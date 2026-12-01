#!/usr/bin/env bash
set -uo pipefail
name=$1
tail -s 0.05 --pid="$(cat ".ci/$name.pid")" -f /dev/null
cat ".ci/$name.log"
exit "$(cat ".ci/$name.rc")"
