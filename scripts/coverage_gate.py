import json
import sys
import xml.etree.ElementTree as ElementTree
from pathlib import Path

PACKAGES = json.loads((Path(__file__).resolve().parents[1] / "coverage.json").read_text())["packages"]


def main() -> int:
    arguments = [a for a in sys.argv[1:] if not a.startswith("--files=")]
    only = {tuple(f.split("/", 2)[1:]) for a in sys.argv[1:] if a.startswith("--files=") for f in a.removeprefix("--files=").split(",") if f.startswith("src/") and f.count("/") >= 2}
    directory = Path(arguments[0] if arguments else "cov")
    reports = list(directory.glob("*/coverage.cobertura.xml"))
    if not reports:
        print("COVERAGE GATE FAILED: no coverage report")
        return 1
    lines = hit = branches = taken = 0
    seen, gaps = set(), set()
    report = max(reports, key=lambda path: (path.stat().st_mtime_ns, path))
    for package in ElementTree.parse(report).iter("package"):
        if package.get("name") not in PACKAGES:
            continue
        seen.add(package.get("name"))
        for cls in package.iter("class"):
            name = cls.get("filename")
            if name.endswith(".g.cs") or (only and (package.get("name"), name.replace("\\", "/")) not in only):
                continue
            for line in cls.find("lines").iter("line"):
                lines += 1
                covered = int(line.get("hits")) > 0
                hit += covered
                condition = line.get("condition-coverage")
                if condition:
                    done, total = condition.split("(")[1].rstrip(")").split("/")
                    taken += int(done)
                    branches += int(total)
                    if done != total:
                        gaps.add(name)
                if not covered:
                    gaps.add(name)
    missing = set() if only else set(PACKAGES) - seen
    print(f"lines {hit}/{lines} branches {taken}/{branches}" + (f" gaps: {sorted(gaps)}" if gaps else "") + (f" missing: {sorted(missing)}" if missing else ""))
    passed = not missing and not gaps and (lines > 0 or bool(only)) and hit == lines and taken == branches
    print("COVERAGE GATE PASSED" if passed else "COVERAGE GATE FAILED")
    return 0 if passed else 1


if __name__ == "__main__":
    sys.exit(main())
