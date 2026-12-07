#!/usr/bin/env bash
set -euo pipefail

APP_NAME="Garuda Kapak - Legenda Nusantara"
INSTALL_DIR="$HOME/.local/share/garuda-kapak"
BIN_DIR="$HOME/.local/bin"
DESKTOP_DIR="$HOME/.local/share/applications"
SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"

echo "====================================================="
echo "  GARUDA KAPAK: LEGENDA NUSANTARA — Linux Installer"
echo "  Syubadubin Studios | Ariana Mischa Fadhila"
echo "====================================================="

mkdir -p "$INSTALL_DIR" "$BIN_DIR" "$DESKTOP_DIR"
cp -a "$SCRIPT_DIR/app/." "$INSTALL_DIR/"
chmod +x "$INSTALL_DIR/GarudaKapak.Desktop"

cat > "$BIN_DIR/garuda-kapak" <<EOF
#!/usr/bin/env bash
cd "$INSTALL_DIR"
exec "$INSTALL_DIR/GarudaKapak.Desktop" "\$@"
EOF
chmod +x "$BIN_DIR/garuda-kapak"

cat > "$DESKTOP_DIR/garuda-kapak.desktop" <<EOF
[Desktop Entry]
Type=Application
Name=$APP_NAME
Comment=Nusantara 2.5D Beat 'em Up by Ariana Mischa Fadhila (Syubadubin Studios)
Exec=$BIN_DIR/garuda-kapak
Path=$INSTALL_DIR
Icon=$INSTALL_DIR/Assets/Backdrops/hero_wiro.png
Categories=Game;ActionGame;
Terminal=false
EOF

echo "Installed cleanly to $INSTALL_DIR!"
echo "Launch via your Application Menu or run: garuda-kapak"
