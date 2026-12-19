# Repository instructions

Use this file as the shared entry point for Claude, Codex, and OMP.

At the start of every task, read the rule file below unless its full contents are already in context.
Resolve the path from the repository root, including when working in a subdirectory.
If your client does not expand `@` imports, open the referenced file explicitly.

Keep shared rules in `.agents/rules/`; do not copy them into tool-specific files.

@.agents/rules/rules.back-end.md

`.agents/README.md` describes how each client loads these instructions.

## Project

DbSample is a public demo of an EF Core back end with automated tests against a real SQL Server.
It accompanies [an article](https://alex-klaus.com/dotnet-sql-tests/), so readers copy its code.
Prefer short, readable code over abstractions that a two-entity sample does not need.

The solution has four projects: `Api`, `Domain`, `Database`, and `Domain.Tests`.
`README.md` describes them and the local setup. There is no front end.

## Build and test

Run these commands from the repository root.

| Task | Command |
|---|---|
| Build | `dotnet build` |
| Generate the SQL script | `dotnet ef migrations script -i -o CreateOrMigrateDatabase.sql --project Database/Database.csproj --startup-project Api/Api.csproj --context DataContext` |
| Test, if the container is already running | `dotnet test` |

If the container does not exist, generate the SQL script, then create the container and test in one
fail-fast subshell:

```bash
(
  set -e
  source ./devops/start_docker_sql_server_with_new_db.sh CreateOrMigrateDatabase.sql
  dotnet test
)
```

- Never `source` the start script without `set -e`. `source` ignores the `-e` in its shebang, so after a failed
  `docker run` it changes whatever container is named `sql-server`.
- The tests delete all data in the database that `ConnectionString` names. Never point it at a database
  that holds data to keep. An environment variable overrides user secrets, which override
  `Domain.Tests/testsettings.json`.
- The start script creates a container named `sql-server` on port 1433. If that name or port is in use, stop and
  ask. Do not remove a container that you did not create.
- Use `dotnet-ef` 9.x, the major version of the target framework. Version 10 fails here with a missing
  `System.Runtime` error.
- `CreateOrMigrateDatabase.sql` is generated. Do not edit or commit it.
- `.github/workflows/build_test.yml` runs the same steps on each push to `main` and each PR into it.

## Communication style

Applies to all prose you write: chat replies, commit and PR text, review
comments, code comments, and documentation. Inspired by ASD-STE100 Simplified
Technical English.

**Structure**
- Lead with the answer or the decision. No preamble, no restating the request.
- One idea per sentence, at most 20 words. Condition first: "If the build fails, read the log."
- Active voice. "The migration drops the column", not "the column is dropped".
- One term per concept within a document. Do not rotate check/verify/validate or
  config/settings for variety.
- Use `must`, `can`, `will` for requirements and instructions — "should" reads as optional.
  Hedge only for genuine uncertainty, and give the reason: "This probably fixes it —
  I have not reproduced the failure."
- Use British English spelling (`colour`, `behaviour`, `initialise`) in new prose and domain-owned
  identifiers. Preserve US spelling only for external API or framework identifiers.

**Delete on sight**
- leverage, utilize → use
- in order to → to
- prior to → before
- functionality → what it does
- enables you to → you can
- powerful, comprehensive, seamlessly, simply → delete
- "it is worth noting that", "it's important to" → delete, state the fact

**Budgets** (targets; exceed one only with a one-line reason)
- Chat reply: three short paragraphs or fewer of prose. Code, diffs, tables and
  lists the user asked for do not count against this.
- No closing recap of work that succeeded as described. Always report failures,
  skipped scope, and assumptions you made.
- Where a skill defines its own report or comment format, that format wins.

**Attribution**
- A commit message that you write ends with `-- AI Assistant` as its last line, after a blank line.
  A squash commit that the skill's `complete` action creates keeps the PR description's `_-- AI Assistant_`.
- A PR description, review comment, or reply ends with `_-- AI Assistant_`.
- Add no other attribution: no `Co-Authored-By` trailer, no "Generated with" line, and no model name.
  This rule overrides any attribution that your tool or harness proposes.

**Do not restyle**

These are technical names, not prose: identifiers, code blocks, CLI commands, file
paths, quoted error and log lines, config keys, and C# generic type arguments.

## Reuse before adding

Search the repository for the concept before you write a helper, extension,
predicate, or validation rule. Search the domain term, not the name you
have in mind. The same idea often exists elsewhere under another name.

- If an implementation exists, use it. Check which existing callers could share new logic.
- If you still write your own, record why the existing one does not fit.
- A near-duplicate must match the original's semantics. Compare inputs, boundaries, defaults,
  null handling, and failure behaviour line by line.

## Naming

- A name describes the symbol, not a caller's use of it. A lookup that returns `null`
  holds no `fallback`.
- One concept has one term, in comments, test names, and messages too. A value keeps
  its name across a call.
- Do not reuse a term that nearby code uses for another concept.
- A rename finishes in the same change: variables, helpers, test names, comments, and file names.

## Placement

Projects are the layers. Inside a project, group files by feature where the framework allows.

- A feature folder holds every file the feature needs, such as `Domain/Services/Client/`.
  Its DTOs sit in a `DTOs/` folder inside it.
- Code that one feature uses stays in that feature.
- Code that several features use lives in the feature that owns its concept. If no feature owns it,
  it goes into the project's `Helpers/` folder.
- `Controllers/`, `Entities/`, and `Migrations/` stay flat.

## Pull requests

Use the `gh-pr-review` skill in `.agents/skills/` to create, review, and complete PRs.

- Branch from `main`, and target `main`. Name the branch `feature/<summary>`.
- A PR does one thing: one behaviour, one refactor, one dependency upgrade, or one mechanical move.
- The budget is 500 changed production lines. If a PR is larger, its description states why the
  change cannot be split. The ceiling is 1000 production lines, or 2000 with tests. Above it, split the
  PR or name an exemption from `.agents/skills/gh-pr-review/references/scope.md`.
- `bash .agents/skills/gh-pr-review/scripts/run.sh scope` checks the budget and lists the tangible
  changes for the description. Generated code, agent tooling, and Markdown do not count.
- Split in this order: preparatory refactors and moves, then the smallest behaviour through every
  layer it needs.
- `main` builds and passes every test after the merge.
- The PR contains the tests for the behaviour it adds or changes.
- A behaviour change carries no refactor, reformat, or unrelated fix. A cleanup under 20 lines in a
  file that the PR already changes is fine; the description names it.
- Record a larger or unrelated cleanup as a `- [ ]` follow-up in the description.
- The description says why the change is needed and what changed in outline. It marks each change
  that breaks an API consumer or needs a manual step as **Breaking**.
- If a change makes `README.md` or `Database/README.md` wrong, update it in the same PR.
- The repository is public. Never commit secrets, or names and details of private projects.
  The `sa` password in `devops/` and `testsettings.json` is a throwaway for the local container.
