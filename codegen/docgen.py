import argparse
import json
import pathlib
import re
import sys

OPEN = re.compile(r"<!-- generated:([A-Za-z0-9_-]+) -->")
CLOSE = "<!-- /generated -->"
TYPE = re.compile(r"^(?:CLASS|RECORD|INTERFACE|ENUM|STRUCT)\s+(?:[a-z]+\s+)*([A-Z]\w*)")
SECTION = re.compile(r'^CONST\b.*\bSectionName\s*=\s*"([^"]*)"')
ROUTE = re.compile(r'^CONST\b.*?\b(\w*Route)\s*=\s*"([^"]*)"')
HEALTH = re.compile(r'MapHealthChecks\(\s*"([^"]*)"')
PROPERTY = re.compile(r"^PROP\s+.*?(\w+)\s*\{[^}]*\}(?:\s*=\s*(.*?);?)?\s*$")
RANGE = re.compile(r"\bRange\((.*?)\)")
STATUS = r"(?:StatusCodes\.Status(\d{3})\w*|(\d{3})\b)"
ARM = re.compile(r"((?:Problem\.\w+(?:\s+or\s+|\s*\|\s*)?)+|\b_)\s*=>\s*\(?\s*" + STATUS)
ENTRY = re.compile(r"\[(Problem\.\w+)\]\s*=\s*\(?\s*" + STATUS)
FALLBACK = re.compile(r"GetValueOrDefault\([^,()]+,\s*\(?\s*" + STATUS)
TEST = re.compile(r"^(?:FACT|EXAMPLE|THROWS|THEORY)\b")


def read(path):
    return path.read_text(encoding="utf-8-sig")


def sources(root):
    return sorted((root / "pseudocode").rglob("*.pseudocode"))


def types(root):
    for path in sources(root):
        name, lines = None, []
        for line in read(path).splitlines():
            found = TYPE.match(line)
            if found:
                if name:
                    yield name, lines
                name, lines = found.group(1), []
            else:
                lines.append(line)
        if name:
            yield name, lines


def table(headers, rows):
    def row(cells):
        return "| " + " | ".join(str(cell).replace("|", "\\|") for cell in cells) + " |"
    return "\n".join([row(headers), row(["---"] * len(headers))] + [row(cells) for cells in rows]) + "\n"


def configuration(root):
    rows = []
    for _, lines in types(root):
        section = next((m.group(1) for m in map(SECTION.match, lines) if m), None)
        if section is None:
            continue
        attributes = []
        for line in lines:
            if line.startswith("ATTR "):
                attributes.append(line[5:])
                continue
            found = PROPERTY.match(line)
            if found:
                allowed = []
                for attribute in attributes:
                    if re.search(r"\bRequired\b", attribute):
                        allowed.append("required")
                    for bounds in RANGE.findall(attribute):
                        allowed.append(" to ".join(part.strip() for part in bounds.split(",")[:2]))
                if allowed:
                    rows.append((section, found.group(1), found.group(2) or "", ", ".join(allowed)))
            attributes = []
    return table(["Section", "Setting", "Default", "Allowed"], rows)


def endpoints(root):
    rows = []
    literals = []
    for name, lines in types(root):
        for line in lines:
            found = ROUTE.match(line)
            if found:
                rows.append((found.group(2), name))
            literals += [(route, name) for route in HEALTH.findall(line)]
    for route, name in literals:
        if (route, name) not in rows and route not in [r for r, _ in rows]:
            rows.append((route, name))
    return table(["Route", "Type"], rows)


def ci_commands(root):
    lines = read(root / ".github" / "workflows" / "ci.yml").splitlines()
    commands = [line[len("      - run:"):].strip() for line in lines if line.startswith("      - run:")]
    return "```sh\n" + "".join(command + "\n" for command in commands) + "```\n"


def problems(root):
    rows = {}
    for name, lines in types(root):
        if "Problem" not in name.rsplit(".", 1)[-1]:
            continue
        text = "\n".join(line for line in lines if not TEST.match(line) and not line.lstrip().startswith("EXPECT"))
        for names, named, plain in ARM.findall(text):
            for problem in re.findall(r"Problem\.(\w+)", names) or ["any other"]:
                rows[problem] = named or plain
        for problem, named, plain in ENTRY.findall(text):
            rows[problem.split(".")[1]] = named or plain
        for named, plain in FALLBACK.findall(text):
            rows["any other"] = named or plain
    if not rows:
        raise ValueError("no Problem to status mapping found in a type named ...Problem...")
    return table(["Problem", "HTTP status"], rows.items())


def plan(root):
    return json.loads(read(root / "codegen" / "compose.json")).get("components", [])


def components(root):
    return table(["Component", "Folder"], [(use["use"], use.get("with", {}).get("Folder", "")) for use in plan(root)])


def count(lines):
    return sum(1 for line in lines if TEST.match(line))


def tests(root):
    present = sources(root)
    total = sum(count(read(path).splitlines()) for path in present)
    have = {path.relative_to(root / "pseudocode").with_suffix("").as_posix() for path in present}
    uses = plan(root) if (root / "codegen" / "compose.json").exists() else []
    for use in uses:
        folder = root / "codegen" / "components" / use["use"]
        if not folder.is_dir():
            raise ValueError(f"component folder missing: {folder}")
        for source in sorted(folder.glob("*.pseudocode")):
            text = read(source)
            for key, value in use.get("with", {}).items():
                text = text.replace("{{" + key + "}}", value)
            composed = False
            for line in text.splitlines():
                if line.startswith("FILE "):
                    path = pathlib.PurePosixPath(line[5:].strip()).with_suffix("").as_posix()
                    composed = path not in have
                elif composed and TEST.match(line):
                    total += 1
    return f"{total}\n"


BLOCKS = {
    "configuration": configuration,
    "endpoints": endpoints,
    "ci-commands": ci_commands,
    "problems": problems,
    "components": components,
    "tests": tests,
}


def fill(root, path):
    lines = path.read_bytes().decode("utf-8").splitlines(keepends=True)
    output, stale, errors = [], [], []
    where = path.relative_to(root).as_posix()
    index = 0
    while index < len(lines):
        line = lines[index]
        output.append(line)
        index += 1
        found = OPEN.fullmatch(line.rstrip("\r\n").lstrip("﻿"))
        if not found:
            continue
        name = found.group(1)
        end = index
        while end < len(lines) and lines[end].rstrip("\r\n") != CLOSE and not OPEN.fullmatch(lines[end].rstrip("\r\n")):
            end += 1
        if end == len(lines) or lines[end].rstrip("\r\n") != CLOSE:
            errors.append(f"{where}: block '{name}' has no closing line")
            continue
        current = "".join(lines[index:end])
        wanted = current
        if name not in BLOCKS:
            errors.append(f"{where}: unknown block '{name}'")
        else:
            try:
                wanted = BLOCKS[name](root)
                if line.endswith("\r\n"):
                    wanted = wanted.replace("\n", "\r\n")
            except (OSError, ValueError, KeyError) as error:
                errors.append(f"{where}: block '{name}': {error}")
        if wanted != current:
            stale.append(f"{where}: block '{name}' differs")
        output += [wanted, lines[end]]
        index = end + 1
    return "".join(output), stale, errors


def main(argv=None):
    parser = argparse.ArgumentParser()
    parser.add_argument("--project", required=True)
    parser.add_argument("--check", action="store_true")
    parser.add_argument("--errors", action="store_true", help="report only blocks that cannot be generated; write nothing")
    arguments = parser.parse_args(argv)
    root = pathlib.Path(arguments.project)
    documents = [path for path in [root / "README.md", *sorted((root / "docs").glob("*.md"))] if path.is_file()]
    failed = False
    for path in documents:
        text, stale, errors = fill(root, path)
        for message in errors + (stale if arguments.check else []):
            print(message, file=sys.stderr)
            failed = True
        if stale and not arguments.check and not arguments.errors:
            path.write_bytes(text.encode("utf-8"))
    return 1 if failed else 0


if __name__ == "__main__":
    sys.exit(main())
