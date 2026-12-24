# Microsoft Store listing: Світлограф (Windows)

Language: Ukrainian (uk-UA). Category: Utilities & tools. Price: free. Privacy policy: https://svitlograph.zgv2.dev/privacy
Support: support@zgv2.dev, website https://svitlograph.zgv2.dev

## Description

Світлограф показує планові відключення світла у Запоріжжі та області для вашої адреси.

Значок у треї завжди показує, чи є зараз світло. Натисніть на нього, щоб побачити графік на сьогодні й завтра, скільки лишилося до відключення чи до ввімкнення, і години можливих відключень.

• Кілька адрес із назвами: Дім, Робота, Батьки
• Пошук за вулицею й будинком або вибір черги напряму
• Сповіщення за 5–60 хвилин до відключення
• Віджет для панелі віджетів Windows 11, окремий для кожної адреси
• Останній графік зберігається і показується без інтернету, з часом оновлення
• Теми оформлення, світлі й темні
• Запуск разом із Windows (можна вимкнути в налаштуваннях)

Дані беруться з офіційних планових графіків АТ «Запоріжжяобленерго» (zoe.com.ua). Аварійні відключення в графіках не відображаються. Застосунок не збирає жодних даних про вас: адреси зберігаються лише на вашому комп'ютері.

## Short description
Графік планових відключень світла в Запоріжжі для вашої адреси: у треї, у віджеті й у сповіщеннях.

## Features (up to 20, one line each)
- Стан світла для вашої адреси просто в треї
- Графік на сьогодні й завтра
- Сповіщення перед відключенням
- Віджет Windows 11 для кожної адреси
- Працює без інтернету з останнім графіком

## Keywords
світло, відключення, графік, Запоріжжя, черга, обленерго, електроенергія

## Restricted capability (runFullTrust) justification
Світлограф is a desktop tray app: it shows the power outage status as a notification-area icon, opens a small panel from it, schedules outage notifications and provides a Windows 11 widget. The tray icon and the widget provider need a full-trust desktop process.

## Notes for certification
The app reads public outage schedules from https://www.zoe.com.ua, which may not respond outside Ukraine. Without data the app shows the last saved schedule with an offline note, or an empty state; it does not crash. To test: open the tray icon, choose "Додати адресу", tab "За чергою", pick 3.1.
