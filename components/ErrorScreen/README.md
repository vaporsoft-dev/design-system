# ErrorScreen

Every error is laid out like a specimen card. On the left, a 112 px tile on the carmine tint with the error's kanji and crop marks. On the right, a mono header with the code and the place it happened, one plain heading, one sentence, and the way back as buttons. A footer row records where and when, for support.

| Kanji | Meaning | Use |
| --- | --- | --- |
| 迷 | lost | 404, a missing page or file |
| 断 | cut | offline, a dropped connection; shows the retry countdown on the scan line |
| 壊 | broken | a crash; shows the first lines of the report and offers to copy it |

Say what happened and what still works ("Your library is safe"). Never blame the person, never show a raw stack trace outside the report well.
