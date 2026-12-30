#!/bin/bash
# puts what is committed on GitHub, in the branch corefall, with the folder engine/ called corefall-juego/ there. The repository is public: only when the user asks.
# Each time it is one commit over the local ones, so the history there is whole and is never rewritten
set -e; cd "$(git rev-parse --show-toplevel)"; git fetch -q origin
here=$(git rev-parse refs/heads/corefall); there=$(git rev-parse refs/remotes/origin/corefall)
tree=$(git ls-tree "$here" | sed 's/\tengine$/\tcorefall-juego/' | LC_ALL=C sort -t"$(printf '\t')" -k2 | git mktree)
parents="-p $here"; git merge-base --is-ancestor "$there" "$here" || parents="$parents -p $there"
new=$(printf 'Corefall for GitHub: the game is in corefall-juego/\n\nCo-Authored-By: Claude Sonnet 5.6 <noreply@anthropic.com>\n' | git commit-tree "$tree" $parents)
git push origin "$new:refs/heads/corefall"
