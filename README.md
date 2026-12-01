# Inventory summary service

The service reads inventory records from the upstream Inventory API page by page, collects the complete dataset, and aggregates it by category. The collector drives the crawl and checks each page for consistency with the totals the upstream reports, as described in `pseudocode/src/Inventory.Api/Domain/InventoryCollector.pseudocode` and `pseudocode/src/Inventory.Api/Domain/PageRules.pseudocode`. The aggregator then excludes records with a zero quantity, groups the rest by category, and computes each category's total inventory value, available record count, most recently updated record, and the records themselves, as described in `pseudocode/src/Inventory.Api/Domain/InventoryAggregator.pseudocode`.

It serves `GET /inventory/categories`.

## Requirements

- The .NET SDK, with its version pinned in `global.json`
- Python 3, which runs `scripts/client_leak_check.py`, `scripts/coverage_gate.py`, `scripts/live_check.py`, `scripts/affected.py`, and the script tests via `python3 -m unittest discover -s scripts -p 'test_*.py'`
- Bash, which runs `scripts/generate.sh`, `scripts/ci_background.sh`, `scripts/ci_scope.sh`, `scripts/ci_live_needed.sh`, `scripts/ci_wait.sh`, `scripts/ci_audit.sh`, `scripts/run-local.sh`, `scripts/mutation.sh`, `scripts/setup-gitflow.sh`, and `scripts/ci_publish.sh`

## Configuration

Settings come from a `.env` file copied from `.env.example`, and from environment variables. The `.env` file holds the upstream values:

```
Upstream__BaseUrl=
Upstream__ApiKey=
```

Environment variables use a double underscore to separate each level of a setting name, so `Upstream__BaseUrl` and `Upstream__ApiKey` set the upstream base address and API key. `scripts/run-local.sh` loads `.env` into the environment before starting the service, and `pseudocode/src/Inventory.Api/Program.pseudocode` passes the process arguments to the application builder, so command-line settings such as `--Upstream:BaseUrl=...`, `--Upstream:ApiKey=...` and `--Upstream:ConcurrencyLimit=...` are read the same way.

Options sections bind configuration by section name. `pseudocode/src/Inventory.Api/InventoryServices.pseudocode` binds `CollectorOptions` to its section, validates its data annotations and validates it at start-up, and builds `CollectorSettings` from the bound `CollectorOptions` and `UpstreamOptions` values.

The table below lists every setting.

<!-- generated:configuration -->
| Section | Setting | Default | Allowed |
| --- | --- | --- | --- |
| Collector | PageSize | 25 | PageRules.MinPageSize to PageRules.MaxPageSize |
| Collector | MaxPages | 1000 | 1 to 1000000 |
| Host | RequestsPerMinute | 60 | 1 to 100000 |
| Snapshot | CacheSeconds | 60 | 0 to 86400 |
| Snapshot | SnapshotTimeoutMs | 120000 | 1000 to 3600000 |
| Upstream | BaseUrl |  | required |
| Upstream | ApiKey |  | required |
| Upstream | ApiKeyHeader | "X-Api-Key" | required |
| Upstream | AttemptTimeoutMs | 5000 | 10 to 60000 |
| Upstream | TotalTimeoutMs | 30000 | 100 to 600000 |
| Upstream | RetryDelayMs | 200 | 1 to 10000 |
| Upstream | MaxRetryAttempts | 3 | 1 to 10 |
| Upstream | CircuitMinimumThroughput | 100 | 2 to 100000 |
| Upstream | ConcurrencyLimit | 1000 | 1 to 10000 |
| Upstream | MaxResponseBytes | 1048576 | 1024 to 104857600 |
| Mock | ApiKey | "" | required |
| Mock | ApiKeyHeader | "X-Api-Key" | required |
| Mock | RecordCount | 157 | 0 to 1000000 |
<!-- /generated -->

## Run locally

`scripts/run-local.sh` generates the C# from the pseudocode, loads `.env` when that file exists, and starts the service against the real upstream. The upstream address and key come from `Upstream__BaseUrl` and `Upstream__ApiKey` in `.env`, as shown in `.env.example`; the service listens on `http://127.0.0.1:5000` by default.

```sh
scripts/run-local.sh
```

### Run against the bundled mock

Start one process per terminal, using the mock's Program and options files `pseudocode/src/Inventory.Mock/Program.pseudocode` and `pseudocode/src/Inventory.Mock/MockOptions.pseudocode`.

Generate the C# from the pseudocode first:

```sh
bash scripts/generate.sh
```

Terminal 1:

```sh
Mock__ApiKey=sample-key Mock__ApiKeyHeader=X-Api-Key Mock__RecordCount=157 dotnet run --project src/Inventory.Mock --urls=http://127.0.0.1:5081
```

Terminal 2:

```sh
Upstream__BaseUrl=http://127.0.0.1:5081/ Upstream__ApiKey=sample-key dotnet run --project src/Inventory.Api --urls=http://127.0.0.1:5080
```

Request the result from a third terminal:

```sh
curl http://127.0.0.1:5080/inventory/categories
```

The service answers on `GET /inventory/categories`; call that route for the result. The mock's own route is only the upstream the service reads: `GET /api/records` with `page` and `pageSize` parameters, defined in `pseudocode/src/Inventory.Mock/MockEndpoint.pseudocode`.

## Test and verify

The verify job runs the checks below on every pull request to `main` and on manual dispatch.

```sh
bash scripts/generate.sh
bash scripts/ci_background.sh codegen bash codegen/check.sh
bash scripts/ci_scope.sh
bash scripts/ci_live_needed.sh
python3 scripts/client_leak_check.py
python3 -m unittest discover -s scripts -p 'test_*.py'
python3 -I codegen/library.py --root . solid
dotnet restore Inventory.slnx
bash scripts/ci_background.sh format dotnet format Inventory.slnx --verify-no-changes --no-restore
bash scripts/ci_background.sh audit bash scripts/ci_audit.sh
dotnet build src/Inventory.Api/Inventory.Api.csproj -c Release --no-restore "-p:RunAnalyzers=$ANALYZE"
bash scripts/ci_background.sh live python3 scripts/live_check.py
dotnet build Inventory.slnx -c Release --no-restore "-p:RunAnalyzers=$ANALYZE"
bash scripts/ci_wait.sh codegen
dotnet test Inventory.slnx -c Release --no-build --collect 'XPlat Code Coverage' --results-directory cov ${FILTER:+--filter "$FILTER"}
python3 scripts/coverage_gate.py cov ${FILES:+--files=$FILES}
bash scripts/ci_wait.sh format
bash scripts/ci_wait.sh audit
bash scripts/ci_wait.sh live
```

- `bash scripts/generate.sh` - produces the C# under `src/` and `tests/` from the pseudocode files, so every later check runs against code generated from the pseudocode in the repository.
- `bash scripts/ci_background.sh codegen bash codegen/check.sh` - starts the codegen check beside the build; the check confirms the generated C# matches the pseudocode, and the wait step below collects its result.
- `bash scripts/ci_scope.sh` - decides what the change has to prove and sets the mode, level and test filter used by the later steps.
- `bash scripts/ci_live_needed.sh` - decides whether the live check runs for this change.
- `python3 scripts/client_leak_check.py` - confirms the repository contains none of the client-leak terms listed in `scripts/client-leak-terms.txt`.
- `python3 -m unittest discover -s scripts -p 'test_*.py'` - runs the script tests, including `scripts/test_live_check.py` and `scripts/test_scripts.py`.
- `python3 -I codegen/library.py --root . solid` - reports SOLID findings in the pseudocode; the step passes only when the output is `no findings`.
- `dotnet restore Inventory.slnx` - restores the packages the solution needs.
- `bash scripts/ci_background.sh format dotnet format Inventory.slnx --verify-no-changes --no-restore` - starts the format check beside the build; the check confirms the code needs no formatting changes, and the wait step below collects its result.
- `bash scripts/ci_background.sh audit bash scripts/ci_audit.sh` - starts the dependency audit beside the build; the wait step below collects its result.
- `dotnet build src/Inventory.Api/Inventory.Api.csproj -c Release --no-restore "-p:RunAnalyzers=$ANALYZE"` - builds the service first so the live check can start as soon as the service is built.
- `bash scripts/ci_background.sh live python3 scripts/live_check.py` - starts the live check beside the build; the wait step below collects its result.
- `dotnet build Inventory.slnx -c Release --no-restore "-p:RunAnalyzers=$ANALYZE"` - builds the whole solution, with every analyzer on at release level.
- `bash scripts/ci_wait.sh codegen` - collects the codegen check result.
- `dotnet test Inventory.slnx -c Release --no-build --collect 'XPlat Code Coverage' --results-directory cov ${FILTER:+--filter "$FILTER"}` - runs the tests and collects coverage into `cov`.
- `python3 scripts/coverage_gate.py cov ${FILES:+--files=$FILES}` - applies the coverage gate to the collected results.
- `bash scripts/ci_wait.sh format` - collects the format check result.
- `bash scripts/ci_wait.sh audit` - collects the dependency audit result; the step passes only when no vulnerable packages are found.
- `bash scripts/ci_wait.sh live` - collects the live check result.

The live check against the real upstream:

```sh
python3 scripts/live_check.py
```

The live check compares what the service reports against the real upstream: it confirms the counts and totals the service returns are consistent with what the upstream reports, not that the upstream data is correct or complete.

## Design and generated code

Each type is specified in one file under `pseudocode/` and `codegen/pseudocode_to_csharp.py` writes the C# file its FILE line names; `codegen/FORMAT.md` documents the format.

`codegen/compose.json` binds library components; `codegen/docgen.py` refreshes the generated tables.

Generation proves the C# matches its pseudocode exactly, and `codegen/check.sh` fails on any drift; it does not prove the specification itself is correct, because the examples and the code come from the same pseudocode, so the specification is checked independently by the real-HTTP tests that start the service and the mock, the two-process byte-for-byte comparison with an independent reference calculation, the live check against the real upstream (`scripts/live_check.py`), the SOLID, security, network, performance and production-readiness review lanes, and the full .NET analyzers and NuGet vulnerability audit as build errors.

More detail:

- `docs/architecture.md` - how the service is put together
- `docs/requirements.md` - what the service must do
- `docs/failure-modes.md` - how failures surface and are handled
- `docs/assumptions-and-limitations.md` - what the service assumes and does not cover
- `docs/extending.md` - how to add types and components

## Decisions on open points

The brief asks for judgement calls on open points to be written down, and these are this service's.

- **Records with a discontinued category, a quantity of zero or less, or a price of zero or less are excluded from every figure and listed in `excludedItems` with one reason each, in id order** - the brief excludes zero quantity because such records are not available stock, and by the same test a discontinued line, a negative quantity and a zero or negative price are not available stock either; listing them keeps nothing hidden and lets the figures be checked by hand (`pseudocode/src/Inventory.Api/Domain/InventoryAggregator.pseudocode`).
- **Category and item names are trimmed and uppercased before grouping and output** - one category per business category whatever the spelling, and one consistent text rule for every string in the response (`pseudocode/src/Inventory.Api/Domain/RecordRules.pseudocode`).
- **Categories are ordered by name and items by id; the most recently updated record wins and a tie goes to the lowest id** - deterministic output for the same snapshot (`pseudocode/src/Inventory.Api/Domain/InventoryAggregator.pseudocode`).
- **A structurally invalid record rejects the whole snapshot: a missing price or quantity, an id below 1, a blank name or category, or a bad timestamp** - the brief prefers complete and correct over partial (`pseudocode/src/Inventory.Api/Domain/RecordRules.pseudocode`).
- **An exact repeat of a raw source record counts once, while any differing copy rejects the snapshot** - the upstream repeats the previous page's last record; with a conflict there is no way to know which copy is true (`pseudocode/src/Inventory.Api/Domain/RecordLedger.pseudocode`).
- **A page may repeat records already seen but may not bring more new records than its page size, and pages are merged as they arrive** - the upstream's even pages carry the previous page's last record again plus a full page of new ones; merging as pages arrive stops at the first bad record (`pseudocode/src/Inventory.Api/Domain/RecordLedger.pseudocode`).
- **Totals must agree on every page, the distinct count must equal `totalRecords`, and an empty set may report 0 or 1 pages** - this proves the collected set is consistent with what the upstream reports, not that the upstream data is correct or complete (`pseudocode/src/Inventory.Api/Domain/PageRules.pseudocode`).
- **Short or empty middle pages are allowed; the distinct count reaching `totalRecords` shows the collected set matches the upstream's reported total** - the upstream repeats records across pages, so per-page counts cannot show consistency with that total (`pseudocode/src/Inventory.Api/Domain/InventoryCollector.pseudocode`).
- **The client asks for 25 records per page by default, configurable via `Collector:PageSize`** - the brief's default is 20 and 25 is its maximum, so fewer requests fetch the same complete set (`pseudocode/src/Inventory.Api/Domain/CollectorOptions.pseudocode`).
- **Money is computed exactly in decimal, then each money field is rounded once (half away from zero) to the most decimal places any source price in the snapshot carries, never fewer than 2 and at most 6, with a US-dollar display string at the same places beside it** - the upstream sends prices with up to 3 decimals and the response keeps that detail; rounding once avoids drift from summing rounded values (`pseudocode/src/Inventory.Api/Endpoint/ResponseMapper.pseudocode`).
- **Money is written as a JSON number with the value's own decimal places over the whole decimal range, and each field is rounded on its own, so rounded items need not add up to the rounded category total** - rounding once per field avoids drift (`pseudocode/src/Inventory.Api/Money/MoneyJsonConverter.pseudocode`).
- **Upstream failures answer 502, timeouts 504, saturation 503, and never a raw 500** - the brief asks for a sensible answer when the upstream fails (`pseudocode/src/Inventory.Api/Endpoint/InventoryEndpoint.pseudocode`).
- **Error responses carry only the problem code; page numbers, record ids, upstream statuses and transport failure kinds are logged as a warning instead** - callers get a stable shape without internal details, and operators get the details in the log (`pseudocode/src/Inventory.Api/Endpoint/ProblemResponses.pseudocode`).
- **A standard resilience handler is used, 200 bodies are read inside the attempt, redirects are not followed, and JSON is strict (no duplicates, no quoted numbers, required fields)** - a 200 is not a guarantee, so failures must be bounded and retried only when safe (`pseudocode/src/Inventory.Api/Upstream/RecordsClient.pseudocode`).
- **Each upstream attempt is cut off at 5 s (`Upstream:AttemptTimeoutMs`, default 5000, accepted range 10 to 60000)** - a hung upstream must not hold a request for long (`pseudocode/src/Inventory.Api/Upstream/UpstreamOptionsRules.pseudocode`).
- **Each page read has a total budget (`Upstream:TotalTimeoutMs`, default 30000, accepted range 100 to 600000) across its attempts and retries** - retries must not stretch one page past a bounded time (`pseudocode/src/Inventory.Api/Upstream/UpstreamOptionsRules.pseudocode`).
- **A snapshot has a deadline (`Snapshot:SnapshotTimeoutMs`, default 120000); when it ends the caller gets 504 with only the problem code** - the whole crawl is bounded even when every page is slow (`pseudocode/src/Inventory.Api/Snapshots/SnapshotDeadline.pseudocode`).
- **The response body limit is 1 MiB by default (`Upstream:MaxResponseBytes`); a larger 200 body is dropped and retried, then reported as unreachable** - 25 records are a few kilobytes, and an unbounded buffer lets a broken upstream exhaust memory (`pseudocode/src/Inventory.Api/Upstream/BufferingHandler.pseudocode`).
- **An upstream call over `Upstream:ConcurrencyLimit` (default 1000) is refused at once with queue length 0 and answered 503** - under overload, failing fast is clearer than queueing behind slow upstream calls (`pseudocode/src/Inventory.Api/Upstream/RecordsClient.pseudocode`).
- **An upstream claiming more than `Collector:MaxPages` pages (default 1000) is refused after page 1 with a 502 TooManyPages problem** - this bounds the work a broken or hostile upstream can cause (`pseudocode/src/Inventory.Api/Domain/InventoryCollector.pseudocode`).
- **The endpoint is rate limited (`Host:RequestsPerMinute`, default 60, 429 when exceeded), successful snapshots are cached (`Snapshot:CacheSeconds`, default 60), and each snapshot has a deadline** - an anonymous caller cannot make the service crawl the upstream without bound (`pseudocode/src/Inventory.Api/Hosting/HostPolicies.pseudocode`).
- **The API key header name must be a valid request header and the key a single line, checked at startup** - a bad name would otherwise fail every request with a 500 (`pseudocode/src/Inventory.Api/Upstream/UpstreamOptionsRules.pseudocode`).
- **Plain http to the upstream is allowed only for this machine (loopback), and the base URL may not carry a user, query or fragment** - the API key must never cross a network in clear text (`pseudocode/src/Inventory.Api/Upstream/UpstreamOptionsRules.pseudocode`).
- **`/health` is a liveness check that does no upstream work and is mapped outside the rate limiter** - a probe must report that the process is alive without depending on the upstream or consuming the caller's request budget (`pseudocode/src/Inventory.Api/Program.pseudocode`).
- **The mock is a local development tool that binds to loopback (127.0.0.1) and is not part of any deployed service** - the fixture data and fixed API key are for tests and local work only (`pseudocode/src/Inventory.Mock/Program.pseudocode`).
- **The response differs from the example shape: each category also carries `excludedItems`, money fields carry a US-dollar display string beside the number, and errors are standard problem documents with one application problem code** - the extra fields make the exclusion rule visible and checkable, and the problem shape gives callers a stable, documented answer (`pseudocode/src/Inventory.Api/Endpoint/CategoryResponse.pseudocode`, `pseudocode/src/Inventory.Api/Endpoint/ProblemResponses.pseudocode`).
- **Accepted risk: decimal keeps 28-29 significant digits, so a category total above about 10^20 can lose sub-cent precision before rounding** - real inventory values are far below this, and BigInteger arithmetic would add complexity for no realistic case (`pseudocode/src/Inventory.Api/Domain/InventoryAggregator.pseudocode`).
- **Accepted risk: the endpoint has no authentication** - the brief does not ask for it; it belongs to the deployment, in a gateway or network policy in front (`pseudocode/src/Inventory.Api/Program.pseudocode`).

## Assumptions and limitations

- The service treats a structurally invalid record as a reason to reject the whole snapshot: a missing price or quantity, an id below 1, a blank name or category, or a bad timestamp fails the read, while zero and negative price or quantity are valid records that the aggregator excludes with a reason (`pseudocode/src/Inventory.Api/Domain/RecordRules.pseudocode`, `pseudocode/src/Inventory.Api/Domain/RecordLedger.pseudocode`).
- Totals must agree on every page and the distinct count must equal `totalRecords`; this proves consistency with what the upstream reports, not that the upstream data is correct or complete (`pseudocode/src/Inventory.Api/Domain/PageRules.pseudocode`, `pseudocode/src/Inventory.Api/Domain/InventoryCollector.pseudocode`).
- Money is computed exactly in decimal and each money field is rounded once (half away from zero) to the most decimal places any source price carries, never fewer than 2 and at most 6, with a US-dollar display string at the same places; each field is rounded on its own, so rounded items need not add up to the rounded category total (`pseudocode/src/Inventory.Api/Endpoint/ResponseMapper.pseudocode`, `pseudocode/src/Inventory.Api/Money/MoneyJsonConverter.pseudocode`).
- Accepted risk: decimal keeps 28-29 significant digits, so a category total above about 10^20 can lose sub-cent precision before rounding; real inventory values are far below this (`pseudocode/src/Inventory.Api/Domain/InventoryAggregator.pseudocode`).
- Accepted risk: the endpoint has no authentication; the brief does not ask for it and it belongs to the deployment, in front of the service (`pseudocode/src/Inventory.Api/Program.pseudocode`).

See `docs/assumptions-and-limitations.md` for every assumption, decision and accepted risk.
