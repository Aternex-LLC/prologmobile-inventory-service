import argparse
import concurrent.futures
import difflib
import hashlib
import json
import pathlib
import re
import subprocess
import sys
import threading
import time
import urllib.error
import xml.etree.ElementTree as ElementTree

ROOT = pathlib.Path(__file__).resolve().parent
sys.path.insert(0, str(ROOT))

import generate as runner
import library
import pseudocode_to_csharp as converter

TODO = re.compile(r"^\s+TODO\b")
INSTRUCTIONS = (
    "Complete this pseudocode file. Replace every TODO line with the steps that do what it says, in the format below. "
    "Keep every other line exactly as it is: declarations, signatures, ATTR, SUBJECT, EXAMPLE, THROWS, FACT and their "
    "steps. Do not add or remove members. The EXAMPLE, THROWS and FACT lines are the tests your steps must pass. "
    "Gate: each method has complexity 4 or less. Each IF, ELSE IF, FOREACH, FOR, WHILE, DO, CASE and DEFAULT adds 1, "
    "and so does each &&, ||, ??, ?., ?[ and ternary ? anywhere in the method, including inside lambdas. A method "
    "starts at 1. When a TODO needs more, add private static METHOD helpers (a bool helper per condition works well). "
    "Gate: the tests must reach every line and every branch you write (100% line and branch coverage). Write only the "
    "conditions the TODO asks for: no extra null checks, fallbacks, throws or guards. When the TODO says a value is never "
    "null, use ! instead of checking it. "
    "Other gates: no comments; async methods end in Async; warnings are errors with nullable on. Reply with only the "
    "complete file in one ```pseudocode block."
)


def fixed_lines(text):
    return [line.rstrip() for line in text.splitlines() if line.strip() and not line.startswith(" ")]


def added_private_methods(original, filled):
    before = set(fixed_lines(original))
    return [line for line in fixed_lines(filled) if line not in before]


def check_preserved(original, filled):
    if any(TODO.match(line) for line in filled.splitlines()):
        return "a TODO line is still there; replace every TODO with steps"
    kept = set(fixed_lines(filled))
    missing = [line for line in fixed_lines(original) if line not in kept]
    if missing:
        return "these lines were changed or removed; keep them exactly: " + " | ".join(missing[:5])
    extra = [line for line in added_private_methods(original, filled) if not line.startswith(("METHOD private ", "USING "))]
    if extra:
        return "only private METHOD and USING lines may be added; remove or restore: " + " | ".join(extra[:5])
    return step_problem(original, filled)


def is_new_member(line):
    return line.startswith(("METHOD private ", "USING "))


def step_problem(original, filled):
    before = [line.rstrip() for line in original.splitlines() if line.strip()]
    after = [line.rstrip() for line in filled.splitlines() if line.strip()]
    for tag, i1, i2, j1, j2 in difflib.SequenceMatcher(a=before, b=after, autojunk=False).get_opcodes():
        removed, added = before[i1:i2], after[j1:j2]
        if tag == "equal":
            continue
        kept = [line for line in removed if not TODO.match(line)]
        if kept:
            return "these lines were changed or removed; keep them exactly: " + " | ".join(kept[:5])
        if not removed and not is_new_member(added[0]):
            return "steps may only replace TODO lines; every other step, including test steps, stays exactly as it is. Added here: " + " | ".join(added[:3])
        if any(not line.startswith(" ") and not is_new_member(line) for line in added):
            return "only private METHOD and USING lines may be added; remove or restore: " + " | ".join(added[:3])
    return None


def validate(filled, root):
    location = converter.project_location(root)
    pieces = [piece for source in converter.project_sources(root) for piece in converter.split_files(source.read_text())]
    try:
        converter.check_injections_used(filled)
        contracts = converter.contracts_in(pieces + [filled], location)
        converter.generate_all(filled, converter.unambiguous(converter.project_types(root)), contracts, location)
    except converter.FormatError as error:
        return f"FORMAT ERROR: {error}"
    return None


def prompt_for(text, root, feedback):
    surface = library.context(root) if pathlib.Path(root).exists() else ""
    sections = [INSTRUCTIONS, (ROOT / "FORMAT.md").read_text().rstrip(),
                "# Examples\n\n" + "\n\n".join(f"```pseudocode\n{p.read_text().rstrip()}\n```"
                                              for p in sorted((ROOT / "examples").glob("*/*.pseudocode")))]
    if surface:
        sections.append("# Project library (public surface; use these exactly)\n\n```\n" + surface + "\n```")
    sections.append("# File to complete\n\n```pseudocode\n" + text.rstrip() + "\n```")
    if feedback:
        sections.append("# The build or tests failed for this file\n\n" + feedback.rstrip())
    return "\n\n".join(sections) + "\n"


class AttemptLog:
    def __init__(self, folder):
        self.folder = pathlib.Path(folder) if folder else None
        self.lock = threading.Lock()
        if self.folder:
            (self.folder / "prompts").mkdir(parents=True, exist_ok=True)

    def write(self, entry, messages):
        if not self.folder:
            return
        text = json.dumps(messages, indent=1)
        digest = hashlib.sha256(text.encode()).hexdigest()
        with self.lock:
            (self.folder / "prompts" / f"{digest}.txt").write_text(text)
            with open(self.folder / "attempts.jsonl", "a") as out:
                out.write(json.dumps({**entry, "prompt_sha256": digest}) + "\n")


class ProviderError(Exception):
    pass


class ProviderGate:
    TRIES = 5
    FIRST_WAIT = 2.0
    LONGEST_WAIT = 30.0
    RETRY_STATUSES = (429, 503)
    SLEEP = staticmethod(time.sleep)

    def __init__(self, limit, sleep=None, folder=None):
        self.slots = threading.BoundedSemaphore(limit)
        self.sleep = sleep or type(self).SLEEP
        self.folder = pathlib.Path(folder) if folder else None
        self.lock = threading.Lock()
        self.retries = []

    def free(self):
        return self.slots._value

    def wait_for(self, error, attempt):
        header = (error.headers or {}).get("Retry-After")
        wanted = float(header) if header and header.strip().isdigit() else self.FIRST_WAIT * 2 ** (attempt - 1)
        return min(wanted, self.LONGEST_WAIT)

    def record(self, entry):
        with self.lock:
            self.retries.append(entry)
            if self.folder:
                self.folder.mkdir(parents=True, exist_ok=True)
                with open(self.folder / "provider.jsonl", "a") as out:
                    out.write(json.dumps({**entry, "at": round(time.time(), 1)}) + "\n")

    def ask(self, messages):
        for attempt in range(1, self.TRIES + 1):
            with self.slots:
                try:
                    return runner.ask_full(messages)
                except urllib.error.HTTPError as error:
                    if error.code not in self.RETRY_STATUSES:
                        raise
                    if attempt == self.TRIES:
                        raise ProviderError(f"HTTP {error.code} after {self.TRIES} tries") from error
                    wait = self.wait_for(error, attempt)
                    status = error.code
                    error.close()
            self.record({"status": status, "wait": wait, "try": attempt})
            self.sleep(wait)
        raise ProviderError("no tries left")


DEFAULT_GATE = ProviderGate(64)


def fill_one(source, root, original, feedback=None, retries=2, log=None, round_number=0, gate=None):
    log = log or AttemptLog(None)
    gate = gate or DEFAULT_GATE
    messages = [{"role": "user", "content": prompt_for(original if feedback is None else source.read_text(), root, feedback)}]
    attempts = []
    name = str(pathlib.Path(source).resolve().relative_to(pathlib.Path(root).resolve()))
    for attempt in range(1, retries + 2):
        try:
            answer, seconds, usage, model = gate.ask(messages)
        except ProviderError as error:
            attempts.append({"seconds": 0, "tokens": 0, "problem": f"provider: {error}"})
            return None, attempts
        tokens = usage.get("completion_tokens", 0)
        answer = answer or ""
        blocks = runner.BLOCK.findall(answer)
        filled = (blocks[-1] if blocks else answer).strip() + "\n"
        problem = None if answer.strip() else "the reply had no text; reply with the whole file in one ```pseudocode block"
        if problem is None:
            problem = check_preserved(original, filled)
        if problem is None:
            problem = validate(filled, root)
        log.write({"file": name, "round": round_number, "attempt": attempt, "model": model, "usage": usage, "seconds": round(seconds, 2),
                   "reply": answer, "filled": filled, "problem": problem, "accepted": problem is None}, messages)
        attempts.append({"seconds": round(seconds, 1), "tokens": tokens, "problem": problem})
        if problem is None:
            return filled, attempts
        messages += [{"role": "assistant", "content": answer}, {"role": "user", "content": problem + "\nReturn the whole file again, fixed."}]
    return None, attempts


def copy_folder(root, source):
    relative = pathlib.Path(source).resolve().relative_to(pathlib.Path(root).resolve())
    return pathlib.Path(root) / ".codegen" / "todo" / relative.parent, relative.stem


def saved(root, source, kind="todo"):
    folder, stem = copy_folder(root, source)
    numbered = [(int(p.suffixes[-2][1:]), p) for p in folder.glob(f"{stem}.*.{kind}")]
    return [p for _, p in sorted(numbered)]


def save_copy(root, source, text, kind="todo"):
    copies = saved(root, source, kind)
    if copies and copies[-1].read_text() == text:
        return copies[-1]
    folder, stem = copy_folder(root, source)
    folder.mkdir(parents=True, exist_ok=True)
    number = int(copies[-1].suffixes[-2][1:]) + 1 if copies else 1
    target = folder / f"{stem}.{number}.{kind}"
    target.write_text(text)
    return target


def all_saved_sources(root):
    folder = pathlib.Path(root) / ".codegen" / "todo"
    names = {p.relative_to(folder).parent / (p.name.rsplit(".", 2)[0] + ".pseudocode") for p in folder.rglob("*.todo")}
    return [pathlib.Path(root) / name for name in sorted(names)]


def todo_texts(root, sources, retry):
    originals = {}
    for source in sources:
        current = source.read_text() if source.exists() else None
        if retry:
            copies = saved(root, source)
            if not copies:
                raise SystemExit(f"{source}: no saved TODO copy under {copy_folder(root, source)[0]}")
            originals[source] = copies[-1].read_text()
            if current is not None and current != originals[source]:
                save_copy(root, source, current, "filled")
        elif current is None:
            raise SystemExit(f"{source}: no such file (paths are relative to --root {root})")
        else:
            originals[source] = current
            if any(TODO.match(line) for line in current.splitlines()):
                save_copy(root, source, current)
    return originals


def coverage_gaps(root, folder, names):
    reports = sorted((pathlib.Path(root) / folder).glob("*/coverage.cobertura.xml"), key=lambda p: p.stat().st_mtime)
    if not reports:
        return {}
    gaps = {}
    for entry in ElementTree.parse(reports[-1]).iter("class"):
        source = pathlib.Path(entry.get("filename"))
        if source.stem not in names or not source.exists():
            continue
        code = source.read_text().splitlines()
        for line in entry.iter("line"):
            number = int(line.get("number"))
            text = code[number - 1].strip() if number <= len(code) else ""
            branches = re.search(r"\((\d+)/(\d+)\)", line.get("condition-coverage") or "")
            if int(line.get("hits")) == 0:
                problem = f"line {number}: the tests never reach `{text}`; remove a check or branch the TODO did not ask for"
            elif branches and branches.group(1) != branches.group(2):
                problem = f"line {number}: the tests reach {branches.group(1)} of {branches.group(2)} branches of `{text}`; remove a check the TODO did not ask for"
            else:
                continue
            if problem not in gaps.setdefault(source.stem, []):
                gaps[source.stem].append(problem)
    return gaps


def build_and_test(root, build, test, coverage=None, names=()):
    failures = {}
    built = subprocess.run(build, shell=True, cwd=root, capture_output=True, text=True)
    for match in re.finditer(r"/([A-Za-z0-9_]+)\.cs\((\d+),\d+\): error ([A-Z0-9]+): ([^\[\n]+)", built.stdout + built.stderr):
        failures.setdefault(match.group(1), set()).add(f"line {match.group(2)}: {match.group(3)} {match.group(4).strip()}")
    if built.returncode != 0:
        return False, failures
    tested = subprocess.run(test, shell=True, cwd=root, capture_output=True, text=True)
    output = tested.stdout + tested.stderr
    for match in re.finditer(r"^\s+Failed [\w.]+\.(\w+?)(?:Tests|ContractTests)?\.(\w+)[^\n]*\n\s+Error Message:\n\s+([^\n]+)", output, re.M):
        failures.setdefault(match.group(1), set()).add(f"test {match.group(2)}: {match.group(3).strip()}")
    if tested.returncode != 0 or not coverage:
        return tested.returncode == 0, failures
    gaps = coverage_gaps(root, coverage, names)
    for name, problems in gaps.items():
        failures.setdefault(name, set()).update(problems)
    return not gaps, failures


def owner_of(name, sources):
    for source in sources:
        if source.stem == name:
            return source
    for source in sources:
        if name.startswith(source.stem) and name != source.stem:
            return source
    return None


def main():
    parser = argparse.ArgumentParser(description="Fill the TODO steps of pseudocode files concurrently, then build, test and repair.")
    parser.add_argument("files", nargs="*")
    parser.add_argument("--retry", action="store_true", help="fill again from the saved TODO copies (all of them when no file is given)")
    parser.add_argument("--root", required=True)
    parser.add_argument("--build", required=True, help="shell command that builds, run from --root")
    parser.add_argument("--test", required=True, help="shell command that runs the tests, run from --root")
    parser.add_argument("--rounds", type=int, default=2, help="repair rounds after the first fill")
    parser.add_argument("--log", help="folder that receives every prompt and reply, for provenance")
    parser.add_argument("--model", required=True, help="model specification, passed through unchanged")
    parser.add_argument("--max-concurrent", type=int, default=8, help="model requests in flight at once from this process")
    parser.add_argument("--coverage", help="results folder of the test command's cobertura report; gaps in filled files fail the round")
    args = parser.parse_args()
    root = pathlib.Path(args.root)
    runner.model_spec = args.model
    sources = [pathlib.Path(f) for f in args.files] or (all_saved_sources(root) if args.retry else [])
    if not sources:
        parser.error("give the files to fill, or --retry with saved TODO copies under <root>/.codegen/todo")
    originals = todo_texts(root, sources, args.retry)
    unfilled = set(sources)
    report = {"fills": {}, "rounds": []}
    started = time.time()
    log = AttemptLog(args.log)
    gate = ProviderGate(args.max_concurrent, folder=args.log)

    def run(batch, feedback, round_number=0):
        with concurrent.futures.ThreadPoolExecutor(max_workers=len(batch)) as pool:
            futures = {pool.submit(fill_one, s, root, originals[s], feedback.get(s), 2, log, round_number, gate): s for s in batch}
            for future in concurrent.futures.as_completed(futures):
                source = futures[future]
                filled, attempts = future.result()
                report["fills"].setdefault(str(source), []).append(attempts)
                if filled is not None:
                    converter.write_types(root, filled)
                    unfilled.discard(source)

    run(sources, {})
    for round_number in range(args.rounds + 1):
        passed, failures = build_and_test(root, args.build, args.test, args.coverage, [s.stem for s in sources])
        report["rounds"].append({"seconds": round(time.time() - started, 1), "passed": passed,
                                 "failures": {k: sorted(v)[:8] for k, v in failures.items()}})
        if passed or round_number == args.rounds:
            break
        feedback = {}
        for name, problems in failures.items():
            owner = owner_of(name, sources)
            if owner is not None:
                feedback[owner] = feedback.get(owner, "") + "\n".join(f"- {p}" for p in sorted(problems)) + "\n"
        if not feedback:
            break
        run(list(feedback), feedback, round_number + 1)
    report["seconds"] = round(time.time() - started, 1)
    report["unfilled"] = sorted(str(s) for s in unfilled)
    print(json.dumps(report, indent=1))
    return 0 if not unfilled and report["rounds"] and report["rounds"][-1]["passed"] else 1


if __name__ == "__main__":
    sys.exit(main())
