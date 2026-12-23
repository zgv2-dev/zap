# Світлограф (Svitlograph)

Графік відключень світла в Запоріжжі та області: застосунок для Android та iPhone з віджетами, сайт і API.
Formerly ZAP. Live at **[svitlograph.zgv2.dev](https://svitlograph.zgv2.dev)**.

| Folder | What | Stack |
| --- | --- | --- |
| [`web/`](web) | Website, privacy policy, terms, support, and the JSON API the apps use | Vercel Functions (TypeScript), static HTML |
| [`android/`](android) | Android app with home-screen and lock-screen widgets | Kotlin, Jetpack Compose, Glance |
| [`ios/`](ios) | iPhone app with WidgetKit widgets | SwiftUI, WidgetKit, XcodeGen |

## Data

Svitlograph has no data of its own. The API reads the official schedule posts on
[zoe.com.ua](https://www.zoe.com.ua/outage/) and zoe.com.ua's address → queue table. It fetches them at most once a minute
and keeps them in Vercel's Runtime Cache, so the source sites are not hit on every refresh of every phone.
See [svitlograph.zgv2.dev/developers](https://svitlograph.zgv2.dev/developers).

Svitlograph is an unofficial app and is not affiliated with JSC Zaporizhzhiaoblenergo.

## Website and API (`web/`)

Deploy on Vercel with **Root Directory** set to `web`; everything else comes from `web/vercel.json`.

```sh
cd web
npm install
npm test        # parsers against saved copies of the zoe.com.ua pages
npm run check   # type-check API and site
```

| Endpoint | |
| --- | --- |
| `GET /api/v1/schedule[?queue=3.1]` | Yesterday, today and tomorrow: OFF intervals per queue. Fresh for 60 s. |
| `GET /api/v1/addresses` | Whole address table for on-device search. Fresh for 10 min. |
| `GET /api/v1/addresses?q=Соборний 100` | Up to 50 matches (used by the website). |
| `GET /api/android/latest.json`, `/api/android/svitlograph-X.Y.Z.apk` | Android self-update, proxied to the R2 bucket. |
| `GET /download/android` | Redirects to the newest APK. |

## Android (`android/`)

Versions follow semver (`versionName`), with `versionCode` +1 per release. `scripts/publish.sh` builds the release APK
and uploads `svitlograph-<version>.apk` and `latest.json` to the R2 bucket that the API proxies.

## iPhone (`ios/`)

Generate the Xcode project with `xcodegen` (see [`ios/README.md`](ios/README.md)).
