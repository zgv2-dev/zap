# iPhone: two screens, named addresses, one widget per address

Approved by DEV on 2026-12-24. `screens.png` / `screens.html` show every screen; the HTML has exact sizes, colours and icon paths.
Animations follow ../android-two-screens/*.mp4 where noted. UI text is Ukrainian. Deployment target stays iOS 17; Liquid Glass on iOS 26+,
the existing `glassSurface` fallback below that. Bundle IDs, App Group, version and build number do not change.

## Rules
- A fact appears once per screen.
- Icons: one family of thin rounded outlines (stroke 2 on a 24 grid), drawn as Shapes from the paths in screens.html. No emoji.
- Countdown in words: "ще 4 год 14 хв", "ще 14 хв" under an hour. In widgets use a live-updating system format that gives words if one
  fits; never show seconds. The lock screen ring keeps "4:14".
- States: "Світло є", "Світла немає", "Може не бути" (replaces "Можливе відключення" everywhere on iPhone).
- Colours: power on = bar colour. Outage = chip (rose) colour with a diagonal hatch, the same on the bar and on its chip. Possible = card colour
  with a yellow-ochre outline on the bar; ochre tint and outline on the chip. Must stay distinct in every theme, light and dark.
- VoiceOver labels on every icon-only control; Dynamic Type must not clip; tap targets at least 44 pt.

## Shell
- Floating glass pill, icons only: bolt in a circle = Графік (opens first), tiles = Віджет. Each tab keeps its scroll position. Hidden while a keyboard is open.
- The same header on both tabs, one row: wordmark left, address button right. A long address truncates; the wordmark never does.
- The selected address is shared by both tabs.

## Графік
1. "ЗАРАЗ" card: status, "до 17:00 · ще 4 год 14 хв" ("увімкнуть о 20:30 · ще …" when off), queue top right. Peach / rose / ochre by state.
2. Сьогодні and Завтра: fixed 00-24 bar with the "now" line, hour labels at `label2` contrast, time chips (past ones faded and struck through,
   "можливе" marked). Tomorrow missing: "Графік ще не опубліковано".
3. "Сповіщати" row: lead time menu ("за 15 хв"; 5, 10, 15, 30, 60) plus the switch. Reschedule when either changes. Alerts cover the selected address.
4. Footer: "Оновлено о 12:41." When a refresh failed: amber dot, "Офлайн · дані за 16:05." (with the date when it is not today), tap to retry.
   Then "Планові графіки АТ «Запоріжжяобленерго», без аварійних відключень."
- Pull to refresh. No address yet: the address search shows here instead of the cards.

## Addresses
- Up to now one address was stored. Migrate it (and its queue) into a list once, without losing it. Each has a stable id, optional name, address, queue.
- The button grows into the glass list (address-dropdown.mp4). Rows: left circle = power now (bolt, crossed bolt, "?"), name, then "address · queue";
  selected row is tinted with a tick; pencil on the right; "Додати адресу" at the bottom. No trash here.
- Add sheet: "За адресою / За чергою" switch on top. Street suggestions, then house number with a grid that filters while typing. Queue grid: 4 columns, pairs grouped.
  Name field is optional and starts empty; suggestions Дім, Робота, Батьки, Дача, without names already used. One button: "Додати · черга 2.2".
  With the keyboard open the sheet is full height, scrolls, sits flush on the keyboard (no rounded bottom corners), and the button stays above it.
- Edit sheet from the pencil: name field with a clear button, suggestions, "Готово", red "Видалити адресу". Empty name shows the address again.
  Deleting offers "Скасувати", which restores the same id.

## Віджет
- Preview on the gradient frame with Малий / Середній / Екран блокування, showing the selected address with the real widget views.
- "Як додати віджет" with a question mark icon, a plain line under the frame; tap shows the short steps. Hidden when the selected address has a widget
  (WidgetCenter.getCurrentConfigurations). Shows again after switching to one that has none.
- Тема, note "застосунок і віджет": four colour tiles including the selected one, "Усі теми" shows the rest. Change = ripple from the tapped tile (theme-ripple.mp4), 700 ms.
- No "Фон" row: transparent backgrounds do not work on the iPhone Home Screen. Widgets always use the theme's card; treat saved scrim/none values as card.
- Reduce Motion: replace the ripple and the growing list with short fades.

## Widgets
- Each widget is set to one address with AppIntentConfiguration (address picker in "Редагувати віджет"). Default = the address selected in the app.
  Widgets already placed (StaticConfiguration) must keep working after the update: keep the kind and show the migrated address.
- Switching address in the app never changes a placed widget.
- Badge: name and queue ("Дім · 3.1"). Small size: name only if both do not fit. Unnamed: keep the house number ("Соборн…, 120"), or "Черга 3.1" if added by queue.
- Offline: amber dot + "дані за 09:15". Deleted address: "Адресу видалено. Торкніться, щоб вибрати іншу"; tap opens the app.
- Clear/tinted look and lock screen (monochrome): power on = filled, outage = empty track at about 20%, possible = outline; no hatching.
  Fix the current bug where the queue badge text is white on white in the Clear look.
- Lock screen: inline, ring, rectangular; a crossed bolt in all three when there is no power.
