# Світлограф (Svitlograph)

Графік відключень світла в Запоріжжі та області: застосунок для Android та iPhone з віджетами, і його сайт.
Formerly ZAP. Live at **[svitlograph.zgv2.dev](https://svitlograph.zgv2.dev)**.

| Folder | What | Stack |
| --- | --- | --- |
| [`web/`](web) | Website, privacy policy, terms, support, Android update downloads | Static HTML, Vercel Functions (TypeScript) |
| [`android/`](android) | Android app with home-screen and lock-screen widgets | Kotlin, Jetpack Compose, Glance |
| [`ios/`](ios) | iPhone app with WidgetKit widgets | SwiftUI, WidgetKit, XcodeGen |

## Data

There is no server-side data. zoe.com.ua only answers connections from Ukraine, so both apps fetch the
official schedule posts on [zoe.com.ua](https://www.zoe.com.ua/outage/) and its address → queue table
themselves, at their own intervals.

Svitlograph is an unofficial app and is not affiliated with JSC Zaporizhzhiaoblenergo.

## Website (`web/`)

Static pages (home, privacy policy, terms, support) on Vercel with **Root Directory** set to `web`.
The only functions serve Android self-updates:

| Path | |
| --- | --- |
| `/api/android/zeus.json` (app ID `dev.zgv2.zeus`), `/api/android/svitlograph-X.Y.Z.apk` | Proxied to the R2 bucket |
| `/download/android` | Redirects to the newest APK |

## Android (`android/`)

Versions follow semver (`versionName`), with `versionCode` +1 per release. `scripts/publish.sh` builds the release APK
and uploads `svitlograph-<version>.apk` and `latest.json` to the R2 bucket that the website proxies.

## iPhone (`ios/`)

Generate the Xcode project with `xcodegen` (see [`ios/README.md`](ios/README.md)).
