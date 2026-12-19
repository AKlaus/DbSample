#!/usr/bin/env bash
# Library and dispatcher cases for the GitHub pull request scripts.
#
# Sourced by harness.sh, never run directly: it supplies SCRIPT_DIR, the assert helpers and
# run_test, and each case runs where it is sourced. Every case stubs curl itself, so this file
# depends on nothing another case file defines.

test_all_scripts_parse() {
  # bash -n reads one file only, so each script gets its own run.
  local script
  for script in "${SCRIPT_DIR}"/*.sh; do
    bash -n "$script" || return 1
  done
}

test_gh_init_and_path_helpers() {
  set -euo pipefail
  source "${SCRIPT_DIR}/lib.sh"

  # GIVEN an owner/repo pair
  gh_init acme/widgets

  # THEN the REST root is repository-scoped, and refs and paths are normalised for GitHub
  [[ "$REPO_URL" == "https://api.github.com/repos/acme/widgets" ]] &&
    [[ "$GH_OWNER" == acme && "$GH_REPO" == widgets ]] &&
    [[ "$(gh_ref_to_branch refs/heads/bugfix/#3)" == 'bugfix/#3' ]] &&
    [[ "$(gh_ref_to_branch feature/x)" == 'feature/x' ]] &&
    [[ "$(gh_repo_path /Api/a.cs)" == 'Api/a.cs' ]] &&
    # AND a repository name without its owner is refused
    ! (GH_SKILL_TOKEN=fake-token gh_init widgets) 2>/dev/null
}

test_curl_gets_the_token_outside_its_arguments() {
  set -euo pipefail
  source "${SCRIPT_DIR}/lib.sh"
  # The stub logs its arguments and stdin, and reads the header file that -H names.
  curl() {
    local header="${2#@}"
    printf 'args: %s\nheader: %s\n' "$*" "$(cat "$header")"
    [[ "$*" != *--data-binary* ]] || printf 'body: %s\n' "$(cat)"
  }
  gh_init acme/widgets

  # GIVEN a GET, a request with a body, and Git Bash, whose curl cannot open /dev/fd
  local get post windows
  get=$(gh_api GET https://api.github.com/x)
  post=$(gh_api POST https://api.github.com/x '{"a":1}')
  cygpath() { printf '%s' "$2"; }
  windows=$(gh_api POST https://api.github.com/x '{"a":1}')

  # THEN curl reads the token from a file, its arguments hold no token, and the body stays on stdin
  local output
  for output in "$get" "$post" "$windows"; do
    assert_contains "$output" 'header: Authorization: Bearer fake-token' || return 1
    assert_not_contains "$(grep '^args: ' <<<"$output")" 'fake-token' || return 1
  done
  assert_contains "$post" 'body: {"a":1}' && assert_contains "$windows" 'body: {"a":1}' &&
    # AND no child process inherits the token, and the temporary file is gone
    ! env | grep -q 'fake-token' &&
    [[ ! -e "$(sed -n 's/^args: -H @\([^ ]*\) .*/\1/p' <<<"$windows")" ]]
}

test_body_guards_cover_bodies_but_not_titles() {
  curl() {
    cat >/dev/null
    printf '%s' '{"number":42,"title":"PR 41 follow-up","body":"D"}'
  }
  export -f curl

  # GIVEN a plain-text reference sent to a PR description and a PR title
  local body_output title_output
  body_output=$(bash "${SCRIPT_DIR}/update_description.sh" \
    o/r 42 'Follows PR 41.' 2>&1)
  title_output=$(bash "${SCRIPT_DIR}/update_title.sh" \
    o/r 42 'PR 41 follow-up' 2>&1)

  # THEN the body is warned about the reference
  assert_contains "$body_output" 'the description names a pull request as plain text' &&
    assert_contains "$body_output" 'Write #<n>' &&
    # AND the title is updated without a warning, because a title carries no reference to link
    assert_contains "$title_output" '"id": 42' &&
    [[ "$title_output" != *'names a pull request'* ]]
}

test_run_rejects_extra_positionals() {
  # A body that reaches bash already split into words lands in the slots after the one the action
  # reads. Those slots were ignored, so the call posted the first word and exited 0. The dispatcher
  # must refuse the call instead, and must still accept every legitimate arity.
  local temp_root output
  temp_root=$(make_skill_fixture)
  trap "rm -rf '${temp_root%/skill}'" EXIT

  cp "${SCRIPT_DIR}/run.sh" "${temp_root}/scripts/run.sh"
  printf 'GITHUB_REPOSITORY=o/r\n' >"${temp_root}/PROJECT_CFG.md"
  # The token sits only in the Git common directory, so this case also covers the folder run.sh names.
  write_git_dir_private_config "$temp_root" github 'GITHUB_TOKEN=fake-token'
  printf '%s\n' '#!/usr/bin/env bash' 'IFS="|"; printf "%s\n" "$*"' \
    | tee "${temp_root}/scripts/update_description.sh" "${temp_root}/scripts/vote_pr.sh" \
      >"${temp_root}/scripts/post_comment.sh"

  # GIVEN a description that arrived as four words rather than one argument
  output=$(bash "${temp_root}/scripts/run.sh" describe 42 He said lease here. 2>&1) && {
    printf 'Expected a non-zero exit, got: %s\n' "$output" >&2
    return 1
  }

  # THEN the dispatcher names the arity and points at the quoting rules
  assert_contains "$output" 'takes at most 2' &&
    assert_contains "$output" '.agents/skills/_shared/references/text.md' &&
    # AND the correctly quoted call still reaches the worker intact
    [[ "$(bash "${temp_root}/scripts/run.sh" describe 42 'He said lease here.')" \
      == 'o/r|42|He said lease here.' ]] &&
    # AND an action's optional trailing slots stay usable: comment takes five
    [[ "$(bash "${temp_root}/scripts/run.sh" comment 42 'Body.' abc123 src/a.cs 12)" \
      == 'o/r|42|Body.|abc123|src/a.cs|12' ]] &&
    ! bash "${temp_root}/scripts/run.sh" comment 42 'Body.' abc123 src/a.cs 12 spurious >/dev/null 2>&1 &&
    # AND vote binds its event, commit, and body, and refuses a fifth slot
    [[ "$(bash "${temp_root}/scripts/run.sh" vote 42 request-changes abc123 'Body.')" \
      == 'o/r|42|request-changes|abc123|Body.' ]] &&
    ! bash "${temp_root}/scripts/run.sh" vote 42 comment abc123 'Body.' spurious >/dev/null 2>&1
}

run_test 'all scripts parse' test_all_scripts_parse
run_test 'gh_init and the path helpers normalise for GitHub' test_gh_init_and_path_helpers
run_test 'curl gets the token outside its arguments' test_curl_gets_the_token_outside_its_arguments
run_test 'body guards cover bodies but not titles' test_body_guards_cover_bodies_but_not_titles
run_test 'run.sh rejects a body split into extra positionals' test_run_rejects_extra_positionals
