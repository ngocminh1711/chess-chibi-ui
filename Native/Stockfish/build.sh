#!/usr/bin/env bash
set -euo pipefail
root=$(cd "$(dirname "$0")/../.." && pwd)
native="$root/Native/Stockfish"
variant=${STOCKFISH_VARIANT:-classic}
if [[ "$variant" == classic ]]; then
  src="$native/classic/src"
  bridge="$native/classic-bridge.cpp"
elif [[ "$variant" == full ]]; then
  src="$native/upstream/src"
  bridge="$native/bridge.cpp"
else
  echo "Use classic or full for STOCKFISH_VARIANT" >&2
  exit 1
fi
cd "$src"
sources=(benchmark.cpp bitboard.cpp evaluate.cpp misc.cpp movegen.cpp movepick.cpp position.cpp search.cpp thread.cpp timeman.cpp tt.cpp uci.cpp ucioption.cpp tune.cpp syzygy/tbprobe.cpp nnue/nnue_accumulator.cpp nnue/nnue_misc.cpp nnue/features/half_ka_v2_hm.cpp nnue/network.cpp engine.cpp score.cpp memory.cpp)
if [[ "$variant" == classic ]]; then
  sources=(benchmark.cpp bitbase.cpp bitboard.cpp endgame.cpp evaluate.cpp material.cpp misc.cpp movegen.cpp movepick.cpp pawns.cpp position.cpp psqt.cpp search.cpp thread.cpp timeman.cpp tt.cpp uci.cpp ucioption.cpp syzygy/tbprobe.cpp)
fi
flags=(-std=c++17 -O3 -fPIC -pthread -I. -fvisibility=hidden -shared -Wl,--no-undefined -s)
standard=-std=c++17
if [[ "$variant" == classic ]]; then
  standard=-std=c++14
  flags[0]="$standard"
  flags+=(-DCHIBI_EMBEDDED)
fi
case "${1:-linux}" in
  linux)
    compiler=${CXX:-c++}
    output="$root/Assets/Plugins/x86_64/libChibiStockfish.so"
    ;;
  android)
    : "${ANDROID_NDK_HOME:?Set ANDROID_NDK_HOME to the Unity Android NDK}"
    compiler="$ANDROID_NDK_HOME/toolchains/llvm/prebuilt/linux-x86_64/bin/aarch64-linux-android23-clang++"
    flags+=(-static-libstdc++ -Wl,-z,max-page-size=16384)
    output="$root/Assets/Plugins/Android/arm64-v8a/libChibiStockfish.so"
    ;;
  ios)
    if [[ $(uname -s) != Darwin ]]; then
      echo "iOS builds require macOS and Xcode" >&2
      exit 1
    fi
    sdk=$(xcrun --sdk iphoneos --show-sdk-path)
    compiler=$(xcrun --sdk iphoneos --find clang++)
    output="$root/Assets/Plugins/iOS/libChibiStockfish.a"
    objects=$(mktemp -d)
    trap 'rm -rf "$objects"' EXIT
    for source in "${sources[@]}" "$bridge"; do
      object="$objects/$(echo "$source" | tr '/.' '__').o"
      extra=()
      if [[ "$variant" == classic ]]; then extra+=(-DCHIBI_EMBEDDED); fi
      "$compiler" "$standard" "${extra[@]}" -O3 -arch arm64 -isysroot "$sdk" -miphoneos-version-min=13.0 -I. -c "$source" -o "$object"
    done
    xcrun libtool -static -o "$output" "$objects"/*.o
    cp "$native/ios-plugin.meta" "$output.meta"
    exit 0
    ;;
  *) echo "Use linux, android or ios" >&2; exit 1 ;;
esac
output=${STOCKFISH_OUTPUT:-$output}
mkdir -p "$(dirname "$output")"
"$compiler" "${flags[@]}" "${sources[@]}" "$bridge" -o "$output"
