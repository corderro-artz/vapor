#!/usr/bin/env bash
# Makes a certificate for https://127.0.0.1 and lets this machine trust it, for the tests that download.
# Only for GitHub's machines, which are thrown away afterwards. It changes what the whole machine trusts.
set -euo pipefail

if [ "${GITHUB_ACTIONS:-}" != true ]; then
  echo "This only runs on GitHub's machines." >&2
  exit 1
fi

cd "$RUNNER_TEMP"
# Without this, Git Bash on Windows takes the subject for a path.
export MSYS_NO_PATHCONV=1
openssl req -x509 -newkey rsa:2048 -nodes -days 7 -subj "/CN=vapor tests" \
  -addext "subjectAltName=IP:127.0.0.1" -addext "extendedKeyUsage=serverAuth" \
  -keyout vapor-tests.key -out vapor-tests.crt 2> openssl.log || { cat openssl.log >&2; exit 1; }
openssl pkcs12 -export -inkey vapor-tests.key -in vapor-tests.crt -passout pass:vapor -out vapor-tests.pfx

folder=$PWD
case "$RUNNER_OS" in
  Windows)
    folder=$(cygpath -m "$PWD")
    certutil -addstore -f Root vapor-tests.crt
    ;;
  Linux)
    sudo cp vapor-tests.crt /usr/local/share/ca-certificates/vapor-tests.crt
    sudo update-ca-certificates
    # vapor's address rule allows no port, so the server has to have 443.
    sudo sysctl net.ipv4.ip_unprivileged_port_start=443
    ;;
  macOS)
    sudo security add-trusted-cert -d -r trustRoot -k /Library/Keychains/System.keychain vapor-tests.crt
    ;;
esac
echo "VAPOR_TEST_CERTIFICATE=$folder/vapor-tests.pfx" >> "$GITHUB_ENV"
