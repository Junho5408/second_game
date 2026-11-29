# QA ORIGAMI-035: 기획 문서 최종 동기화 (밤 공방 실제 값)

- QA: qa-engineer
- Branch: worktree-agent-a6d3d83b1bc08da84, impl commit 1dcc0f6, base 1db86fb, review b4f7736 (APPROVED_WITH_WARNINGS)
- Verification items: `review` (pass). There are no `unity-*` items because this task only changes docs.
- Result: **PASS**, so the status is COMPLETED.

## Checks run
| Command | Result |
|---|---|
| `git diff --name-only 1db86fb HEAD` | `Docs/design/{CONTENT_SPECS,FEATURE_SPECS,GAME_DESIGN}.md`, `Reports/review/ORIGAMI-035.md` and `Tasks/ORIGAMI-035.json` only |
| `[Core]` lines re-extracted per design `.md` (`grep -F "[Core]" \| sha1sum`), comparing 1db86fb with HEAD | FEATURE_SPECS 82 lines, b165ecf5a76a = b165ecf5a76a. GAME_DESIGN 1 line, 49c76b7a1bc7 = 49c76b7a1bc7. CONTENT_SPECS and GAME_RULES have 0 lines. All identical |
| `git diff --quiet 1db86fb HEAD -- GAME_RULES.md balance_check.py` | untouched |
| CONTENT §6.1 block (`### 6.1` to `### 6.2`), sha1 before and after | 091f78ec… = 091f78ec… (identical) |
| `python3 studio/scripts/check_meta.py Games/Origami/Unity` | OK |
| `bash studio/scripts/verify_core.sh Origami` | PASS (735/735) |
| `python3 Games/Origami/Docs/design/balance_check.py` | exit 0 |

## Acceptance criteria

### AC-1: CONTENT §6.4 lighting table and §6.5 surface names hold the real values. **PASS**
I spot-checked these values against the code and the asset list myself:
- `NightLights.cs:57-58`: DeskLamp (1.95, 1.22, 1.95), 1.3 / 3.0 m / 70°, shadowed (l.158 `true`). Matches §6.4.
- `NightLights.cs:77-78`: Fire (−3.85, 0.45, −1.4), 3.0 / 7.5 m, flicker 0.15 at 0.5–2 Hz, unshadowed (l.161 `false`). Matches.
- `NightLights.cs:89-90`: Candle (−3.85, 1.25, 2.7), 2.0 / 3.5 m, ±8 % at 1–3 Hz. Lantern l.82-83 (3.3, 2.0, −2.3), 2.3 / 3.5 m. Colours l.94-96 (#FFB36B, #FF8A3D, #FFA552, #FFC27A, #8FA8D8, #6FB7C8). Accent (2.5, 2.45, −1.9) aimed at (2.5, 1.0, −2.3). MaxShadowedLights 2, ShadowStrength 0.9, ShadowDistance 12, ProbeIntensity 0.8, Ambient #0A0806. All match.
- Moon shaft and pool opacities 0.035 / 0.05 match `WorkshopView.cs:206` (`MoonShaftAlpha`, `MoonPoolAlpha`).
- `PostVolume.cs:33-35`: PostExposure 0.75, Bloom 1.5 / threshold 1.5, Vignette 0.4. Matches the §6.4 last bullet.
- §6.5 against `Art/ASSETS.md`: `painted_plaster_wall` replaces `plastered_wall_02` (l.61, same reason, `_Color` (1.00, 0.86, 0.64)). `Carpet015` at 1280 px/m gives ≈ `#46201A` (l.114). `fabric_pattern_05` is rejected (l.80). `dark_wooden_planks` and `red_brick_03` are at 256 px/m (l.60, 62). `rough_pine_door` (l.109). `Paper003` mean 0.97 with no ×0.85 (l.18, 63). `book_pattern` (l.117). All match.

### AC-2: F-007 AC-06 closing wording. **PASS** (Low wording note)
- `Core/Screens/ScreenFlow.cs:152-158`: in Bookshelf mode, Escape, Interact (E) and Book (B) all call `CloseBook`. This matches "책장 읽기에서는 Esc·E·B".
- `ScreenFlow.cs:133-150`: in Seated mode, B calls `ToggleBook` and there is no Escape case. `OrigamiGui.cs:486` adds the book panel Close button, which calls `flow.CloseBook()`. This matches "앉음에서는 B 또는 책 화면의 닫기 버튼".
- The desk-book click is gated by `PointerOverGui` (`InputReader.cs:78`, `WorldProps.cs:128` `!p.OverGui`), so a click on the book panel covering the desk book does not close the book. This matches the AC and DECISIONS 2026-11-29 (l.73).
- The lead clause "기본 수단은 B·Esc" copies the task criterion and DECISIONS l.73 word for word. Seated Esc does nothing to the book, and the parenthetical states this correctly per mode. This is the same issue as review W-1. It is a Low-severity wording follow-up for the next design pass, not a defect against this task's criterion. No bug is filed.

### AC-3: F-003 AC-05 west points, with no change to [Core], rules or values. **PASS**
- The chair point (2.5, 0.8) is in CONTENT §6.1 l.247. Moving 1.1 m and 1.3 m west (−x) gives (1.4, 0.8) and (1.2, 0.8), as written in the AC. This matches DECISIONS l.54, including the reasons (south is in counter range, north is inside the table box).
- Apart from adding the direction, the AC text is unchanged (checked with diff). The [Core] hashes, GAME_RULES, balance_check and §6.1 are identical (see the table above).

## Bugs
None. Review W-1 (wording) and W-2 (DECISIONS remark, owned by the Orchestrator) remain Low follow-ups, both confirmed above.

## Tests added
None. This is a docs-only task, so no testable code changed.

## Untested areas
- I did not re-check every value in §6.6 and §6.7 or in the GAME_DESIGN 12 polish values. The review checked them, and I only spot-checked §6.4 and §6.5.
- Rendered appearance is out of scope. This task makes no Unity claims.
