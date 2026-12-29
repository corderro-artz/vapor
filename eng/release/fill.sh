#!/usr/bin/env bash
# Writes SHA256SUMS and the two install scripts into a folder of downloads, with the version and the hashes.
# Usage, from the root of the repository: fill.sh <folder with the downloads>
set -euo pipefail
out=$1
version=$(sed -n 's:.*<Version>\(.*\)</Version>.*:\1:p' Directory.Build.props)
if command -v sha256sum >/dev/null; then sums=(sha256sum); else sums=(shasum -a 256); fi
# Git Bash marks binary files with a star, which the list has no use for.
(cd "$out" && "${sums[@]}" vapor-"$version"-* | sed 's/ \*/  /' > SHA256SUMS)

replace=(-e "s/@VERSION@/$version/g")
while read -r hash file; do
  platform=${file#vapor-"$version"-}
  platform=${platform%.zip}
  platform=${platform%.tar.gz}
  replace+=(-e "s/@SHA256_$(echo "$platform" | tr 'a-z-' 'A-Z_')@/$hash/g")
done < "$out/SHA256SUMS"
for script in install.ps1 install.sh; do
  sed "${replace[@]}" "eng/install/$script" > "$out/$script"
done
