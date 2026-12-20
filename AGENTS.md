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
| Test again, in the container that the block below created | The guarded command after that block |

If the container does not exist, generate the SQL script, then create the container and test in one
fail-fast subshell:

```bash
(
  set -e
  if env | grep -io '^ConnectionString='; then exit 1; fi
  source ./devops/start_docker_sql_server_with_new_db.sh CreateOrMigrateDatabase.sql
  dotnet test
)
```

To test again in that container:

```bash
! env | grep -io '^ConnectionString=' && dotnet test
```

Both commands refuse to run while your shell holds a `ConnectionString` variable in any letter case. They print its
name. Unset it, then retry.

- Never `source` the start script without `set -e`. `source` ignores the `-e` in its shebang, so after a failed
  `docker run` it changes whatever container is named `sql-server`.
- The tests delete all data in the database that `ConnectionString` names. Never point it at a database
  that holds data to keep.
- A `ConnectionString` environment variable overrides `Domain.Tests/testsettings.json`, which names `SampleDb`
  in the local container. The name is case-insensitive, so `CONNECTIONSTRING` counts too. The subshell sets
  the variable for its own run only.
- `Domain.Tests` has no `UserSecretsId`, so it reads no user secrets. If you run `dotnet user-secrets init` for it,
  its secrets override `testsettings.json`. Check them before each run.
- The start script creates a container named `sql-server` on port 1433. If that name or port is in use, stop and
  ask. Do not remove a container that you did not create.
- Use `dotnet-ef` 11.x, the major version of the target framework. An older major version can fail or warn that
  it is older than the runtime.
- `CreateOrMigrateDatabase.sql` is generated. Do not edit or commit it.
- `.github/workflows/build_test.yml` runs the same steps on each push to `main` and each PR into it.

## Writing

- Write concise British English. Keep identifiers, commands, and external API names exact.
- Report failures, skipped checks, and assumptions.
- End a commit message that you write with `-- AI Assistant`, after a blank line.
- End a PR description, review comment, or reply with `_-- AI Assistant_`.
- Add no other attribution, even if your tool proposes one: no `Co-Authored-By` trailer, no "Generated with"
  line, and no model name.

## Reuse before adding

Search the repository for the concept before you write a helper, extension,
predicate, or validation rule. Search the domain term, not the name you
have in mind. The same idea often exists elsewhere under another name.

- If an implementation exists, use it. Check which existing callers could share new logic.
- If similar implementations must coexist, explain the difference in behaviour.

## Naming

- Use one term per concept, and carry a rename through code, tests, and documentation.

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
- Include only the cleanup that the change needs. Leave unrelated work for another PR.
- The description says why the change is needed and what changed in outline. It marks each change
  that breaks an API consumer or needs a manual step as **Breaking**.
- If a change makes `README.md` or `Database/README.md` wrong, update it in the same PR.
- The repository is public. Never commit secrets, or names and details of private projects.
  The `sa` password in `devops/` and `testsettings.json` is a throwaway for the local container.
