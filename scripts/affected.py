import json
import re
import subprocess
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
DOCS = re.compile(r"^(README\.md|docs/)")
SCOPED = re.compile(r"^(src|tests)/.+\.cs$|^pseudocode/.+\.pseudocode$")


def changed(base: str) -> list[str]:
    run = subprocess.run(["git", "diff", "--name-only", f"{base}...HEAD"], cwd=ROOT, capture_output=True, text=True)
    if run.returncode:
        run = subprocess.run(["git", "diff", "--name-only", base, "HEAD"], cwd=ROOT, capture_output=True, text=True, check=True)
    return [line for line in run.stdout.splitlines() if line]


def source_of(path: str) -> str | None:
    if path.startswith("pseudocode/"):
        path = path.removeprefix("pseudocode/").removesuffix(".pseudocode") + ".cs"
    return path if path.startswith("src/") and path.endswith(".cs") else None


def scope(files: list[str], tests: dict[str, str]) -> dict:
    code = [f for f in files if not DOCS.match(f)]
    if not code:
        return {"mode": "none", "filter": "", "files": ""}
    if any(not SCOPED.match(f) for f in code):
        return {"mode": "full", "filter": "", "files": ""}
    sources = sorted({s for s in map(source_of, code) if s})
    names = {Path(s).stem for s in sources}
    classes = {Path(f).stem for f in code if f.startswith("tests/") and f.endswith(".cs")}
    classes |= {Path(f).stem.removesuffix("Tests") + "Tests" for f in code if f.startswith("pseudocode/tests/")}
    classes |= {Path(path).stem for path, text in tests.items() if any(re.search(rf"\b{re.escape(name)}\b", text) for name in names)}
    if not classes:
        return {"mode": "full", "filter": "", "files": ""}
    return {"mode": "diff", "filter": "|".join(f"FullyQualifiedName~.{name}" for name in sorted(classes)), "files": ",".join(sources)}


def main() -> int:
    base = sys.argv[1]
    tests = {str(p.relative_to(ROOT)): p.read_text() for p in ROOT.glob("tests/*/*.cs")}
    result = scope(changed(base), tests)
    print(json.dumps(result))
    return 0


if __name__ == "__main__":
    sys.exit(main())
