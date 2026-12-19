# Scope budget and counting rules

This file is for the people who maintain the PR budget and the `scope` scripts. Agents follow
**Pull requests** in `AGENTS.md` and `references/scope.md`, and read this file only for the
definition of a simple rename.

## The budget

**Pull requests** in `AGENTS.md` sets the target and the ceiling.

The budget is measured in changed lines, but no report shows a line count. The agent that
reviews a PR and the person who approves it learn more from what changed, such as endpoints
and migrations, so `scope` reports that and gives the budget result only on
stderr.

## Why these numbers

- A review loads much more than the diff. `review.md` makes the agent read the rules, the whole
  of each touched method or file, every use site of each touched symbol, and the existing
  threads. Each extra line of diff brings more of that context with it.
- Model accuracy falls as the context grows, and falls further when the relevant fact sits in
  the middle of it ([Lost in the Middle](https://aclanthology.org/2024.tacl-1.9/);
  [Context Rot](https://research.trychroma.com/context-rot)). Anthropic treats context as a
  [finite attention budget](https://www.anthropic.com/engineering/effective-context-engineering-for-ai-agents).
  A PR with one goal keeps that budget on the code that serves the goal, so a defect is less
  likely to drown among unrelated changes.
- Human review shows the same limit. A SmartBear study at Cisco found that reviewers find defects
  best in [200 to 400 lines at a time](https://smartbear.com/learn/code-review/best-practices-for-peer-code-review/).
  Google's guide calls [100 lines reasonable and 1000 lines usually too large](https://google.github.io/eng-practices/review/developer/small-cls.html).
- The target is 500 lines, above the SmartBear range, so that each flag gets attention.
- The ceiling is twice the target. It leaves room for a slice that is atomic but not small.
- Tests have no target, because a PR must carry its tests. The 2000-line ceiling still stops a
  PR whose tests crowd the production change out of the review context.
- Generated code, auxiliary files, and Markdown do not count. The review does not analyse a
  designer file or a lockfile line by line. Agent tooling under `.agents/` is not shipped code, and
  Markdown is prose. None of them appears under **Areas** either.
- Comment lines and simple renames do not count. A comment changes no behaviour, and a rename
  that touches many call sites would otherwise push a small change over the target. A simple
  rename can still hide a behaviour change; **What counts** names the limit.

## What counts

`classify.awk` puts each changed file in one category.

| Category | Files | Counts |
|---|---|---|
| Production | everything not below, migration classes included | target and ceiling |
| Tests | `*.Test/`, `*.Tests/`, `Test/`, `Tests/`, `test/`, `tests/` | ceiling |
| Generated | `*.Designer.cs` and `*ModelSnapshot.cs` in `Migrations/` | no |
| Auxiliary | `packages.lock.json`, `*.sln`, `*.slnf`, `*.DotSettings`, settings such as `.gitignore` and `.editorconfig`, and anything under `.agents/` or `.claude/` | no |
| Docs | every `*.md`, `AGENTS.md` included, and `docs/` | no |
| Binary | files that Git cannot count in lines | no |

A moved file counts by its edits only, as the GitHub diff shows it.

`uncounted.awk` removes two more kinds of line from the production and test counts:

- **Comment lines**: a line that holds only a comment, or a line inside a block comment. A code
  line with a trailing comment counts. The script knows the comment syntax of C#, TypeScript,
  JavaScript, SCSS, CSS, Bicep, SQL, Python, shell, PowerShell, YAML, TOML, INI, Dockerfile, and
  XML files such as `*.csproj`, `*.props`, HTML, and SVG. A comment in another file type counts.
- **Simple renames**: a deleted line and the added line that replaces it, if all of these are
  true:
  - The two lines differ only in identifiers. Whitespace does not matter. A changed number,
    operator, or argument list counts. So does a name that changes only in its digits, such as
    `net8.0` to `net9.0` or `api/v1` to `api/v2`.
  - No replaced identifier is a keyword, a modifier, a literal such as `true` or `null`, a type
    keyword such as `class`, or a built-in type, in any case. A swap of `public` to `private`, `int` to `long`, or SQL `AND` to
    `OR` counts.
  - No replaced identifier remains in the code of the new file. A `[Fact]` that became
    `[Theory]` counts while other tests in the file keep `[Fact]`.
  - No replacing identifier occurs in the code of the old file. A loop over `orderedFields`
    that now loops over `fields` counts, because `fields` was already there.
  - Another such line pair in the diff makes the same replacement. The comparison ignores case
    and the shared start and end of the names, so `Widget` to `Gadget`, `widgetId` to
    `gadgetId`, and `IWidgetService` to `IGadgetService` are the same replacement. A replacement
    made on one line only counts.

The rename check is a heuristic. It cannot tell a renamed symbol from a switch to another symbol
that the old file did not use, such as another table name inside an SQL string. That switch still
looks like a rename. The reviewer reads every line, and judges a PR whose result looks wrong.
