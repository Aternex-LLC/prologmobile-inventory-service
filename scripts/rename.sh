#!/usr/bin/env bash
set -euo pipefail
name=${1:-}
if [[ $# != 1 || ! $name =~ ^[A-Z][A-Za-z0-9]*$ ]]; then
  printf 'Usage: bash scripts/rename.sh <Name>\n' >&2
  exit 2
fi
cd "$(dirname "$0")/.."
if [[ ! -f Service.slnx ]]; then
  printf 'Service.slnx is missing.\n' >&2
  exit 2
fi
find src tests scripts .github pseudocode $( [[ -d codegen ]] && echo codegen ) -type d \( -name bin -o -name obj -o -name __pycache__ \) -prune -o \
  -type f ! -path scripts/rename.sh ! -path scripts/test_rename.sh -print0 |
  xargs -0 sed -i "s/Service\.Api/$name.Api/g; s/Service\.Tests/$name.Tests/g; s/Service\.slnx/$name.slnx/g; s/namespace Service\./namespace $name./g"
sed -i "s/Service\.Api/$name.Api/g; s/Service\.Tests/$name.Tests/g; s/Service\.slnx/$name.slnx/g" Service.slnx coverage.json README.md pseudocode.json
if [[ $name != Service ]]; then
  mv src/Service.Api/Service.Api.csproj "src/Service.Api/$name.Api.csproj"
  mv tests/Service.Tests/Service.Tests.csproj "tests/Service.Tests/$name.Tests.csproj"
  mv src/Service.Api "src/$name.Api"
  mv tests/Service.Tests "tests/$name.Tests"
  mv Service.slnx "$name.slnx"
  [[ ! -d pseudocode/src/Service.Api ]] || mv pseudocode/src/Service.Api "pseudocode/src/$name.Api"
  [[ ! -d pseudocode/tests/Service.Tests ]] || mv pseudocode/tests/Service.Tests "pseudocode/tests/$name.Tests"
fi
sed -i -E '/^  rename:$/,/^  [[:alnum:]_-]+:$/ { /^  rename:$/d; /^  [[:alnum:]_-]+:$/!d; }' .github/workflows/ci.yml
cat > README.md <<README
# $name service

The $name service. Its C# is generated from the pseudocode under \`pseudocode/\` by the generator in \`codegen/\`; the generated C# is not committed. Run \`bash scripts/generate.sh\` before building, and read the generated code on the \`generated/main\` branch. The service is being built: this file is replaced by the full service documentation (setup, configuration, endpoint, architecture, assumptions and limitations) when it is delivered.

## Commands that work at this commit

\`\`\`
bash scripts/generate.sh
dotnet build $name.slnx -c Release
dotnet test $name.slnx -c Release
bash codegen/check.sh
\`\`\`
README
rm scripts/test_rename.sh scripts/rename.sh
printf 'Renamed service to %s\n' "$name"
