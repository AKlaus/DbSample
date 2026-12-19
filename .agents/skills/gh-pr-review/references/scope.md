# PR Scope

Read this before `create` or `describe`, and before the size step of a review. **Pull requests**
in `AGENTS.md` sets the budget and the split order. This file gives the exemptions from
the ceiling, how to split a change, and how to use the `scope` action.

`scope` prints the budget result on stderr, never a line count. It does not count comment lines
or simple renames, and a simple rename can still hide a behaviour change. Read every line, and
judge a PR whose result looks wrong. `scripts/scope/README.md` gives the reasons for the numbers
and the counting rules.

## Exemptions from the ceiling

A PR over the ceiling names one of these in its description. It contains nothing else.

- **Mechanical**: a rename, a move, a reformat, with no behaviour change.
- **Removal**: dead code deleted, with only the edits that the deletion forces.
- **Atomic**: a change that leaves `main` broken if it is split, such as a schema change that
  every layer must follow in one deploy. The description says why each split fails. The reviewer
  judges the reason.

## Split a change

Follow the split order in `AGENTS.md`.

- Each slice is a branch from `main`.
- If slice B builds on slice A before A merges, branch B from A. Open B as a draft that targets
  A's branch, then form the stack: `stack create <PR of A> <PR of B>`. Add a later slice with
  `stack add <stack> <PR of C>`.
- Complete A with `complete`, which merges the bottom of a stack alone; it refuses B while A is
  open. GitHub's stack-aware merge then retargets B to `main` and replays B's commits onto the
  squash commit by itself, with the same patches under new hashes, and `complete` deletes A's
  branch once no open PR targets it. Fetch B's new head and check it with `git range-diff`
  before you build on it. A PR that is not in the stack, such as one opened after the stack
  formed, keeps its old base and needs a rebase by hand: onto its parent's new tip, with the
  parent's old tip as the upstream, `git rebase --onto <parent new tip> <parent old tip> <C branch>`,
  never onto `origin/main`, or its PR shows the parent's changes again. If GitHub leaves B
  untouched, rebase it the same way onto the squash commit with A's merged head as the upstream.

## Run `scope`

`scope` reads the local clone. It never calls GitHub, so it needs no token.

```bash
# Author: the committed branch against main
git fetch origin
bash .agents/skills/gh-pr-review/scripts/run.sh scope

# Author of a stacked slice: the committed branch against the parent slice
bash .agents/skills/gh-pr-review/scripts/run.sh scope "<parent branch>"

# Reviewer: the commits that `review` returns
git fetch origin pull/<n>/head
bash .agents/skills/gh-pr-review/scripts/run.sh scope <baseCommit> <sourceCommit>
```

Uncommitted edits do not count. Commit before you run it.

The output is the **Changes at a glance** section of the description, in this order. The budget
result goes to stderr, not into it.

- A table that counts each kind of tangible change as added, changed, or removed. A renamed
  endpoint counts as removed and added, because its callers see the change. A renamed contract file
  counts as changed only when its content changes too, and the list names it by its new name. The table does not count projects.
- **Areas**: the top-level folders with changed production or test files. Agent tooling and root
  files are not areas.
- One detail list per kind that has rows, which names each tangible change. Each list stops at
  15 rows and gives a count of the rest.

If the report grows long, keep the rows a reviewer needs and replace the rest with a count.

### What each kind detects

| Kind | Source | It cannot see |
|---|---|---|
| Project references | `ProjectReference` in each changed `*.csproj` | a change in `Directory.Build.props`, such as the target framework |
| Package dependencies | `PackageReference` and `Directory.Packages.props` | transitive packages |
| API endpoints | verb, route, and policy attributes in each touched controller class, all its partial files included, at both ends of the diff; endpoints compare per service | a behaviour change in a service that an unchanged action calls; actions in a `*ControllerBase.cs` |
| API contracts | C# files in `DTOs/` folders, one row per file | which record of a file changed; DTOs outside those folders |
| Database migrations | EF Core migration classes in `Migrations/` | what the migration does; a change to an entity that has no migration |
| Configuration keys | keys added to or removed from `appsettings*.json` | changed values, which it never prints, because they can hold secrets |
| Infrastructure files | `devops/`, `.github/workflows/`, Dockerfiles, and `docker-compose*` | the effect of the change |

An endpoint reads **Changed** when an added, edited, or deleted line falls inside the action: its
doc comment, attributes, signature, or body. The blank lines and the class's closing brace after it
are outside. A change to spacing within a line does not count; a re-wrapped line does. An action
that moves to another file of its class, or to a renamed controller, keeps its verb and route, so
it is not a change. A route that a constant builds reads `{Constant}`.

## Put it in the description

1. Paste the **Changes at a glance** section as `scope` prints it.
2. Add what `scope` cannot see. Name each behaviour change behind an unchanged endpoint, and
   what each migration changes in the schema and the data.
3. Mark each change that breaks a consumer as **Breaking**, and name the consumer. Examples are
   a removed endpoint, a removed DTO member, a renamed configuration key, or a changed route.
4. Delete a row that is wrong.
5. If the PR is over the target, add the reason. If it is over the ceiling, name the exemption.

When a push changes the result, run `scope` again and update the description with `describe`.
