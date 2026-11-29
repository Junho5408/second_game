# Review ORIGAMI-038 — GAME_DESIGN 책 닫기 문구 정정

Result: **APPROVED**
Base commit: e12fb93d · Commits: c6def24 (GAME_DESIGN.md), 5605846 (task to REVIEW)

## Scope
- `check_scope.py Origami ORIGAMI-038` → OK
- Diff touches only `Games/Origami/Docs/design/GAME_DESIGN.md` (one line, §구현 결정 9) plus the task file (status/result/notes).

## Claims checked against code and spec
| GAME_DESIGN 129 claim | Evidence | OK |
|---|---|---|
| Seated: B closes | `ScreenFlow.ProcessKeys` Seated `case GameKeys.Book: ToggleBook()` (Core/Screens/ScreenFlow.cs ~141) | yes |
| Seated: right-side "책" button (`ToggleBook`) | `OrigamiGui.BuildSideButtons` adds `WorkshopTexts.Book -> flow.ToggleBook()` in Seated (OrigamiGui.cs:509) | yes |
| No close button inside the book screen | `Scripts/Book/BookPanel.cs` has no Close/CloseBook; the only `CloseBook` button is the Bookshelf side button (OrigamiGui.cs:492) | yes |
| Bookshelf: Esc·E·B or "닫기" | ProcessKeys Bookshelf `Escape/Interact/Book -> CloseBook()`; BuildSideButtons Bookshelf `WorkshopTexts.Close -> CloseBook()` | yes |
| Seated Esc does not close, only cancels a drag | ProcessKeys Seated has no Escape case (`default: return false`); Esc reaches the table only via `PointerFrame.Escape` (InputReader.cs:76); OrigamiApp.cs:190 skips ProcessKeys while dragging without overlay | yes |
| Desk-book click close only when not covered (16:9 covered) | Unchanged from prior text, consistent with F-007 AC-06 and DECISIONS 2026-11-29 | yes |
| Matches F-007 AC-06 (FEATURE_SPECS line 197) and DECISIONS row 80 "책 닫기 정정 2" | Same wording/means; the stale "기본 B·Esc(앉음에서는 B·닫기 버튼)" is removed | yes |

Grep of GAME_DESIGN.md for 책/닫기/Esc/CloseBook: no other book-closing claim (line 109 is about where the book can be opened only). Developer note is accurate.

## Checklist
1. Spec/AC: both acceptance criteria met.
2-6. Docs-only change; no code, architecture or performance impact.
7. No existing functionality affected.
8. Tests: not applicable (verification item is `review` only). `verify_core.sh Origami` → PASS (735/735) as a sanity check; `check_meta.py` → OK.

## Findings
None blocking. Informational only: while a seated drag is in progress OrigamiApp does not pass keys to ProcessKeys at all, so B also does nothing mid-drag. GAME_DESIGN makes no claim about that, so no change needed.
