#!/usr/bin/env bash
# Installs the real products from their real releases, sees that they are listed and start, and removes them.
# The steps are the same on every system. A new kind of product gets a function here, and a line at the end.
#
#   install-real-products.sh <path to vapor>
#
# It runs on GitHub's machines. Everything goes into a folder of its own.
set -euo pipefail

vapor=$1
VAPOR_HOME=$(mktemp -d)
if [ "${RUNNER_OS:-}" = Windows ]; then VAPOR_HOME=$(cygpath -m "$VAPOR_HOME"); fi
export VAPOR_HOME

fail() {
  echo "::error::$1"
  exit 1
}

# Installs an app, and then: it is listed without a remark, its command starts, and a second install changes nothing.
app() {
  local name=$1
  echo "::group::$name"
  "$vapor" install "$name" || fail "$name was not installed"
  "$vapor" list --json > list.json
  jq -e --arg name "vaporsoft/$name" \
    '.results | any(.product == $name and .version != null and .note == null)' list.json || { cat list.json; fail "$name is not in the list as it should be"; }
  "$VAPOR_HOME/bin/$name" --help > help.txt || fail "the command $name does not start"
  test -s help.txt || fail "the command $name said nothing"
  "$vapor" install "$name" --json > again.json
  jq -e '.results[0].action == "unchanged"' again.json || { cat again.json; fail "a second install of $name was not left alone"; }
  echo "::endgroup::"
}

# On Linux the file is called vapor-<name>.desktop.
shortcut() {
  test -n "$(find "$VAPOR_HOME/shortcuts" -type f \( -name "$1.*" -o -name "vapor-$1.*" \))" || fail "there is no shortcut $1"
}

# Removes an app, and then: it isn't listed, and its command, shortcuts and files are gone.
gone() {
  local name=$1
  echo "::group::remove $name"
  "$vapor" remove "$name" || fail "$name was not removed"
  "$vapor" list --json > list.json
  jq -e --arg name "vaporsoft/$name" '.results | all(.product != $name)' list.json || { cat list.json; fail "$name is still in the list"; }
  if [ -e "$VAPOR_HOME/bin/$name" ] || [ -e "$VAPOR_HOME/bin/$name.exe" ]; then fail "the command $name is still there"; fi
  test ! -e "$VAPOR_HOME/apps/vaporsoft/$name" || fail "files of $name are left"
  test -z "$(find "$VAPOR_HOME/shortcuts" -type f \( -name "$name.*" -o -name "vapor-$name.*" \) 2>/dev/null)" || fail "the shortcut $name is still there"
  echo "::endgroup::"
}

cd "$(mktemp -d)"
app nfty
shortcut nfty
# crispr has only a file for Windows.
if [ "${RUNNER_OS:-}" = Windows ]; then app crispr; fi
"$vapor" list

# nfty keeps its settings. They stay after a removal, until --purge.
settings="$VAPOR_HOME/keep/vaporsoft/nfty/.nfty"
echo mine > "$settings/from-ci"
gone nfty
test "$(cat "$settings/from-ci")" = mine || fail "the settings of nfty are gone"
"$vapor" remove nfty --purge --yes || fail "the settings of nfty were not purged"
test ! -e "$VAPOR_HOME/keep/vaporsoft/nfty" || fail "the settings of nfty are still there"
if [ "${RUNNER_OS:-}" = Windows ]; then gone crispr; fi
