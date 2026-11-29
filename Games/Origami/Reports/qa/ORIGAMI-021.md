# QA ORIGAMI-021: first-person night lamp-lit workshop design (docs only)

- QA: qa-engineer, 2026-11-29
- Branch: worktree-agent-a089949fdc8cb7ba0, HEAD 02d2cfc (impl b32c43b + fix a2484e5, base b5001fe)
- Inputs: AGENTS.md, Tasks/ORIGAMI-021.json (6 AC, verification `review`), Reports/review/ORIGAMI-021.md (re-review APPROVED_WITH_WARNINGS), DECISIONS 2026-11-29 rows 48-51, Docs/design/{GAME_DESIGN,FEATURE_SPECS,CONTENT_SPECS}.md
- Scratch scripts: `/tmp/claude-0/-home-user-second-game/636884ad-8c21-5cae-9861-9592d708d5ff/scratchpad/qa21/check.py`, `old.py`

## Result: **PASS** (status COMPLETED, `qa=pass`)

All 6 criteria are met. No Critical, High or Medium defects. There is one Low spec ambiguity (BUG-ORIGAMI-021-1) and one wrong number in the review report. Neither blocks the task. W-6 (folded paper overlapping the stack and book) is the Orchestrator follow-up the review already recorded. QA did not count it as a failure.

## Objective checks (run independently)

| Check | Command / method | Result |
|---|---|---|
| [Core] lines unchanged | `grep -F '[Core]'` per design file, b5001fe vs HEAD, `diff` | FEATURE_SPECS: 81 old lines, 0 removed or changed. The 1 added match is the "수정 3차" header note, not an AC. GAME_DESIGN: 0 old lines, 1 added (header note). CONTENT_SPECS and GAME_RULES: 0 and 0 |
| [Core] lines under the same `### F-xxx` heading | awk heading-prefix, then `diff` | identical except the header note |
| GAME_RULES.md, balance_check.py, tools/, Docs/tech, Unity/ | `git diff --stat b5001fe..HEAD -- …` | empty (untouched) |
| CONTENT_SPECS hunks only in §6 | `git diff -U0` hunk headers | all hunks at old lines 236-256 (§6). §1-§5 and §7-§9 are unchanged. The §6.1 furniture boxes, interaction points, start position and radius are unchanged; only the window and door decoration text changed and a fireplace row (decoration) was added |
| Balance | `python3 Docs/design/balance_check.py econ` | `경제 검증 OK` |
| Core regression | `bash studio/scripts/verify_core.sh Origami` | PASS, 735/735 |
| Meta | `check_meta.py Games/Origami/Unity` | OK |

## Acceptance criteria

| # | Criterion | Verdict | Evidence |
|---|---|---|---|
| 1 | GAME_DESIGN "시점과 공간" rewritten (first person, no model, night lamp-lit workshop, per research and DECISIONS) | **pass** | The new section states first person at eye height 1.55 with no body, hands or shadow, and gives 3 reasons tied to DECISIONS 2026-11-29. It also covers the closed 8×6 room, the light list, "the room shows information", sound, and "always night". The scope and phase tables were updated, and old decision 1 (quarter view) is struck through. This matches critique C4 (FOV 60), no fog and no hands |
| 2 | F-002: view-relative WASD, mouse look, FOV 60 vertical, eye 1.55, ±80°, no bob or lag, cursor-lock table, AC-02/03/04/04b restated, AC-06 replaced | **pass** | All items are present. Yaw and pitch conventions are defined, and look input is given in degrees after sensitivity, so tests can inject it directly. The cursor table is 6 modes × 2 overlay states = 12 cells, and Ended is included. AC-06 checks every frame: camera = (x, 1.55, z) ±0.01, height ±0.001, roll 0. The numbers check out (below) |
| 3 | F-003 AC-05 centre dot + highlight (1.2 m kept), AC-06 stand-up spot unchanged, sitting = 0.6 s smooth move | **pass** | Dot 4 px/`#E9E7E1`/0.8, which becomes gold at 8 px on a bounds hit. The target follows R-004 for all 4 yaws. AC-06: arrival within 0.6 s (+0.1) at the fold pose with FOV 50 ±0.1. At 0.3 s the camera is 0.355 m from both the start and end positions (> 0.05). Stand-up returns to (2.5, 1.55, 0.2), yaw 180. See BUG-1 for the direction of the 1.1 m / 1.3 m offsets |
| 4 | F-007 AC-06, F-010 AC-06, F-011 AC-07, F-013 AC-03 (HUD = coin + money; day, paper and popularity shown by objects) | **pass** | F-010 AC-06 example 8(★2)·4(★1)·12(★3) = house on day 1 (plane is popular) matches the §5 table and F-011 AC-03 (24). The chalkboard "×1.5" = POPULAR_PCT 150. F-013 AC-03 gives concrete calendar states (new run: 0 X and a circle on day 1; after 3 `Night`s: X on days 1-3 and a circle on day 4) and stack counts 5 → 4 → 0, each with a frame bound. F-007 AC-06 defines click precedence for a drag that starts on the paper |
| 5 | CONTENT_SPECS §6 revised (closed room, lights, surfaces, fireplace, SFX, world text = digits and icons) | **pass** | §6.2 closed room (full-height south wall, ceiling and beams, a real window hole, night-sky plane 0.6 m outside). §6.4 has 6 lights plus ambient (2 shadowed, moon unshadowed with a beam card, flicker from a fixed seed). §6.5 surfaces with CC0 sources. §6.6 fireplace recessed (x ∈ [−4.4, −4.0], room side ≥ −3.85). §6.9 has 15 SFX IDs, ≤ 3 MB, CC0. §6.7 allows only digits and icons (× and . allowed) |
| 6 | [Core] ACs unchanged, no rule or number changes | **pass** | See objective checks |

## Testability review (from a test author's view)

The new and changed ACs give inputs, numbers and tolerances, and their outcomes are deterministic. Movement tests take key input and duration. Look tests inject degrees directly. The cursor table is a pure function. The viewport checks fix the aspect ratio (16/9) and the camera pose. Flicker uses a fixed seed. Points that need a decision in 023 (architect) rather than a design change:
- F-014 AC-01 ("1 m louder than 6 m") and the sound counts: these need the sound-request log or AudioSource-settings hook that the F-014 note hands to 023 (review W-5). They cannot be tested headless as written. This is untested here and is a design-to-architecture hand-off.
- F-002 AC-09 (losing window focus): PlayMode has to simulate focus loss (e.g. by calling the focus handler). 023 should name the hook.
- F-014 AC-03 counts a fold sound "at the end of the fold animation". The test must go through Runtime input, or the hook must log the sound, not just call Core `Fold`.
- F-002 AC-10, F-013 AC-05 and F-014 AC-06 are user playtests and cannot be automated, as stated in the specs.

### Numeric spot checks (scratch `check.py`; yaw 0 = +z, 90 = +x; right = yaw + 90)
| Example | Spec | Computed |
|---|---|---|
| F-002 AC-02: yaw 90, W 1.0 s | x +3.0, z ±0.05 | (−1.6, 0) → (1.4, 0.0) |
| F-002 AC-02: yaw 90, D 0.5 s (right = south) | z −1.5 ±0.1 | (−1.6, −1.5) |
| F-002 AC-02: yaw 45, W 0.5 s | x and z each +1.06 ±0.1 | +1.0607, +1.0607 |
| F-002 AC-03: W+D 0.5 s at yaw 0, 90, 225 | 1.5 ±0.1 | 1.500 each. Ends (−0.539, 1.061), (−0.539, −1.061), (−3.1, 0.0); all clear of the furniture boxes and walls |
| F-002 AC-04: yaw 90, S | west wall −3.7 | direction (−1, 0). Clamped by −4 + 0.3. The fireplace is not a Core obstacle, and z = 0 lies outside the fireplace's z ∈ [−2.1, −0.7] |
| F-014 AC-02: footsteps over 3.0 m, one per 0.7 m | 4 ±1 | 4 at 30, 60 and 144 fps |
| Seated pose (paper (2.5, 0.75, 1.6), distance 0.44, pitch 58°, FOV 50) | camera ≈ (2.5, 1.123, 1.367) | (2.5, 1.1231, 1.3668) |
| Stack tag (2.72, 0.76, 1.47) viewport x / y | in [0.02, 0.98] at 16:9 and 16:10 | 16:9 **0.866** / 0.810; 16:10 0.907; 4:3 0.988 (outside, as the doc says: "not guaranteed") |
| Desk book (2.28, 0.765, 1.6) viewport x / y | in [0.02, 0.98] | 16:9 **0.189** / 0.480; 16:10 0.155; 4:3 0.086 |
| Calendar (3.95, 1.50, 0) from start eye, yaw 90, FOV 60 | in the viewport, "head-on" | (0.500, 0.508) |
| Chalkboard (2.5, 1.65, −2.97) from stand-up eye, yaw 180 | "head-on" | (0.500, 0.473) |

My projection model reproduces the reviewer's first-pass table exactly for the old positions (book 0.105 / 0.061 / −0.027, tag 0.966 / 1.017 / 1.121; `old.py`). The doc cites only the 16:10 values (0.907 and 0.155), and these match. The re-review's **16:9** figures (tag 0.944, book 0.124) are wrong. A wider aspect must move both props toward 0.5, and the correct values are 0.866 and 0.189. This error is in the review report only. The design has more margin than the review states, so no design change is needed.

### Cross-document consistency
GAME_DESIGN, FEATURE_SPECS and CONTENT_SPECS agree on these values: eye 1.55, FOV 60/50, ±80°, a 0.6 s smoothstep, the stand-up pose (2.5, 0.2) at yaw 180, the dot size and colours, the cursor rule (locked only when walking with no overlay), the HUD (coin + money), world objects with digits and icons only, the stack and book at ±0.22, the 16:9 reference, footsteps every 0.7 m, and SFX ≤ 3 MB, CC0, no music. GAME_RULES (unchanged) has no third-person or camera wording that conflicts. Its "캐릭터" is redefined by the FEATURE_SPECS header as the invisible body. No contradictions found.

## Bugs

### BUG-ORIGAMI-021-1 (Low): F-003 AC-05 does not fix the direction of the 1.1 m / 1.3 m test offsets
- Feature: F-003 AC-05 (FEATURE_SPECS line 107). The same wording existed before this task; this task extended the AC with "other targets not highlighted".
- Preconditions: walking with no overlay. The test puts the player 1.1 m or 1.3 m from the chair interaction point (2.5, 0.8).
- Reproduction (`check.py`, R-004 ≤ 1.2 m):
  - South, 1.3 m → (2.5, −0.5): the counter point (2.5, −1.5) is 1.0 m away and in range.
  - North, 1.1 m → (2.5, 1.9): inside the table floor box (z ∈ [1.15, 2.05]), so the player cannot reach it.
  - South, 1.1 m: the counter is exactly 1.2 m away and in range (the table still wins as nearest).
- Expected: every choice of offset satisfies "1.3 m → no prompt, no highlight, E does nothing".
- Actual: in the south direction, "E: 판매대 보기" shows and E opens the counter view, so the AC fails for that choice. East and west (3.6/3.8, 0.8) and (1.4/1.2, 0.8) work cleanly.
- Workaround / fix: the test author uses the west offset (1.4, 0.8) and (1.2, 0.8). Recommended one-phrase design touch: "서쪽(−x)으로 1.1m / 1.3m".
- Reproducibility: always (pure geometry).

### Not a QA failure (already tracked)
- Review W-6: folded paper can overlap the desk stack and book, and click precedence when paper covers the book is undefined. The Orchestrator should take this into 023 or 027 before `PaperStackView`/`DeskBookView` are built.
- The review's list of renumbered or retargeted tests and docs (old F-013 AC-03 → AC-04, F-002 AC-06 PlayMode tests now invalid, camera blend 0.5 → 0.6 in ARCHITECTURE/INTERFACE_CONTRACTS) still applies to 023 and 025.

## Tests added
None. This is a docs-only task, and no production behaviour changed. The [Unity] ACs will be implemented and tested in 023 to 027.

## Untested areas
- Every [Unity] AC: no implementation exists yet. Testability was reviewed on paper only.
- Lighting brightness targets (mean 0.08-0.20) and visual quality: these are left to the 022 and 026 screenshots.
- The F-014 audio verification method is still open for 023.
