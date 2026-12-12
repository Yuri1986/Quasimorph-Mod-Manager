#!/usr/bin/env bash
# QMM's release versions (ADR 0013, docs/releasing.md). Three kinds of release, each a tag v<version>:
#   stable             vX.Y.Z           manual (Actions -> Release)
#   release candidate  vX.Y.Z-rc.N      manual (Actions -> Release)
#   developer build    vX.Y.Z-dev.N     automatic, by the nightly run when main changed and passed (nightly.yml), or
#                                       manual (Actions -> Release)
#
#   scripts/ci/versions.sh kind <version>
#       Prints stable, rc or dev; exits 1 for anything else (another suffix, not a version). A leading v is allowed.
#   <tags> | scripts/ci/versions.sh next-dev [<next version>]
#       Prints the version of the next developer build. X.Y.Z is the highest of: the newest stable release with the
#       patch number + 1; the newest release candidate or developer build above the newest stable release (so
#       developer builds never go down, even after release candidates were deleted); and <next version> (the manual
#       Nightly run's next_version input, X.Y.Z, used when it is above the newest stable release), so developer
#       builds carry the version the next release is meant to have. N is 1 + the highest N of the existing
#       vX.Y.Z-dev.N tags (the newest one is never pruned), else 1.
#   <tags> | scripts/ci/versions.sh next-release <X.Y.Z> <stable|rc|dev>
#       Prints the version a manual release (Actions -> Release) publishes: X.Y.Z itself for a stable release, else
#       X.Y.Z-rc.N or X.Y.Z-dev.N with N = 1 + the highest N of that kind for X.Y.Z, else 1 (Jerzy, 2026-12-12: only
#       X.Y.Z is typed, so nobody has to remember the next number). Exits 1 with a message when X.Y.Z isn't X.Y.Z, when
#       the stable release X.Y.Z already exists (it closes its release candidates and developer builds too), or when
#       X.Y.Z is below the newest stable release (whose release pruned the pre-releases below it, and which Velopack
#       would never update down from).
#   <tags> | scripts/ci/versions.sh prune <tag>
#       Prints the tags whose releases (and tags) go once <tag> is published: for a stable release every release
#       candidate and developer build below it; for a release candidate or developer build nothing, because the history
#       up to the stable release is kept (Jerzy, 2026-12-06). Tags of other forms are never printed.
#   <tags> | scripts/ci/versions.sh notes-base <tag>
#       Prints the tag the release notes of <tag> start from (Jerzy, 2026-12-11): the newest older release of the same
#       kind and the same X.Y.Z (rc.2 from rc.1, dev.6 from dev.5); else the newest stable release below X.Y.Z (the
#       first rc or dev build of 1.1.0 from 1.0.0, and 1.1.0 itself from 1.0.0); else nothing, meaning the notes cover
#       the project from its start.
#
# <tags>: one tag per line on stdin, in any order (for example from the GitHub API's matching-refs/tags/v).
set -euo pipefail

core_re='[0-9]+\.[0-9]+\.[0-9]+'

kind() {
  local v="${1#v}"
  if [[ "$v" =~ ^${core_re}$ ]]; then echo stable
  elif [[ "$v" =~ ^${core_re}-rc\.[0-9]+$ ]]; then echo rc
  elif [[ "$v" =~ ^${core_re}-dev\.[0-9]+$ ]]; then echo dev
  else return 1
  fi
}

core_of() { local v="${1#v}"; echo "${v%%-*}"; }

# Highest of the X.Y.Z arguments (empty arguments are skipped).
max_core() { printf '%s\n' "$@" | { grep -E "^${core_re}$" || true; } | sort -t. -k1,1n -k2,2n -k3,3n | tail -n 1; }

# 0 when X.Y.Z $1 is above X.Y.Z $2.
core_gt() { [ "$1" != "$2" ] && [ "$(max_core "$1" "$2")" = "$1" ]; }

next_dev() {
  local next="${1:-}" tags stable_max base rc_max candidates core n
  if [ -n "$next" ] && ! [[ "$next" =~ ^${core_re}$ ]]; then
    echo "next version '$next' isn't X.Y.Z" >&2
    return 1
  fi
  tags="$(cat)"
  stable_max="$(max_core 0.0.0 $(printf '%s\n' "$tags" | grep -E "^v${core_re}$" | sed 's/^v//' || true))"
  IFS=. read -r major minor patch <<< "$stable_max"
  base="$major.$minor.$((patch + 1))"
  candidates=("$base")
  rc_max="$(max_core $(printf '%s\n' "$tags" | grep -E "^v${core_re}-(rc|dev)\.[0-9]+$" | sed -E 's/^v([^-]+)-.*/\1/' || true))"
  if [ -n "$rc_max" ] && core_gt "$rc_max" "$stable_max"; then candidates+=("$rc_max"); fi
  if [ -n "$next" ] && core_gt "$next" "$stable_max"; then candidates+=("$next"); fi
  core="$(max_core "${candidates[@]}")"
  n="$(printf '%s\n' "$tags" | grep -E "^v${core//./\\.}-dev\.[0-9]+$" | sed -E 's/.*-dev\.//' | sort -n | tail -n 1 || true)"
  echo "$core-dev.$(( ${n:-0} + 1 ))"
}

next_release() {
  local core="${1#v}" want="$2" tags stable_max n
  if ! [[ "$core" =~ ^${core_re}$ ]]; then
    echo "'$1' isn't X.Y.Z (three numbers, no suffix: the kind adds -rc.N or -dev.N)" >&2
    return 1
  fi
  case "$want" in stable|rc|dev) ;; *) echo "kind '$want' isn't stable, rc or dev" >&2; return 1 ;; esac
  tags="$(cat)"
  if printf '%s\n' "$tags" | grep -qxF "v$core"; then
    echo "$core is already released as stable; its release candidates and developer builds are closed, so pick a higher X.Y.Z" >&2
    return 1
  fi
  stable_max="$(max_core $(printf '%s\n' "$tags" | grep -E "^v${core_re}$" | sed 's/^v//' || true))"
  if [ -n "$stable_max" ] && core_gt "$stable_max" "$core"; then
    echo "$core is below the newest stable release $stable_max; pick a higher X.Y.Z" >&2
    return 1
  fi
  if [ "$want" = stable ]; then echo "$core"; return 0; fi
  n="$(printf '%s\n' "$tags" | grep -E "^v${core//./\\.}-$want\.[0-9]+$" | sed -E 's/.*\.//' | sort -n | tail -n 1 || true)"
  echo "$core-$want.$(( ${n:-0} + 1 ))"
}

prune() {
  local tag="$1" new_kind new_core t k
  new_kind="$(kind "$tag")" || { echo "'$tag' isn't a stable, rc or dev tag" >&2; return 1; }
  new_core="$(core_of "$tag")"
  while read -r t; do
    [ -z "$t" ] || [ "$t" = "$tag" ] && continue
    [[ "$t" == v* ]] || continue
    k="$(kind "$t")" || continue
    case "$new_kind" in
      dev|rc) ;;
      stable)
        if [ "$k" != stable ] && ! core_gt "$(core_of "$t")" "$new_core"; then echo "$t"; fi ;;
    esac
  done
  return 0
}

notes_base() {
  local tag="$1" want core n t k best_n="" stable_max=""
  want="$(kind "$tag")" || { echo "'$tag' isn't a stable, rc or dev tag" >&2; return 1; }
  core="$(core_of "$tag")"
  n="${tag##*.}"
  while read -r t; do
    [[ "$t" == v* ]] || continue
    k="$(kind "$t")" || continue
    if [ "$want" != stable ] && [ "$k" = "$want" ] && [ "$(core_of "$t")" = "$core" ] && [ "${t##*.}" -lt "$n" ]; then
      if [ -z "$best_n" ] || [ "${t##*.}" -gt "$best_n" ]; then best_n="${t##*.}"; fi
    fi
    if [ "$k" = stable ] && core_gt "$core" "$(core_of "$t")"; then stable_max="$(max_core "$stable_max" "$(core_of "$t")")"; fi
  done
  if [ -n "$best_n" ]; then echo "v$core-$want.$best_n"
  elif [ -n "$stable_max" ]; then echo "v$stable_max"
  fi
  return 0
}

case "${1:-}" in
  kind) kind "${2:?version}" ;;
  next-dev) shift; next_dev "${1:-}" ;;
  next-release) next_release "${2:?X.Y.Z}" "${3:?kind}" ;;
  prune) prune "${2:?tag}" ;;
  notes-base) notes_base "${2:?tag}" ;;
  *) echo "usage: versions.sh kind <version> | next-dev [<next>] | next-release <X.Y.Z> <kind> | prune <tag> | notes-base <tag>" >&2; exit 2 ;;
esac
