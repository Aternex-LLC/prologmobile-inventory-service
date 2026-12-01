import os
import re
import subprocess
from pathlib import Path


def main() -> int:
    root = Path(os.fsdecode(subprocess.check_output(["git", "rev-parse", "--show-toplevel"])).rstrip("\n"))
    terms_path = "scripts/client-leak-terms.txt"
    terms = [
        re.compile(term, re.IGNORECASE)
        for term in (root / terms_path).read_text(encoding="utf-8").splitlines()
        if term
    ]
    tracked = subprocess.check_output(["git", "ls-files", "-z"], cwd=root)
    failed = False
    for entry in tracked.split(b"\0"):
        if not entry:
            continue
        path = os.fsdecode(entry)
        if path.startswith("todo/") or path.endswith(".todo"):
            print(f"{path}:0:forbidden path")
            failed = True
        if path == terms_path:
            continue
        file = root / path
        if file.is_symlink() or not file.is_file():
            continue
        with file.open("rb") as handle:
            if b"\0" in handle.read(8000):
                continue
        for number, line in enumerate(file.read_text(encoding="utf-8", errors="replace").splitlines(), 1):
            for term in terms:
                if term.search(line):
                    print(f"{path}:{number}:{term.pattern}")
                    failed = True
    print("CLIENT LEAK CHECK FAILED" if failed else "CLIENT LEAK CHECK PASSED")
    return int(failed)


if __name__ == "__main__":
    raise SystemExit(main())
