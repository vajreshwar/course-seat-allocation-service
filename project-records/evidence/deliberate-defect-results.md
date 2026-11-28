# Mutation check (spec 07 section 4, 06 section 1)

Each row deliberately breaks the implementation in one way, on a throwaway **copy** of the repository, and records the first test that failed. A mutation that no test caught would mean a weak suite. The real source tree was never modified.

- Baseline (no mutation): the unit and integration suite passed (223 tests) before the first mutation was applied.
- Each run uses the verification suite with `xUnit.StopOnFail=true`, so the test column lists the first failure(s) seen, not every test that would fail.
- Result: **21 of 21 mutations caught, 0 survived.**
- **What is and is not stored.** The mutations were applied to throwaway copies of the repository that were not kept, so there is no raw run log and no script in this folder. The table is reproducible: each row names the file changed and the first failing test, and every named test exists and passes on the real tree (`test-results-detailed.txt`). A reviewer can re-apply any one mutation by hand to confirm the named test fails.

| # | Mutation | File | First failing test(s) |
|---|---|---|---|
| 1 | FIFO becomes LIFO: promote the LAST eligible waiter | `CourseOffering.cs` | `Application.EnrollmentBehaviorTests.B6_drop_promotes_the_earliest_waiter` |
| 2 | Drop the already-enrolled duplicate check | `CourseOffering.cs` | `Domain.DomainTests.D5_version_rises_only_on_state_changes`<br>`Stress.ModelBasedTests.M4_metamorphic_repeating_an_operation_is_idempotent_and_the_waitlist_stays_in_arrival_order` |
| 3 | Drop the already-waitlisted duplicate check | `CourseOffering.cs` | `Stress.ModelBasedTests.M4_metamorphic_repeating_an_operation_is_idempotent_and_the_waitlist_stays_in_arrival_order` |
| 4 | Skip the prerequisite check at enroll time | `CourseOffering.cs` | `Stress.ModelBasedTests.M4_metamorphic_repeating_an_operation_is_idempotent_and_the_waitlist_stays_in_arrival_order`<br>`Application.EnrollmentBehaviorTests.B9_ineligible_learner_is_rejected_when_full_and_not_waitlisted` |
| 5 | Skip the eligibility check at promotion time (only 'missing from directory' is ineligible) | `EnrollmentService.cs` | `Application.EnrollmentBehaviorTests.B12_a_skipped_learner_who_regains_eligibility_is_promoted_later` |
| 6 | Remove mutual exclusion (the gate always grants the lock) | `FifoGate.cs` | `Concurrency.ConcurrencyTests.C5_drop_races_enroll_with_an_empty_waitlist_and_the_newcomer_ends_enrolled`<br>`Concurrency.FifoOrderTests.C15_requests_queued_behind_a_busy_writer_are_committed_in_the_order_they_arrived` |
| 7 | Skip the compare-and-swap (last writer silently wins) | `InMemoryOfferingRepository.cs` | `Fault.ConflictRetryTests.F2_when_a_competing_writer_takes_the_last_seat_the_retry_returns_waitlisted` |
| 8 | Promote more than one learner per drop | `CourseOffering.cs` | `Stress.ModelBasedTests.M4_metamorphic_repeating_an_operation_is_idempotent_and_the_waitlist_stays_in_arrival_order`<br>`Application.EnrollmentBehaviorTests.B33_invariants_hold_after_every_step_of_a_mixed_script` |
| 9 | Remove ineligible waiters instead of skipping and retaining them (A-5) | `CourseOffering.cs` | `Application.EnrollmentBehaviorTests.B12_a_skipped_learner_who_regains_eligibility_is_promoted_later` |
| 10 | Off-by-one on the waitlist limit | `CourseOffering.cs` | `Stress.ModelBasedTests.M4_metamorphic_repeating_an_operation_is_idempotent_and_the_waitlist_stays_in_arrival_order`<br>`Application.EnrollmentBehaviorTests.B17_a_slot_frees_when_a_waiter_leaves` |
| 11 | Off-by-one on capacity | `CourseOffering.cs` | `Stress.SoakTests.M6_concurrent_soak_keeps_invariants_conservation_and_zero_conflicts` |
| 12 | Version is not advanced on a committed change | `CourseOffering.cs` | `Domain.DomainTests.D5_version_rises_only_on_state_changes` |
| 13 | Rate limiter ignores unknown routes and wrong methods under /api/v1 | `ClientRateLimiter.cs` | `Api.ProtectionTests.H16_unknown_routes_and_wrong_methods_under_the_api_prefix_also_consume_tokens` |
| 14 | Request timeout is no longer checked against the directory retry budget | `ProtectionOptionsValidator.cs` | `Configuration.OptionsValidationTests.A_single_attempt_directory_needs_only_a_timeout_above_one_attempt` |
| 15 | Missing Content-Type is reported as 400 instead of 415 | `GlobalExceptionHandler.cs` | `Api.ApiTests.H6_a_missing_content_type_is_415_and_changes_nothing` |
| 16 | Rate limiter folds EVERY IPv6 address to IPv4 (unrelated IPv6 clients share a bucket) | `ClientRateLimiter.cs` | `Api.ProtectionTests.H17_unrelated_ipv6_addresses_with_the_same_low_bits_have_separate_budgets` |
| 17 | A request timeout is reported as a client abort (499) instead of 504 | `GlobalExceptionHandler.cs` | `Api.ApiTests.H9_a_request_timeout_is_not_reported_as_a_client_abort` |
| 18 | Bare error responses fall back to the framework writer (plain text when Accept excludes JSON) | `Program.cs` | `Api.ApiTests.H7_error_bodies_are_problem_json_even_when_the_client_does_not_accept_json (3 cases)` |
| 19 | The gate hands the lock to the NEWEST waiter (LIFO) instead of the longest-waiting one | `FifoGate.cs` | `Concurrency.FifoOrderTests.C15_requests_queued_behind_a_busy_writer_are_committed_in_the_order_they_arrived` |
| 20 | A cancelled waiter is not checked for queue membership (a late cancel breaks the handoff) | `FifoGate.cs` | `Stress.SoakTests.M9_cancellation_storm_leaves_consistent_state_and_no_leaked_gate` |
| 21 | Releasing frees the lock before the next waiter takes it (late arrivals can overtake) | `FifoGate.cs` | `Stress.SoakTests.M6_concurrent_soak_keeps_invariants_conservation_and_zero_conflicts` |

Mutations 13 to 18 target behavior added or fixed after the first review passes: rate-limit scope (13), timeout against the retry budget (14), 415 for a missing Content-Type (15), the IPv6 partition key (16), timeout reported as 504 not 499 (17), and problem+json bodies when the client does not accept JSON (18). Mutations 19 to 21 target the first-come-first-served write gate (`FifoGate`, ADR-20): newest-first release (19), a late cancel breaking the handoff (20), and freeing the lock before the next waiter takes it (21). Mutation 6 now removes the gate's mutual exclusion. Mutations 1 to 12 are the ones named in spec 07 section 4 plus the off-by-one and version cases.

Harness notes: (1) the first attempt at this check reported every mutation as surviving because the script mis-parsed quiet test output; the parser was fixed and the whole run repeated. (2) Mutation 18 was recorded without a test name because the failing test is a theory whose case names contain spaces, which the name parser does not match; it was re-run by hand and failed three cases of the H7 theory, as listed. (3) Mutation 21 fails the soak test and then leaves the test host stuck, which blocked the batch run. It was re-run alone with a hang timeout and the first failure is the soak test listed above.
