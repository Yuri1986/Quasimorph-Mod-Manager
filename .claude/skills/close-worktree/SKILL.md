---
name: close-worktree
description: After a branch's pull request is merged, remove its git worktree folder and local branch, and fast-forward the main folder to the newest pushed main. Use when the user says a PR is merged, or asks to close, finish or clean up a worktree.
---

# Close a worktree after its PR is merged

QMM is developed in git worktrees. The **main folder** (the first entry of `git worktree list`) always stays on `main` and is only ever fast-forwarded. Each feature branch
lives in its own worktree folder.

## Steps

1. **Identify the worktree.** Use the branch name or folder the user gives. Otherwise list them with
   `git worktree list` and ask which one, unless exactly one non-main worktree exists.
2. **Leave the worktree first.** A shell or session whose current folder is inside the worktree keeps it locked
   (on Windows the folder can't be deleted). If this session is inside it, exit it without removing it
   (`ExitWorktree` with action `keep`), then run everything from the main folder.
3. **Run the script from the main folder**, passing the branch name or the worktree path:
   - Windows / PowerShell: `pwsh -NoProfile -File .claude/skills/close-worktree/close-worktree.ps1 <branch-or-path>`
   - bash (Linux, macOS, Git Bash): `bash .claude/skills/close-worktree/close-worktree.sh <branch-or-path>`

   The script:
   - fetches `origin` with `--prune`;
   - **refuses** if the worktree has uncommitted or untracked changes;
   - **refuses** unless the branch is merged: its PR is `MERGED` (checked with `gh` when installed), or its tip is
     contained in `origin/main`, or (for squash and rebase merges) merging it into `origin/main` again would change nothing;
   - removes the worktree folder (including ignored `bin/`/`obj/` data), prunes worktree metadata, and deletes the local branch;
   - **refuses** to touch the main folder if it isn't on `main` or isn't clean, otherwise fast-forwards it
     (`git merge --ff-only origin/main`). It never rebases, resets or force-updates anything.
4. **Report** what was removed and the commit `main` is now at (`git log -1 --oneline`).

## When the script refuses

Don't work around a refusal with `--force`, `git reset` or deleting folders by hand. Tell the user why it
refused (uncommitted work, branch not merged, main folder dirty or on another branch) and ask what to do.
`-Force` / `--force` exists only for the case where the user explicitly confirms the branch's work can be discarded.

The remote branch is left alone (GitHub's "automatically delete head branches" setting handles it). Delete it only
if the user asks: `git push origin --delete <branch>`.
