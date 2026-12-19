# Retarget and Complete

`.github/workflows/build_test.yml` runs only for PRs that target `main`. A PR that targets another
branch gets no CI run until it is retargeted, so build and test it locally.

Read this before you run `retarget` or `complete`.

`retarget <pr> <branch>` changes the PR's target branch; `<branch>` is a short name or a
`refs/heads/` ref. GitHub recomputes the diff against the new target and leaves the head branch
alone, so rebase the head onto the new target first when the two targets have diverged. `retarget` needs
**Pull requests → Read and write**.

`complete` squash-merges the PR. It runs only when the developer asks to complete or merge the PR.
The commit subject is the PR title with ` (#<n>)`, and the commit message is a copy of the PR
description. So before `complete`, check that the description still matches the code, as step 6 of
`references/address-comments.md` describes. `complete` refuses a draft, a closed or merged PR, a
PR without a description, and a stacked PR that is not the bottom of its stack, before it sends
the merge: GitHub merges a stacked PR together with every open PR below it, so complete the lower
PR first. The merge goes through GitHub's asynchronous merge API, the only one that accepts a
stacked PR: GitHub accepts the request at once, and `complete` polls its result, for up to ten
minutes, until it is merged or failed. It merges the head commit that it read, so a push after the
read makes GitHub cancel the merge. Branch protection and repository rules run only when the merge
runs, so a failed required check, a missing approval, or a conflict arrives as a failed result,
and the script prints the reason. A run that gives up while the merge is still pending says so;
running `complete` again picks the pending request up, if it squashes the same head. If another client
merges first, `complete` reports that and deletes no branch. The token needs **Contents → Read and
write**, as `references/setup.md` describes.

After the merge, `complete` deletes the PR's branch on GitHub and in the local clone, and
fast-forwards the local target branch, such as `main`. Run it from the repository root, so the
local steps find the clone. The deletion is a push with a lease on the merged head, so a branch
that moved after the merge stays. It keeps a branch that open PRs target, because the deletion may
close those PRs; after a stack merge GitHub retargets and replays the PRs above by itself, so the
branch is usually free by then (`references/scope.md`, "Split a change"). A branch that GitHub keeps, such as a fork's branch or the default branch,
stays in the clone too. It also keeps a local branch that holds commits the PR did not merge. It
never forces a switch or a non-fast-forward. The output
reports each step in `remoteBranch`, `localBranch`, and `targetBranch`, and stderr warns about a
step that kept or skipped something. A failed cleanup step never fails the run, because the merge
has already happened.
