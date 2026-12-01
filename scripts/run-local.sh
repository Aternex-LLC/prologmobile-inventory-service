#!/usr/bin/env bash
set -e
cd -- "$(dirname -- "${BASH_SOURCE[0]}")/.."
bash scripts/generate.sh
set -a
if [[ -f .env ]]; then
    source .env
fi
set +a
exec dotnet run --project src/Inventory.Api --urls "${1:-http://127.0.0.1:5000}"
