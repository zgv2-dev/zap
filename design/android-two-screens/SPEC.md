# Android: two screens (Графік + Віджет)

Approved by the owner on 2026-12-24. `screens.png` is the target look (`screens.html` has exact sizes, colours and icon paths).
The three `.mp4` files are the approved animations; the `.js` next to each has the exact timing (see its `seek` function).
Colours come from the app's existing theme palettes, not from the drawings.

## Rules
- The same fact appears once per screen. Do not add titles, captions, legends or repeated queue/status texts.
- Icons: one family of thin rounded outlines (24 viewport, 2 stroke, round caps and joins). Use the paths in `screens.html`
  as own ImageVectors. No emoji and no Material icons on these two screens or their sheets. The bolt stays the app's own bolt.
- Countdown in words: `ще 4 год 14 хв` (under an hour `ще 14 хв`), in the app and in the widget. In the widget keep the
  short `4:14` form only where the words do not fit.

## Navigation
Floating pill at the bottom, centred, icons only, two tabs: calendar = Графік (opens first), widget = Віджет.
Content scrolls under it with a soft fade; keep bottom padding so nothing is hidden. Hide it while the keyboard is open.
Content descriptions "Графік" / "Віджет". Each tab keeps its scroll position. Back on Віджет goes to Графік.
Opened to configure a widget: open on Віджет with the existing address chooser at the top.

## Графік
Wordmark; address button; "ЗАРАЗ" card (queue top right, status, `до 17:00 · ще 4 год 14 хв`); card per day (Сьогодні, Завтра):
title, date, bar, 00–24 ticks, outage time chips (past ones struck through and faded, possible ones in the "maybe" colour with "можливе").
Keep existing states: loading, not published yet, no outages. Pull to refresh stays, the refresh button goes. Data note at the bottom.
Update banner (only when there is an update) and the old-app card go at the top of this screen.
No saved address: show the address search directly in place of the button and the cards.

### Address button and list
Short address + chevron. Tap: the button itself grows into the panel (address-dropdown.mp4): springs damping 0.8 / stiffness 380,
rows staggered 45 ms, scrim over everything including the pill. Rows: tick for the current address, pin for others, queue under the name,
trash button. "Додати адресу" at the bottom. Tapping a row selects it and closes. Trash removes with the existing "Скасувати" snackbar.
Tap outside, chevron or Back closes.

### Add address sheet
Bottom sheet: street field with suggestions, then house field with a grid of numbers, then address + queue and "Додати".
"Знаю свою чергу" swaps to the queue grid with "Додати чергу 3.1". Reuse the existing search logic and its error fallback.
The sheet's bottom corners are square and it sits flush on the keyboard while the keyboard is open.

## Віджет
0. The same address button as on Графік at the top (same component, same list, same selection), so it is clear whose widget this is.
1. Preview: the real widget on its gradient frame (existing WidgetPreview), with "Додати на головний екран" inside the frame, under the widget.
   Hidden when the SELECTED address already has a widget (see "One widget per address"). Where pinning is not supported, keep the existing hint text inside the frame.
   After a widget is added: widget-added.mp4 (card bounce, one light ring, button becomes "Додано" with a tick that draws itself, then the
   button leaves and the frame closes up). The confirmation window in the video is Android's own; do not build it. If the user cancels, nothing changes.
2. Background choice, font, exact updates (no explanation text under the background choice).
3. Тема: tiles with colours only (no "Світло є" text) and the name. Four tiles, always including the selected one; "Усі теми" expands to all,
   with "Як шпалери" as the wide tile.
   Picking a theme: theme-ripple.mp4. The new colours spread as a circle from the centre of the tapped tile over the whole screen, pill and system
   bars area included, 700 ms, cubic-bezier(.35,0,.25,1), with a soft glowing edge in the new primary colour that fades as it grows. The tile dips while pressed.
   Suggested way: record the old screen into a GraphicsLayer/bitmap, switch the theme, draw the old picture on top with a growing circular hole.
   A second tap mid-animation must not break it. Keep changing the launcher icon only after the app is left.
4. Version and "Перевірити оновлення".

## One widget per address (DEV, 2026-12-24)
Each address has its own widget. If address A has a widget and the user switches to B, which has none, "Додати на головний екран" appears again.
- The selected address is one shared value for both screens. The preview on Віджет shows the selected address.
- Button hidden only if a placed widget (PlacedWidgets) is bound to the selected address in Prefs.widgetPlaces. Re-check on address switch,
  resume, and widget add/remove. Switching address must not play the "added" animation; just animate the button in or out.
- Pinning from the button: pass the selected Place.id through PinnedReceiver.callback and, on success, call setWidgetPlace(newId, placeId),
  then redraw. Take the id from the callback, not from the selection at that later moment. Only then play the "added" animation.
- Adding from the launcher keeps the existing address chooser and binding.
- Upgrade: placed widgets without a binding show the first saved address today. Bind them to it once, so switching or reordering never changes them.
- Switching the address in the app never changes any placed widget.
- Deleted address: its widget must not silently turn into another address's widget. Show "Адресу видалено. Торкніться, щоб вибрати іншу"; a tap
  opens the address chooser for that widget. "Скасувати" restores the address with the same Place.id, so its widget comes back by itself.
- Drop the binding when a widget is removed from the home screen.
- Background, font and theme stay shared by all widgets. The round lock screen widget keeps its current behaviour.

## Second round (DEV, 2026-12-24). Drawing: screens-v14.png / screens-v14.html
On hold: do not build until DEV lifts the hold on Android. Where this differs from the text above, this section wins.
- Header: one row on both tabs, wordmark left, address button right. The list opens from the button's new place (down and left) and the wordmark fades.
- Tab icons: bolt in a circle, tiles. Paths are in the HTML.
- Named addresses, pencil and edit sheet, "За адресою / За чергою", one "Додати" button above the keyboard: as in ../ios-two-screens/SPEC.md. Queue grid: 2 columns.
- Outage uses the chip colour with a hatch on the bar and on chips. Yellow/ochre is only for "можливе" and "офлайн"; selected options use primaryContainer.
- "Може не бути" replaces "Можливе відключення". Footer: "Оновлено о 12:41." or amber dot + "Офлайн · дані за 16:05."
- Alerts, new on Android: "Сповіщати / За 15 хв до відключення" on Графік. Tap the row for the lead time (5, 10, 15, 30, 60), switch for on/off. A plain notification
  in its own channel, not the dropped Now Bar one. Ask for the notification permission only when it is switched on. Off by default. For the selected address.
  Reschedule after every schedule refresh, address change, setting change and reboot.
- Default widget background: Картка (was Без фону). New installs only: on update, anyone who never picked a background keeps Без фону, so placed widgets don't change.
- "Без фону" shows "Текст: Світлий / Темний"; the first value comes from WallpaperColors.HINT_SUPPORTS_DARK_TEXT when available, else light.
- Themes: one horizontal row, "Усі" in the header opens all. Version and update check: one footer line; a clear update card only when an update exists.
- Narrow widget: "до 17:00" and "ще 4:14" on two lines; "now" line taller than the bar. Must survive the largest font scale.
- Field names on the text field border; no right-pointing arrows on rows; Material Switch.
- With "Remove animations" on, the ripple and the list use a short fade or none.
