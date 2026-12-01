import argparse
import json
import os
import pathlib
import re
import sys
import time
import urllib.request

ROOT = pathlib.Path(__file__).resolve().parent
sys.path.insert(0, str(ROOT))

import library
import pseudocode_to_csharp as converter

model_spec = None
BLOCK = re.compile(r"```(?:pseudocode|pcs|text)?\n(.*?)\n```", re.S)


def current_pseudocode(root):
    sources = sorted(path for path in pathlib.Path(root).rglob("*.pseudocode") if not {"bin", "obj"} & set(path.parts))
    return "\n".join(path.read_text().rstrip() for path in sources)


def library_section(root, edit):
    entries, planned = library.load(root)
    names = sorted(planned) if edit else sorted(set(entries) | set(planned))
    if not names:
        return ""
    return ("# Project library\n\nPublic surface of the project's types. Reuse them; never redefine one. A type marked "
            "planned must be implemented with exactly these public members.\n\n```\n"
            + library.context(root, names) + "\n```")


def build_prompt(plan, context_files, current="", library_text=""):
    examples = "\n\n".join(
        f"```pseudocode\n{path.read_text().rstrip()}\n```" for path in sorted((ROOT / "examples").glob("*/*.pseudocode"))
    )
    context = "\n\n".join(f"# {path}\n```\n{pathlib.Path(path).read_text().rstrip()}\n```" for path in context_files)
    if current:
        task = ("Change the current pseudocode below as the plan asks, in exactly the format below. Return the complete "
                "new pseudocode of every type you change or add, each starting with its FILE line, and nothing for types "
                "that stay the same. Reply with only the pseudocode.")
    else:
        task = ("Write the pseudocode for every type in the plan, in exactly the format below. Start each type with its "
                "FILE line. Reply with only the pseudocode.")
    task += (" Use the common terms (INJECT, LOGGER, OPTIONS, GUARD, LOG, HTTP) wherever they do what the plan "
             "needs, instead of writing the same code out.")
    sections = [task, (ROOT / "FORMAT.md").read_text().rstrip(), "# Examples\n\n" + examples]
    if current:
        sections.append(f"# Current pseudocode\n\n```pseudocode\n{current}\n```")
    sections += [library_text, "# Plan\n\n" + plan.rstrip(), context]
    return "\n\n".join(part for part in sections if part).rstrip() + "\n"


def secret(route):
    return os.environ.get(f"CODEGEN_{route.upper()}_API_KEY")


def request_for(spec, messages):
    route, _, model = spec.partition(":")
    url = os.environ.get(f"CODEGEN_{route.upper()}_URL")
    if not url or not model:
        raise ValueError(f"unknown route in {spec!r}; set its CODEGEN_<ROUTE>_URL and use route:model")
    body = {"model": model, "messages": messages, "max_tokens": 8000, "temperature": 0}
    for field, value in json.loads(os.environ.get(f"CODEGEN_{route.upper()}_BODY") or "{}").items():
        if value is None:
            body.pop(field, None)
        else:
            body[field] = value
    headers = {"Content-Type": "application/json"}
    key = secret(route)
    if key:
        headers["Authorization"] = "Bearer " + key
    return url, headers, body


def ask_full(messages):
    url, headers, body = request_for(model_spec, messages)
    request = urllib.request.Request(url, json.dumps(body).encode(), headers)
    started = time.time()
    reply = json.load(urllib.request.urlopen(request, timeout=300))
    return reply["choices"][0]["message"]["content"], time.time() - started, reply.get("usage", {}), reply.get("model", body["model"])


def ask(messages):
    content, seconds, usage, _ = ask_full(messages)
    return content, seconds, usage["completion_tokens"]


def convert(answer):
    blocks = BLOCK.findall(answer)
    text = "\n".join(blocks) if blocks else answer
    return text, [converter.generate(part) for part in converter.split_files(text)]


def keep_only(pseudocode, only):
    if not only:
        return pseudocode, []
    kept, skipped = [], []
    for part in converter.split_files(pseudocode):
        name = converter.read_type(part).type_name
        (kept if name in only else skipped).append(part if name in only else name)
    return "\n".join(kept), skipped


def main():
    parser = argparse.ArgumentParser(description="Plan in, C# out: a model writes pseudocode, the script writes C#.")
    parser.add_argument("plan")
    parser.add_argument("--context", action="append", default=[], help="tests or existing files the model must see")
    parser.add_argument("--model", required=True, help="model specification")
    parser.add_argument("--root", required=True, help="folder the FILE paths are written under")
    parser.add_argument("--retries", type=int, default=2)
    parser.add_argument("--edit", action="store_true", help="change the .pseudocode files already under --root")
    parser.add_argument("--only", nargs="*", help="type names to write; any other type in the answer is skipped")
    args = parser.parse_args()
    global model_spec
    model_spec = args.model
    current = current_pseudocode(args.root) if args.edit else ""
    if args.edit and not current:
        print(json.dumps({"ok": False, "error": f"no .pseudocode files under {args.root} to edit"}))
        return 1
    library_text = library_section(args.root, args.edit) if pathlib.Path(args.root).exists() else ""
    messages = [{"role": "user", "content": build_prompt(pathlib.Path(args.plan).read_text(), args.context, current, library_text)}]
    attempts = []
    for _ in range(args.retries + 1):
        answer, seconds, tokens = ask(messages)
        try:
            pseudocode, outputs = convert(answer)
        except converter.FormatError as error:
            attempts.append({"seconds": round(seconds, 1), "tokens": tokens, "error": str(error)})
            messages += [{"role": "assistant", "content": answer},
                         {"role": "user", "content": f"FORMAT ERROR: {error}\nReturn all the pseudocode again, fixed."}]
            continue
        if any(not path for path, _ in outputs):
            attempts.append({"seconds": round(seconds, 1), "tokens": tokens, "error": "a type has no FILE line"})
            messages += [{"role": "assistant", "content": answer},
                         {"role": "user", "content": "FORMAT ERROR: every type must start with its FILE line.\nReturn it again, fixed."}]
            continue
        attempts.append({"seconds": round(seconds, 1), "tokens": tokens, "error": None})
        kept, skipped = keep_only(pseudocode, args.only)
        written = converter.write_types(args.root, kept) if kept.strip() else []
        print(json.dumps({"ok": True, "attempts": attempts, "files": written, "skipped": skipped,
                          "contracts": library.check(args.root)}))
        return 0
    failed = pathlib.Path(args.root) / ".library" / "failed-answer.txt"
    failed.parent.mkdir(parents=True, exist_ok=True)
    failed.write_text(answer)
    print(json.dumps({"ok": False, "attempts": attempts, "last_answer": str(failed)}))
    return 1


if __name__ == "__main__":
    sys.exit(main())
