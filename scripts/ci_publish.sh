#!/usr/bin/env bash
set -euo pipefail
source=$(git rev-parse HEAD)
branch_tip=$(git ls-remote origin "refs/heads/$GITHUB_REF_NAME" | cut -f1)
if [[ $branch_tip != "$source" ]]; then
  echo "### Generated mirror: not published for $source, because $GITHUB_REF_NAME has moved on to $branch_tip; that run publishes it" >> "${GITHUB_STEP_SUMMARY:-/dev/stderr}"
  exit 0
fi
out="$RUNNER_TEMP/generated-solution"
rm -rf "$out"
mkdir -p "$out"
git ls-files -z --cached | xargs -0 -I{} cp --parents {} "$out"
git ls-files -z --others --ignored --exclude-standard -- 'src/**/*.cs' 'tests/**/*.cs' ':!:**/bin/**' ':!:**/obj/**' | xargs -0 -I{} cp --parents {} "$out"
rm -rf "$out/.github" "$out/docs/delivery-report.pdf"
for attempt in 1 2 3; do
  rm -rf published
  git worktree prune
  if git ls-remote --exit-code --heads origin "$BRANCH" >/dev/null; then
    git fetch -q origin "$BRANCH"
    git worktree add -q published FETCH_HEAD
  else
    git worktree add -q --detach published
    git -C published checkout -q --orphan "$BRANCH"
  fi
  git -C published rm -rqf --ignore-unmatch .
  cp -a "$out"/. published/
  git -C published add -A -f src tests
  git -C published add -A
  git -C published -c user.name="github-actions[bot]" -c user.email="41898282+github-actions[bot]@users.noreply.github.com" commit -q -m "Generated C# for ${source}" || exit 0
  if git -C published push -q origin "HEAD:refs/heads/$BRANCH"; then
    exit 0
  fi
  echo "publishing attempt $attempt was rejected; the mirror moved, so it is fetched again"
done
exit 1
