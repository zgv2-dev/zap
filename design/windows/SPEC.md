# Світлограф for Windows: tray app + Windows 11 widget

Approved by DEV on 2026-12-24 ("ok" on the drawing). `screens.png` / `screens.html` show every screen; the HTML has the sizes,
colours and icon paths (the `I` object). Theme colours: `themes.html` (CSS classes, one per theme). UI text is Ukrainian.
DEV chose to ship the tray app and the Widgets board widget together in the first version.

## Stack
- C# on .NET, WinUI 3 with the Windows App SDK (latest stable), one **packaged** (MSIX) app that contains the tray app and the
  widget provider (COM server, `IWidgetProvider`). Tray icon: H.NotifyIcon.WinUI or an equivalent maintained package.
- Package identity for now: name `dev.zgv2.zap`, display name "Світлограф", version 1.0.0.0, x64 + arm64. The Store will replace the
  publisher later. Single instance: a second launch brings up the panel.
- Font: the system font (Segoe UI Variable). Corner radius 8 (panel, cards), 4–6 (buttons, chips). Windows' own controls:
  ToggleSwitch, ComboBox, ContentDialog, menus, notifications.

## Data (same as the phones)
- Schedule: the official posts on https://www.zoe.com.ua/outage/ (HTML). Address → queue: the zoe.com.ua Google Apps Script table.
  Port the parsing from `ios/Shared/ScheduleRepository.swift`, `ios/Shared/Status.swift` and `ios/App/AddressBook.swift` on `main`
  (the Android copies in `android/.../data/` do the same). Use the same URLs and headers.
- Refresh every 15 minutes while running, on resume from sleep, on network change and from "Оновити зараз".
- Cache the last good schedule and the address table on disk (LocalState). When a refresh fails, keep showing the cache with
  "Офлайн · дані за 09:15" (add the date when it is not today).
- Times are Europe/Kyiv regardless of the PC's time zone.

## Rules
- A fact appears once per view. Countdown in words: "ще 4 год 14 хв", "ще 14 хв". No seconds.
- States: "Світло є", "Світла немає", "Може не бути".
- Colours: power = bar colour; outage = rose chip colour with a diagonal hatch, same on bar and chip; possible = yellow outline + tint.
  Yellow only means "possible" or "offline". Past chips faded and struck through; past bar segments faded.
- Icons: thin rounded outlines (stroke 1.8–2 on a 24 grid) from the paths in screens.html. No emoji, no Fluent icon font glyphs.
- Keyboard: everything reachable with Tab/arrows, Esc closes the panel and dialogs. Narrator names on icon-only buttons.
  Text scaling up to 150% must not clip. "Animation effects" off in Windows → no motion, fades only.

## Tray icon (panel 7)
- Shows the selected address: filled bolt = power, crossed bolt = no power, bolt + yellow dot = possible, faded bolt + grey dot = offline.
  Render for light and dark taskbars and for 100–200% scaling (16–32 px). Update at every state change and every minute.
- Tooltip: "Дім · Світло є до 17:00\nще 4 год 14 хв". Left click toggles the panel. Right click: menu (panel 10): the addresses with a tick
  on the selected one, Оновити зараз, Налаштування, Вийти.

## Panel (panels 1, 3–6)
- 380 px wide, opens above the tray icon (respect taskbar position and the work area), desktop acrylic backdrop, closes when it loses
  focus or on Esc. Light/dark follows the theme.
- Header: bolt + "Світлограф", address ComboBox-style button, settings button (sliders icon) that opens Налаштування.
- "ЗАРАЗ" card with queue top right; Сьогодні and Завтра cards: fixed 00–24 bar with the "now" line, hour labels, time chips.
  Tomorrow missing: "Графік ще не опубліковано". "Сповіщати" row with "За 15 хв до відключення" and a toggle. Footer:
  "Оновлено о 12:41. Планові графіки АТ «Запоріжжяобленерго», без аварійних відключень." or the offline line.
- Address list (panel 5): rows with a power circle (bolt / crossed bolt), name, "address · queue", tick on the selected one,
  "Додати адресу", "Керувати адресами…" (opens Налаштування). Switching changes the panel and the tray icon, never a placed widget.
- No address yet: the panel shows a short prompt with "Додати адресу".

## Налаштування window (panel 8)
- Normal window with Mica. Sections: Адреси (list, Змінити = rename dialog with name field + clear button and the name suggestions
  Дім, Робота, Батьки, Дача minus used ones; ✕ deletes with an undo bar "Адресу видалено · Скасувати"), "Додати адресу" button;
  Сповіщення (toggle, lead time 5/10/15/30/60 хв); Тема (tiles, selected outlined); Запуск і оновлення ("Запускати разом із Windows"
  via a StartupTask, on by default; Версія + Перевірити, which for the Store build opens the Store page).
- Closing the window leaves the app in the tray. Only "Вийти" quits.

## Нова адреса dialog (panel 9)
- ContentDialog. "За адресою / За чергою" switch. Street field with suggestions while typing, then house number with quick picks that
  filter while typing; "Знайдено: черга 3.1". За чергою: grid of 1.1–6.2, pairs in one row. Optional name with suggestions.
  Buttons: "Додати" (primary) and "Скасувати".

## Themes
- Tiles: "Як у Windows" (default; Тепла пастель light or dark following the Windows app mode), Тепла пастель, Тепла пастель · темна,
  Рожева (+ темна), Синьо-жовта (+ темна), Мʼята, Червоно-чорна, Неон 2077, Пустка 2049, Чорна AMOLED. Values in themes.html.
  Тепла пастель · темна: primary #FFB98C, onPrimary #4A2208, pc #6B3B1E, onPc #FFE3D0, sc #4a3a20, onSc #FFE9B8, surface #1E1714,
  card #2A211C, high #352A24, hh #40332c, on #F3E6DC, onv #c9b5a6, outline #8a7567, ec #6E2A2E, onEc #FFD9DA, bar #FFB98C, yellow #FFD27A.
- A theme recolours the panel, the settings window and the widgets.

## Notifications (panel 2)
- App notifications (Windows App SDK). Title "Дім: о 17:00 вимкнуть світло", body "Відключення 17:00–20:30, черга 3.1.",
  buttons "Відкрити графік" (opens the panel) and "Закрити". Fire at outage start minus the lead time for each saved address while
  alerts are on; schedule them as scheduled toasts too, so they fire even if the app was closed. Reschedule after every refresh.
  Possible outages: "Дім: о 20:30 світла може не бути".

## Windows 11 widget (panel 11)
- Widget provider in the same package. Sizes small, medium, large. Each widget shows one address, picked in the widget's
  Customize view (default: the selected address). Title "Світлограф · Дім" (unnamed: street + house, or "Черга 3.1").
- Adaptive Card templates: status, "до 17:00 · ще 4 год 14 хв", queue badge, today's bar (medium/large also tomorrow with the outage
  times). Draw the bars as a PNG/SVG image (data URI) if the board accepts it; otherwise a ColumnSet approximation. Theme colours where
  the host allows; the host's light/dark otherwise.
- Update when the data or the minute-level countdown text changes (no more often than once a minute). Deleted address:
  "Адресу видалено. Торкніться, щоб вибрати іншу". Offline: "дані за 09:15".

## Out of scope for this build
- Microsoft Store submission and a signed website download (DEV hasn't bought a certificate). No publishing.
