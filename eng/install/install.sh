#!/bin/sh
# Installs vapor, or brings it up to date. It downloads one file from vapor's release, checks it
# against the SHA-256 below, and runs `vapor setup`. The README says how to start it.
set -eu

fail() {
  echo "vapor was not installed: $1" >&2
  exit 1
}

# Everything is in a function, so that a script that arrives only in part does nothing.
main() {
  version='@VERSION@'
  case "$(uname -s)-$(uname -m)" in
    Linux-x86_64) platform=linux-x64 sha256='@SHA256_LINUX_X64@' ;;
    Linux-aarch64 | Linux-arm64) platform=linux-arm64 sha256='@SHA256_LINUX_ARM64@' ;;
    Darwin-x86_64) platform=osx-x64 sha256='@SHA256_OSX_X64@' ;;
    Darwin-arm64) platform=osx-arm64 sha256='@SHA256_OSX_ARM64@' ;;
    *) fail "there is no build for $(uname -s) on $(uname -m)." ;;
  esac
  name="vapor-$version-$platform"
  from="${VAPOR_DOWNLOADS:-https://github.com/corderro-artz/vapor/releases/download/v$version}"
  temp=$(mktemp -d)
  trap 'rm -rf "$temp"' EXIT
  curl -fsSL -o "$temp/$name.tar.gz" "$from/$name.tar.gz" || fail "the download did not work."
  if command -v sha256sum >/dev/null; then
    got=$(sha256sum "$temp/$name.tar.gz")
  else
    got=$(shasum -a 256 "$temp/$name.tar.gz")
  fi
  [ "${got%% *}" = "$sha256" ] || fail "the download is not the file of this release."
  tar -xzf "$temp/$name.tar.gz" -C "$temp"
  "$temp/$name/vapor" setup --sha256 "$sha256"
}

main
