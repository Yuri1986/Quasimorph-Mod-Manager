#!/usr/bin/env bash
# Guards the post-release checks that ask GitHub for updates without a token, as a user's copy does. GitHub allows 60
# such REST calls an hour per IP address, in a fixed window that resets all at once (X-RateLimit-Reset), and a hosted
# runner shares its address with other people's jobs, so the allowance can be used up before QMM asks. Then the check
# would fail on GitHub's limit, not on the release.
# Asks GitHub's /rate_limit (which costs no call) how many calls are left. With at least NEEDED left it runs the check;
# else it waits for the reset when that is at most MAX_WAIT seconds away, and otherwise skips the check with a warning.
# Writes run=true or run=false to $GITHUB_OUTPUT (stdout outside Actions). If GitHub can't be asked, it runs the check.
#
#   - id: limit
#     shell: bash
#     run: scripts/ci/github-rate-limit.sh
#   - if: steps.limit.outputs.run == 'true'
#
# The decision alone, for the tests: scripts/ci/github-rate-limit.sh decide <remaining> <reset epoch> <now epoch>
# prints "run", "wait <seconds>" or "skip".
set -euo pipefail

needed=10
max_wait=600

decide() {
  local remaining="$1" reset="$2" now="$3" wait
  if [ "$remaining" -ge "$needed" ]; then echo run; return; fi
  wait=$((reset - now + 5))
  if [ "$wait" -le 5 ]; then echo run; return; fi
  if [ "$wait" -le "$max_wait" ]; then echo "wait $wait"; else echo skip; fi
}

if [ "${1:-}" = decide ]; then
  decide "$2" "$3" "$4"
  exit 0
fi

output() { echo "run=$1" >> "${GITHUB_OUTPUT:-/dev/stdout}"; }

# Without a token on purpose: the anonymous allowance is the one QMM uses.
read_limit() { curl -fsS --max-time 20 https://api.github.com/rate_limit | jq -r '"\(.resources.core.remaining) \(.resources.core.reset)"'; }

if ! limit=$(read_limit); then
  echo "Could not read GitHub's rate limit; running the check."
  output true
  exit 0
fi
read -r remaining reset <<< "$limit"
echo "Anonymous GitHub API calls left: $remaining, reset at $(date -u -d "@$reset" +%H:%M:%S 2>/dev/null || echo "$reset") UTC"
decision=$(decide "$remaining" "$reset" "$(date +%s)")
case "$decision" in
  run) output true ;;
  wait*)
    seconds=${decision#wait }
    echo "Fewer than $needed calls left; waiting $seconds s for the reset."
    sleep "$seconds"
    output true
    ;;
  skip)
    echo "::warning::GitHub's anonymous rate limit is used up on this runner ($remaining calls left, reset in more than $((max_wait / 60)) minutes); skipping the update check. Re-run the job to check it."
    output false
    ;;
esac
