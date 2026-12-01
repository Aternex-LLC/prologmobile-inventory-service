#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")/.."
scratch=$(mktemp -d)
trap 'rm -rf -- "$scratch"' EXIT
git ls-files -z | tar --null -T - -cf - | tar -xf - -C "$scratch"
cd "$scratch"
bash scripts/rename.sh Sample
bash scripts/generate.sh
grep -q '^# Sample service$' README.md
! grep -q 'rename' README.md
dotnet build Sample.slnx
dotnet test Sample.slnx
if [[ -f codegen/check.sh ]]; then bash codegen/check.sh; fi
git init -q
git add -A
if git grep -nI -E '\bService\.' --; then
  exit 1
else
  status=$?
  if [[ $status != 1 ]]; then
    exit "$status"
  fi
fi
