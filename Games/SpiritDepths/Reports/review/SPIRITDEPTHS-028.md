# Review — SPIRITDEPTHS-028 (bar text contrast, HUD-safe camera, one-line bar buttons)

- Base commit: f575edb · Reviewed commits: 88ad223 (implementation), 022d774 (status)
- Result: **APPROVED_WITH_WARNINGS**

## Checks run
| Command | Result |
|---|---|
| `python3 studio/scripts/check_scope.py SpiritDepths SPIRITDEPTHS-028` | OK |
| `bash studio/scripts/verify_core.sh SpiritDepths` | PASS (1837/1837) |
| `python3 studio/scripts/check_meta.py Games/SpiritDepths/Unity` | OK |

Unity has not compiled or run this change; `unity-compile` / `unity-playmode` remain for CI.

## Acceptance criteria
1. **Bar text contrast**: the fills are darker now (`UiPalette.FillHp/HpLow/Light/LightDim/Exp/FillDanger`). Text is white (`UiPalette.BarText`) with a 1 px drop shadow (`UiStyles.BarTextShadow` = 19). The shadow is drawn before the text in `UiItems.AddMeter`. White text has a WCAG contrast of at least 4.5:1 on every fill and track. The independent calculation gave 4.81 to 19.4; the old light fill was about 1.13. `T028_BarTextContrastsWithEveryBarColour` computes the ratio from the style colour and the skin texture, and `T028_TheLightGaugeTextIsDrawnWithItsShadowOverTheFill` checks the draw order. Met.
2. **Camera / HUD**: `UiLayout.BoardSafeArea` is a single conservative rectangle that no HUD panel covers. `CameraRig.Follow` keeps the hero's cell inside it, one axis at a time, after the edge clamp. It is continuous, so the camera does not jump. The safe area is cached per screen size, so nothing is allocated per frame. Tests:
   - `CameraRigTests` covers 5 resolutions × 5 map sizes × every cell × 4 mid-move positions.
   - Away from the edges the hero stays centred.
   - The four map corners are checked through the app with the real HUD items.
   - A null camera or a 0×0 screen does nothing.
   The independent simulation found 0 failures with the new code and 17,654 with the old code. Met.
3. **One-line bar buttons**: the buttons use the new `UiStyles.BarButton` style (24): `wordWrap = false`, padding 4/4. They are 84 reference px wide (was 76). `T028_BottomBarButtonLabelsFitOnOneLine` checks the estimated text width against the inner width at 5 sizes. `T028_TheHudButtonsUseTheOneLineBarStyle` checks that the HUD uses the style. Met.

F-024 AC-02 still holds: the bar is 829 px wide at 1024 px and 1038 px at 1280, and the log ends above the bar. The existing `HudTests` and `UiLayout` tests are unchanged and consistent with the new layout. Style IDs 19 and 24 are unused elsewhere. `CameraRig` (Gameplay) now references `UiLayout` (UI); both are in the same Runtime assembly, so this is not a circular reference.

## Findings
**W-1 (docs drift, follow-up)**
- **Location:** `Docs/tech/INTERFACE_CONTRACTS.md` IC-18 (around line 2733, `CameraRig`) and `ARCHITECTURE.md` §9.
- **Problem:** the documented camera rule ("stops at the map edge, small map centred") no longer describes the behaviour. The hero cell is now also kept inside `UiLayout.BoardSafeArea`, so a dark margin can appear under the HUD near a map edge. The new public members `UiLayout.BoardSafeArea`, `CameraRig.SafeArea`, `UiLayout.BarButtonWidth`/`SafeAreaGap` and `UiStyles.BarTextShadow`/`BarButton`/`BarButtonPadding` are not documented. Docs are outside this task's `file_scope`; the developer recorded this in the task notes.
- **Impact:** a later task that reads only the docs could reintroduce the plain edge clamp.
- **Fix:** add an architect follow-up task to update IC-18 and ARCHITECTURE §9.

**W-2 (test margin)**
- **Location:** `Tests/PlayMode/Screens/HudReadabilityTests.cs`, `T028_BottomBarButtonLabelsFitOnOneLine`.
- **Problem:** the test would also pass with the old 76 px width (about 53 px of room against about 52 px needed at 1024×720). The text width is a 1-em-per-Hangul estimate, not a measurement with `GUIStyle.CalcSize`.
- **Impact:** the extra 76→84 width is not protected by a test. `wordWrap = false` alone already prevents the two-line wrap. With a real font wider than 1 em per glyph, the label could be clipped without the test noticing.
- **Fix (optional):** when a font is available in PlayMode, also check `style.CalcSize(new GUIContent(label)).x <= room`. Otherwise check the CI screenshot.

**W-3 (cosmetic)**
- **Location:** `UiSkin.LabelStyle`, case `BarTextShadow`.
- **Problem:** the shadow is offset with padding (3/1, 2/0), so its content area is 2 px shorter than the text's.
- **Impact:** on the 11 px experience bar at 1024×720, the top of the shadow may be clipped about 1 px early. This is cosmetic only.
- **Fix:** check the CI screenshot; if it shows, offset the label rect instead of the padding.

## Conclusion
All three acceptance criteria are implemented and tested. No correctness, performance or scope problems were found. Next status: AWAITING_UNITY (`unity-compile`, `unity-playmode`).
