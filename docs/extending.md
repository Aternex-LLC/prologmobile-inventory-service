# Extending the service

Behavior is specified in `pseudocode/`: one file describes one C# type, and `scripts/generate.sh` turns those files into the C# under `src/` and `tests/` using the templates in `codegen/`. The generated C# is not committed, so every behavior change starts as an edit to a pseudocode file such as `pseudocode/src/Inventory.Api/Domain/InventoryCollector.pseudocode`.

After every change:

```sh
bash scripts/generate.sh
python3 scripts/client_leak_check.py
python3 -m unittest discover -s scripts -p 'test_*.py'
python3 -I codegen/library.py --root . solid
dotnet restore Inventory.slnx
dotnet build Inventory.slnx -c Release --no-restore "-p:RunAnalyzers=$ANALYZE"
dotnet test Inventory.slnx -c Release --no-build --collect 'XPlat Code Coverage' --results-directory cov ${FILTER:+--filter "$FILTER"}
python3 scripts/coverage_gate.py cov ${FILES:+--files=$FILES}
```

## Add a field

1. Add the field to the upstream record in `pseudocode/src/Inventory.Api/Domain/SourceRecord.pseudocode`.
2. Carry the field into the domain item in `pseudocode/src/Inventory.Api/Domain/InventoryItem.pseudocode`.
3. Map the record to the item in `pseudocode/src/Inventory.Api/Domain/RecordRules.pseudocode`.
4. Add the field to the response shape in `pseudocode/src/Inventory.Api/Endpoint/ItemResponse.pseudocode`.
5. Populate the response field in `pseudocode/src/Inventory.Api/Endpoint/ResponseMapper.pseudocode`.
6. Regenerate the C# with `scripts/generate.sh`.

## Add a setting

1. Add the option property to `pseudocode/src/Inventory.Api/Domain/CollectorOptions.pseudocode`, with its validation attribute and default value.
2. Add the matching constructor parameter and guard to `pseudocode/src/Inventory.Api/Domain/CollectorSettings.pseudocode`.
3. Pass the option through in `pseudocode/src/Inventory.Api/InventoryServices.pseudocode`, where `CollectorSettings` is built from `CollectorOptions`.
4. Add the setting to `pseudocode/src/Inventory.Api/Upstream/UpstreamOptions.pseudocode` when it belongs to the upstream client, and to `pseudocode/src/Inventory.Api/Upstream/UpstreamOptionsRules.pseudocode` when it needs a validation rule.
5. Add the key to `.env.example` so local runs can set it.

The table below lists the current settings.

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

## Add a library component

1. Add an entry to the `components` array in `codegen/compose.json` with a `use` field naming the component and a `with` object holding its settings. The `upstream-client` entry sets `TestsFolder`, `TestsNs`, `Ns`, `Folder`, `Section`, `Client` and `Implementation`; the `snapshot-source` entry sets `TestsFolder`, `TestsNs`, `Ns`, `Folder`, `Section`, `Snapshot`, `Failure`, `LateFailure`, `SampleSnapshot` and `SampleFailure`; the `money` entry sets `TestsFolder`, `TestsNs`, `Ns`, `Folder` and `CommonNs`; the `host-policies` entry sets `TestsFolder`, `TestsNs`, `Ns`, `Folder`, `Section`, `RatePolicy` and `RateLimitedCode`.
2. Run `scripts/generate.sh` to produce the C# under `src/` and `tests/` from the `pseudocode/` files.
3. Confirm the generated files land in the folders named by each entry's `Folder` setting, for example `pseudocode/src/Inventory.Api/Upstream/RecordsClient.pseudocode` for the `upstream-client` component and `pseudocode/src/Inventory.Api/Snapshots/SnapshotSource.pseudocode` for the `snapshot-source` component.
4. Confirm the generated tests land in the folder named by each entry's `TestsFolder` setting, for example `pseudocode/tests/Inventory.Tests/UpstreamClientChecks.pseudocode` for the `upstream-client` component and `pseudocode/tests/Inventory.Tests/SnapshotChecks.pseudocode` for the `snapshot-source` component.
5. Confirm the money component's registration is null-guarded, as described in `pseudocode/src/Inventory.Api/Money/MoneyServices.pseudocode`.
6. Confirm the host-policies component's rate options are validated at start, as described in `pseudocode/src/Inventory.Api/Hosting/RateOptions.pseudocode`.
