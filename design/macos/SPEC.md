# Світлограф for macOS

Approved by DEV on 2026-12-24 ("build it"). Drawing: `mac-design-v1.png`, exact sizes and colours in `source.html`.
Behaviour follows the iPhone spec (`../ios-two-screens/SPEC.md`, branch claude/project-thread-v1v0hc) wherever this file is silent.
UI text is Ukrainian. Bundle ID `dev.zgv2.zap` (same as iPhone, for universal purchase), widget `dev.zgv2.zap.widget`, App Group `group.dev.zgv2.zap`
(on macOS a sandboxed app group needs the team prefix form `76L899J47L.dev.zgv2.zap` if the plain one is refused; say which you used).
Minimum macOS 14 (desktop widgets). Liquid Glass on macOS 26+, a material fallback below. Version 1.0.0, build 1.

## Shape
- Menu bar app: `LSUIElement`, no Dock icon, no main window. `MenuBarExtra` with `.window` style.
- Menu bar item: filled bolt + "до 17:00" by default. Power off: crossed bolt + "до 20:30". Possible: "до 21:00?".
  Setting "Показувати": Значок / До котрої / Скільки лишилось ("4 год 14 хв"). Never seconds. Refresh the label on minute boundaries and on schedule change.
- Panel (372 pt wide): header row = wordmark, address button, "⋯" menu (Оновити ⌘R, Налаштування… ⌘,, Про Світлограф, Вийти ⌘Q).
  Then exactly the iPhone Графік: ЗАРАЗ card, Сьогодні / Завтра with 00–24 bar, now line and chips, "Сповіщати" row (lead time + switch), footer
  ("Оновлено о …" or amber "Офлайн · дані за …", click to retry; then the source line).
- Addresses live in the panel: the address button grows into the list (circle = power only, tick on selected, pencil on the right, "Додати адресу").
  "Нова адреса" and rename/delete open inside the same panel with a back arrow. Keyboard: arrows and Enter in lists, Esc goes back / closes.
- Settings window (⌘,), standard Settings scene, two toolbar tabs:
  - Загальне: menu bar display choice, open at login (SMAppService), refresh interval, about line (version, svitlograph.zgv2.dev, support@zgv2.dev).
  - Віджети і тема: preview on the gradient frame with Малий / Середній / Великий, "Як додати віджет на робочий стіл" line with steps, all 8 themes as tiles
    (no "Усі теми"); theme change recolours panel, window and widgets.
- Notifications: UNUserNotificationCenter, same rules as iPhone (lead time before an outage, and when power is due back). Ask permission only when switched on.

## Desktop widgets
- Small, medium, and large (large = today + tomorrow with chips, "Оновлено о …" at the bottom). AppIntentConfiguration, one address per widget,
  default = the address selected in the app. Deleted address: "Адресу видалено. Натисніть, щоб вибрати іншу" (click opens the panel).
- Full colour = theme card. When macOS shows widgets in the accented / monochrome look (windows over the desktop, or Clear/Tinted on macOS 26),
  use widgetRenderingMode: power on = filled, outage = empty track ~20 %, possible = outline; no hatching.

## Code
- Share the iPhone code: Shared/ (model, repository with caching, status, bar views) and the widget views. Prefer one multiplatform project later;
  for now build in its own folder so the iPhone build is not disturbed.
- Data: zoe.com.ua directly, cached last schedule as on iPhone. Sandbox with outgoing network only.

## Distribution (DEV chose both)
- Mac App Store: universal purchase with the iPhone listing (dev.zgv2.zap). Not uploaded without DEV's typed go-ahead.
- Website: Developer ID signed, notarized DMG `svitlograph-mac-<version>.dmg` with its own update check (Sparkle or a small JSON feed on the site).
  Needs a Developer ID Application certificate. Not published without DEV's go-ahead.
