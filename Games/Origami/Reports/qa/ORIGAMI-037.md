# QA ORIGAMI-037: 기획 문서 마지막 정리 (가격표 색·책 닫기 문구)

- QA: qa-engineer
- Base: d777dd6 → HEAD afddb58 (docs only; verification items: `review`)
- **Result: PASS**

## Checks run
| Command | Result |
|---|---|
| `bash studio/scripts/verify_core.sh Origami` | PASS (735/735, 0 failed) |
| `python3 studio/scripts/check_meta.py Games/Origami/Unity` | OK |
| `git diff --stat d777dd6..HEAD -- Games/Origami/Docs Games/Origami/Unity` | CONTENT_SPECS.md (+3/-2), FEATURE_SPECS.md (+2/-1) only |
| `python3 studio/scripts/check_scope.py Origami ORIGAMI-037 --role qa` | OK |

## Acceptance criteria
| AC | Result | Evidence (checked independently against code) |
|---|---|---|
| CONTENT §6.7 popular price-tag colour reads #C0301C + underline, matching WorldProps code | PASS | `Scripts/World/WorldPalette.cs:22` `PopularRed = (0xC0,0x30,0x1C)`, `:14` `Ink = (0x2E,0x17,0x0A)`; `Scripts/World/PriceTagsView.cs:31` `UnderlineWidth = 2, UnderlineGap = 3`, `:151` digits in `PopularRed` if popular else `Ink`, `:156` underline rect `bottom-Gap-Width .. bottom-Gap` in `PopularRed` (popular only). Doc text "밝은 주홍 #C0301C … 밑줄(텍스처 2px, 숫자 아래 3px 띄움) … 없으면 잉크색 #2E170A, 밑줄 없음" matches. `RedInk #661710` (`WorldPalette.cs:16`) is still used for calendar and desk book (`DeskBookView.cs:19` tint toward #661710), so keeping #661710 there and the §6.5 palette split are correct. |
| F-007 AC-06 closing keys match DECISIONS and OrigamiApp input handling | PASS | `Core/Screens/ScreenFlow.cs` `ProcessKeys`: overlays handled first (Pause/Confirm only via overlay); Seated `Book` → `ToggleBook` (= `CloseBook` while `BookVisible`), Seated `Escape` → `default: return false` (no close, no pause); Bookshelf `Escape`/`Interact`/`Book` → `CloseBook`; Walking `Escape` → `OpenPause`. `Scripts/UI/OrigamiGui.cs` `BuildSideButtons`: Bookshelf shows only "닫기" (`WorkshopTexts.Close`) → `CloseBook`; Seated always shows "책" (`WorkshopTexts.Book`) → `ToggleBook`. `Scripts/Book/BookPageView.cs` `BookButtonKind` = Contents/Buy/TurnBack/TurnForward only, so "책 화면 안에는 닫기 버튼이 없다" is true. `Scripts/Gameplay/OrigamiApp.cs:190` skips `ProcessKeys` while dragging with no overlay, and `FoldTable.cs:521` cancels the drag on `p.Escape`, so "앉음에서 Esc는 끌던 접기 취소에만" is true. Only other `OpenPause` call (`OrigamiApp.cs:305`) is a debug path. The DECISIONS 2026-11-29 key-correction row agrees; the older row 75 does not (see open issues). |
| Only the two design files changed | PASS | Diff under Docs/ and Unity/ = CONTENT_SPECS.md and FEATURE_SPECS.md only; the other changed files are the review report and the task file (status/result/notes). |

## Bugs
None.

## Tests added
None (docs-only task; no testable code change).

## Untested areas
- Unity runtime behaviour of AC-06 (actual seated Esc/B, button clicks) is not run here; this task has no `unity-*` items. Code paths were checked by reading only.

## Open issues (outside this task's scope, for the Orchestrator; same as review W-1/W-2)
- `Docs/design/GAME_DESIGN.md:129` "앉음에서는 B·닫기 버튼" contradicts the code and the corrected FEATURE_SPECS.
- `Docs/DECISIONS.md:75` "앉아 있을 때는 B 또는 책 화면 '닫기' 버튼 … (앉아서 Esc는 일시정지)" is wrong on both points; needs a correction row.
