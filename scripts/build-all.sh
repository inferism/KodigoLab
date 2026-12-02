#!/usr/bin/env bash
set -euo pipefail

ROOT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
cd "$ROOT_DIR"

export DOTNET_CLI_TELEMETRY_OPTOUT=1
export DOTNET_NOLOGO=1

if ! command -v dotnet >/dev/null 2>&1 || ! dotnet --list-sdks | grep -q '^9\.'; then
  echo "Installing .NET 9 SDK..."
  curl -sSL https://dot.net/v1/dotnet-install.sh -o /tmp/dotnet-install.sh
  bash /tmp/dotnet-install.sh --channel 9.0 --install-dir "$HOME/.dotnet"
  export DOTNET_ROOT="$HOME/.dotnet"
  export PATH="$HOME/.dotnet:$PATH"
fi

TMP_PUB="$ROOT_DIR/.tmp-vbnet-pub"
TARGET_DIR="$ROOT_DIR/hub/public/labs/vbnet-winforms"

rm -rf "$TMP_PUB" "$TARGET_DIR"
mkdir -p "$TARGET_DIR"

dotnet publish "$ROOT_DIR/labs/vbnet-winforms/KodigoLab.VbLab/KodigoLab.VbLab.csproj" -c Release -o "$TMP_PUB"
cp -R "$TMP_PUB/wwwroot/." "$TARGET_DIR/"
rm -rf "$TMP_PUB"

# Rewrite Blazor base href for subpath hosting under /labs/vbnet-winforms/ and remove stale pre-compressed copies
node -e '
const fs = require("fs");
const p = process.argv[1];
const html = fs.readFileSync(p, "utf8").replace("<base href=\"/\" />", "<base href=\"/labs/vbnet-winforms/\" />");
fs.writeFileSync(p, html, "utf8");
' "$TARGET_DIR/index.html"
rm -f "$TARGET_DIR/index.html.br" "$TARGET_DIR/index.html.gz"

npm --prefix "$ROOT_DIR/hub" ci
npm --prefix "$ROOT_DIR/hub" run build
