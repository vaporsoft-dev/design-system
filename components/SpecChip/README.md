# SpecChip

A strip of labelled values that reads like a product label; see the **Spec chips** section for the full key vocabulary.

- **Use it for** two to six short facts in a row or on a card.
- **Not for** a longer list; use DetailList.

Markup: `<dl class="spec"><div><dt>License</dt><dd>MIT</dd></div>…</dl>`. Add `.sm` inside cards, `.fill` with `--n` for equal columns, `.sheet2` for the 4-column product sheet. Status values take a `.dot` (`ok`, `warn`) before the word. Unknown values use `<dd class="na">Not listed</dd>`.

## Styles

Add one class to `.spec`. It combines with `.sm`, `.fill` and `.sheet2`.

| Class | Look | Use |
| --- | --- | --- |
| `.spec` | Hairline strip of keys and values on panel | The default |
| `.sv-ink` | The strip on an ink plate | Hero spec lines and release headers |
| `.sv-bare` | No frame or ground, hairlines between values | Inside cards that already have a frame |
| `.sv-edge` | A carmine rule along the top | The product sheet that leads a page |
| `.sv-inline` | Key and value on one line | Narrow columns and dense lists |
