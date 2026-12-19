# Review SPIRITDEPTHS-070: UI skin (DS-33 ui_chrome, 37 ids) and title art (DS-33 title, 6 ids)

**RESULT: APPROVED_WITH_WARNINGS** (re-review, round 2)

- Base `42b9f14`. Round 2 reviewed fix commit `808d502` (ui.json, README) and `503ad4a` (task file). Branch `worktree-agent-ac7ab25cfdbd74e07`.
- `check_scope.py SpiritDepths SPIRITDEPTHS-070` → OK.
- `verify_core.sh SpiritDepths` → PASS (3614/3614, which includes the Core `ArtDataTests` outline/size checks).
- `check_meta.py Games/SpiritDepths/Unity` → OK.
- The fix changes only `ui_frame_bar`, `ui_frame_slot` and two README rows/notes. The other 35 ui_chrome ids, the 23 DS-31 sprites and title.json are unchanged since round 1, so the round-1 checks still hold for them (ids/sizes/frames, P-51 window colours and AC-03 pixels, P-59 hotspots, P-61 busy frames, P-63 title layers and seams, originality versus SPD).
- Checker findings for this round: none were supplied.

## Round 1 required items: status

| Item | Round 1 | Round 2 status | Evidence |
|---|---|---|---|
| R-1 `ui_frame_bar` danger frame invisible | required, in scope | **Resolved** | Ring 0 is now `D` #B5A47E, with `k` #1B1426 only at the 4 corner pixels and the #0A0D16 track kept. Multiplying by #FF6B5A (`UiSkin.cs:309`) gives #B5442C, against #B5A47E for the normal frame. R−G is 0x71 for danger and 0x11 for normal, so the danger frame passes the 087 follow-up check (red exceeds green by at least 0x40, normal does not). Four `k` pixels satisfy the outline test (`verify_core` passes). |
| R-2 README `ui_icon_focus` text | required, in scope | **Resolved** | The README now describes the art correctly: a 1 ap `k` ring, a 4×4 #E04848 plate and a 2×2 centre. It also explains the 5U sampling. I re-sampled rows/cols 0,2,4,5,7 and got `.rrr.`/`.rwr.`/`.rrr.`, which matches the text "the ring disappears and a 3×3 red/white blob is left". It points to R-5 / 087. |
| R-3 busy art frozen at frame 0 | high, outside scope, merge gate | **Routed** → SPIRITDEPTHS-087 AC "R-3 (P-61)" (developer, BACKLOG, depends on 070). See W-R3. |
| R-4 slot/toast fill alpha | decision needed | **Decided: route (a)** → 087 AC "R-4(a)", which asks for alpha 89/242 on the art path plus a PlayMode test. 070 art needs no change. |
| R-5 focus icon at 5U | outside scope | **Routed** → 087 AC "R-5 (P-50)", which draws it at 8U×8U with a size assertion. |
| W-1 two-tone slot inner line | optional | **Resolved**. The inner ring is `H` #2F2940 all the way round (P-51). |
| W-2 completeness test | follow-up | **Routed** → 087 AC "W-2". |
| W-3 stale doc comment | follow-up | **Routed** → 087 AC "W-3". |

SPIRITDEPTHS-087 exists on the main checkout (`fad7d82`, `fa76e49`). It is not on this branch, which is expected because orchestrator task planning lives on main.

## Remaining warnings

### W-R3 (high; merge/release gate; Orchestrator): do not ship 070 without 087
- **Location**: `Scripts/UI/Hud/HudLayer.Dynamic.cs` `Busy()`, as described in round-1 R-3.
- **Problem**: The R-3 regression is unchanged on this branch. With the `ui_busy` art loaded, the P-61 indicator shows frame 0 and does not turn, and CI tests stay green (`P61_AC03` checks only `.Text`). 087 depends on 070, so 070 will reach main first.
- **Impact**: Any Windows build cut from main between the merge of 070 and the merge of 087 has a still busy indicator. The R-4 opaque fills ship with it.
- **Recommendation**: Treat 070's Unity CI pass as compile/test evidence only. Merge 087 before any playtest build or milestone report, as the routing note already says ("merged together with 070"). Do not report the P-61 look as done until 087 is COMPLETED.

### N-1 (informational, playtest): normal bars now have a light frame
All bar frames (party HP, exp, light gauge, boss bar) now show a #B5A47E ring where the code fallback had a dark #463B2C ring. P-51 gives no bar-frame colour, and the toast border already uses this colour, so this is not a defect. Include it in the playtest "readability/look" checklist. If it reads as too bright, the danger route (b) from round 1 (replace the ring with #E8402E instead of multiplying) would allow a dark normal ring again.

## Round 1 history (summary)
Round 1 (`dab0ef4`/`c7e940a`) was CHANGES_REQUESTED.
- In scope: R-1 (medium), the bar frame had no light pixel, so `BarFrameDanger` was invisible; R-2 (low), the README described `ui_icon_focus` wrongly.
- Outside scope: R-3 (high), busy art frozen at frame 0; R-4 (medium), P-51 slot/toast fill alpha lost on the art path; R-5 (medium), the focus icon was drawn at a non-integer 5U.
- Warnings: W-1, the two-tone slot inner line; W-2, no completeness test for ui_chrome/title; W-3, a stale `P51_AC03` comment.
- Pre-review dispositions: contract-01/correctness-2/tests-unity-01 went to R-4, contract-02/correctness-3 to R-5 and R-2, contract-03 to R-1, contract-04 to W-1, correctness-1 to R-3, tests-unity-02 to W-2 and tests-unity-03 to W-3.

## 계약 갱신 필요
없음. This task adds data only and no public API. Because R-4 route (a) was chosen (087), the architect should record the art-path fill-alpha rule (Slot a=89 #000000, Toast a=242) under IC-21h `UiChrome` at the next contract sync. R-1 used the in-scope route (a), so the multiply rule for `BarFrameDanger` is unchanged and needs no contract edit.
