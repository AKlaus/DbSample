---
name: gh-pr-review
description: >-
  Work with GitHub pull requests of the repository through a GitHub token.
  Covers pull requests: create, list, review, diff, comment, reply, submit a review
  (approve or request changes), retitle, redescribe, change the target branch, manage
  stacks of PRs, publish a draft, resolve threads, address the review comments on
  your own PR, complete (squash-merge) a PR, and size a change against the PR budget and
  summarise its tangible changes. Trigger on requests
  naming a PR, pull request, repo, diff, review, review comments, PR size, a target
  branch, a stack, or completing or merging a PR.
---

# GitHub Pull Request Skill

Works with the repository's GitHub pull requests through the GitHub REST and GraphQL APIs. All
calls go through `scripts/run.sh`.

The skill does not cover GitHub issues. Read an issue that a PR references with `gh issue view <n>`.

---

## ⚠️ Execution Rules — Read Before Running Anything

- **Every pull request operation goes through `scripts/run.sh`** — it is the only entry point to the API. Never hand-write `curl`/API calls, never call other `scripts/` directly, and never source config manually (`run.sh` handles auth, encoding, and config). Each API action is its own `run.sh` invocation; don't chain multiple actions into one Bash call.
- **Local, read-only analysis is allowed**: you may redirect a `fetch` to a temp file and run `diff`/`grep` over fetched files to reconstruct and study the change. You may also run `git fetch origin pull/<n>/head` and `git diff` locally. This never touches the API, so it's exempt from the `run.sh`-only rule above.
- **Always invoke from the repo root**: `bash .agents/skills/gh-pr-review/scripts/run.sh <action>`. Never `cd` into the skill directory first.
- **On Windows, run `run.sh` with Git Bash.** From PowerShell, `bash` can start WSL instead, or not
  resolve at all. If `bash -c 'uname -s'` does not print a name that starts with `MINGW`, call
  `& "$env:ProgramFiles\Git\bin\bash.exe"` in place of `bash`.
- For `fetch`, pass a branch or a commit SHA exactly as `review` returns it. A branch may be short or full (for example, `"refs/heads/feature/#3"`); the script strips `refs/heads/` and URL-encodes special characters. To fetch an immutable review snapshot, pass a commit SHA from `review`'s SNAPSHOT. Always double-quote refs and never URL-encode them yourself.
- **If a `run.sh` action fails** (non-zero exit, auth error, or `404`/not-found), report the failure and its likely cause — expired or unapproved token → see `references/setup.md`; wrong PR number, thread or comment id, branch, or file path — rather than retrying blindly or fabricating a result.

---

## Step 1 — Configuration

`run.sh` reads the repository from `PROJECT_CFG.md` and the token from `PROJECT_CFG.Local.md`.
If it reports that a configuration file or the token is missing, tell the user to follow
`references/setup.md`.

---

## Step 2 — Choose an Action

**Default to a full review.** A PR URL or number alone (`#10` or `10`) is a review request.
Follow `references/review.md` and post findings on GitHub without asking for confirmation.
For a dry run, private review or “do not post” request, report findings only in chat.
Submit a formal `vote` only when explicitly requested.

If the user requests another action, do that instead. To address open comments on the developer's
own PR, follow `references/address-comments.md`.

If a review has no clear PR in the request or conversation, run `list`.
Use the open PR whose `source` matches the current branch.
If none or several match, ask only which PR to review.

---

## Step 3 — Run the Action

| Goal                      | Command                                                                                                   |
|---------------------------|-----------------------------------------------------------------------------------------------------------|
| List open PRs             | `bash .agents/skills/gh-pr-review/scripts/run.sh list`                                                    |
| List by status            | `bash .agents/skills/gh-pr-review/scripts/run.sh list merged` (`open`, `merged`, `closed`, `all`)         |
| Create draft PR           | `bash .agents/skills/gh-pr-review/scripts/run.sh create <source> <target> "Title" [description]`          |
| Create ready PR           | `bash .agents/skills/gh-pr-review/scripts/run.sh create <source> <target> "Title" [description] --ready`  |
| Review a PR               | `bash .agents/skills/gh-pr-review/scripts/run.sh review <pr>`                                             |
| Size a change             | `bash .agents/skills/gh-pr-review/scripts/run.sh scope [base] [head]`                                     |
| Fetch a file              | `bash .agents/skills/gh-pr-review/scripts/run.sh fetch path/to/file.cs "<ref>"`                           |
| General comment           | `bash .agents/skills/gh-pr-review/scripts/run.sh comment <pr> "Your comment"`                             |
| File-level comment        | `bash .agents/skills/gh-pr-review/scripts/run.sh comment <pr> "Your comment" <commit> path/to/file.cs`    |
| Line comment              | `bash .agents/skills/gh-pr-review/scripts/run.sh comment <pr> "Your comment" <commit> path/to/file.cs <line>` |
| Reply                     | `bash .agents/skills/gh-pr-review/scripts/run.sh reply <thread_id or general_comment_id> "Your comment"`  |
| Edit your comment         | `bash .agents/skills/gh-pr-review/scripts/run.sh edit <comment_id> "New text"`                            |
| Delete your comment       | `bash .agents/skills/gh-pr-review/scripts/run.sh delete <comment_id>`                                     |
| Approve                   | `bash .agents/skills/gh-pr-review/scripts/run.sh vote <pr> approve ["Body"]`                              |
| Request changes           | `bash .agents/skills/gh-pr-review/scripts/run.sh vote <pr> request-changes "Reason"`                      |
| Comment without a verdict | `bash .agents/skills/gh-pr-review/scripts/run.sh vote <pr> comment "Body"`                                |
| Update description        | `bash .agents/skills/gh-pr-review/scripts/run.sh describe <pr> "New description"`                         |
| Update title              | `bash .agents/skills/gh-pr-review/scripts/run.sh title <pr> "New title"`                                  |
| Change the target branch  | `bash .agents/skills/gh-pr-review/scripts/run.sh retarget <pr> <branch>`                                  |
| List or show stacks       | `bash .agents/skills/gh-pr-review/scripts/run.sh stack list` / `stack show <pr>`                           |
| Form or grow a stack      | `bash .agents/skills/gh-pr-review/scripts/run.sh stack create <pr> <pr> [...]` / `stack add <stack> <pr> [...]` |
| Unstack the unmerged PRs  | `bash .agents/skills/gh-pr-review/scripts/run.sh stack unstack <stack>`                                   |
| Publish a draft           | `bash .agents/skills/gh-pr-review/scripts/run.sh publish <pr>`                                            |
| Complete (squash-merge)   | `bash .agents/skills/gh-pr-review/scripts/run.sh complete <pr>`                                           |
| Resolve                   | `bash .agents/skills/gh-pr-review/scripts/run.sh resolve <thread_id or general_comment_id>`               |
| Reopen                    | `bash .agents/skills/gh-pr-review/scripts/run.sh unresolve <thread_id or general_comment_id>`             |

`<pr>` is the PR number. `<thread_id>` is a review thread node ID (`PRRT_…`). `<comment_id>` is a
general comment (`IC_…`) or a review comment (`PRRC_…`); the node ID decides which kind `edit`
and `delete` change. `review` prints all three. Paths are repository-relative, without a leading
`/`; the scripts strip one if present.

GitHub threads only review comments. A general comment stays a flat item in the conversation, so
`reply` and `resolve` treat its `IC_…` id the closest way GitHub allows:

| Action      | Review thread (`PRRT_…`)        | General comment (`IC_…`)                                                       |
|-------------|---------------------------------|--------------------------------------------------------------------------------|
| `reply`     | Nested reply in the thread      | New general comment that mentions the author, links the original, and quotes its first line |
| `resolve`   | Marks the thread resolved       | Hides the comment with the reason "Resolved"; it collapses and anyone can expand it |
| `unresolve` | Reopens the thread              | Shows the hidden comment again                                                 |

Hiding needs write access to the repository. Resolving or reopening a review thread needs
**Contents → Read and write**, as `references/setup.md` describes. `review` reports `isResolved`
for both kinds. To answer a review comment (`PRRC_…`), reply to its thread.

For `create`, source and target may be short branch names or full `refs/heads/...`
references. New PRs are drafts unless `--ready` is supplied. The flag may appear
before or after the optional description. Use `--` before a description that begins
with `--`.

`publish` takes a draft out of draft state, which requests its reviewers and notifies them. GitHub
Actions builds draft PRs too, so publish only when the PR is ready for people. `review` reports
`isDraft`, so check there first: publishing a published PR changes nothing and still answers
`"isDraft": false`.

### Comment forms

| Form        | Arguments                            | Lands as                                                       |
|-------------|--------------------------------------|----------------------------------------------------------------|
| General     | `<pr> <text>`                        | A PR conversation comment (`IC_…`); flat, with no thread       |
| File-level  | `<pr> <text> <commit> <file>`        | A review thread on the whole file; the file must be in the PR  |
| Line        | `<pr> <text> <commit> <file> <line>` | A review thread on a line of that commit's version of the file |

`<commit>` is the full `sourceCommit` that `review` printed: the commit you read. A push after
`review` then cannot move the comment to another line; GitHub marks it outdated instead.

A line comment needs a line inside a diff hunk of the PR. GitHub refuses any other line with `422`,
and the script prints a hint. For a finding outside the diff, see "Findings outside the diff" in
`references/review.md`. GitHub also refuses every file or line comment with `422` while your
account has an unsubmitted (pending) review on the PR, for example one started in VS Code. Submit
or discard that review, or post a general comment with a permalink to the line.

### Review events for `vote`

| Event             | Meaning                         | Body                             |
|-------------------|---------------------------------|----------------------------------|
| `approve`         | Approve the PR                  | Optional                         |
| `request-changes` | Block the PR until it changes   | Required: state the reason       |
| `comment`         | Submit a review with no verdict | Required                         |

GitHub refuses `approve` and `request-changes` on a PR you opened. There is no reset: a later
review from you replaces your earlier verdict.

### Other actions

`scope` checks a change against the PR budget and counts its tangible changes: project
references, package dependencies, endpoints, contracts, database migrations, configuration keys,
and infrastructure. It never prints line counts, and it
prints the budget result on stderr. It reads the local clone only, so it needs no token. `base`
defaults to `origin/main` and `head` to `HEAD`. Before `create` or `describe`, run it and read
`references/scope.md`; its output goes into the description.

`retarget`, `stack`, and `complete` change a PR's target branch, change its stack, or merge it.
Before you run one of them, read `references/stack-and-complete.md`. Run `complete` only when the
developer asks to complete or merge the PR.

Before writing a PR title or description, review comment, reply, or review report, read
`references/writing.md` and `.agents/skills/_shared/references/text.md`.

---

## Maintaining the Scripts

When changing files under `scripts/`, follow `tests/README.md`.

---

## Reference Files

- `references/setup.md` — How to create a GitHub token, set up config files, configure `.gitignore`
- `references/api.md` — GitHub REST and GraphQL reference for maintainers of `scripts/`; agents call `run.sh` instead
- `references/stack-and-complete.md` — `retarget`, `stack`, and `complete`: preconditions, GitHub behaviour, and cleanup
- `references/review.md` — Review analysis, comment, and report workflow
- `references/address-comments.md` — Address the review comments on your own PR: judge, fix, review, push, reply and resolve, and check the description
- `references/review-worksheet.md` — Scratch template that each review pass fills, step by step
- `references/writing.md` — PR titles, descriptions, comments, replies, reports, and references
- `references/scope.md` — PR size budget, exemptions, how to split, and how to use `scope` in a description or a review
