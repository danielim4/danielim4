#!/usr/bin/env bash
set -euo pipefail

# Build the output tree without switching branches or touching the checkout index.
work=$(mktemp -d)
export GIT_INDEX_FILE="$work/index"
export GIT_AUTHOR_NAME='github-actions[bot]' GIT_COMMITTER_NAME='github-actions[bot]'
export GIT_AUTHOR_EMAIL='41898282+github-actions[bot]@users.noreply.github.com'
export GIT_COMMITTER_EMAIL="$GIT_AUTHOR_EMAIL"
parent=()
remote=$(git ls-remote --heads origin refs/heads/output)
if [[ -n "$remote" ]]; then
  git fetch --no-tags origin refs/heads/output
  old=$(git rev-parse FETCH_HEAD)
  parent=(-p "$old")
  git read-tree "$old"
else
  git read-tree --empty
fi
for file in repos.svg repos-mobile.svg activity.svg activity-mobile.svg snake.svg snake-dark.svg achievements.svg; do
  status=$CALENDAR
  if [[ "$file" == achievements.svg ]]; then status=$ACHIEVEMENTS; fi
  if [[ "$file" == repos*.svg ]]; then status=$REPOS; fi
  if [[ "$status" == success ]]; then
    source="fresh/$file"
  elif git ls-files --error-unmatch "$file" >/dev/null 2>&1; then
    echo "::warning::Keeping previous $file"
    continue
  else
    echo "::warning::Using initial snapshot for $file"
    source="assets/generated/$file"
  fi
  test -s "$source"
  blob=$(git hash-object -w "$source")
  git update-index --add --cacheinfo "100644,$blob,$file"
done
tree=$(git write-tree)
if [[ -n "$remote" && "$tree" == "$(git rev-parse "$old^{tree}")" ]]; then
  echo 'No changes'
  exit 0
fi
commit=$(git commit-tree "$tree" "${parent[@]}" -m 'Refresh profile graphics')
git push origin "$commit:refs/heads/output"
