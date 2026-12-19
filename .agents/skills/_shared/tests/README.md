# Shared test harness

`.agents/skills/_shared/tests/harness.sh` is the harness: counters, assert helpers, and
`run_test`. Each skill's `tests/run_tests.sh` names the skill and sources it. The cases live in
`tests/cases/*.sh`, one file per area, each ending with the `run_test` calls for the cases above
it. The harness also runs the cases in `.agents/skills/_shared/tests/cases/`, which hold only
cases for `_shared/scripts`. Add an area of a skill as a new file in `tests/cases/` — the harness
sources whatever it finds.
