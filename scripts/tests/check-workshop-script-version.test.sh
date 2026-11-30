#!/usr/bin/env bash
# Tests scripts/check-workshop-script-version.sh against a generated repository.
# Run: scripts/tests/check-workshop-script-version.test.sh
set -euo pipefail

script="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)/check-workshop-script-version.sh"
root="$(mktemp -d)"
trap 'rm -rf "$root"' EXIT
failures=0

cd "$root"
git init -q
git config user.email test@example.invalid
git config user.name test
git config commit.gpgsign false
mkdir -p src/QMM.App/Assets

# Commits the script's content and prints the commit.
commit() {
  if [ "$1" = "--delete" ]; then
    git rm -q src/QMM.App/Assets/workshop.js
  else
    printf '%b' "$1" > src/QMM.App/Assets/workshop.js
    git add -A
  fi
  git commit -q --allow-empty -m change
  git rev-parse HEAD
}

# expect <0|1> <description> <base> <head>
expect() {
  local status=0
  "$script" "$3" "$4" > /dev/null 2>&1 || status=$?
  if [ "$status" -ne "$1" ]; then
    echo "FAIL: $2 (exit $status, expected $1)"
    failures=$((failures + 1))
  else
    echo "ok: $2"
  fi
}

touch other.txt
git add other.txt
start="$(git commit -q -m start && git rev-parse HEAD)"
unversioned="$(commit 'run();\n')"
v1="$(commit '// qmm-workshop-script: 1\nrun();\n')"
v1edited="$(commit '// qmm-workshop-script: 1\nrunEdited();\n')"
v3="$(commit '//qmm-workshop-script:3\r\nrunEdited();\n')"
v2="$(commit '// qmm-workshop-script: 2\nrunAgain();\n')"
bom="$(commit '\xEF\xBB\xBF// qmm-workshop-script: 010\nrun();\n')"
echo x > other.txt
git commit -q -am other
untouched="$(git rev-parse HEAD)"
dropped="$(commit 'run();\n')"
deleted="$(commit --delete)"

expect 0 "an unchanged script passes" "$bom" "$untouched"
expect 0 "a new script with a version passes" "$start" "$v1"
expect 1 "a new script without a version fails" "$start" "$unversioned"
expect 0 "a version added to an unversioned script passes" "$unversioned" "$v1"
expect 1 "a change with the same version fails" "$v1" "$v1edited"
expect 0 "a change with a higher version passes" "$v1edited" "$v3"
expect 1 "a change with a lower version fails" "$v3" "$v2"
expect 0 "a byte order mark and leading zeros are read" "$v2" "$bom"
expect 1 "dropping the version line fails" "$untouched" "$dropped"
expect 1 "deleting the script fails" "$dropped" "$deleted"

if [ "$failures" -gt 0 ]; then
  echo "$failures check(s) failed"
  exit 1
fi
