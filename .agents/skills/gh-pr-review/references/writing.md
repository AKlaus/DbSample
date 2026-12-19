# Writing Conventions

Use these conventions for PR titles and descriptions, review comments and replies, and final
review reports. The `AGENTS.md` Communication style section governs the prose itself; these
conventions add what is specific to GitHub pull requests.
`.agents/skills/_shared/references/text.md` holds the rules for multiline content.

## Titles and descriptions

These rules apply to `create`, `title`, and `describe`.

**Title**: an imperative summary under 60 characters, such as `Upgrade to .NET 9`.
GitHub squash-merges, so the title becomes the commit subject, and GitHub appends ` (#<n>)` to
it. Keep it readable on its own. `complete` copies the description into the commit message, so
the description must still match the code when the PR merges.

**Description**: why the change is needed, what changed in outline, its tangible changes, any
check that it needs, and relevant issues. Do not enumerate changed files, give line counts,
or include the budget result. A PR over the target or the ceiling adds the reason or the
exemption. GitHub accepts up to 65,536 characters, but aim for a reviewer to grasp the change in
30 seconds.

An agent ends the description with `_-- AI Assistant_` on a new line, as it ends a comment. It
adds no other attribution; **Attribution** in `AGENTS.md` lists what to leave out.

**What changed** gives one bullet per part of the change: a bold name and a fragment of about ten
words. It is an outline, not an explanation. Leave out what **Changes at a glance** already shows,
such as endpoints, and details the diff makes plain.

**How to verify** lists only the checks that this change needs and a reviewer would not run
anyway: a manual step in the app, or a command with arguments that this PR chose. Leave out a
step that every PR repeats, such as running the project's test suite. If no such check exists,
leave out the section.

Before `create` or `describe`, run `scope` and read `scope.md`. Paste its **Changes at a glance**
section, then add what `scope` cannot see, as `scope.md` describes. Run it again after a push that
changes the result. If the tables grow long, keep the rows a reviewer needs and replace the rest
with a count, as `scope.md` describes.

GitHub renders the description as GitHub Flavored Markdown, including `<details>` blocks, Mermaid
diagrams, and task lists. Format for scanning, not for volume: keep section headings at `###`.
Follow the skeleton below. Add a table only for three or more parallel facts, such as settings
changed or before-and-after behaviour; the tables that `scope` prints stay as they are. Use a
`- [ ]` task list only for follow-up work left out of the PR. Use a `>` call-out only for
something a reviewer must not miss, such as a required manual migration or a **Breaking** change.
Fold long supporting detail, such as a full `scope` table, into a `<details>` block.

If the PR resolves an issue, put `Closes #<n>.` on its own line before the attribution. GitHub then
closes the issue at the merge. If the PR only relates to an issue, write `Related: #<n>.` instead.
If the PR follows another PR, append `Follows #<pr>.` to that line. Omit the line when nothing applies.

```markdown
### Why

A client saved without a name change was refused as a duplicate of itself.

### What changed

- **Client update** — the unique name check ignores the client being updated
- **Tests** — an update that keeps the name, and one that takes another client's name

### Changes at a glance

No tangible change that `scope` detects.

**Areas**: `Domain`, `Domain.Tests`

`PUT api/v1/Clients/{clientId}` now returns 204 instead of 400 when the name stays the same.

Closes #12.

_-- AI Assistant_
```

## References

These rules apply to PR descriptions, comments, replies, reviews, and edits. GitHub links `#12`
to a pull request or issue of this repository and links a bare commit SHA. `PR 12` stays plain text.

| Target | Write | Never |
|---|---|---|
| Pull request or issue | `#12` | `PR 12`, `PR #12`, or a hand-built `[PR 12](url)` link |
| Commit | A bare SHA, such as `7f50a06af3` (7 or more characters) | A link built by hand |

- Write `#12` as prose, not inside backticks. A code span is literal text.
- Outside code, escape a `#` that is not a reference, such as a hex colour: `\#fff`.
- Push a commit before you post its SHA, or GitHub leaves it unlinked.
- A PR title carries no reference. GitHub appends ` (#<n>)` to the squash commit.
- Every action that posts a description, a comment, or a review warns on stderr about `PR 12`.
  If the text quotes a commit subject, ignore the warning.

## Review comments and replies

See "References" for issue, pull request, and commit references.

- Start with `[Minor]`, `[Major]`, `[Blocker]`, `[Question]`, `[Info]`, `[Suggestion]`, or
  `[Critical]`. Grade by effect:

  | Marker | Effect |
  |---|---|
  | `[Critical]` | Data loss, a security hole, or an outage |
  | `[Blocker]` | Wrong results on the main path, or a failing build |
  | `[Major]` | Wrong results on an edge, failure, or concurrency path, or the main behaviour untested. Also stored data that existing data gives, one rule in two places, a PR over the size ceiling without a valid exemption, or a breaking change that the description does not name |
  | `[Minor]` | No wrong results: a misleading name, a member at the wrong abstraction level, a policy in the wrong layer, a test gap, stale text, excess comments, or a breach of the back-end rules. Also a description that omits a tangible change, or a PR over the size target without a reason |
  | `[Suggestion]` | Optional; nothing is wrong |

- After the importance marker, use two or three sentences. Explain the defect, effect, and remedy.
- If the remedy needs more than a one-line change, add a fenced example the author can paste.
- End with `_-- AI Assistant_` on a new line.

## Review reports

Report, in this order:

1. Title, author, branches, status, `sourceCommit`, and changed files. Add the budget result
   that `scope` prints on stderr, and the tangible changes from its output.
2. Whether the PR meets the issue requirements in scope, as defined in step 1 of `review.md`.
3. The result of each `review.md` step: the description claims, the thread audit,
   the design and data model verdict, posted comments (or the drafts, on a dry run),
   build warnings, the naming inventory (how many symbols you checked, and each one you flagged),
   documentation, and the coverage table. Include what is clean.
4. What you could not verify.
5. Recommendation and review event. Request changes while a `[Major]` or more severe thread is
   open. Comment while a `[Question]` is open. Otherwise approve. Submit the review with `vote`
   only when asked.
6. Follow-up items and post-release checks.
