# Світлограф (Svitlograph) — power outage schedule widget (Zaporizhzhia)

Android app + resizable home-screen widget (Jetpack Glance) that shows the planned outage
schedule of АТ «Запоріжжяобленерго» for your queue (1.1–6.2): current state, countdown to the
next change, and 24-hour bars for today and tomorrow. Designed to look native in Niagara Launcher
(background opacity is adjustable down to 0%).

Package: `ua.zp.svitlo.widget` · minSdk 26 · targetSdk 35.

## Data

There is no official API, and zoe.com.ua only answers Ukrainian connections, so the phone fetches
everything itself:

- **Schedule:** the official posts on <https://www.zoe.com.ua/outage/>, parsed from HTML (`<article>`
  title gives the date, lines like `3.1: 00:00–05:00, 09:00–14:00` give OFF intervals in 30-minute steps).
- **Address → queue:** the Apps Script behind zoe.com.ua's "Дізнатися свою чергу" form; one call returns
  the whole table (~13k rows), searched on the device.
- **Self-updates:** `https://svitlograph.zgv2.dev/api/android/latest.json` and `svitlograph-X.Y.Z.apk`,
  which the website proxies from the R2 bucket that `scripts/publish.sh` uploads to.

## Build

Requirements: JDK 21 (builds with toolchain target 17), Android SDK with `platforms;android-35`
and `build-tools;35.0.0`.

```bash
brew install --cask android-commandlinetools
export JAVA_HOME=$(/usr/libexec/java_home -v 21)
SDK=/opt/homebrew/share/android-commandlinetools
yes | sdkmanager --sdk_root=$SDK --licenses
sdkmanager --sdk_root=$SDK "platforms;android-35" "build-tools;35.0.0" "platform-tools"
echo "sdk.dir=$SDK" > local.properties
./gradlew assembleRelease
```

Output: `app/build/outputs/apk/release/app-release.apk`. The release build is minified (R8) and
signed with the local debug key, so it is installable but meant for sideloading only.

## Sideload

- **USB:** enable Developer options → USB debugging on the phone, then
  `$SDK/platform-tools/adb install -r app/build/outputs/apk/release/app-release.apk`.
- **Without a cable:** copy the APK to the phone (Drive, Telegram, etc.), open it, and allow
  "Install unknown apps" for that app when asked.

Because it is debug-signed, an APK built on another machine has a different signature: uninstall
the old one before installing.

## Use

1. Open the app, type the address (e.g. `Соборний 1`) and tap "Знайти мою чергу", or pick the
   queue manually.
2. Add the widget: the "Додати віджет на головний екран" button, or the launcher's widget picker
   ("Графік світла"). Resize freely: small sizes show only the status line; taller sizes add the
   today/tomorrow bars and the list of OFF intervals.
3. Tap the widget to open the app.
