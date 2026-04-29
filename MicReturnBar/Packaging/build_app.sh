#!/usr/bin/env bash
set -euo pipefail

if [[ $# -lt 2 ]]; then
  echo "Usage: $0 /path/to/MicReturnBar.xcodeproj SchemeName"
  echo "Example: $0 ./MicReturnBar.xcodeproj MicReturnBar"
  exit 1
fi

PROJECT_PATH="$1"
SCHEME="$2"

ROOT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
BUILD_DIR="$ROOT_DIR/build"
ARCHIVE_DIR="$BUILD_DIR/Archive"
EXPORT_DIR="$BUILD_DIR/App"

mkdir -p "$ARCHIVE_DIR" "$EXPORT_DIR"

ARCHIVE_PATH="$ARCHIVE_DIR/${SCHEME}.xcarchive"

echo "[1/2] Archiving..."
xcodebuild \
  -project "$PROJECT_PATH" \
  -scheme "$SCHEME" \
  -configuration Release \
  -archivePath "$ARCHIVE_PATH" \
  clean archive \
  CODE_SIGNING_ALLOWED=YES

echo "[2/2] Exporting .app (unsigned by default)..."

if [[ -f "$ROOT_DIR/Packaging/ExportOptions.plist" ]]; then
  xcodebuild -exportArchive \
    -archivePath "$ARCHIVE_PATH" \
    -exportPath "$EXPORT_DIR" \
    -exportOptionsPlist "$ROOT_DIR/Packaging/ExportOptions.plist"
else
  APP_PATH="$ARCHIVE_PATH/Products/Applications/${SCHEME}.app"
  if [[ ! -d "$APP_PATH" ]]; then
    echo "Cannot find app at: $APP_PATH"
    exit 2
  fi
  cp -R "$APP_PATH" "$EXPORT_DIR/"
fi

echo "Done."
echo "App output: $EXPORT_DIR/${SCHEME}.app"

