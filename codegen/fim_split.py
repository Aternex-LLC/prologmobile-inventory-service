import argparse
import concurrent.futures
import json
import os
import pathlib
import subprocess
import sys
import threading
import time


def needs_fill(path):
    return any(line.startswith("  TODO ") for line in path.read_text().splitlines())


def sources_under(root, paths, parser):
    found = set()
    for name in paths:
        path = pathlib.Path(name).resolve()
        try:
            path.relative_to(root)
        except ValueError:
            parser.error(f"{name}: resolves outside --root {root}")
        candidates = path.rglob("*.pseudocode") if path.is_dir() else [path]
        for candidate in candidates:
            candidate = candidate.resolve()
            if candidate.suffix == ".pseudocode" and candidate.is_file() and needs_fill(candidate):
                found.add(candidate)
    return sorted(found, key=str)


def run_filler(root, filler, files, log, seconds, script):
    started = time.monotonic()
    command = ["python3", "-I", str(script), "--root", str(root), "--build", "true", "--test", "true", "--rounds", "0",
               "--model", filler["model"], "--log", str(log / filler["name"]), *map(str, files)]
    timed_out = False
    try:
        subprocess.run(command, timeout=seconds, check=False, capture_output=True)
    except subprocess.TimeoutExpired:
        timed_out = True
    unfilled = list(files) if timed_out else [path for path in files if needs_fill(path)]
    return {"filler": filler["name"], "files": [str(path) for path in files],
            "unfilled": [str(path) for path in unfilled], "seconds": round(time.monotonic() - started, 1)}


def share_work(root, fillers, files, log, seconds, script):
    lock = threading.Condition()
    waiting = sorted(files, key=lambda path: path.stat().st_size, reverse=True)
    tried = {path: set() for path in files}
    left = set(files)
    shares = {filler["name"]: {"filler": filler["name"], "files": [], "unfilled": [], "seconds": 0.0} for filler in fillers}

    def take(name):
        with lock:
            while any(name not in tried[path] for path in left):
                for path in waiting:
                    if name not in tried[path]:
                        waiting.remove(path)
                        tried[path].add(name)
                        return path
                lock.wait()
        return None

    def work(filler):
        name = filler["name"]
        while (path := take(name)) is not None:
            result = run_filler(root, filler, [path], log, seconds, script)
            with lock:
                share = shares[name]
                share["files"].append(str(path))
                share["seconds"] = round(share["seconds"] + result["seconds"], 1)
                if result["unfilled"]:
                    share["unfilled"].append(str(path))
                    if len(tried[path]) < len(fillers):
                        waiting.append(path)
                    else:
                        left.discard(path)
                else:
                    left.discard(path)
                lock.notify_all()

    with concurrent.futures.ThreadPoolExecutor(max_workers=len(fillers)) as pool:
        list(pool.map(work, fillers))
    report = [share for share in shares.values() if share["files"]]
    unfilled = sorted({path for share in report for path in share["unfilled"]} - {path for share in report for path in share["files"] if path not in share["unfilled"]})
    return report, unfilled


def main():
    parser = argparse.ArgumentParser(description="Fill unfinished pseudocode files from one shared queue: largest first, each filler takes the next "
                                                 "file when free, and a file that fails or times out goes to a filler that has not tried it.")
    parser.add_argument("paths", nargs="+")
    parser.add_argument("--root", required=True)
    parser.add_argument("--fillers", required=True)
    parser.add_argument("--log", required=True)
    parser.add_argument("--seconds", required=True, type=float, help="time limit for one filler on one file")
    args = parser.parse_args()
    root = pathlib.Path(args.root).resolve()
    fillers = json.loads(pathlib.Path(args.fillers).read_text())
    if not fillers:
        parser.error("the fillers list is empty")
    files = sources_under(root, args.paths, parser)
    if not files:
        parser.error("nothing to fill")
    default_script = pathlib.Path(__file__).resolve().with_name("fill.py")
    script = pathlib.Path(os.environ.get("FIM_SPLIT_FILL", default_script))
    report, unfilled = share_work(root, fillers, files, pathlib.Path(args.log), args.seconds, script)
    print(json.dumps({"shares": report, "unfilled": unfilled}, indent=1))
    return 1 if unfilled else 0


if __name__ == "__main__":
    sys.exit(main())
