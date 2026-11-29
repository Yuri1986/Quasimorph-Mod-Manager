#!/usr/bin/env bash
# Close a merged worktree: remove its folder and local branch, then fast-forward the main folder to origin/main.
# Usage: close-worktree.sh <branch-or-worktree-path> [--force]
set -euo pipefail

die() { printf 'close-worktree: %s\n' "$1" >&2; exit 1; }

target="${1:-}"
force="${2:-}"
[ -n "$target" ] || die "usage: close-worktree.sh <branch-or-worktree-path> [--force]"

main_dir="$(git worktree list --porcelain | sed -n '1s/^worktree //p')"
[ -n "$main_dir" ] || die "not inside a git repository"
cd "$main_dir"

# Find the worktree by path or by branch.
wt_path=""
wt_branch=""
current_path=""
while IFS= read -r line; do
  case "$line" in
    "worktree "*) current_path="${line#worktree }" ;;
    "branch refs/heads/"*)
      branch="${line#branch refs/heads/}"
      if [ "$branch" = "$target" ] || [ "$current_path" = "$target" ] \
        || { [ -d "$target" ] && [ "$(cd "$target" && pwd -P)" = "$(cd "$current_path" 2>/dev/null && pwd -P)" ]; }; then
        wt_path="$current_path"
        wt_branch="$branch"
      fi
      ;;
  esac
done < <(git worktree list --porcelain)

[ -n "$wt_path" ] || die "no worktree found for '$target' (see: git worktree list)"
[ "$wt_path" != "$main_dir" ] || die "refusing to remove the main folder"
[ "$wt_branch" != "main" ] || die "refusing to close a worktree on main"
case "$(pwd -P)/" in "$(cd "$wt_path" && pwd -P)/"*) die "leave the worktree folder first" ;; esac

echo "Worktree: $wt_path"
echo "Branch:   $wt_branch"

git fetch origin --prune --quiet

if [ "$force" != "--force" ]; then
  [ -z "$(git -C "$wt_path" status --porcelain)" ] || die "the worktree has uncommitted or untracked changes"

  merged=""
  if command -v gh >/dev/null 2>&1; then
    state="$(gh pr view "$wt_branch" --json state --jq .state 2>/dev/null || true)"
    [ "$state" = "MERGED" ] && merged="pull request merged"
  fi
  if [ -z "$merged" ] && git merge-base --is-ancestor "$wt_branch" origin/main; then
    merged="branch tip is in origin/main"
  fi
  if [ -z "$merged" ]; then
    # Squash or rebase merge: merging the branch into origin/main again must change nothing.
    merged_tree="$(git merge-tree --write-tree origin/main "$wt_branch" 2>/dev/null | head -n 1 || true)"
    if [ -n "$merged_tree" ] && [ "$merged_tree" = "$(git rev-parse 'origin/main^{tree}')" ]; then
      merged="all of the branch's changes are already in origin/main"
    fi
  fi
  [ -n "$merged" ] || die "branch '$wt_branch' isn't merged into origin/main (use --force only if its work may be discarded)"
  echo "Merged:   $merged"
fi

git worktree remove ${force:+--force} "$wt_path"
[ ! -e "$wt_path" ] || rm -rf -- "$wt_path"
git worktree prune
git branch -D "$wt_branch" >/dev/null
echo "Removed the worktree folder and branch '$wt_branch'."

[ "$(git rev-parse --abbrev-ref HEAD)" = "main" ] || die "the main folder isn't on main; not fast-forwarding"
[ -z "$(git status --porcelain)" ] || die "the main folder has local changes; not fast-forwarding"
git merge --ff-only --quiet origin/main
echo "main is now at: $(git log -1 --oneline)"
