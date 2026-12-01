#!/usr/bin/env bash
set -euo pipefail
dotnet list Inventory.slnx package --vulnerable --include-transitive | tee vulnerable.txt
if grep -q 'has the following vulnerable packages' vulnerable.txt; then
  exit 1
fi
