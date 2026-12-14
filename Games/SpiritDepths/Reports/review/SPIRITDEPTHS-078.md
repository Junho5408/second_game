# Review: SPIRITDEPTHS-078 (fx_sparkle frame cleanup)

**Result: APPROVED**

Base `8274546` → head `cbfd441`. Reviewer: code-reviewer.

## Scope
- Changed: `Unity/Assets/Game/Art/Resources/Art/fx.json` and the task file (status/result/notes only).
- `check_scope.py SpiritDepths SPIRITDEPTHS-078` → OK; `--role review` → OK; `--role qa` → OK.

## Verification
- `bash studio/scripts/verify_core.sh SpiritDepths` → PASS, 3557/3557.
- `python3 studio/scripts/check_meta.py Games/SpiritDepths/Unity` → OK.
- Independent checker: decoded all 14 sprites before and after. Ids and order are unchanged, and only fx_sparkle differs. In a scratch copy, removing a sparkle frame makes verify_core FAIL, so the tests load the real fx.json and enforce the sparkle shape.

## Acceptance criteria
1. fx_sparkle is still 3x3 with 3 frames. Frame 0 is a cross with white arms and a white centre (`.w./www/.w.`). Frame 1 is the same cross with neutral `g` arms and a white centre, so it is dimmer and not an X. Frame 2 is a single white dot. Palette `g` changed from #D8D8E0 to #B0B0B0. It is now neutral grey with no blue cast, so the particle tint decides the hue. The grey appears only in frame 1, the frame meant to be dimmer. — met.
2. Only fx_sparkle uses `g` (checked by script), so the palette change affects no other sprite. verify_core passes. — met.

## Checklist
- Spec/AC: met. Matches the 065 W-3 frame mapping: cross, then dimmer cross, then dot, with no rotation (P-10).
- Conventions/boundaries: content-only JSON change, no code, no new files (no `.meta` needed).
- Regressions: none. Same sprite ids, dimensions and frame count.
- Tests: the existing MediaValidator and ArtDataTests cover the format and sparkle shape. No test checks how each frame looks, but this content task's scope is fx.json only and none was required. The fx set tests are planned in SPIRITDEPTHS-077. This is a note, not a finding.

## Findings
None.
