# Data model: Errors (NFR2)

No stored data changes. NFR2 concerns two shapes that already exist.

## Problem (API response, unchanged)

Defined in [contracts/error-format.md](contracts/error-format.md). It holds `type`, `title`,
`status`, `detail` (or null) and `errors`, a list of at least one error. Each error has:
- `code`: a stable code from a catalogue;
- `field`: the request field, or null;
- `message`: the catalogue message.

## FormErrors (frontend, one rule changed)

What a page shows for a failed request, built by `toFormErrors`:

| Part | Holds | Rule |
|---|---|---|
| `fieldErrors` | field → message | The first message for each field the page shows |
| `formErrors` | messages, in server order (EC-001) | Every other message: one with no field, and, **new in 010**, a further message for a field and a message for a field the page does not show. Every page lists the fields it shows on its own controls. |

When the response is not a Problem, `formErrors` holds the page's client-only catalogue message
and `fieldErrors` is empty (unchanged).

**Invariant (FR-005)**: every message in the Problem is in `fieldErrors` or `formErrors`. Nothing
is dropped.
