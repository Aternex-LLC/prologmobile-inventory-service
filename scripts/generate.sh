#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")/.."
python3 -I -c "import pathlib,sys; sys.path.insert(0,'codegen'); import pseudocode_to_csharp as c; c.write_project(pathlib.Path('.'))"
