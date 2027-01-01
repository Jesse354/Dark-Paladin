#!/usr/bin/env bash
# Measure a build folder against the jam size limits. See measure_build.py.
set -euo pipefail
DIR="$(cd "$(dirname "$0")" && pwd)"
exec python3 "$DIR/measure_build.py" "$@"
