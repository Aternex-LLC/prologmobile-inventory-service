#!/usr/bin/env bash
set -euo pipefail
repo=${1:-}
mode=${2:-}
if [[ ! $repo =~ ^[A-Za-z0-9_.-]+/[A-Za-z0-9_.-]+$ || $# -gt 2 || ( $# == 2 && $mode != --dry-run ) ]]; then
  printf 'Usage: bash scripts/setup-gitflow.sh <owner/repo> [--dry-run]\n' >&2
  exit 2
fi

run_gh() {
  if [[ $mode == --dry-run ]]; then
    printf '%q ' gh "$@"
    printf '\n'
  else
    gh "$@"
  fi
}

if [[ $mode == --dry-run ]]; then
  run_gh api "repos/$repo/git/ref/heads/develop" --jq .ref
  run_gh api "repos/$repo/git/ref/heads/main" --jq .object.sha
  run_gh api --method POST "repos/$repo/git/refs" -f ref=refs/heads/develop -f 'sha=<main-sha>'
else
  if ! develop=$(run_gh api "repos/$repo/git/ref/heads/develop" --jq .ref 2>&1); then
    if [[ $develop != *'(HTTP 404)'* ]]; then
      printf '%s\n' "$develop" >&2
      exit 1
    fi
    main_sha=$(run_gh api "repos/$repo/git/ref/heads/main" --jq .object.sha)
    run_gh api --method POST "repos/$repo/git/refs" -f ref=refs/heads/develop -f "sha=$main_sha"
  fi
fi

run_gh api --method PATCH "repos/$repo" -f default_branch=develop
for branch in main develop; do
  protection='{"required_status_checks":{"strict":true,"contexts":["verify"]},"enforce_admins":false,"required_pull_request_reviews":{"required_approving_review_count":0},"restrictions":null,"allow_force_pushes":false,"allow_deletions":false}'
  if [[ $mode == --dry-run ]]; then
    printf 'printf %%s %q | ' "$protection"
  fi
  printf '%s' "$protection" | run_gh api --method PUT "repos/$repo/branches/$branch/protection" --input -
done
