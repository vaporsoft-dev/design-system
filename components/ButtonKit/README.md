# ButtonKit

The full set beyond the four roles. Every button keeps the same skeleton (square 2 px corners, Space Grotesk capitals, a 16 px glyph 8 px from the label) and changes one thing at a time.

- **Emphasis ladder**: primary (carmine), ink (solid ink, for dark-on-light toolbars), secondary (hairline), outline carmine, ghost, link. Use one primary per view.
- **Danger** has a quiet form (carmine text on hairline) for menus and a loud form (vermilion fill) for the confirm step.
- **Hold to confirm**: for deletes; a carmine fill crosses the button while it is held (1.2 s), then the action runs. See HoldButton.
- **Keyboard hint** puts the shortcut in kbd chips on the right; **count** puts a mono count in a tinted cell.
- **Menu and split**: a chevron half joined by a 1 px seam; **more** is a square ⋯ button.
- **Toggle** buttons fill ink when pressed (`aria-pressed`); a star toggle turns carmine.
- **Groups**: attached, vertical, toolbar with separators, input with an attached action, stepper, and pager.
- **Progress** buttons show stage and percent in the button itself; **stamp** buttons leave a 済 seal when finished.
- **Inverse** buttons sit on ink or carmine bands: panel fill with ink text, or a hairline ghost in the band's text colour.
- **Disabled** buttons always carry the reason beside them, in mono with a glyph.
- **Idle** (`.btn.p.idle`): the main button of a narrow panel while there is nothing to do. It says so itself, and is outlined and quiet.

QA rules every specimen passes: one height per row from the control scale (24, 28, 32 or 40), side padding half the height (8, 12, 16, 20; 8 for ghosts), 8 px between glyph and label, 1 px seams in groups with no doubled borders, counts and keys inside the button frame, and fills that cover the whole button height.
