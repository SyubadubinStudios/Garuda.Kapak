#!/usr/bin/env bash
set -euo pipefail
SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
APP_SRC="$SCRIPT_DIR/Garuda Kapak.app"
APP_DST="/Applications/Garuda Kapak.app"

echo "====================================================="
echo "  GARUDA KAPAK: LEGENDA NUSANTARA — macOS Installer"
echo "  Syubadubin Studios | Ariana Mischa Fadhila"
echo "====================================================="

rm -rf "$APP_DST"
cp -R "$APP_SRC" "$APP_DST"
chmod +x "$APP_DST/Contents/MacOS/GarudaKapak.Desktop"
xattr -dr com.apple.quarantine "$APP_DST" 2>/dev/null || true

echo "Installed to $APP_DST! Opening Garuda Kapak..."
open "$APP_DST"
