import argparse
import json
import os
import pathlib
import re
import sys
from dataclasses import dataclass, field

ROOT = pathlib.Path(__file__).resolve().parent
sys.path.insert(0, str(ROOT))

import pseudocode_to_csharp as converter

KEYWORDS = ROOT / "library" / "keywords.json"
CONTRACTS = pathlib.Path(".library") / "contracts"
MAX_DEPENDENCIES = 4
MAX_PUBLIC_METHODS = 7
MAX_INTERFACE_MEMBERS = 5
SHARED_METHOD_NAMES = {"ToString", "Equals", "GetHashCode", "Dispose", "DisposeAsync", "Deconstruct", "Main"}
PARAMETER_MODIFIERS = {"this", "ref", "out", "in", "params", "scoped", "readonly"}
TYPE_WORD = re.compile(r"\b[A-Z]\w*\b")
TEST_ATTRIBUTE = re.compile(r"^(Fact|Theory)\b")


def constructor_parameters(text):
    start = text.index("(")
    depth = 0
    for index in range(start, len(text)):
        depth += {"(": 1, ")": -1}.get(text[index], 0)
        if depth == 0:
            return text[start + 1:index]
    raise converter.FormatError(f"unbalanced constructor {text!r}")


@dataclass
class TypeEntry:
    name: str
    kind: str
    namespace: str
    file: str
    source: pathlib.Path | None
    declaration: str
    bases: list
    dependencies: list
    members: list
    text: str
    planned: bool = False
    static: bool = False
    referenced: set = field(default_factory=set)

    @property
    def key(self):
        return f"{self.namespace}.{self.name}"


def split_top_level(text, separator=","):
    parts, depth, current = [], 0, ""
    for char in text:
        depth += {"(": 1, "<": 1, "[": 1, "{": 1, ")": -1, ">": -1, "]": -1, "}": -1}.get(char, 0)
        if char == separator and depth == 0:
            parts.append(current)
            current = ""
        else:
            current += char
    parts.append(current)
    return [p.strip() for p in parts if p.strip()]


def parameter_types(parameters):
    types = []
    for parameter in split_top_level(parameters):
        parameter = re.sub(r"^\[[^\]]*\]\s*", "", parameter).split("=")[0].strip()
        words = [w for w in parameter.split() if w not in PARAMETER_MODIFIERS]
        if len(words) >= 2:
            types.append(" ".join(words[:-1]))
    return types


def base_name(type_text):
    return re.sub(r"[<?\[].*$", "", type_text.strip())


def head_and_bases(name_part):
    depth = 0
    for index, char in enumerate(name_part):
        depth += {"(": 1, "<": 1, ")": -1, ">": -1}.get(char, 0)
        if char == ":" and depth == 0:
            return name_part[:index].strip(), split_top_level(name_part[index + 1:])
    return name_part.strip(), []


def surface(declaration):
    return re.split(r"\s*(?:=>|\{|=(?!=))", declaration, maxsplit=1)[0].strip()


def public_members(info):
    members = []
    interface = info.kind == "INTERFACE"
    head, _ = head_and_bases(info.name_part)
    if "(" in head and info.kind in ("RECORD", "CLASS", "STRUCT"):
        inner = head[head.index("(") + 1: head.rindex(")")]
        kind = "property" if info.kind == "RECORD" else "primary constructor"
        members += [(kind, p) for p in split_top_level(inner)]
    for member in info.members:
        if member.kind == "EXTENSION":
            members += [(f"extension{member.text}", surface(child.text)) for child in member.children
                        if child.text.startswith("public ")]
            continue
        visible = interface and not member.text.startswith("private ")
        visible = visible or member.text.startswith(("public ", "protected "))
        if member.kind == "VALUE":
            members.append(("value", member.text.split("=")[0].strip()))
        elif member.kind == "CTOR" and member.text.startswith(("public ", "protected ")):
            members.append(("constructor", f"{info.type_name}({constructor_parameters(member.text)})"))
        elif visible and member.kind in ("CONST", "PROP", "EVENT", "FIELD"):
            members.append((member.kind.lower().replace("prop", "property"), surface(member.text)))
        elif visible and member.kind == "METHOD" and not TEST_ATTRIBUTE.match(" ".join(member.attributes)):
            members.append(("method", converter.split_constraints(member.text).split("\n")[0]))
    return members


def dependencies(info):
    found = []
    head, _ = head_and_bases(info.name_part)
    if "(" in head and info.kind == "CLASS":
        found += parameter_types(head[head.index("(") + 1: head.rindex(")")])
    for member in info.members:
        if member.kind == "CTOR" and not member.text.startswith("static "):
            found += parameter_types(constructor_parameters(member.text))
    return found


def entry_from(text, source, planned=False):
    info = converter.read_type(text)
    _, bases = head_and_bases(info.name_part)
    declaration = f"{info.kind} {' '.join(info.modifiers)} {info.rest}".replace("  ", " ")
    return TypeEntry(info.type_name, info.kind, info.namespace, info.path or "", source, declaration, bases,
                     dependencies(info), public_members(info), text, planned, "static" in info.modifiers)


def pseudocode_files(root):
    yield from converter.project_sources(root)


def contract_files(root):
    folder = pathlib.Path(root) / CONTRACTS
    return sorted(folder.glob("*.pseudocode")) if folder.exists() else []


def contract_parse(text):
    path, usings, namespace, type_line, members = converter.parse(text)
    for member in members:
        if member.steps and member.kind in ("CTOR", "METHOD"):
            raise converter.FormatError(f"a contract declares members only; {member.text} has steps")
    return path, namespace, type_line, members


def contract_entry(text, source):
    contract_parse(text)
    return entry_from(text, source, planned=True)


def load(root):
    entries = {}
    for source in pseudocode_files(root):
        for part in converter.split_files(source.read_text()):
            entry = entry_from(part, source)
            if (pathlib.Path(root) / entry.file).resolve() == converter.source_path(root, source).resolve():
                entries[entry.key] = entry
    planned = {}
    for source in contract_files(root):
        entry = contract_entry(source.read_text(), source)
        if entry.key in planned:
            raise converter.FormatError(f"two contracts for {entry.key}: {planned[entry.key].source.name} and {source.name}")
        planned[entry.key] = entry
    by_name = {}
    for entry in list(entries.values()) + list(planned.values()):
        by_name.setdefault(entry.name, set()).add(entry.key)
    for entry in list(entries.values()) + list(planned.values()):
        words = set(TYPE_WORD.findall(converter.strip_strings(entry.text)))
        entry.referenced = {key for word in words & set(by_name) for key in by_name[word]} - {entry.key}
    return entries, planned


def references_to(entries, key):
    return sorted(e.name for e in entries.values() if key in e.referenced)


def resolve(everything, name):
    if name in everything:
        return name
    matches = sorted(k for k, e in everything.items() if e.name == name)
    if len(matches) > 1:
        raise converter.FormatError(f"{name} is ambiguous: {', '.join(matches)}")
    return matches[0] if matches else None


def describe(entry, entries):
    lines = [f"{entry.declaration}{'  (planned)' if entry.planned else ''}", f"  namespace {entry.namespace}",
             f"  file {entry.file}"]
    if entry.dependencies:
        lines.append(f"  depends on {', '.join(entry.dependencies)}")
    used_by = references_to(entries, entry.key)
    if used_by:
        lines.append(f"  used by {', '.join(used_by)}")
    lines += [f"  {kind} {signature}" for kind, signature in entry.members]
    return "\n".join(lines)


def compact(entry):
    lines = [f"{entry.declaration}{'  (planned: implement exactly this)' if entry.planned else ''}"]
    lines += [f"  {signature}" for kind, signature in entry.members if kind != "value"]
    values = [signature for kind, signature in entry.members if kind == "value"]
    if values:
        lines.append(f"  values {', '.join(values)}")
    return "\n".join(lines)


def context(root, names=None):
    entries, planned = load(root)
    everything = {**entries, **planned}
    if names:
        wanted, frontier = set(), [k for k in (resolve(everything, n) for n in names) if k]
        while frontier:
            name = frontier.pop()
            if name not in wanted:
                wanted.add(name)
                frontier += [n for n in everything[name].referenced if n in everything and n not in wanted]
        chosen = [everything[n] for n in sorted(wanted)]
    else:
        chosen = sorted(everything.values(), key=lambda e: (e.namespace, e.name))
    return "\n\n".join(compact(e) for e in chosen)


def solid(root):
    entries, planned = load(root)
    findings = []
    concrete = {e.name: e for e in entries.values() if e.kind == "CLASS" and not e.static}
    interfaces_by_name = {e.name for e in entries.values() if e.kind == "INTERFACE"}
    for entry in entries.values():
        if entry.kind != "CLASS":
            continue
        dependency_names = [base_name(d) for d in entry.dependencies]
        for dependency in dependency_names:
            if dependency in concrete:
                interfaces = [base_name(b) for b in concrete[dependency].bases if base_name(b) in interfaces_by_name]
                hint = f"; depend on {', '.join(interfaces)} instead" if interfaces else "; give it an interface"
                findings.append(f"D {entry.name} depends on the concrete class {dependency}{hint}")
        if len(dependency_names) > MAX_DEPENDENCIES:
            findings.append(f"S {entry.name} takes {len(dependency_names)} dependencies (more than {MAX_DEPENDENCIES})")
        methods = [s for k, s in entry.members if k == "method" and " operator " not in s]
        if len(methods) > MAX_PUBLIC_METHODS:
            findings.append(f"S {entry.name} has {len(methods)} public methods (more than {MAX_PUBLIC_METHODS})")
    for entry in entries.values():
        if entry.kind == "INTERFACE" and len(entry.members) > MAX_INTERFACE_MEMBERS:
            findings.append(f"I {entry.name} has {len(entry.members)} members (more than {MAX_INTERFACE_MEMBERS})")
    declared_by_interfaces = {method_key(s) for e in list(entries.values()) + list(planned.values())
                              if e.kind == "INTERFACE" for k, s in e.members if k == "method"}
    owners = {}
    for entry in entries.values():
        if entry.kind == "INTERFACE":
            continue
        for kind, signature in entry.members:
            key = method_key(signature) if kind == "method" else None
            if (key and key[0] not in SHARED_METHOD_NAMES and "operator" not in signature
                    and " override " not in f" {signature} " and key not in declared_by_interfaces):
                owners.setdefault(key, []).append(entry.name)
    for (name, parameters), types in sorted(owners.items()):
        if len(types) > 1:
            findings.append(f"DRY {name}({', '.join(parameters)}) is public in {', '.join(sorted(types))}; keep one")
    partial = os.environ.get("SOLID_PARTIAL") == "1"
    return findings + ([] if partial else dead_members(root, entries, declared_by_interfaces)) + banned(entries) + guards_pass(root, entries) + limits_generated(root, entries) + null_guards_tested(entries)


NULL_ARGUMENT = re.compile(r"^(\([^()]*\))?\s*(null!?|default!?)$")


def arguments(call):
    found = top_level_calls(call)
    return split_arguments(found[-1][1]) if found else []


def split_arguments(inner):
    parts, depth, current = [], 0, ""
    for char in inner + ",":
        if char == "," and depth == 0:
            parts.append(current.strip())
            current = ""
            continue
        depth += {"(": 1, "[": 1, "{": 1, "<": 0, ")": -1, "]": -1, "}": -1}.get(char, 0)
        current += char
    return [part for part in parts if part]


def parameter_names(signature):
    opening = converter.parameter_list(signature)[0] if not signature.lstrip().split(" ", 1)[-1].startswith("(") and re.search(r"\S\(", signature) else signature.index("(")
    depth, closing = 0, len(signature)
    for index in range(opening, len(signature)):
        depth += {"(": 1, ")": -1}.get(signature[index], 0)
        if depth == 0:
            closing = index
            break
    inner = signature[opening + 1:closing]
    names, depth, current = [], 0, ""
    for char in inner + ",":
        if char == "," and depth == 0:
            if current.strip():
                names.append(current.split("=", 1)[0].split()[-1])
            current = ""
            continue
        depth += {"(": 1, "<": 1, "[": 1, ")": -1, ">": -1, "]": -1}.get(char, 0)
        current += char
    return names


def null_guards_tested(entries):
    calls = []
    for entry in entries.values():
        calls += [call for call in re.findall(r"^THROWS ArgumentNullException (.+)$", entry.text, re.M)]
        calls += [call for call in re.findall(r"^\s+EXPECT ArgumentNullException FROM (.+)$", entry.text, re.M)]
    nulled = {(name, index) for call in calls for name, inner in top_level_calls(call) for index, argument in enumerate(split_arguments(inner)) if NULL_ARGUMENT.match(argument)}
    findings = []
    for entry in entries.values():
        if not entry.file.startswith("src/") or "/Common/" in entry.file:
            continue
        limited = set(re.findall(r"^LIMITS (\S+) ", entry.text, re.M))
        header = None
        for line in converter.split_tests(entry.text)[0].splitlines():
            if line.startswith(("METHOD ", "CTOR ")):
                header = line
                continue
            guarded = re.match(r"^\s+(?:GUARD (\S+) NOT NULL|NOTNULL (\S+))\s*$", line)
            if not guarded or header is None or " private " in f" {header} ":
                continue
            value = guarded.group(1) or guarded.group(2)
            signature = header.split(" ", 1)[1]
            names = parameter_names(signature) if "(" in signature else []
            if value not in names or value in limited:
                continue
            name = entry.name if header.startswith("CTOR ") else method_key(signature)[0]
            if (name, names.index(value)) not in nulled:
                findings.append(f"NULL {entry.name}: no test passes null for {value} to {name}; add a LIMITS {value} line")
    return findings


def limits_generated(root, entries):
    lock = pathlib.Path(root) / "codegen" / "compose.lock.json"
    composed = set(json.loads(lock.read_text())) if lock.exists() else set()
    findings = []
    for entry in entries.values():
        if not entry.file.startswith("src/") or entry.file in composed or "/Common/" in entry.file:
            continue
        covered = set(re.findall(r"^LIMITS (\S+) ", entry.text, re.M))
        for value, condition in re.findall(r"^\s+GUARD (\S+) (.+)$", entry.text, re.M):
            if condition.strip() != "NOT NULL" and converter.boundaries(condition.strip()) and value not in covered:
                findings.append(f"LIMITS {entry.name}: the guard on {value} ({condition.strip()}) has no LIMITS line, so its boundaries are not generated")
                covered.add(value)
    return findings


THROWS_CALL = re.compile(r"^THROWS \S+ (.+)$", re.M)


def top_level_calls(call):
    call = call.strip().removeprefix("await ").strip()
    depth, found = 0, []
    for index, char in enumerate(call):
        if char == "(" and depth == 0:
            head = re.sub(r"<[^<>]*>$", "", call[:index].rstrip())
            name = re.search(r"([A-Za-z_]\w*)$", head)
            close, inner = index, 0
            for close in range(index, len(call)):
                inner += {"(": 1, ")": -1}.get(call[close], 0)
                if inner == 0:
                    break
            if name:
                found.append((name.group(1), call[index + 1:close]))
        depth += {"(": 1, "[": 1, "{": 1, ")": -1, "]": -1, "}": -1}.get(char, 0)
    return found


def callee(call):
    found = top_level_calls(call)
    return found[-1][0] if found else None


def guards_pass(root, entries):
    lock = pathlib.Path(root) / "codegen" / "compose.lock.json"
    composed = set(json.loads(lock.read_text())) if lock.exists() else set()
    passing = []
    for entry in entries.values():
        _, spec = converter.split_tests(entry.text)
        passing += [step for case in spec.cases for _, step in case.steps if not (step.startswith("EXPECT ") and " FROM " in step)]
    corpus = converter.strip_strings("\n".join(passing))
    findings = []
    for entry in entries.values():
        if entry.file in composed or "/Common/" in entry.file:
            continue
        for call in sorted(set(THROWS_CALL.findall(entry.text))):
            name = callee(converter.strip_strings(call))
            if name and name not in SHARED_METHOD_NAMES and not re.search(rf"\b{re.escape(name)}\s*(?:<[^()]*>)?\(", corpus):
                findings.append(f"GUARD {entry.name}: {name} is tested only where it throws; add a test where it succeeds")
    return findings


REFLECTION = re.compile(r"\bBindingFlags\.|\bActivator\.CreateInstance\(|\bSystem\.Reflection\b|(typeof\([^)]*\)|GetType\(\))\.Get(Field|Property|Method|Constructor|Fields|Properties|Methods|Member|Members)\b")
DISPOSABLE = r"(?:[\w.]+\.)?(HttpClient|HttpRequestMessage|HttpResponseMessage|CancellationTokenSource|HttpClientHandler|SocketsHttpHandler)"
UNDISPOSED = re.compile(rf"^\s+LET (\w+) = new {DISPOSABLE}\b", re.M)
SHARED_CLIENT = re.compile(rf"^FIELD [^\n]*\bstatic\b[^\n=]*\b{DISPOSABLE}\s+\w+", re.M)


def test_text(entry):
    if entry.file.startswith("tests/"):
        return entry.text
    _, spec = converter.split_tests(entry.text)
    return "\n".join(f"  {step}" for case in spec.cases for _, step in case.steps)


def banned(entries):
    enums = sorted({e.name for e in entries.values() if e.kind == "ENUM"})
    alternatives = "|".join(map(re.escape, enums))
    enum_map = re.compile(rf"Dictionary<\s*(?:[\w.]+\.)?({alternatives})\s*,") if enums else None
    enum_keys = re.compile(rf"\[\s*(?:[\w.]+\.)?({alternatives})\.\w+\s*\]\s*=|\{{\s*(?:[\w.]+\.)?({alternatives})\.\w+\s*,") if enums else None
    findings = []
    for entry in entries.values():
        production = converter.strip_strings(converter.split_tests(entry.text)[0])
        tests = converter.strip_strings(test_text(entry))
        if enum_map and entry.file.startswith("src/") and enum_map.search(production) and enum_keys.search(production):
            findings.append(f"ENUM {entry.name} maps an enum through a dictionary; use a switch expression so a new value fails to compile")
        if REFLECTION.search(tests):
            findings.append(f"REFLECT {entry.name} uses reflection; test only the public or internal surface")
        for match in UNDISPOSED.finditer(production + "\n" + tests):
            if not re.search(rf"^\s+RETURN {re.escape(match.group(1))}\s*$", production + "\n" + tests, re.M):
                findings.append(f"DISPOSE {entry.name} creates a disposable with LET; write USING so it is disposed")
                break
        if entry.file.startswith("tests/") and SHARED_CLIENT.search(tests):
            findings.append(f"DISPOSE {entry.name} keeps a static disposable field; create it per use with USING or take it from IHttpClientFactory")
    return findings


def dead_members(root, entries, declared_by_interfaces):
    lock = pathlib.Path(root) / "codegen" / "compose.lock.json"
    composed = set(json.loads(lock.read_text())) if lock.exists() else set()
    production = [e for e in entries.values() if e.file.startswith("src/")]
    own = [e for e in production if e.file not in composed and "/Common/" not in e.file]
    calls = "\n".join(line for e in production for line in converter.strip_strings(converter.split_tests(e.text)[0]).splitlines()
                      if not line.startswith(("METHOD ", "PROP ", "CTOR ")))
    interface_names = {key[0] for key in declared_by_interfaces}
    findings = []
    for entry in own:
        if entry.kind == "INTERFACE":
            continue
        for line in converter.split_tests(entry.text)[0].splitlines():
            if not line.startswith("METHOD ") or " operator " in f" {line} ":
                continue
            signature = line[len("METHOD "):]
            head = signature[:converter.parameter_list(signature)[0]].split()
            if not {"public", "internal"} & set(head) or "override" in head:
                continue
            name = method_key(signature)[0]
            if name in SHARED_METHOD_NAMES or name in interface_names or name in FRAMEWORK_INVOKED:
                continue
            if not re.search(rf"\b{re.escape(name)}\b", calls):
                findings.append(f"DEAD {entry.name}.{name} has no caller in production code; delete it or call it")
    return findings


FRAMEWORK_INVOKED = {"Invoke", "InvokeAsync", "ExecuteAsync", "StartAsync", "StopAsync", "Configure", "ConfigureServices"}


def method_key(signature):
    open_index, close = converter.parameter_list(signature)
    name = re.sub(r"<.*$", "", signature[:open_index].split()[-1])
    return name, tuple(parameter_types(signature[open_index + 1: close]))


def declare(root, text):
    folder = pathlib.Path(root) / CONTRACTS
    folder.mkdir(parents=True, exist_ok=True)
    written = []
    for part in converter.split_files(text):
        entry = contract_entry(part, None)
        for existing in contract_files(root):
            if contract_entry(existing.read_text(), existing).key == entry.key:
                existing.unlink()
        (folder / f"{entry.key}.pseudocode").write_text(part.rstrip() + "\n")
        written.append(entry.name)
    return written


def check(root, prune=False):
    entries, planned = load(root)
    report = []
    for key, contract in sorted(planned.items()):
        name = contract.name
        implemented = entries.get(key)
        if implemented is None:
            report.append(f"{name}: not implemented yet")
            continue
        have = {normalize(s) for _, s in implemented.members}
        missing = [s for _, s in contract.members if normalize(s) not in have]
        if missing:
            report += [f"{name}: missing {s}" for s in missing]
        elif prune:
            contract.source.unlink()
            report.append(f"{name}: implemented; contract removed")
    return report


def normalize(signature):
    signature = re.sub(r"\[[^\]]*\]\s*", "", signature)
    return re.sub(r"\s+", " ", re.sub(r"\b(async|virtual|override|sealed)\b", "", signature)).strip()


def retire(root, name):
    entries, planned = load(root)
    key = resolve(entries, name)
    if key is None:
        raise SystemExit(f"{name} is not a type in {root}")
    users = references_to({**entries, **planned}, key)
    if users:
        raise SystemExit(f"{name} is still used by {', '.join(users)}; change them first")
    source = entries[key].source
    generated = converter.source_path(root, source)
    generated.unlink(missing_ok=True)
    source.unlink()
    return [str(source), str(generated)]


def keywords(search=None):
    rows = json.loads(KEYWORDS.read_text())
    if search:
        needle = search.lower()
        rows = [r for r in rows if needle in " ".join(r[k] for k in ("keyword", "level", "syntax", "writes")).lower()]
    return [f"{r['level']:<11} {r['syntax']}\n            {r['writes']} (examples/{r['example']})" for r in rows]


def main():
    parser = argparse.ArgumentParser(description="Query or change the project's pseudocode library.")
    parser.add_argument("--root", default=".", help="project folder holding the .pseudocode files")
    commands = parser.add_subparsers(dest="command", required=True)
    commands.add_parser("keywords", help="list keywords and terms").add_argument("search", nargs="?")
    commands.add_parser("types", help="list project types").add_argument("--kind")
    commands.add_parser("show", help="one type: bases, dependencies, users, public members").add_argument("name")
    commands.add_parser("search", help="types and public members matching every word").add_argument("words", nargs="+")
    commands.add_parser("context", help="compact public surface for a prompt").add_argument("names", nargs="*")
    commands.add_parser("solid", help="SOLID and duplication findings").add_argument("--strict", action="store_true")
    commands.add_parser("declare", help="record planned types and public members").add_argument("file")
    commands.add_parser("check", help="report planned members not implemented yet").add_argument("--prune", action="store_true")
    commands.add_parser("undeclare", help="drop a planned type").add_argument("name")
    commands.add_parser("retire", help="delete a type nothing uses").add_argument("name")
    args = parser.parse_args()
    root = args.root
    try:
        if args.command == "keywords":
            print("\n".join(keywords(args.search)))
        elif args.command == "types":
            entries, planned = load(root)
            rows = [e for e in list(entries.values()) + list(planned.values()) if not args.kind or e.kind == args.kind.upper()]
            for e in sorted(rows, key=lambda e: (e.namespace, e.name)):
                print(f"{e.kind:<9} {e.namespace}.{e.name}  {len(e.members)} public  {e.file}{'  (planned)' if e.planned else ''}")
        elif args.command == "show":
            entries, planned = load(root)
            everything = {**entries, **planned}
            key = resolve(everything, args.name)
            if key is None:
                print(f"no type {args.name}", file=sys.stderr)
                return 1
            print(describe(everything[key], everything))
        elif args.command == "search":
            entries, planned = load(root)
            words = [w.lower() for w in args.words]
            for e in sorted(list(entries.values()) + list(planned.values()), key=lambda e: e.name):
                for line in [e.declaration] + [s for _, s in e.members]:
                    if all(w in line.lower() for w in words):
                        print(f"{e.name}: {line}")
        elif args.command == "context":
            print(context(root, args.names))
        elif args.command == "solid":
            sources = list(pseudocode_files(root))
            if sources and not load(root)[0]:
                print(f"SOLID FAILED: no types loaded from {len(sources)} pseudocode files")
                return 2
            findings = solid(root)
            print("\n".join(findings) if findings else "no findings")
            return 1 if findings and args.strict else 0
        elif args.command == "declare":
            print("\n".join(f"declared {n}" for n in declare(root, pathlib.Path(args.file).read_text())))
        elif args.command == "check":
            report = check(root, args.prune)
            print("\n".join(report) if report else "every contract is implemented")
            return 1 if any("missing" in r or "not implemented" in r for r in report) else 0
        elif args.command == "undeclare":
            _, planned = load(root)
            planned[resolve(planned, args.name)].source.unlink()
            print(f"removed contract {args.name}")
        elif args.command == "retire":
            print("\n".join(f"deleted {p}" for p in retire(root, args.name)))
    except converter.FormatError as error:
        print(f"FORMAT ERROR: {error}", file=sys.stderr)
        return 1
    return 0


if __name__ == "__main__":
    sys.exit(main())
