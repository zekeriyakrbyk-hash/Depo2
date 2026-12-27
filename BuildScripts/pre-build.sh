#!/usr/bin/env bash
set -euo pipefail

RVMRC="${HOME}/.rvmrc"
RVM_FLAG="rvm_silence_path_mismatch_check_flag=1"

touch "$RVMRC"

if ! grep -qxF "$RVM_FLAG" "$RVMRC"; then
  printf '%s\n' "$RVM_FLAG" >> "$RVMRC"
fi

echo "RVM PATH mismatch warning setting prepared in $RVMRC"
