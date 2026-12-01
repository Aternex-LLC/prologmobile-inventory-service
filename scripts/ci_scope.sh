#!/usr/bin/env bash
set -euo pipefail
out=${GITHUB_OUTPUT:-/dev/stdout}
summary=${GITHUB_STEP_SUMMARY:-/dev/stderr}
if [[ $REF == refs/heads/main || $REF == refs/heads/release/* || $BASE_REF == main ]]; then level=release; else level=develop; fi
echo "level=$level" >> "$out"
tree=$(git rev-parse 'HEAD^{tree}')
gh api "repos/$GITHUB_REPOSITORY/actions/runs?status=success&per_page=50" --jq '.workflow_runs[] | select(.name == "CI") | "\(.id) \(.head_sha)"' > runs.txt
while read -r id sha; do
  git cat-file -e "$sha^{commit}" 2>/dev/null && [[ $(git rev-parse "$sha^{tree}") == "$tree" ]] || continue
  full=$(gh api "repos/$GITHUB_REPOSITORY/actions/runs/$id/jobs" --jq '[.jobs[] | select(.name == "verify") | .steps[] | select((.name == "tests (full)" or .name == "format") and .conclusion == "success") | .name] | length')
  if [[ $full == 2 ]]; then
    { echo "mode=none"; echo "filter="; echo "files="; } >> "$out"
    echo "### Scope: the identical source tree passed every gate and every test in run $id (commit $sha)" >> "$summary"
    exit 0
  fi
done < runs.txt
if [[ $level == release ]]; then
  { echo "mode=full"; echo "filter="; echo "files="; } >> "$out"
  echo "### Scope: full, every gate and every test (release level: format, every analyzer, the dependency audit, full coverage and the live check)" >> "$summary"
  exit 0
fi
if [[ $EVENT == pull_request ]]; then
  base=$BASE_SHA
elif [[ -n $BEFORE && ! $BEFORE =~ ^0+$ ]] && git cat-file -e "$BEFORE^{commit}" 2>/dev/null; then
  base=$BEFORE
else
  base=$(git merge-base HEAD origin/develop 2>/dev/null || git rev-list --max-parents=0 HEAD | tail -1)
fi
scope=$(python3 scripts/affected.py "$base")
python3 -c 'import json,sys; d=json.loads(sys.argv[1]); print("\n".join(f"{k}={v}" for k, v in d.items()))' "$scope" >> "$out"
echo "### Scope against $base (develop level: the pseudocode checks and the tests this change touches): $scope" >> "$summary"
