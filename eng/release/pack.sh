#!/usr/bin/env bash
# Makes the download of one system: vapor-<version>-<platform>.zip on Windows and .tar.gz elsewhere,
# with one folder of the same name inside.
# Usage, from the root of the repository: pack.sh <folder with the native files> <platform> <output folder>
set -euo pipefail
native=$1 platform=$2 out=$3
version=$(sed -n 's:.*<Version>\(.*\)</Version>.*:\1:p' Directory.Build.props)
name="vapor-$version-$platform"

mkdir -p "$out/$name"
cp LICENSE "$out/$name/"
if [[ $platform == win-* ]]; then
  cp "$native/vapor.exe" "$native/vapor-launcher.exe" "$out/$name/"
  (cd "$out" && 7z a -bso0 -bsp0 -tzip "$name.zip" "$name")
else
  cp "$native/vapor" "$out/$name/"
  tar -czf "$out/$name.tar.gz" -C "$out" "$name"
fi
rm -r "${out:?}/$name"
