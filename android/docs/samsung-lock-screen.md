> **Now Bar dropped in Svitlograph 3.5.** The "Світло зараз" notification, its channels and the settings
> checklist were removed; the round lock-screen ring widget and the home widget stay.
> Why: on the owner's retail S25 Ultra (One UI 9), the "Live notifications for all apps" toggle is not in
> Developer options. Samsung's Settings code still holds it (key `notification_nowbar_test`, title
> "Live notifications for all apps", writes secure `enable_notification_nowbar_test`), but it sits in
> `SecDevelopmentSettingsDashboardFragment` (`sec_development_settings.xml`, category
> `com.android.settings.category.ia.sec_development`), a separate Samsung screen that the normal Developer
> options page does not show on this build. Only its controllers' enable/disable hooks run from the normal
> page. So on retail phones the flag can only be set over adb
> (`adb shell settings put secure enable_notification_nowbar_test 1`), and apps on Samsung's own allowlist
> get the Now Bar without it. Not worth asking users to use adb, so the widget alone covers the lock screen.

# Svitlograph on the Samsung lock screen

How Svitlograph gets onto the lock screen of a Galaxy S25 Ultra (SM-S938B) running One UI 9.0 / Android 17 (SDK 37), as of December 2026. Everything here was tested on that phone over USB with a throwaway test app (`dev.zgv2.zap.spike`, since removed). The behaviour was then read from Samsung's own code: SystemUI and the AOD service, decompiled with jadx.

Svitlograph 3.1 ships the results:
- the "Світло зараз" notification (`live/LiveStatus.kt`, `live/LiveChecks.kt`, `ui/NowBarRow.kt`)
- the round lock-screen widget (`widget/LockWidget.kt`, `widget/LockRing.kt`, `res/xml/lock_widget_info.xml`)

---

## 1. Now Bar (the pill at the bottom of the lock screen)

### What makes a notification appear there

1. **An Android 16 "Live Update" (promoted ongoing notification).** It has to meet all of these:
   - Manifest permission `android.permission.POST_PROMOTED_NOTIFICATIONS` (not a runtime permission).
   - Extra `android.requestPromotedOngoing = true` (`Notification.EXTRA_REQUEST_PROMOTED_ONGOING`). That constant is public only from API 36.1, so Svitlograph sets the raw extra and still builds with SDK 35.
   - `setOngoing(true)` and a content title.
   - No custom `RemoteViews` content view, no `setColorized(true)`, not a group summary, and the channel must not be `IMPORTANCE_MIN`.
   - On the phone, `NotificationManager.canPostPromotedNotifications()` was `true`, and the posted notification had `FLAG_PROMOTED_ONGOING`.
2. **Samsung's gate for third-party apps.** The secure setting `enable_notification_nowbar_test` must be `1`. It is the developer option "Live notifications for all apps". With it at `0`, the notification shows as promoted, but SystemUI keeps `isPromotedState=false` and the Now Bar ignores it. With it at `1`, the status-bar chip and the Now Bar appear. It was switched on over USB on the owner's phone and left on. Samsung's own apps and an allowlist don't need it.
3. **Content visible on the lock screen.** If the user set "Hide content" for the lock screen phone-wide (`lock_screen_allow_private_notifications = 0`), One UI redacts every notification, and the Now Bar shows only the app name.
   - The rule is in `NotificationLockscreenUserManagerImpl.getRedactionType()`. It ignores `VISIBILITY_PUBLIC` because of the rune `NOTI_LOCKSCREEN_ALWAYS_HIDE_SENSITIVE`.
   - The fix is One UI's **per-app** setting, not the category: Settings → Notifications → App notifications → Svitlograph → the lock-screen menu "Default (Hide when locked) / **Show always** / Hide when locked" → Show always. It's stored as `appLockScreenVisibility=1` in the package's notification preferences (`dumpsys notification` → `AppSettings: dev.zgv2.zap … appLockScreenVisibility=1`). The channel itself stays at `mLockscreenVisibility=-1000`.
   - The category's own "Lock screen" menu offers only "Hide content / Don't show notifications" while the phone-wide setting hides content. A channel can only restrict further, so it's the wrong place.
   - An app can't set any of this itself. `NotificationChannel.setLockscreenVisibility(PUBLIC)` is ignored, and the per-app value isn't readable by the app. Svitlograph's checklist shows "?" for this item while content is hidden phone-wide, and its button opens Svitlograph's app notification page.

Svitlograph's settings show a checklist of all of this, each item with a button to the right settings page:
- notifications allowed
- Live Updates allowed
- content shown on the lock screen
- (Samsung only) "Now Bar для всіх застосунків"

### What the pill shows (Samsung's fixed layout)

- **Layout:** round icon on the left, then two left-aligned lines. Line 1 is the title, line 2 is the text (`android.ongoingActivityNoti.nowbarPrimaryInfo` / `nowbarSecondaryInfo`, or the title/text).
- **Icon:** the app's launcher icon. With extra `android.showSmallIcon = true` it uses the notification's small icon instead (`nowbar_key_only_small_icon`). That's how Svitlograph shows a light bulb: filled when power is on, outline when off, lower half filled for "можливе". The size of the glyph inside its drawable sets how big it looks.
- **Circle colour:** `android.ongoingActivityNoti.chipBgColor`. The same value also colours the status-bar chip.
  - Bright lock screen: drawn as given. A transparent value (`0x00FFFFFF`) leaves only the bulb. Svitlograph 3.1 uses that.
  - AOD: `NowBarOngoingCardView.l0()` → `m05.q(color)` forces brightness to 0.6 and opacity to 0.6. Transparent or black therefore comes out grey, and red comes out dim red. The circle can't be removed on AOD.
- **Live countdown:** possible through `chronometerRemoteView` + `nowbarChronometerPosition`, but it replaces the text: the pill shows only "1:23:37". A countdown next to the status isn't possible.
- **Status-bar chip** (top left, phone unlocked): `chipExpandedText` (e.g. "Немає · 5.1"), `chipIcon`, `chipBgColor`.
  - Good Lock's QuickStar can hide it with `quickstar_indicator_hide_ongoing_chip = 1`, which was set on the owner's phone.

### What didn't work

- **Samsung extras alone** (`android.ongoingActivityNoti.*` plus manifest meta-data `com.samsung.android.support.ongoing_activity`, no Live Update): never promoted.
- **`setExtras()` instead of `addExtras()`:** it wipes `requestPromotedOngoing`, so the notification isn't promoted.
- **Centring the text or dropping the icon:** not possible.
- **`nowbarRemoteView` (full custom layout, "use full custom view" in `OngoingActivityLayoutCreatorImpl`):** Samsung draws its standard text plus a black icon circle, and our layout lands on top of it. Overlapping and unusable, in style 1 and 2.
- **`nowbarIcon` / `chipIcon` to swap the round icon:** ignored by the pill. Only `showSmallIcon` + the small icon works.
- **`android.ongoingActivityNoti.automation = true`:** sets the circle colour to 0 (no circle, also on AOD), but it's Gemini's automation path and swaps in the Gemini icon.
- **Swapping the colour on screen off / AOD:** pointless, because AOD forces 60% brightness whatever the colour.

### Keys read by SystemUI (`OngoingActivityData`)

All prefixed `android.ongoingActivityNoti.`:
- style, primaryInfo, secondaryInfo, secondaryInfoIcon
- chipIcon, chipBgColor, chipExpandedText, chipExpandedView
- nowbarPrimaryInfo, nowbarSecondaryInfo, nowbarIcon, nowbarIconType
- nowbarRemoteView, nowbarExpandRemoteView, nowbarChronometerPosition, nowbarCallChronometerWithText, nowbarExtraData
- chronometerRemoteView, chronometerRemoteViewTag, chronometerRemoteViewPosition
- progress, progressMax, progressSegments (+ .segmentStart, .segmentColor, .progressColor, .icon), progressIndeterminate
- actionType, actionPrimarySet, actionBgColor
- firstIcon, secondIcon, description
- aodRemoteAppIcon, aodRemoteAppName, aodRemoteAppPendingIntent (for notifications relayed from another device, not for styling)
- nowBarHasFullscreenCard, automation, automationPackage

Classes:
- `com.android.systemui.statusbar.phone.ongoingactivity.{OngoingActivityData, OngoingActivityDataHelper, OngoingActivityLayoutCreatorImpl}`
- `NotificationLockscreenUserManagerImpl`
- `SensitiveContentCoordinatorImpl`
- AOD service: `com.samsung.android.app.facewidget.presentation.NowBarOngoingCardView` (`g0`, `l0`) and `aod.m05` (`q`, `G0`)

---

## 2. Round lock-screen widget (the row of round tiles under the clock)

### The declaration that makes One UI accept it

One UI 9's lock-screen row (host `com.android.systemui`, hostId 2304, built by `com.samsung.android.app.aodservice`) lists providers from `getInstalledProvidersForProfile(8705)`. It keeps only widgets with Samsung's attributes, read from `res-auto` (the same way Samsung Weather declares it):

```xml
<!-- res/values/attrs_lock_widget.xml -->
<attr name="widgetSize" format="string"/> <attr name="widgetStyle" format="string"/> <attr name="targetHost" format="string"/>
<attr name="initialLayoutTiny" format="reference"/> <attr name="previewLayoutTiny" format="reference"/>
<attr name="initialLayoutSmall" format="reference"/> <attr name="previewLayoutSmall" format="reference"/>

<!-- res/xml/lock_widget_info.xml -->
<appwidget-provider xmlns:android="http://schemas.android.com/apk/res/android"
    xmlns:app="http://schemas.android.com/apk/res-auto"
    android:initialLayout="@layout/lock_ring" android:previewLayout="@layout/lock_ring"
    android:targetCellWidth="1" android:targetCellHeight="1"
    app:widgetSize="0x3" app:widgetStyle="0x2" app:targetHost="0x2"
    app:initialLayoutTiny="@layout/lock_ring" app:previewLayoutTiny="@layout/lock_ring"
    app:initialLayoutSmall="@layout/lock_ring" app:previewLayoutSmall="@layout/lock_ring" />
```

- `widgetSize`: 0x1 tiny, 0x2 small. The lock row accepts only these two, so there's no wide variant (`initialLayoutWideSmall` exists but isn't offered there).
- `widgetStyle 0x2` is monotone. `targetHost 0x2` is "Lock and AOD".
- The framework then sets `widgetCategory = 8192` (complication), so this widget doesn't appear in home-screen pickers. Use a separate receiver from the home-screen widget.
- `isAllowedWidget` (system app, platform-signed, or a hardcoded list: Samsung Health, Rakuten Pay) is stored but didn't block the lock row.

### How it looks

- The slot is about 61 dp, a rounded square on a blurred background.
- **Monotone:** One UI repaints everything in the lock-screen clock's colour (yellow on the owner's phone). States can only differ by alpha and fill, so Svitlograph draws everything in white into one bitmap.
- **Svitlograph's design** (`LockRing`):
  - a 24 h ring with midnight at the top: power on opaque, possible outage 60%, off 25%
  - sections meet flush, with gaps only at midnight and around the "now" line (a radial tick, about 2 dp, cut out about 1.5 dp on each side)
  - a light bulb behind the centre: filled about 42% when on, outline about 16% when off or with no schedule, lower half filled for "можливе"
  - the next switch time on top, with a transparent outline of about 1.7 dp knocked out of the bulb around the digits
  - with no schedule, the queue number instead of the time
- **Updates** come from the same redraws as the home widget: every switch alarm and the 15-minute worker.

### Gotcha: resets on app update

After an app reinstall or update, the system calls `onUpdate`. If that draws the plain initial layout, the widget falls back to it ("Z —"). `LockWidget.onUpdate` therefore redraws the full ring right away.

---

## 3. Good Lock → LockStar

LockStar (`com.samsung.systemui.lockstar` 9.0.00.5) lists third-party widgets in its code: all `home_screen` providers through `AppWidgetManager.getInstalledProviders(1)`. It filters out only `hide_from_picker` and Good Lock itself.

But on the owner's phone no third-party widgets show at all (not even Google's or Spotify's). Two causes look likely:
- the provider list is cached once at plugin start, and the package-added handler throws its result away
- the icon is null when the list is built in the SystemUI process, which drops every entry

There's no app-side fix. Svitlograph uses One UI's own lock-screen row instead (section 2).

---

## 4. Settings changed on the owner's phone

- `secure enable_notification_nowbar_test = 1`: left on, because Svitlograph's Now Bar needs it.
- "Show always" (per-app lock-screen content) for Svitlograph, set by the owner on Svitlograph's app notification page. Svitlograph's checklist links straight to that page.
- The test app and its widgets were removed. Its pictures in Pictures/ZAP-designs were deleted. The decompiled Samsung code was deleted from the Mac.
