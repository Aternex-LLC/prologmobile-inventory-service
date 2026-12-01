# Architecture

The service is a single ASP.NET Core application assembled in `pseudocode/src/Inventory.Api/Program.pseudocode`. Startup builds the host, applies host policies, registers the inventory services, adds problem-details customization and health checks, then maps the inventory route and the health route. The inventory route is rate limited by the host policy; the health route is not.

The request path has four layers:

- Host layer: `pseudocode/src/Inventory.Api/Program.pseudocode` creates the application, installs the exception handler and rate limiter, and maps `InventoryEndpoint.Route` to `HandleAsync`, which forwards to the endpoint. The same file maps the health route at `HealthRoute` and customizes problem details so an unhandled exception carries the `UnexpectedError` problem code.
- Endpoint layer: `pseudocode/src/Inventory.Api/Endpoint/InventoryEndpoint.pseudocode` handles a request by reading a snapshot through `InventoryReader`, mapping it with `IResponseMapper`, and returning the response. `pseudocode/src/Inventory.Api/Endpoint/ResponseMapper.pseudocode` and `pseudocode/src/Inventory.Api/Endpoint/ProblemResponses.pseudocode` shape the success and problem bodies.
- Snapshot layer: `pseudocode/src/Inventory.Api/Snapshots/SnapshotSource.pseudocode` serves one snapshot per cache window, using `SnapshotCache`, `RefreshGate` and `SnapshotDeadline` so concurrent misses share one read under one deadline. A snapshot is produced by the collector and aggregator.
- Collection layer: `pseudocode/src/Inventory.Api/Domain/InventoryCollector.pseudocode` reads page one through `IRecordPageSource`, checks it with `PageRules`, then reads the remaining pages with bounded read-ahead and admits each page into `RecordLedger`. `pseudocode/src/Inventory.Api/Domain/RecordLedger.pseudocode` rejects duplicate, conflicting, invalid and miscounted records and finishes with a `Collected` result or a `CollectFailed` problem. `pseudocode/src/Inventory.Api/Domain/InventoryAggregator.pseudocode` then partitions records, groups the included ones by category, orders categories and items, and computes totals, the most recently updated record and the money places.
- Upstream layer: `pseudocode/src/Inventory.Api/Upstream/RecordsClient.pseudocode` implements `IRecordPageSource` over HTTP, with `PageBodyReader` bounding response bodies and `UpstreamOptionsRules` validating configuration at start.

`pseudocode/src/Inventory.Api/InventoryServices.pseudocode` wires these layers together: it binds and validates `CollectorOptions`, builds `CollectorSettings` from the collector and upstream options, registers the upstream client, the snapshot source and the money services, and registers the collector, aggregator, mapper and endpoint with their lifetimes. Its `Inventory_services_register_the_expected_types_and_lifetimes` check proves the registrations match the expected implementation types and lifetimes; it proves consistency with the registrations the code declares, not that the upstream data is correct or complete.

## Routes

The service exposes the inventory endpoint and a health route, both mapped in `pseudocode/src/Inventory.Api/Program.pseudocode`.
| Route | Purpose | Proved by |
| --- | --- | --- |
| `InventoryEndpoint.Route` | Serves the inventory response through `InventoryEndpoint.HandleAsync` with the rate policy applied. | `Inventory_services_register_the_expected_types_and_lifetimes` |
| `/health` | Reports service health through the health checks registered on the host. | `Registration_returns_the_supplied_service_collection` |

<!-- generated:endpoints -->
| Route | Type |
| --- | --- |
| /inventory/categories | InventoryEndpoint |
| /health | Program |
| /api/records | MockEndpoint |
<!-- /generated -->

## Request flow

1. `Program.HandleAsync` (`pseudocode/src/Inventory.Api/Program.pseudocode`) - receives the request on the mapped route, guards the endpoint argument, and delegates to the endpoint.
2. `InventoryEndpoint.HandleAsync` (`pseudocode/src/Inventory.Api/Endpoint/InventoryEndpoint.pseudocode`) - runs the endpoint logic and produces the result.
3. `InventoryReader` (`pseudocode/src/Inventory.Api/Endpoint/InventoryReader.pseudocode`) - reads the snapshot through the snapshot source.
4. `SnapshotSource` (`pseudocode/src/Inventory.Api/Snapshots/SnapshotSource.pseudocode`) - serves the cached snapshot or refreshes it through the collector.
5. `InventoryCollector.CollectAsync` (`pseudocode/src/Inventory.Api/Domain/InventoryCollector.pseudocode`) - requests page one from the page source and crawls the remaining pages.
6. `RecordsClient.GetPageAsync` (`pseudocode/src/Inventory.Api/Upstream/RecordsClient.pseudocode`) - fetches and reads each upstream page.
7. `RecordLedger.Admit` (`pseudocode/src/Inventory.Api/Domain/RecordLedger.pseudocode`) - validates and stages each page's records, rejecting duplicates, conflicts and count mismatches.
8. `RecordLedger.FinishCrawl` (`pseudocode/src/Inventory.Api/Domain/RecordLedger.pseudocode`) - checks the accumulated record count against the upstream total and returns `Collected` or `CollectFailed`.
9. `InventoryAggregator.Summarize` (`pseudocode/src/Inventory.Api/Domain/InventoryAggregator.pseudocode`) - partitions records into included and excluded, groups by category, and computes totals, counts and the most recently updated item.
10. `ResponseMapper` (`pseudocode/src/Inventory.Api/Endpoint/ResponseMapper.pseudocode`) - maps the aggregate result into the response shape.
11. `UsdFormatter` (`pseudocode/src/Inventory.Api/Money/UsdFormatter.pseudocode`) - formats money values for the response.
12. `ProblemResponses` (`pseudocode/src/Inventory.Api/Endpoint/ProblemResponses.pseudocode`) - turns a `CollectFailed` problem into the error response.

## Sequence

```mermaid
sequenceDiagram
participant Client
participant Program
participant InventoryEndpoint
participant InventoryReader
participant SnapshotSource
participant InventoryCollector
participant RecordsClient
participant InventoryAggregator
participant ResponseMapper
Client->>Program: GET InventoryEndpoint.Route
Program->>Program: UseExceptionHandler, UseRateLimiter
Program->>InventoryEndpoint: HandleAsync(endpoint, cancellationToken)
InventoryEndpoint->>InventoryReader: read snapshot
InventoryReader->>SnapshotSource: read
SnapshotSource->>InventoryCollector: CollectAsync(cancellationToken)
InventoryCollector->>RecordsClient: GetPageAsync(1, PageSize, cancellationToken)
RecordsClient-->>InventoryCollector: PageResult
InventoryCollector->>RecordsClient: GetPageAsync(next, PageSize, cancellationToken) for remaining pages
RecordsClient-->>InventoryCollector: PageResult
InventoryCollector-->>SnapshotSource: CollectResult
SnapshotSource-->>InventoryReader: ReadResult
InventoryReader-->>InventoryEndpoint: AggregateResult
InventoryEndpoint->>ResponseMapper: map AggregateResult to InventoryResponse
ResponseMapper-->>InventoryEndpoint: InventoryResponse
InventoryEndpoint-->>Program: IResult
Program-->>Client: response
```

The endpoint is reached through `pseudocode/src/Inventory.Api/Program.pseudocode`, which maps `InventoryEndpoint.Route` to `HandleAsync` and applies the rate limiter. The endpoint delegates to `InventoryReader` (`pseudocode/src/Inventory.Api/Endpoint/InventoryReader.pseudocode`), which reads through `SnapshotSource` (`pseudocode/src/Inventory.Api/Snapshots/SnapshotSource.pseudocode`). Collection runs through `InventoryCollector` (`pseudocode/src/Inventory.Api/Domain/InventoryCollector.pseudocode`), which calls `IRecordPageSource.GetPageAsync` on `RecordsClient` (`pseudocode/src/Inventory.Api/Upstream/RecordsClient.pseudocode`) for page one and then the remaining pages. Summaries come from `InventoryAggregator` (`pseudocode/src/Inventory.Api/Domain/InventoryAggregator.pseudocode`) and the response is built by `ResponseMapper` (`pseudocode/src/Inventory.Api/Endpoint/ResponseMapper.pseudocode`).

### Domain

- `pseudocode/src/Inventory.Api/Domain/AggregateResult.pseudocode` - `AggregateResult`: carries the outcome of a summarization as the ordered category summaries, the excluded items, and the number of money places.
- `pseudocode/src/Inventory.Api/Domain/CategorySummary.pseudocode` - `CategorySummary`: holds one category's name, total inventory value, count of available records, most recently updated item, and its items.
- `pseudocode/src/Inventory.Api/Domain/CollectFailed.pseudocode` - `CollectFailed`: reports a failed page read with the problem, page, record id, status, and optional transport kind.
- `pseudocode/src/Inventory.Api/Domain/CollectResult.pseudocode` - `CollectResult`: the abstract base for the outcome of a collection.
- `pseudocode/src/Inventory.Api/Domain/Collected.pseudocode` - `Collected`: the successful collection outcome carrying the collected items.
- `pseudocode/src/Inventory.Api/Domain/CollectorOptions.pseudocode` - `CollectorOptions`: the bound configuration for the collector, with a page size defaulting to 25 and a maximum page count defaulting to 1000, both range-validated.
- `pseudocode/src/Inventory.Api/Domain/CollectorSettings.pseudocode` - `CollectorSettings`: the validated collector settings for page size, maximum pages, and concurrency limit, rejecting values outside their allowed ranges.
- `pseudocode/src/Inventory.Api/Domain/ExcludedItem.pseudocode` - `ExcludedItem`: pairs an excluded inventory item with the reason it was left out.
- `pseudocode/src/Inventory.Api/Domain/IInventoryAggregator.pseudocode` - `IInventoryAggregator`: defines the summarization of a list of inventory items into an aggregate result.
- `pseudocode/src/Inventory.Api/Domain/IInventoryCollector.pseudocode` - `IInventoryCollector`: defines the asynchronous collection of a collect result.
- `pseudocode/src/Inventory.Api/Domain/IRecordPageSource.pseudocode` - `IRecordPageSource`: defines the asynchronous retrieval of a single page result for a page number and page size.
- `pseudocode/src/Inventory.Api/Domain/InventoryAggregator.pseudocode` - `InventoryAggregator`: partitions items into included and excluded, groups included items by exact category name in ordinal order, orders items by id, computes each category's total value and available count, picks the most recently updated item, and computes money places across all source records.
- `pseudocode/src/Inventory.Api/Domain/InventoryCollector.pseudocode` - `InventoryCollector`: reads page one, validates it, enforces the page cap, then reads the remaining pages with bounded read-ahead, merging records through a ledger and returning a collected result or the first failure.
- `pseudocode/src/Inventory.Api/Domain/InventoryItem.pseudocode` - `InventoryItem`: represents one inventory record with id, name, category, price, quantity, and last-updated timestamp.
- `pseudocode/src/Inventory.Api/Domain/PageLoaded.pseudocode` - `PageLoaded`: the page result carrying a successfully loaded record page.
- `pseudocode/src/Inventory.Api/Domain/PageResult.pseudocode` - `PageResult`: the abstract base for the outcome of a page read.

### Endpoint

- `pseudocode/src/Inventory.Api/Endpoint/CategoryResponse.pseudocode` - `CategoryResponse`: a sealed record carrying one category's name, total inventory value and its display string, available record count, the most recently updated record reference, and the items in that category.
- `pseudocode/src/Inventory.Api/Endpoint/ExcludedItemResponse.pseudocode` - `ExcludedItemResponse`: a sealed record describing an item left out of the summaries, with its id, name, category, price and display string, quantity, last-updated time, and the reason for exclusion.
- `pseudocode/src/Inventory.Api/Endpoint/IResponseMapper.pseudocode` - `IResponseMapper`: an interface with a single `Map` method that turns an `AggregateResult` into an `InventoryResponse`.
- `pseudocode/src/Inventory.Api/Endpoint/InventoryEndpoint.pseudocode` - `InventoryEndpoint`: a sealed partial class exposing the route constant `Route` set to `/inventory/categories`; it injects an `ISnapshotSource` and its `HandleAsync` returns the snapshot as an OK result when present, otherwise renders a problem response, logging failures with structured fields and a diagnostic message.
- `pseudocode/src/Inventory.Api/Endpoint/InventoryReader.pseudocode` - `InventoryReader`: a sealed class implementing `ISnapshotReader` that collects records, observes cancellation, passes collection failures through unchanged, and summarizes by aggregating and mapping, converting an `OverflowException` into a value-overflow failure.
- `pseudocode/src/Inventory.Api/Endpoint/InventoryResponse.pseudocode` - `InventoryResponse`: a sealed record holding the list of category responses and the list of excluded item responses.
- `pseudocode/src/Inventory.Api/Endpoint/ItemResponse.pseudocode` - `ItemResponse`: a sealed record carrying an item's id, name, price and display string, quantity, and last-updated time.
- `pseudocode/src/Inventory.Api/Endpoint/ProblemDefinitions.pseudocode` - `ProblemDefinitions`: an internal static class that maps each defined problem to its status code, code, title, and whether it carries context, rejecting undefined values.
- `pseudocode/src/Inventory.Api/Endpoint/ProblemDiagnostics.pseudocode` - `ProblemDiagnostics`: an internal static class whose `Describe` method renders a failure as its problem name plus page, record, and upstream status parts when the problem carries context.
- `pseudocode/src/Inventory.Api/Endpoint/ProblemResponses.pseudocode` - `ProblemResponses`: a public static class that renders a problem as a problem result with its status, title, and a `problem` extension, and exposes the status and context lookups.
- `pseudocode/src/Inventory.Api/Endpoint/RecordReference.pseudocode` - `RecordReference`: the type identifying a record referenced by a category summary.
- `pseudocode/src/Inventory.Api/Endpoint/ResponseMapper.pseudocode` - `ResponseMapper`: the implementation of `IResponseMapper` that builds the response from an aggregate result.

### Upstream

- `pseudocode/src/Inventory.Api/Upstream/BudgetStartHandler.pseudocode` - `BudgetStartHandler`: a delegating handler that records the start timestamp of each request in the request options under `StartKey`, so later budget checks can measure elapsed time against the total timeout.
- `pseudocode/src/Inventory.Api/Upstream/BufferingHandler.pseudocode` - `BufferingHandler`: a delegating handler that reads the whole response body into a buffer bounded by `UpstreamOptions.MaxResponseBytes`, attaches the request to the response, and disposes the response if buffering fails.
- `pseudocode/src/Inventory.Api/Upstream/PageBodyReader.pseudocode` - `PageBodyReader`: a static reader that turns an upstream response into a `PageResult`, returning a failed result for non-200 statuses and for bodies that are not valid JSON or use an unsupported encoding, and logging JSON diagnostics.
- `pseudocode/src/Inventory.Api/Upstream/RecordPageWire.pseudocode` - `RecordPageWire`: the wire record for a page of records, whose `ToResult` maps a null record list to a bad-body failure, any null record to an invalid-record failure, and otherwise produces an immutable `RecordPage`.
- `pseudocode/src/Inventory.Api/Upstream/RecordsClient.pseudocode` - `RecordsClient`: the `IRecordPageSource` implementation that validates pagination, sends `GET api/records?page={page}&pageSize={pageSize}`, reads the page through `PageBodyReader`, and maps handled transport errors to failed results.

### Composed components and shared helpers

- `pseudocode/src/Inventory.Api/Upstream/RecordsClient.pseudocode` - `RecordsClient`: typed upstream HTTP client; the base URL must be https (plain http only to loopback), end in / and carry no user, query or fragment; the API key is required, non-blank, printable ASCII, and sent once on every request in the configured header (non-default header tested); every response body, sized or unsized and of any status, is bounded by MaxResponseBytes (exact limit and one byte over tested); 408, 429 and 5xx are retried with attempt and total timeouts, a circuit breaker and a concurrency limit; Retry-After beyond the remaining total budget or maximum delay returns the upstream response immediately; the resilience pipeline uses the DI TimeProvider (system clock by default); every option is validated at start with range and timeout-coherence rules, tested on both sides of each limit.
- `pseudocode/src/Inventory.Api/Snapshots/SnapshotSource.pseudocode` - `SnapshotSource`: serves one snapshot per cache window; the cache never hands out an expired snapshot (served at 59 s, refused at 60 s, monotonic clock); concurrent misses share one read behind a gate that rechecks the cache; one deadline covers the wait for the gate, the recheck and the read; a late snapshot is never stored; a caller cancelled while waiting or reading gets cancellation, never a result; failures are returned and never cached; options are validated at start, tested on both sides.
- `pseudocode/src/Inventory.Api/Money/UsdFormatter.pseudocode` - `UsdFormatter`: US-dollar money handling on top of the template's MoneyExtensions; values are read exactly as the source sends them; JSON numbers and display strings carry the value's own places (at least 2, at most 6), rounded once away from zero, negatives and negative midpoints included; registration is null-guarded.
- `pseudocode/src/Inventory.Api/Hosting/HostServices.pseudocode` - `HostServices`: host hardening; service-provider validation at build and for scopes; no Server header; a fixed one-minute rate limit per caller IP with a fallback key, answered 429 as application/problem+json with only the problem code and a Retry-After header; the health route is not rate limited; rate options are validated at start, tested on both sides.
- `pseudocode/src/Inventory.Api/Common/MoneyExtensions.pseudocode` - `MoneyExtensions`: shared money helpers; converts finite doubles and invariant strings to decimal, rounds to a requested number of places (0 to 6) away from zero, formats US-dollar strings, and reports the decimal places of a value or the widest places across a set (at least 2, at most 6).
- `pseudocode/src/Inventory.Api/Snapshots/RefreshGate.pseudocode` - `RefreshGate`: shared gate that runs exclusive work one at a time; waiting honours the caller's cancellation, a cancelled queued waiter releases no permit, and a disposed gate refuses further work.
- `pseudocode/src/Inventory.Api/Snapshots/SnapshotCache.pseudocode` - `SnapshotCache`: shared cache that serves a stored snapshot until the cache window ends on a monotonic clock, replaces it with a later store, serves nothing before a store, and turns caching off when the window is zero.
- `pseudocode/src/Inventory.Api/Snapshots/SnapshotDeadline.pseudocode` - `SnapshotDeadline`: shared deadline that gives the read a token cancelled at the snapshot timeout and linked to the caller's token; a result at or after the deadline is refused as late, a caller cancellation stays cancellation, and a missing read is refused.
- `pseudocode/src/Inventory.Api/Snapshots/SnapshotOptions.pseudocode` - `SnapshotOptions`: shared snapshot settings; cache window defaults to 60 seconds (0 to 86400) and snapshot timeout defaults to 120000 ms (1000 to 3600000), validated at start on both sides.
- `pseudocode/src/Inventory.Api/Hosting/RateOptions.pseudocode` - `RateOptions`: shared rate settings; requests per minute default to 60 and are validated in the range 1 to 100000 on both sides.
- `pseudocode/src/Inventory.Api/Money/MoneyJsonConverter.pseudocode` - `MoneyJsonConverter`: shared JSON converter for money; reads decimals as sent and writes each value with its own places, never fewer than two, rounded once away from zero.
- `pseudocode/src/Inventory.Api/Money/MoneyServices.pseudocode` - `MoneyServices`: shared registration for money; registers the US-dollar formatter and adds the money converter to the HTTP JSON options, null-guarded.
- `pseudocode/src/Inventory.Api/Hosting/HostPolicies.pseudocode` - `HostPolicies`: shared host policies; turns on service-provider validation at build and for scopes, removes the Server header, configures the fixed one-minute rate limit per caller IP with a fallback key, answers refusals 429 as application/problem+json with only the problem code and a Retry-After header when the lease carries one, and null-guards each entry point.

### Mock upstream

- `pseudocode/src/Inventory.Mock/MockOptions.pseudocode` - `MockOptions`: holds the mock's settings, namely the API key, the header name that carries it, the record count (0 to 1000000, default 157), and the two fault page lists `FailPages` and `FailOncePages`, which accept only canonical positive integers.
- `pseudocode/src/Inventory.Mock/ValidFaultPagesAttribute.pseudocode` - `ValidFaultPagesAttribute`: a validation attribute that accepts a fault page string only when `MockOptions.ValidFaultPages` accepts it.
- `pseudocode/src/Inventory.Mock/IFaultPlan.pseudocode` - `IFaultPlan`: the interface with a single `ShouldFail(int page)` method.
- `pseudocode/src/Inventory.Mock/FaultPlan.pseudocode` - `FaultPlan`: implements `IFaultPlan`; parses the configured page lists into immutable sets and reports a page as failing when it is in the always list or the first time it is seen in the once list.
- `pseudocode/src/Inventory.Mock/MockCatalog.pseudocode` - `MockCatalog`: builds deterministic records from an index and pages either a materialized list or a lazy record source, enforcing the paging rules.
- `pseudocode/src/Inventory.Mock/LazyMockRecords.pseudocode` - `LazyMockRecords`: exposes a fixed count of records, creating and caching each record only when its index is read, and enumerating a snapshot.
- `pseudocode/src/Inventory.Mock/MockEndpoint.pseudocode` - `MockEndpoint`: serves the records route at `/api/records`; checks the configured header and key, then the page range, then the fault plan, and returns the page.
- `pseudocode/src/Inventory.Mock/MockProgram.pseudocode` - `MockProgram`: builds the mock host, binds and validates the `Mock` configuration section, registers the fault plan and endpoint, maps the records route, and delegates requests to the endpoint.
- `pseudocode/src/Inventory.Mock/Program.pseudocode` - `MockEntryPoint`: the process entry point that creates the mock app and runs it.

The mock serves `GET /api/records` with `page` defaulting to 1 and `pageSize` defaulting to 20; a missing or wrong key returns 401, a page below 1 or a page size outside the accepted range returns 400 with the title "page or pageSize outside the accepted range", a page listed in `FailPages` returns 500 with the title "Something went wrong on our side" on every request, and a page listed in `FailOncePages` returns that same 500 only on its first request.

## Configuration

The service reads its upstream connection settings from the environment variables `Upstream__BaseUrl` and `Upstream__ApiKey`, as shown in `.env.example`.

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

## Problem to status

The table below maps each problem code to the HTTP status the service returns for it.

| Problem | HTTP status |
| --- | --- |
| `UpstreamStatus` | 502 |
| `UpstreamUnreachable` | 502 |
| `UpstreamTimeout` | 504 |
| `BadBody` | 502 |
| `PageMismatch` | 502 |
| `InvalidRecord` | 502 |
| `ConflictingRecord` | 502 |
| `CountMismatch` | 502 |
| `ValueOverflow` | 502 |
| `Saturated` | 503 |
| `TooManyPages` | 502 |
| `SnapshotTimeout` | 504 |
| `UnexpectedError` | 500 |

<!-- generated:problems -->
| Problem | HTTP status |
| --- | --- |
| UpstreamStatus | 502 |
| UpstreamUnreachable | 502 |
| UpstreamTimeout | 504 |
| BadBody | 502 |
| PageMismatch | 502 |
| InvalidRecord | 502 |
| ConflictingRecord | 502 |
| CountMismatch | 502 |
| ValueOverflow | 502 |
| Saturated | 503 |
| TooManyPages | 502 |
| SnapshotTimeout | 504 |
| any other | 500 |
<!-- /generated -->

## Composition

`codegen/compose.json` binds each library component to the project's own types by naming, for every component, the project and test project it targets and the values the component's templates substitute: the namespace and folder the generated C# is written to, the test folder and test namespace, the configuration section, and the concrete type names the component's placeholders stand for. For `upstream-client` the client interface is `IRecordPageSource` and its implementation is `RecordsClient`, generated into `src/Inventory.Api/Upstream` under the `Upstream` section. For `snapshot-source` the snapshot type is `InventoryResponse`, the failure type is `CollectFailed`, with a late failure of `new CollectFailed(Problem.SnapshotTimeout, 0, 0, 0)`, a sample snapshot of `new InventoryResponse([], [])` and a sample failure of `new CollectFailed(Problem.BadBody, 1, 0, 200)`, generated into `src/Inventory.Api/Snapshots` under the `Snapshot` section. For `money` the common namespace is `Inventory.Api.Common`, generated into `src/Inventory.Api/Money`. For `host-policies` the rate policy is `inventory` and the rate-limited code is `RateLimited`, generated into `src/Inventory.Api/Hosting` under the `Host` section. The projects are `src/Inventory.Api/Inventory.Api.csproj` for the service and `tests/Inventory.Tests/Inventory.Tests.csproj` for the tests.

The table below lists the components bound this way.

<!-- generated:components -->
| Component | Folder |
| --- | --- |
| upstream-client | src/Inventory.Api/Upstream |
| snapshot-source | src/Inventory.Api/Snapshots |
| money | src/Inventory.Api/Money |
| host-policies | src/Inventory.Api/Hosting |
<!-- /generated -->

## Tests

A `FACT`, `EXAMPLE` or `THROWS` line in a test pseudocode file becomes one test method in the generated test class for that file. The line's name becomes the method name, and its steps become the method body, so each line is one test the test run reports. For example, the lines in `pseudocode/tests/Inventory.Tests/CollectorChecks.pseudocode` become the methods of the collector checks test class.

The count below is generated from the pseudocode and is the number of tests the test run reports.

<!-- generated:tests -->
908
<!-- /generated -->
