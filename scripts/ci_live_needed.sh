#!/usr/bin/env bash
set -euo pipefail
out=${GITHUB_OUTPUT:-/dev/stdout}
summary=${GITHUB_STEP_SUMMARY:-/dev/stderr}
if [[ ! ( $BASE_REF == main || ( $EVENT == workflow_dispatch && ( $REF == refs/heads/main || $REF == refs/heads/release/* ) ) ) ]]; then
  echo "run=false" >> "$out"
  exit 0
fi
if [[ ! -f scripts/live_check.py ]]; then
  echo "run=false" >> "$out"
  echo "### Live staging check: NOT RUN, because scripts/live_check.py is not in this commit; this run is not a real-upstream pass" >> "$summary"
  exit 0
fi
echo "run=true" >> "$out"
