#!/usr/bin/env bash
set -euo pipefail
if [[ $# -eq 0 ]]; then set -- play; fi
exec "$(dirname -- "${BASH_SOURCE[0]}")/GAME DEVELOPERS/EscapeWay/Tools/unity.sh" "$@"
