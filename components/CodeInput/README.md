# CodeInput

Six boxes for a code sent by email or text, centred in their card and split three and three with a short rule, so the code reads the way people say it. Typing moves to the next box; pasting fills them all; the current box shows a carmine caret. A wrong code turns the boxes red and says what to do next; a right one turns them jade and stamps 検 (verified).

- **Use it for** a one-time code of six digits.
- **Not for** a password or a coupon; use TextField.

Set `autocomplete="one-time-code"` and `inputmode="numeric"`, and keep the message under the boxes, centred, in mono.

One real `<input>` sits over the boxes (`.otp>input`) and holds the code, so typing, pasting, autofill from a text message and screen readers all work; the boxes are drawn from its value and hidden from screen readers. Its `maxlength` matches the number of boxes.
