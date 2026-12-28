# Світло ЗП for iOS

SwiftUI app plus a WidgetKit widget for the Zaporizhzhia planned outage schedule. It's a port of the Android app in `../svitlo-widget`.

- **Address → черга:** the zoe.com.ua "Дізнатися свою чергу" Apps Script table, downloaded each time the app opens, kept in memory and searched as you type. You can also pick the черга by hand.
- **Schedule:** the official posts on zoe.com.ua/outage, fetched directly by the phone (zoe.com.ua only answers Ukrainian connections, so there is no server in between).
- **No caching on the phone:** the schedule is never stored. The widget fetches fresh data on every timeline reload (iOS allows about every 30 minutes) and the app fetches on open, on pull-to-refresh and with "Оновити зараз". The App Group holds only the chosen address and черга.
- **Widget sizes:** small and medium on the Home Screen, plus rectangular, circular and inline on the Lock Screen. The countdown ticks live (`Text(timerInterval:)`), and the timeline has an entry for every half-hour so the headline and the "now" marker flip on time between fetches.

Only planned outages (ГПВ) are shown. Emergency outages are not.

## Layout

```
project.yml           XcodeGen spec (team ID, bundle ID and app group are set here)
App/                  SwiftUI app (address search, manual черга, schedule view)
Widget/               WidgetKit extension
Shared/               Code built into both targets: models, fetching, parsing, settings, bar views
ExportOptions.plist   For uploading to App Store Connect from the command line
```

## Build

Requirements: Xcode 15 or newer (iOS 17 SDK), and an Apple Developer Program membership for TestFlight.

```sh
brew install xcodegen
cd svitlo-ios
# 1. In project.yml, set DEVELOPMENT_TEAM to your Team ID (developer.apple.com → Account → Membership).
#    Change APP_BUNDLE_ID / APP_GROUP if dev.zgv2.svitlograph is already taken.
# 2. Generate and open the project:
xcodegen generate
open Svitlo.xcodeproj
```

Pick the **Svitlo** scheme and your iPhone, then press Run. Regenerate with `xcodegen generate` after adding or removing files. The generated `.xcodeproj`, `Info.plist` and entitlements files are build outputs.

## Signing

Signing is automatic. On the first build Xcode registers both bundle IDs (`dev.zgv2.svitlograph` and `dev.zgv2.svitlograph.widget`) and the App Group `group.dev.zgv2.svitlograph`. If Xcode reports an App Group error, open the target → Signing & Capabilities → App Groups and tick the group (or press the refresh button) for both targets. Then build again.

## TestFlight

1. In [App Store Connect](https://appstoreconnect.apple.com) → Apps → **+** → New App: platform iOS, name "Світлограф" (or any free name), primary language Ukrainian, bundle ID `dev.zgv2.svitlograph`, any SKU.
2. Archive and upload, either way:
   - **Xcode:** select "Any iOS Device (arm64)", then Product → Archive → Distribute App → App Store Connect → Upload.
   - **Command line:** put your Team ID in `ExportOptions.plist`, then:
     ```sh
     xcodebuild -project Svitlo.xcodeproj -scheme Svitlo -configuration Release \
       -destination 'generic/platform=iOS' -archivePath build/Svitlo.xcarchive \
       -allowProvisioningUpdates archive
     xcodebuild -exportArchive -archivePath build/Svitlo.xcarchive \
       -exportOptionsPlist ExportOptions.plist -exportPath build/export -allowProvisioningUpdates
     ```
     The upload uses the Apple ID signed in under Xcode → Settings → Accounts.
3. Wait for processing (usually 5 to 15 minutes), then in App Store Connect → TestFlight add yourself as an internal tester. Install it with the TestFlight app on the phone.
4. For each new upload, bump `CURRENT_PROJECT_VERSION` in `project.yml` and run `xcodegen generate` again.

`ITSAppUsesNonExemptEncryption` is already set to `false`, so there's no export-compliance question. Both targets include a privacy manifest that declares their UserDefaults use.

## Adding the widget

Long-press the Home Screen → Edit → Add Widget → "Світло ЗП". For the Lock Screen: long-press it → Customize → Lock Screen → tap the widget area. Open the app once first and choose your address, otherwise the widget asks for one.
