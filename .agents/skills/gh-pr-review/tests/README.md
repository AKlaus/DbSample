# gh-pr-review tests

When changing files under `scripts/`, run the mocked regression suite from the repository root:

```bash
bash .agents/skills/gh-pr-review/tests/run_tests.sh
```

The suite uses fake token files and an in-process curl replacement. The `scope` cases build a
throwaway Git repository. The suite does not contact GitHub or mutate remote state.

Run the suites with the oldest supported versions too: bash 3.2 (macOS `/bin/bash`) and jq 1.7.1
(macOS `/usr/bin/jq`). jq 1.8 accepts expressions that 1.7 rejects, so a pass on 1.8 alone does
not show that the scripts run on a default macOS. On macOS, put the system tools first on `PATH`:

```bash
PATH="/usr/bin:/bin:$PATH" /bin/bash .agents/skills/gh-pr-review/tests/run_tests.sh
```

`.agents/skills/_shared/tests/README.md` describes the harness and where to add cases.
