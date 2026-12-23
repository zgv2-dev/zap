#!/usr/bin/env bash
# Build the release APK and publish it as a Svitlograph self-update to the Cloudflare R2 bucket "zap-updates".
# The app and the website download it through https://svitlograph.zgv2.dev/api/android/, which proxies the bucket.
# Bump versionName (semver) and versionCode (+1) in app/build.gradle.kts first.
# Usage: scripts/publish.sh ["short Ukrainian changelog"]
set -euo pipefail
cd "$(dirname "$0")/.."
ROOT="$(cd .. && pwd)"
BUCKET=zap-updates
NOTES="${1:-Нова версія Світлографа}"

export JAVA_HOME="${JAVA_HOME:-$(/usr/libexec/java_home -v 21)}"
./gradlew --quiet assembleRelease

CODE=$(grep -E '^\s*versionCode = ' app/build.gradle.kts | grep -oE '[0-9]+')
NAME=$(grep -E '^\s*versionName = ' app/build.gradle.kts | grep -oE '"[^"]+"' | tr -d '"')
APK="$ROOT/release/zap.apk"            # copied there by the assembleRelease hook
VERSIONED="svitlograph-$NAME.apk"    # semver, e.g. svitlograph-1.0.0.apk
cp "$APK" "$ROOT/release/$VERSIONED"
SHA=$(shasum -a 256 "$APK" | cut -d' ' -f1)

MANIFEST="$ROOT/release/latest.json"
python3 -c 'import json,sys; print(json.dumps({"versionCode": int(sys.argv[1]), "versionName": sys.argv[2], "apk": sys.argv[3], "sha256": sys.argv[4], "notes": sys.argv[5]}, ensure_ascii=False))' \
  "$CODE" "$NAME" "$VERSIONED" "$SHA" "$NOTES" > "$MANIFEST"

export WRANGLER_HIDE_BANNER=true
# The Cloudflare account that owns the bucket (not the other one wrangler may also see):
# CLOUDFLARE_ACCOUNT_ID from the environment or from scripts/publish.env (not committed).
[ -f scripts/publish.env ] && source scripts/publish.env
: "${CLOUDFLARE_ACCOUNT_ID:?Set CLOUDFLARE_ACCOUNT_ID or create scripts/publish.env}"
export CLOUDFLARE_ACCOUNT_ID
# APK first, so latest.json never points at a missing file.
npx --yes wrangler r2 object put "$BUCKET/$VERSIONED" --file "$APK" --remote \
  --content-type application/vnd.android.package-archive
npx --yes wrangler r2 object put "$BUCKET/latest.json" --file "$MANIFEST" --remote \
  --content-type application/json --cache-control no-cache

echo "Published $NAME ($CODE): $VERSIONED sha256=$SHA"
