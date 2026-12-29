#!/usr/bin/env bash
# The one-line install as people run it, with the downloads served by this machine. Only for GitHub's
# machines, which are thrown away afterwards: it installs vapor and changes the PATH.
# Usage: try-install.sh <folder with the downloads and the filled-in scripts>
set -euo pipefail
if [ "${GITHUB_ACTIONS:-}" != true ]; then echo "This only runs on GitHub's machines." >&2; exit 1; fi

python3 -m http.server 8123 --bind 127.0.0.1 --directory "$1" > /dev/null 2>&1 &
server=$!
trap 'kill "$server"' EXIT
export VAPOR_DOWNLOADS=http://127.0.0.1:8123
export SHELL=/bin/bash
# A PATH without the command folder, as on a computer that never had one.
bin=$HOME/.local/bin
PATH=$(echo "$PATH" | tr : '\n' | grep -vx "$bin" | paste -sd: -)
export PATH

curl --retry 5 --retry-connrefused -fsSL "$VAPOR_DOWNLOADS/install.sh" | sh
"$bin/vaporsoft" --version
"$bin/vaporsoft" setup --check

# A new terminal finds the command.
if [ "$(uname -s)" = Darwin ]; then startup=$HOME/.bash_profile terminal=-lc; else startup=$HOME/.bashrc terminal=-ic; fi
grep '# added by vapor' "$startup"
test "$(bash "$terminal" 'command -v vaporsoft')" = "$bin/vaporsoft"

"$bin/vaporsoft" remove vapor --offline
if grep '# added by vapor' "$startup"; then echo "::error::The PATH line is still there"; exit 1; fi
if [ -e "$bin/vapor" ] || [ -e "$bin/vaporsoft" ]; then echo "::error::A command is still there"; exit 1; fi
