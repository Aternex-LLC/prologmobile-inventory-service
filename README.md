# .NET service template

The template provides an ASP.NET Core API with a health endpoint, an integration test, central package versions, and CI gates.

| Path | Contents |
| --- | --- |
| `src/` | API source |
| `tests/` | Integration tests |
| `pseudocode/` | Service behavior specifications |
| `codegen/` | Code generation checks |
| `scripts/` | Local verification and repository setup |
| `docs/` | Service documentation |

## Start a project

```sh
gh repo create <owner>/<name> --private --template Aternex-LLC/dotnet-service-template
gh repo clone <owner>/<name>
cd <name>
bash scripts/rename.sh <Name>
bash scripts/setup-gitflow.sh <owner>/<name>
```

Replace the angle-bracket placeholders with your repository details. The service name starts with an uppercase letter and contains only letters and digits. The rename script updates the solution and projects and removes the template rename check.

## Branches

- `main` holds production releases.
- `develop` is the default integration branch.
- `feature/*` branches start from and merge into `develop`.
- `release/*` branches start from `develop` and merge into `main` and `develop`.
- `hotfix/*` branches start from `main` and merge into `main` and `develop`.

## CI

- `verify` checks formatting, builds with warnings treated as errors, runs tests, requires full line and branch coverage for the packages in `coverage.json`, scans tracked files for forbidden paths and text, and runs the script tests. It runs the code generation check when `codegen/check.sh` exists.
- `rename` checks that a renamed copy builds and passes its tests.
- `staging` runs after verification on pushes. When `scripts/live_check.py` exists, it builds the service, runs the live check using the staging secrets, and uploads its evidence.

## Local verification

Install the SDK pinned in `global.json`. Stage files you want included in the tracked-file checks.

```sh
dotnet restore Service.slnx
dotnet format Service.slnx --verify-no-changes
dotnet build Service.slnx -c Release
dotnet test Service.slnx -c Release --collect 'XPlat Code Coverage' --results-directory cov
python3 scripts/coverage_gate.py cov
python3 scripts/client_leak_check.py
python3 -m unittest discover -s scripts -p 'test_*.py'
actionlint .github/workflows/ci.yml
```
