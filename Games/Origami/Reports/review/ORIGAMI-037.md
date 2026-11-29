# Review ORIGAMI-037: 기획 문서 마지막 정리 (가격표 색·책 닫기 문구)

- Reviewer: code-reviewer
- Base: d777dd6 → HEAD (926fe35, 4e1e981)
- **Verdict: CHANGES_REQUESTED** (first review), **APPROVED_WITH_WARNINGS** (re-review after fix pass 1, see below)

## Checks run
| Command | Result |
|---|---|
| `python3 studio/scripts/check_scope.py Origami ORIGAMI-037` | OK |
| `bash studio/scripts/verify_core.sh Origami` | PASS (735/735) |
| `python3 studio/scripts/check_meta.py Games/Origami/Unity` | OK |
| `git diff d777dd6..HEAD --stat` | CONTENT_SPECS.md, FEATURE_SPECS.md, the task file only |

## Acceptance criteria
| AC | Result | Evidence |
|---|---|---|
| CONTENT §6.7 popular price colour #C0301C + underline, matching WorldProps code | PASS | `Scripts/World/WorldPalette.cs:22` `PopularRed = (0xC0,0x30,0x1C)`; `Scripts/World/PriceTagsView.cs:31` `UnderlineWidth = 2, UnderlineGap = 3`; `:150-157` popular uses PopularRed + underline, otherwise `WorldPalette.Ink` (#2E170A). Calendar (`CalendarView.cs:97-117`) and desk book (`DeskBookView.cs:19`) still use #661710, so keeping it there is correct. §6.5 palette entry is right |
| F-007 AC-06 closing keys match DECISIONS and OrigamiApp input handling | PASS for keys, FAIL for the button (F-1) | `Core/Screens/ScreenFlow.cs` `ProcessKeys`: Seated → `GameKeys.Book` → `ToggleBook`; Escape falls through to `default: return false` (no close, no pause); Bookshelf → Escape/Interact/Book → `CloseBook`; Walking → Escape → `OpenPause`. `OrigamiApp.cs:190` skips `ProcessKeys` while dragging (Esc cancels the drag). The new "시험" sentence (seated + book open: Esc → still open, no overlay; B → closed) is right |
| Only the two design files changed | PASS | diff and check_scope |

## Findings

### F-1 (must fix): there is no "닫기" button while seated
- **Where:** `Games/Origami/Docs/design/FEATURE_SPECS.md` F-007 AC-06 (line 197): "앉음에서는 B 또는 책 화면의 \"닫기\" 버튼"; the same claim is in the 수정 5차 header line (line 10): "앉음 = B 또는 책 화면 닫기 버튼".
- **Problem:** The code does not match this. `Scripts/UI/OrigamiGui.cs:486-511` `BuildSideButtons` adds the `WorkshopTexts.Close` ("닫기") → `flow.CloseBook()` button **only in `WorkshopMode.Bookshelf`** (line 490-494). While seated, the only screen button that closes the book is the side button `WorkshopTexts.Book` ("책") → `flow.ToggleBook()` (line 509). That button is always shown while seated and is not part of the book screen. The book panel (`Scripts/Book/BookPanel.cs` `Press`, `BookButtonKind`) has only Contents, Buy, TurnBack and TurnForward buttons, so it has no close button at all. The task told the designer to use "panel close button", and DECISIONS row 75 says the same, but both are wrong about the code. Only the key part of row 75 was corrected (row 77).
- **Impact:** AC-06 is an [Unity] acceptance criterion that QA tests directly. A QA engineer following it would look for a "닫기" button in the seated book screen that does not exist, and would either report a false failure or have to guess. The task is meant to make this wording match the code, so this is a new factual error in the very sentence being corrected.
- **Fix (within scope):** In AC-06 and the 수정 5차 line, change the seated button part to the real one. For example: "앉음에서는 B 또는 오른쪽 버튼 줄의 \"책\" 버튼(`ToggleBook`, F-013), 책장 읽기에서는 Esc·E·B 또는 \"닫기\" 버튼". Optionally add "책장 읽기의 \"닫기\" 버튼" too, because that one does exist (`OrigamiGui.cs:492`).
- **For the Orchestrator (outside this task's scope):** DECISIONS row 75 ("앉아 있을 때는 B 또는 책 화면 '닫기' 버튼") has the same error. Correct it in an orchestrator commit.

### Note (no action needed)
- The CONTENT §6.7 underline wording "텍스처 2px, 숫자 아래 3px 띄움" matches `PriceTagsView.cs:156` (`bottom - UnderlineGap - UnderlineWidth .. bottom - UnderlineGap`).
- F-002 control table line 99 ("Esc 끌던 접기 취소") and line 100 ("책장 읽기에서는 Esc/E/B로 닫기") agree with the new AC-06 text.

## Side effects
Docs only. No code, test or meta changes. No rule values changed.

---

## Re-review after fix pass 1 (HEAD 88527b9, fix commit 8c4c139)
- **Verdict: APPROVED_WITH_WARNINGS**

### Checks run
| Command | Result |
|---|---|
| `python3 studio/scripts/check_scope.py Origami ORIGAMI-037` | OK |
| `bash studio/scripts/verify_core.sh Origami` | PASS (735/735) |
| `python3 studio/scripts/check_meta.py Games/Origami/Unity` | OK |
| `git diff d777dd6..HEAD -- Games/Origami/Docs` | CONTENT_SPECS.md (+3/-2), FEATURE_SPECS.md (+2/-1) only |

### F-1: RESOLVED
- `FEATURE_SPECS.md:197` (AC-06) now says: seated = B or the "책" button in the right button row (`ToggleBook`, F-013), with "책 화면 안에는 닫기 버튼이 없다"; bookshelf = Esc·E·B or the "닫기" button. The 수정 5차 line (`:10`) says the same.
- Checked against the code:
  - `Scripts/UI/OrigamiGui.cs` `BuildSideButtons`: Bookshelf adds only `WorkshopTexts.Close` ("닫기", `WorkshopTexts.cs:31`) → `CloseBook`. Seated always adds `WorkshopTexts.Book` ("책", `:40`) → `ToggleBook`, whether or not there is a sheet. Matches.
  - `Scripts/Book/BookPageView.cs` `BookButtonKind`: Contents, Buy, TurnBack and TurnForward only, so the book screen has no close button. Matches.
  - `Core/Screens/ScreenFlow.cs` `ProcessKeys`: Seated `Book` → `ToggleBook` (`:142`), `Escape` → `default: return false` (`:150`, no close and no pause). Bookshelf `Escape`/`Interact`/`Book` → `CloseBook` (`:155-158`). Walking `Escape` → pause (`:122`). `ToggleBook` = `CloseBook` while `BookVisible` (`:193-196`). Matches.
  - `Scripts/Gameplay/OrigamiApp.cs:190` skips `ProcessKeys` while a drag is in progress with no overlay, so Esc while dragging cancels only the drag (F-005 AC-17 `:160`). The only other `OpenPause` call (`:305`) is in a debug path. So "앉음에서 Esc ... 끌던 접기 취소에만" and the test "앉음 + 책 펼침에서 Esc → 책은 펴진 채, 덮개 없음; B → 책 닫힘" are correct.
  - The F-013 cross-reference is correct: the F-013 HUD list (`FEATURE_SPECS.md:293`) includes the seated "책" button.

### Re-check of the other claims in the diff
- CONTENT §6.7 price tag (#C0301C, 2px underline 3px below the number, otherwise ink #2E170A with no underline) and the §6.5 palette entries (#661710 for the calendar and desk book, #C0301C for popular prices only): unchanged since the first review and still match `WorldPalette.cs:22`, `PriceTagsView.cs:31,150-157`, `CalendarView.cs` and `DeskBookView.cs:19`. The CONTENT 수정 5차 header is correct.
- The acceptance criteria are met: AC 1 PASS, AC 2 PASS (keys and buttons now match `ScreenFlow`/`OrigamiGui`/`OrigamiApp`), AC 3 PASS (only the two design files changed in Docs. The other files in the diff are this report and the task file).

### Warnings (outside this task's scope, for the Orchestrator)
- **W-1** `Games/Origami/Docs/design/GAME_DESIGN.md:129` says "앉음에서는 B·닫기 버튼". This is the same error as F-1. The designer flagged it in the task notes. Impact: GAME_DESIGN and FEATURE_SPECS disagree. Fix: in a later doc task or an orchestrator commit, change it to "B 또는 오른쪽 '책' 버튼".
- **W-2** `Games/Origami/Docs/DECISIONS.md:75` says "앉아 있을 때는 B 또는 책 화면 '닫기' 버튼 ... (앉아서 Esc는 일시정지)". Both parts are wrong in the code. Row 77 corrects only the key part. Fix: add a correction row, or annotate row 75, in an orchestrator commit.

Neither warning blocks this task. FEATURE_SPECS, which QA tests against, is now correct.
