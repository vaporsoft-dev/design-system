# ConfirmButton

The button makes room for the question and both answers, in the same row.

- **Use it for** deletes inside lists and tables, where a dialog would be too much.
- **Not for** a decision that stops everything else; use Dialog. Something that can be undone; just do it and offer Undo in a Notice.

## Behaviour

- Put `data-confirm` on the button and the `.b7-cf`, `hidden`, right after it.
- The focus goes to the first answer, Cancel, and back to the button when the question is answered.
- Cancel, Esc and leaving it by Tab or by a press elsewhere bring the button back.
- Listen to `click` on the second answer. Name in the question what goes and how many: **Delete 3 files?**
