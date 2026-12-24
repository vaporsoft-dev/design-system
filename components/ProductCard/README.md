# ProductCard

One product per card: mark, a carmine mono type line (`Library · .NET`), the name, one sentence, and a three-field spec chip. The unit id sits top right. A product built on another uses `.card.surf` (dashed, no fill) and swaps LICENSE for BUILT ON.

- **Use it for** one product in an index of products.
- **Not for** a feature; use FeatureCard.

Hover turns the border carmine and reveals the action (`Open →`, `Open app ↗` for external). Keep the sentence to two lines.

## Styles

Add one class to `.card`; `.surf` still marks a product built on another.

| Class | Look | Use |
| --- | --- | --- |
| `.card` | Hairline card, carmine on hover | The default |
| `.sv-band` | Mark, type and name on a band | Product indexes with many cards |
| `.sv-edge` | Carmine edge | The featured product |
| `.sv-crop` | Crop marks that turn carmine on hover | Brand and about pages |
