#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")/.."
unity_data="${UNITY_DATA:-$HOME/Unity/Hub/Editor/2022.3.62f1/Editor/Data}"
mkdir -p Builds/Tools
benchmark_hash="$(cat Assets/EscapeWay/Scripts/Domain/*.cs Tools/BotBenchmark.cs | sha256sum | cut -c1-16)"
benchmark_binary="Builds/Tools/BotBenchmark-$benchmark_hash.exe"
if [[ ! -f "$benchmark_binary" ]]; then
  benchmark_temporary="Builds/Tools/.benchmark-${benchmark_hash}-$$.exe"
  "$unity_data/MonoBleedingEdge/bin/mono" "$unity_data/MonoBleedingEdge/lib/mono/4.5/csc.exe" -nologo -langversion:9 -out:"$benchmark_temporary" Assets/EscapeWay/Scripts/Domain/*.cs Tools/BotBenchmark.cs
  mv -f "$benchmark_temporary" "$benchmark_binary"
fi
exec "$unity_data/MonoBleedingEdge/bin/mono" "$benchmark_binary" "${1:-40}" "${2:-Documentation/V04Implementation/BotBenchmark.json}" "${3:-baseline}" "${4:-100}" "${5:-0}" "${6:-}"
