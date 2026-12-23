# ZAP

Графік відключень світла в Запоріжжі та області: застосунок для Android та iPhone з віджетами, сайт і API.
Live at **[zap.zgv2.dev](https://zap.zgv2.dev)**.

| Folder | What | Stack |
| --- | --- | --- |
| [`web/`](web) | Website, privacy policy, terms, support, and the JSON API the apps use | Vercel Functions (TypeScript), static HTML |
| [`android/`](android) | Android app with home-screen and lock-screen widgets | Kotlin, Jetpack Compose, Glance |
| [`ios/`](ios) | iPhone app with WidgetKit widgets | SwiftUI, WidgetKit, XcodeGen |

## Data

ZAP has no data of its own. The API collects the public schedules from the official posts on
[zoe.com.ua](https://www.zoe.com.ua/outage/) (which win) and the [svitlo.zp.ua](https://svitlo.zp.ua) spreadsheet
(which fills in missing days), plus zoe.com.ua's address → queue table. It fetches them at most once a minute
and keeps them in Vercel's Runtime Cache, so the source sites are not hit on every refresh of every phone.
See [zap.zgv2.dev/developers](https://zap.zgv2.dev/developers).

ZAP is an unofficial app and is not affiliated with JSC Zaporizhzhiaoblenergo.

## Website and API (`web/`)

Deploy on Vercel with **Root Directory** set to `web`; everything else comes from `web/vercel.json`.

```sh
cd web
npm install
npm test        # parsers against saved copies of the source pages
npm run check   # type-check API and site
```

| Endpoint | |
| --- | --- |
| `GET /api/v1/schedule[?queue=3.1]` | Yesterday, today and tomorrow: OFF intervals per queue. Fresh for 60 s. |
| `GET /api/v1/addresses` | Whole address table for on-device search. Fresh for 10 min. |
| `GET /api/v1/addresses?q=Соборний 100` | Up to 50 matches (used by the website). |
| `GET /api/android/latest.json`, `/api/android/zap-X.Y.Z.apk` | Android self-update, proxied to the R2 bucket. |
| `GET /download/android` | Redirects to the newest APK. |

## Android (`android/`)

Versions follow semver (`versionName`), with `versionCode` +1 per release. `scripts/publish.sh` builds the release APK
and uploads `zap-<version>.apk` and `latest.json` to the R2 bucket that the API proxies.

## iPhone (`ios/`)

Generate the Xcode project with `xcodegen` (see [`ios/README.md`](ios/README.md)).
