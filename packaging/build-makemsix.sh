#!/usr/bin/env bash
# Builds makemsix (Microsoft's MSIX SDK, MIT licence) with packing support, so the
# MSIX for the Microsoft Store is made on Linux. Same script as Spuntly's own.
#
#   bash packaging/build-makemsix.sh <folder>   ->  <folder>/bin/makemsix, <folder>/lib/libmsix.so
#
# Needs: git, clang, make, python3 with venv, libicu-dev. Every download is pinned.
set -euo pipefail

SDK_REPO=https://github.com/microsoft/msix-packaging.git
SDK_COMMIT=25a65f5c1690930813bcc10cdf1d59fa865f2bb1
CMAKE_WHEEL='cmake==3.31.6 --hash=sha256:1c8b05df0602365da91ee6a3336fe57525b137706c4ab5675498f662ae1dbcec'

[ $# -eq 1 ] || { echo "uso: $0 <cartella>" >&2; exit 2; }
dest=$(mkdir -p "$1" && cd "$1" && pwd)
work=$(mktemp -d)
trap 'rm -rf "$work"' EXIT

python3 -m venv "$work/cmake"
printf '%s\n' "$CMAKE_WHEEL" > "$work/requisiti.txt"
"$work/cmake/bin/pip" install --quiet --no-deps --only-binary=:all: --require-hashes -r "$work/requisiti.txt"

git init --quiet "$work/sdk"
git -C "$work/sdk" fetch --quiet --depth 1 "$SDK_REPO" "$SDK_COMMIT"
git -C "$work/sdk" checkout --quiet FETCH_HEAD
[ "$(git -C "$work/sdk" rev-parse HEAD)" = "$SDK_COMMIT" ] || { echo "commit dell'SDK diverso da $SDK_COMMIT" >&2; exit 1; }

(cd "$work/sdk" && PATH="$work/cmake/bin:$PATH" bash ./makelinux.sh --pack --skip-samples --skip-tests)

mkdir -p "$dest/bin" "$dest/lib"
cp "$work/sdk/.vs/bin/makemsix" "$dest/bin/"
cp "$work/sdk/.vs/lib/libmsix.so" "$dest/lib/"
LD_LIBRARY_PATH="$dest/lib" "$dest/bin/makemsix" pack -? > /dev/null
echo "makemsix pronto in $dest/bin (MSIX SDK $SDK_COMMIT)"
