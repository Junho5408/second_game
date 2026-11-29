# QA ORIGAMI-038 — GAME_DESIGN 책 닫기 문구 정정

Result: **PASS**
Branch: claude/serene-fermat-4bwjlo · Base e12fb93 · Commits c6def24 (doc), 5605846 (task), b9d347c (review APPROVED)
Verification items: `review` (pass, Reports/review/ORIGAMI-038.md). Docs-only task; no Unity items.

## Acceptance criteria

| # | Criterion | Result | Evidence |
|---|---|---|---|
| 1 | GAME_DESIGN book-closing wording matches F-007 AC-06 and `OrigamiGui.BuildSideButtons` / `ScreenFlow.ProcessKeys` | PASS | See the table below |
| 2 | Only GAME_DESIGN.md changed | PASS | `git show c6def24 --stat` → only `Games/Origami/Docs/design/GAME_DESIGN.md` (1+/1-). The other ORIGAMI-038 commit changes only the task file (status/result/notes). `check_scope.py Origami ORIGAMI-038` → OK |

### GAME_DESIGN.md:129 (§구현 결정 9) checked against code

| Claim | Code evidence | OK |
|---|---|---|
| Seated: B closes | `Core/Screens/ScreenFlow.cs:142` Seated `case GameKeys.Book: ToggleBook()`; `ToggleBook` = `CloseBook` while `BookVisible` (:193-196) | yes |
| Seated: right-side "책" button (`ToggleBook`) | `Scripts/UI/OrigamiGui.cs:509` `WorkshopTexts.Book` ("책", WorkshopTexts.cs:40) → `flow.ToggleBook()` | yes |
| No close button inside the book screen | `Scripts/Book/IBookHost.cs` exposes only CurrentPage/OwnedModelIds/Money/TurnPage/BuyPage, so BookPanel buttons cannot close the book | yes |
| Bookshelf: Esc·E·B or "닫기" | `ScreenFlow.cs:155-159` Bookshelf Escape/Interact/Book → `CloseBook()`; `OrigamiGui.cs:492` `WorkshopTexts.Close` → `flow.CloseBook()` | yes |
| Seated Esc does not close the book | Seated switch has no `Escape` case → `default: return false` | yes |
| Desk-book click closes only when not covered (16:9 covered) | Unchanged sentence; still matches F-007 AC-06 and DECISIONS 2026-11-29 | yes |
| Matches F-007 AC-06 (FEATURE_SPECS:197) and DECISIONS row 80 "책 닫기 정정 2" | Same means, same wording; the stale "기본 B·Esc (앉음에서는 B·닫기 버튼)" is gone | yes |

Grep of GAME_DESIGN.md for `책|닫기|Esc`: line 129 is the only claim about closing the book (line 109 covers where the book can be opened). No leftover stale wording.

## Tests added
None. This is a docs-only task, so no code behaviour changed.

## Bugs
None.

## Untested areas
- I did not test runtime behaviour in Unity. The claims were checked against source code only, and the task needs no Unity verification.
