#!/usr/bin/env bash
set -euo pipefail
name=$1
shift
mkdir -p .ci
(
  set +e
  "$@" > ".ci/$name.log" 2>&1
  echo $? > ".ci/$name.rc"
) > /dev/null 2>&1 < /dev/null &
echo $! > ".ci/$name.pid"
