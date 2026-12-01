import argparse
import hashlib
import json
import pathlib
import re
import sys

PLACEHOLDER = re.compile(r"\{\{([A-Za-z][A-Za-z0-9]*)\}\}")
DECLARATION = re.compile(r"^(?:CLASS|RECORD|INTERFACE|ENUM|STRUCT)\s+(?:[a-z]+\s+)*([A-Z][A-Za-z0-9]*)")
LOCK = "codegen/compose.lock.json"
ROLES = ("service", "tests")
SELF_CLOSING = re.compile(r"(<Project\b[^>]*?)\s*/>")
COMPOSED = re.compile(r"  <ItemGroup Label=\"composed\">\n.*?  </ItemGroup>\n", re.S)


class ComposeError(Exception):
    pass


def digest(text: str) -> str:
    return hashlib.sha256(text.encode()).hexdigest()


def load_json(path: pathlib.Path) -> dict:
    if not path.exists():
        raise ComposeError(f"{path}: missing")
    return json.loads(path.read_text())


def substitute(text: str, values: dict[str, str], where: str) -> str:
    unknown = sorted({name for name in PLACEHOLDER.findall(text) if name not in values})
    if unknown:
        raise ComposeError(f"{where}: no value for {', '.join(unknown)}")
    return PLACEHOLDER.sub(lambda match: values[match.group(1)], text)


def sections(text: str, where: str) -> dict[str, str]:
    found, current, lines = {}, None, []
    for line in text.splitlines() + ["FILE \0"]:
        if line.startswith("FILE "):
            if current is not None:
                found[current] = "\n".join(lines).rstrip() + "\n"
            current, lines = line[5:].strip(), []
            if current in found:
                raise ComposeError(f"{where}: {current} appears twice")
        elif current is None and line.strip():
            raise ComposeError(f"{where}: text before the first FILE line")
        lines.append(line)
    return found


def component(library: pathlib.Path, use: dict) -> tuple[dict[str, str], list[str]]:
    name = use.get("use", "")
    folder = library / "components" / name
    spec = load_json(folder / "component.json")
    values = use.get("with", {})
    declared = set(spec.get("params", {}))
    missing, extra = sorted(declared - set(values)), sorted(set(values) - declared)
    if missing or extra:
        raise ComposeError(f"{name}: " + "; ".join(part for part in (missing and f"missing {', '.join(missing)}", extra and f"unknown {', '.join(extra)}") if part))
    files: dict[str, str] = {}
    for source in sorted(folder.glob("*.pseudocode")):
        for path, text in sections(substitute(source.read_text(), values, f"{name}/{source.name}"), f"{name}/{source.name}").items():
            if path in files:
                raise ComposeError(f"{name}: {path} appears twice")
            files[path] = text
    requires = [substitute(item, values, f"{name}/component.json") for item in spec.get("requires", [])]
    references = {role: {"packages": list(spec.get("packages", {}).get(role, [])),
                         "usings": [substitute(item, values, f"{name}/component.json") for item in spec.get("usings", {}).get(role, [])]} for role in ROLES}
    return files, requires, references


def composed(library: pathlib.Path, project: pathlib.Path) -> tuple[dict[str, tuple[str, str]], list[tuple[str, str]], dict[str, dict[str, set[str]]]]:
    plan = load_json(project / "codegen" / "compose.json")
    output: dict[str, tuple[str, str]] = {}
    needed: list[tuple[str, str]] = []
    wanted = {role: {"packages": set(), "usings": set()} for role in ROLES}
    for use in plan.get("components", []):
        files, requires, references = component(library, use)
        for path, text in files.items():
            if path in output:
                raise ComposeError(f"{path}: written by both {output[path][0]} and {use['use']}")
            output[path] = (use["use"], text)
        needed += [(use["use"], item) for item in requires]
        for role in ROLES:
            for kind in ("packages", "usings"):
                wanted[role][kind] |= set(references[role][kind])
    return output, needed, wanted


def block(items: list[str]) -> str:
    return "  <ItemGroup Label=\"composed\">\n" + "".join(f"    {item}\n" for item in items) + "  </ItemGroup>\n"


def without_block(text: str) -> str:
    return COMPOSED.sub("", text)


def with_block(text: str, items: list[str]) -> str:
    bare = without_block(text)
    if not items:
        return bare
    bare = SELF_CLOSING.sub(lambda match: f"{match.group(1)}>\n</Project>", bare, count=1)
    if "</Project>" not in bare:
        raise ComposeError("a project file has no </Project> to add composed references before")
    return bare.replace("</Project>", block(items) + "</Project>", 1)


def project_files(library: pathlib.Path, project: pathlib.Path, wanted: dict) -> dict[pathlib.Path, str]:
    plan = load_json(project / "codegen" / "compose.json")
    paths = plan.get("projects", {})
    versions = json.loads((library / "packages.json").read_text()) if (library / "packages.json").exists() else {}
    changed: dict[pathlib.Path, str] = {}
    every = set()
    for role in ROLES:
        if not wanted[role]["packages"] and not wanted[role]["usings"]:
            stale = project / paths[role] if role in paths else None
            if stale is not None and stale.exists() and COMPOSED.search(stale.read_text()):
                changed[stale] = without_block(stale.read_text())
            continue
        if role not in paths:
            raise ComposeError(f"codegen/compose.json: projects has no {role} project")
        path = project / paths[role]
        if not path.exists():
            raise ComposeError(f"{paths[role]}: missing")
        bare = without_block(path.read_text())
        packages = sorted(p for p in wanted[role]["packages"] if f'Include="{p}"' not in bare)
        usings = sorted(u for u in wanted[role]["usings"] if f'<Using Include="{u}"' not in bare)
        every |= set(packages)
        changed[path] = with_block(path.read_text(), [f'<PackageReference Include="{p}" />' for p in packages] + [f'<Using Include="{u}" />' for u in usings])
    props = project / "Directory.Packages.props"
    if every or (props.exists() and COMPOSED.search(props.read_text())):
        if not props.exists():
            raise ComposeError("Directory.Packages.props: missing")
        bare = without_block(props.read_text())
        unknown = sorted(p for p in every if p not in versions and f'Include="{p}"' not in bare)
        if unknown:
            raise ComposeError(f"packages.json: no version for {', '.join(unknown)}")
        changed[props] = with_block(props.read_text(), [f'<PackageVersion Include="{p}" Version="{versions[p]}" />' for p in sorted(every) if f'Include="{p}"' not in bare])
    return changed


def pseudocode_folder(project: pathlib.Path) -> pathlib.Path:
    config = project / "pseudocode.json"
    folder = json.loads(config.read_text()).get("pseudocode") if config.exists() else None
    if not folder:
        raise ComposeError(f"{config}: needs a \"pseudocode\" folder")
    return project / folder


def target(folder: pathlib.Path, path: str) -> pathlib.Path:
    return folder / pathlib.PurePosixPath(path).with_suffix(".pseudocode")


def declared_types(folder: pathlib.Path, extra: list[str]) -> set[str]:
    texts = [p.read_text() for p in folder.rglob("*.pseudocode")] + extra
    return {match.group(1) for text in texts for line in text.splitlines() if (match := DECLARATION.match(line))}


def unmet(folder: pathlib.Path, output: dict, needed: list[tuple[str, str]]) -> list[str]:
    known = declared_types(folder, [text for _, text in output.values()])
    return [f"{name} needs {item}, which no pseudocode declares" for name, item in needed if item not in known]


def write(library: pathlib.Path, project: pathlib.Path) -> list[str]:
    output, needed, wanted = composed(library, project)
    folder = pseudocode_folder(project)
    lock_path = project / LOCK
    previous = json.loads(lock_path.read_text()) if lock_path.exists() else {}
    edited = [path for path, entry in previous.items() if target(folder, path).exists() and digest(target(folder, path).read_text()) != entry["sha256"]]
    if edited:
        raise ComposeError("library pseudocode was edited in the project: " + ", ".join(sorted(edited)))
    owned = [path for path, (_, text) in output.items() if path not in previous and target(folder, path).exists() and target(folder, path).read_text() != text]
    if owned:
        raise ComposeError("a component would replace the project's own pseudocode: " + ", ".join(sorted(owned)))
    references = project_files(library, project, wanted)
    for path in previous.keys() - output.keys():
        stale = target(folder, path)
        if stale.exists():
            stale.unlink()
    for path, (_, text) in output.items():
        destination = target(folder, path)
        destination.parent.mkdir(parents=True, exist_ok=True)
        destination.write_text(text)
    for path, text in references.items():
        path.write_text(text)
    problems = unmet(folder, output, needed)
    lock = {path: {"component": name, "sha256": digest(text)} for path, (name, text) in sorted(output.items())}
    lock_path.parent.mkdir(parents=True, exist_ok=True)
    lock_path.write_text(json.dumps(lock, indent=1) + "\n")
    return problems


def check(library: pathlib.Path, project: pathlib.Path) -> list[str]:
    output, needed, wanted = composed(library, project)
    folder = pseudocode_folder(project)
    lock_path = project / LOCK
    lock = json.loads(lock_path.read_text()) if lock_path.exists() else {}
    problems = [f"{path}: not composed yet" for path in output if path not in lock]
    problems += [f"{path}: in the lock but no component writes it" for path in lock if path not in output]
    for path, (_, text) in output.items():
        written = target(folder, path)
        if not written.exists():
            problems.append(f"{written.relative_to(project)}: missing")
        elif written.read_text() != text:
            problems.append(f"{written.relative_to(project)}: differs from its component")
    problems += [f"{path.relative_to(project)}: its composed references are out of date" for path, text in project_files(library, project, wanted).items() if path.read_text() != text]
    return problems + unmet(folder, output, needed)


def main() -> int:
    parser = argparse.ArgumentParser(description="Compose library components into a project's pseudocode folder.")
    parser.add_argument("--library", required=True, type=pathlib.Path, help="folder holding components/")
    parser.add_argument("--project", required=True, type=pathlib.Path, help="project root holding codegen/compose.json and pseudocode.json")
    parser.add_argument("--check", action="store_true", help="fail if the pseudocode folder differs from what the components compose")
    args = parser.parse_args()
    try:
        problems = (check if args.check else write)(args.library.resolve(), args.project.resolve())
    except ComposeError as error:
        print(f"COMPOSE FAILED: {error}")
        return 1
    print("\n".join(problems) or ("COMPOSE CHECK PASSED" if args.check else "COMPOSED"))
    return 1 if problems else 0


if __name__ == "__main__":
    sys.exit(main())
