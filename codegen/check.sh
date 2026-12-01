#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")/.."
python3 -I codegen/compose.py --library codegen --project . --check
python3 -I codegen/pseudocode_to_csharp.py --root . --check
