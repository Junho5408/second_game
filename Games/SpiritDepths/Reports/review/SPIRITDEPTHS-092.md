# Review: SPIRITDEPTHS-092 (P-51 flat-fill guard and UiItem doc comment)

**Result: APPROVED**

Reviewed: commits f1150ed and a55b756, diffed against base e5b7fd1.

## Verification
| Command | Result |
|---|---|
| `python3 studio/scripts/check_scope.py SpiritDepths SPIRITDEPTHS-092` | OK |
| `bash studio/scripts/verify_core.sh SpiritDepths` | PASS 3618/3618 |
| `python3 studio/scripts/check_meta.py Games/SpiritDepths/Unity` | OK |

Changed files: `Tests/EditMode/Core/MediaData/ArtDataTests.cs` (+134), `Scripts/Systems/UiItem.cs` (one comment line moved), and the task json. All are inside file_scope.

## Checklist
1. **Spec / AC.**
   - AC1 is met.
     - `P51_TheSlotAndToastFillIsOneFlatColourOffTheBorder` checks `ui_frame_slot` and `ui_frame_toast`:
       - every pixel in ring 2 and above equals the centre colour (full RGBA);
       - the centre colour appears nowhere in rings 0–1;
       - the centre is opaque.
     - The companion test checks fixtures for each failure case: a border drawn in the fill colour (ring 1 and ring 0), a dithered fill, a centre highlight and a transparent centre. It also has a clean control, a different flat fill colour.
   - AC2 is met. The 064 `WithSound` summary now sits on `WithSound`, and `Tint` keeps its 067 summary. No code changed.
   - AC3 is met. verify_core passes, and no other files changed.
2. **Matches the Runtime.**
   - The fill pick `px[(n/2)*n + n/2]` from `Render(s, 0)` (frame 0, top-first) is the same as `UiChrome.ArtFillAlpha` (`Scripts/UI/Kit/UiChrome.cs:127-138`).
   - Both sides compare all four channels.
   - Ring is `min(x, y, w-1-x, h-1-y)`. In the shipped art, ring 0 is the outline `k`, ring 1 the inner line `H`/`D`, and ring 2 and above the fill `R`/`G`, which matches the rule.
   - One intentional difference: the runtime silently skips a transparent centre, while the guard reports one. That is correct for a guard.
3. **Boundaries.** The test stays in Core tests and uses only existing helpers (`LoadArt`, `ReplacingSprites`, `SpriteJson`, `I`, `Hex`). It has no UnityEngine and no C# 10+ syntax. Every assert is on the W-03 allowlist (`IsEmpty`, `AreEqual`, `IsTrue`, `CollectionAssert.AreEqual`).
4. **Invalid states.** The helper reports a missing piece, a non-square piece and a transparent centre instead of throwing. `WithUiPiece` asserts that the fixture was loaded.
5. **Performance.** Nothing to note; the test only scans two pixel grids of 100 pixels or fewer.
6. **Duplication.** None. The helper is small and private to the test class.
7. **Regressions.** None. The production change is a doc comment only. All 3618 Core tests pass.
8. **Test strength.**
   - The exact message lists (`CollectionAssert.AreEqual`) prove that the swapped fixture was actually checked.
   - The commit body records two mutation tables:
     - Table A: 8 of 9 ui.json mutants are killed. The one survivor is M7, the flat-recolour control, which is meant to survive.
     - Table B: all 4 helper mutants are killed.
   - The independent checker's extra helper probes (fill picked off-centre, ring threshold changed, ring measured one-sided) were also killed.
   - Two probes survived: rendering the last frame instead of frame 0, and comparing RGB only. Both are equivalent today, because every piece has one frame and every DS-30 palette colour is opaque.

## Findings
No blocking findings and no warnings. Two notes that need no action:
- `ArtDataTests.cs`, the summary of `P51_TheSlotAndToastFillIsOneFlatColourOffTheBorder`: "border (rings 0–1)" means the drawn border lines. It does not mean the 9-slice border width of 3 (UiChrome.Border, P-51). The wording could be read either way, but it causes no behaviour impact. Optional: reword it as "outline / inner line (rings 0–1)" in a later doc tidy.
- `ArtDataTests.cs`, `static readonly string[] FlatFillPieces`: CODING_CONVENTION §1.4 targets Core state, and Core tests already have many such fields. This follows the existing precedent, so it is not a problem.

## Status
APPROVED → AWAITING_UNITY, because the verification list has unity-compile and unity-editmode.
