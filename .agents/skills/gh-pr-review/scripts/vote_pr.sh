#!/usr/bin/env bash
# vote_pr.sh — Submit a review on a GitHub pull request
# Usage: bash vote_pr.sh <OWNER/REPO> <PR> <approve|request-changes|comment> <COMMIT> [BODY]
#
# COMMIT is the full SHA of the commit the reviewer read: sourceCommit from review. The review is
# refused when the head has moved, and is pinned to COMMIT, so it never covers unread code.
#
# approve submits APPROVE, request-changes REQUEST_CHANGES, and comment COMMENT. The last two need
# a BODY. A submitted review stays; a later review by the same user replaces its state.
set -euo pipefail
source "$(dirname "${BASH_SOURCE[0]}")/lib.sh"

REPOSITORY="${1:?Missing GITHUB_REPOSITORY}"
PR="${2:?Missing PR}"
VOTE="${3:?Missing EVENT}"
COMMIT="${4:?Missing COMMIT}"
REVIEW_BODY="${5:-}"

gh_require_pr_number "$PR"
case "$VOTE" in
  approve)         EVENT=APPROVE ;;
  request-changes) EVENT=REQUEST_CHANGES ;;
  comment)         EVENT=COMMENT ;;
  *)
    echo "ERROR: invalid vote '${VOTE}'. Valid: approve, request-changes, comment." >&2
    exit 1
    ;;
esac
if [[ ! "$COMMIT" =~ ^[0-9a-f]{40}$ ]]; then
  echo "ERROR: COMMIT must be the full 40-character SHA that review prints as sourceCommit, got '${COMMIT}'." >&2
  exit 1
fi
# GitHub rejects these two events without a body, so the error is raised before the request.
if [[ "$EVENT" != APPROVE && -z "$REVIEW_BODY" ]]; then
  echo "ERROR: ${VOTE} needs a body that states the reason." >&2
  exit 1
fi

gh_init "$REPOSITORY"
warn_body_text "the review" "$REVIEW_BODY"

PULL=$(gh_get "${REPO_URL}/pulls/${PR}" "pull request ${PR} was not found.")
HEAD_SHA=$(printf '%s' "$PULL" | jq -r '.head.sha')
if [[ "$HEAD_SHA" != "$COMMIT" ]]; then
  echo "ERROR: the head of pull request ${PR} is now ${HEAD_SHA}, not the reviewed ${COMMIT}. Review the new commits first." >&2
  exit 1
fi

# commit_id pins the review, so a push after the check above cannot move it to unread code.
BODY=$(jq -n --arg event "$EVENT" --arg body "$REVIEW_BODY" --arg sha "$COMMIT" \
  '{event: $event, commit_id: $sha} + (if $body == "" then {} else {body: $body} end)')

# GitHub refuses an approval or a change request from the PR's author with HTTP 422; the reason
# is in .errors, which fail_with_body prints.
RESPONSE=$(gh_api POST "${REPO_URL}/pulls/${PR}/reviews" "$BODY") \
  || fail_with_body "$RESPONSE" "review was not submitted on PR ${PR}."
require_json_field "$RESPONSE" '.state' "review was not submitted on PR ${PR}."

printf '%s' "$RESPONSE" | jq '{id: .node_id, reviewer: .user.login, state: .state, url: .html_url}'
