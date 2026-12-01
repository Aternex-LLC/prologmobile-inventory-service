# Failure modes

The service turns upstream failures into problem responses with a status and a problem code, and it stops a crawl as soon as a page cannot be trusted.

| Failure | Detection | Response (status and problem code) | Test |
| --- | --- | --- | --- |
| The upstream answers a page with a non-success status | The page read returns a failure carrying the status | 502 with `UpstreamStatus` | `A_failed_first_page_stops_with_its_problem_and_status` |
| The upstream cannot be reached | The page read returns a transport failure | 502 with `UpstreamUnreachable` | `A_page_failure_preserves_the_transport_kind` |
| The upstream does not answer within the request budget | The page read returns a timeout failure | 502 with `UpstreamTimeout` | `A_failed_later_page_stops_at_that_page` |
| The upstream body cannot be read as a page | The page read returns a body failure | 502 with `BadBody` | `A_failed_first_page_stops_with_its_problem_and_status` |
| The first page reports a page number, page size or totals that do not fit the request | `PageRules.FirstPageProblem` returns a problem | 502 with `PageMismatch` | `An_inconsistent_first_page_fails_at_page_one` |
| A later page reports a different page number, page size or totals than the first page | `PageRules.NextPageProblem` returns a problem | 502 with `PageMismatch` | `A_failed_later_page_stops_at_that_page` |
| A page brings more new records than its page size | `RecordLedger.NewRecordsProblem` | 502 with `PageMismatch` | `A_page_bringing_more_new_records_than_its_size_is_refused` |
| A record has no usable id, name or category | `RecordRules.ToItem` returns nothing | 502 with `InvalidRecord` | `A_bad_record_on_page_one_stops_the_read_before_page_two` |
| The same record id appears with different content | `RecordPageStage.AdmitRecord` finds a non-identical copy | 502 with `ConflictingRecord` | `A_conflicting_staged_copy_is_refused` |
| The same record id appears with the same value at a different price scale | `RecordRules.SamePriceScale` fails | 502 with `ConflictingRecord` | `A_scale_conflict_with_an_existing_copy_is_refused` |
| The accumulated record count cannot reach the reported total, or already exceeds it | `RecordLedger.CountProblem` | 502 with `CountMismatch` | `Checked_admission_rejects_an_unreachable_total_without_committing` |
| The crawl ends with fewer records than the reported total | `RecordLedger.Finish` compares the count with the total | 502 with `CountMismatch` | `A_short_count_is_reported_at_the_last_page` |
| The upstream reports more pages than the configured maximum | `InventoryCollector.CollectFromFirstAsync` compares the page count with the limit | 502 with `TooManyPages` | `More_pages_than_the_cap_are_refused_after_page_one` |
| A category total exceeds the decimal range | The sum of price times quantity overflows | 502 with `ValueOverflow` | `A_value_too_large_for_decimal_throws_overflow` |
| The snapshot read does not finish within its deadline | The snapshot deadline expires | 504 with `SnapshotTimeout` | `A_failed_crawl_waits_for_every_started_request` |
| An unexpected exception escapes the endpoint | The exception handler feature is present | 500 with `UnexpectedError` | `An_unexpected_exception_is_a_problem_response_without_its_details_over_real_http` |
| A client exceeds the request rate | The rate limiter refuses the request | 429 with `RateLimited` | `Top_level_program_host_contracts_are_tested_by_the_component` |
| The upstream API key is missing at start | Options validation fails on start | The service does not start | `A_missing_api_key_stops_the_service_at_start` |
| The rate limit setting is outside its allowed range at start | Options validation fails on start | The service does not start | `Invalid_rate_options_are_rejected_at_startup` |

The page-count and record-count checks prove consistency with the totals the upstream reports; they do not prove that the upstream data is correct or complete.
