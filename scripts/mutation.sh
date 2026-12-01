#!/usr/bin/env bash
set -uo pipefail
root=$(cd "$(dirname "$0")/.." && pwd -P)
tests=("$root"/tests/*/*.csproj)
dotnet tool restore --tool-manifest "$root/.config/dotnet-tools.json" >/dev/null || exit 1
cd "${tests[0]%/*}" || exit 1
failed=0
for project in "$root"/src/*/*.csproj; do
  dotnet tool run dotnet-stryker --config-file "$root/stryker-config.json" --project "$(basename "$project")" --concurrency "${MUTATION_CONCURRENCY:-4}" || failed=1
done
exit "$failed"
