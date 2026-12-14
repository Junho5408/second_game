# Review: SPIRITDEPTHS-056 — 느낌 개편 기획 B: 연출 명세서 PRESENTATION_SPECS.md

- Reviewer: code-reviewer
- Commits: cfc8534, 72b8d9e, 5971fae (base 2cffac9)
- Round 1 result: **CHANGES_REQUESTED** (history below)
- Round 2 result (fix round 1, d3f257d/d563c3a): **APPROVED_WITH_WARNINGS** (see "Round 2" at the end)

## Checks
| Command | Result |
|---|---|
| `python3 studio/scripts/check_scope.py SpiritDepths SPIRITDEPTHS-056` | OK |
| `bash studio/scripts/verify_core.sh SpiritDepths` | PASS (3322/3322; doc-only task, no regression) |
| `python3 studio/scripts/check_meta.py Games/SpiritDepths/Unity` | OK |

Changed files: `Docs/design/PRESENTATION_SPECS.md` (new, 1723 lines), task file (status/notes).

Cross-check basis: the 055 worktree `agent-afe14d2e23b81d785`, i.e. HEAD `0fc5a58` (fix round 1, R-8: adopt minimal
rebinding) plus its uncommitted FEATURE_SPECS/GAME_RULES/CONTENT_SPECS edits. 055 is still in its own fix round, so
anything that depends on its exact wording has to be re-checked once 055 lands.

## Overall
The document is thorough and mostly well built. It has numeric timings, easing curves, colours, sizes, a Core-event SFX
table, a music plan, fallbacks before the art exists, and an appendix mapping all 94 items. The problem is that 056 was
written against an older picture of 055. 055 now fixes flow, text slots and tags in several places where P contradicts it,
and some ACs in each document cannot pass together. A few P ACs also fail on their own geometry. Per the review rule for doc
tasks, a gap that forces an implementer to guess, or a pair of ACs that cannot both pass, is CHANGES_REQUESTED.

Ownership rule used below: 055 owns flow, input and text (PRESENTATION §0 header and §14.1 #11 say so), so by default
**PRESENTATION_SPECS changes**. Where reconciling is a real design choice, the doc to change is named and the Orchestrator
should record the decision in DECISIONS.md.

## Required fixes (high)

**R-1 Defeat/victory skip contradicts 055.** (pre-review consistency-01, testability-01, original-01; extended)
- P-23 input paragraph (l.661) and P-23 AC-04 (l.667): a confirm input after 0.60 s skips to the end state.
- P-25 input (l.700) and P-25 AC-04: "1.00초 뒤 확인 입력은 건너뛰기". 055 F-029 7 says the victory screen likewise has
  "건너뛰기 없음", and the input during the boss banner before it is dropped. This victory half was not a separate pre-review
  finding; I am adding it.
- 055 F-029 6 / AC-08 / F-027 2 ("건너뛰기는 하지 않는다") / AC-24 say input does nothing. The ACs cannot both pass.
- Fix (PRESENTATION_SPECS): remove both skips. Rewrite P-23 AC-04 and P-25 AC-04 as "Enter at 1.00 s / 2.00 s changes
  nothing, and the timeline continues". Keep the 0.9-alpha button gate. If a skip is wanted, 055 F-029 6/7 must change
  first, and the Orchestrator decides.

**R-2 P-57 edge tags do not match 055 F-028.** (consistency-03, testability-03, coverage-01, original-02)
- P-57 (l.1217-1232) has 4 tags (공격·위험·줍기·재개). 055 F-028 has 5 (위험·공격·발밑 아이템·**계단**·이어 가기). The stairs tag
  has no show rule, tint, icon, slot order or AC. F-028 AC-23 needs it.
- P-57's attack tag and aim marker use `World.LastHeroTargetId`, else the nearest wild. F-028 uses the Runtime **공격 대상**:
  the Tab or danger-tag choice first, then the F-022 default (distance → hp% → spawn). F-028 also hides the marker during
  cursor modes and cards.
- P-57 makes a danger-tag click pan the camera with Exp(k=8), and AC-02 has it go first to the nearest wild. In F-028 the
  click is Tab: the next target in the list, with the camera moving only when that target is off-screen (F-028 AC-21).
- P-60 sizes the tag column "최대 4개", §11.5 has no stairs icon, and "055가 재개를 채택하고" is stale (055 adopted resume).
- Fix (PRESENTATION_SPECS): rebuild P-57 on F-028's 5 tags (order, tints, stairs icon, either reusing `ui_stairs_hint` or
  adding a new 8×8 icon to §11.5). Make the attack tag and marker point at the F-028 공격 대상. Make a danger click equal Tab,
  with the camera following 055's off-screen rule. Size P-60 for 5 tags. Rewrite AC-02/AC-04 and add a stairs-tag AC.

**R-3 055 text blocks have no slot in the card, banner, defeat and victory layouts.** (consistency-04/05/06, testability-07,
original-10 a/c)
- P-20 (l.596, AC-02 l.606): the boss-floor title is "<지역명>의 깊은 방" and the progress line is always "N층으로 내려가는 중".
  055 CONTENT §16.3 and F-029 AC-04 use title "이끼 굴" plus a boss **보조 줄**, and "빛샘을 찾아 내려가는 중" for a new run.
  P also puts the story box above the progress line, while §16.3 puts it below. The continue prompt is "계속 (Enter)" and
  accepts Esc, while §16.3 and F-029 4 use "Enter · Space · 클릭: 계속" with Enter, Space and click only.
- P-22: every banner is one line. CONTENT §16.4 gives boss banners a big line plus a small line, and §16.5 gives the defeat
  banner a big line plus a cause line plus an encouragement line. There is no sub-line style, offset or timing. The P-23 card
  band (40–90 %) has not been checked against the banner's extra lines. The 2페이즈 fallback "<보스 이름> 2페이즈!" is stale.
- P-25 (l.691-705) reuses "결과 줄 7개(P-23과 같음)" plus one line at y = 300. 055 F-029 7 / §16.6 / AC-09 need a title,
  3 story lines, a 함께한 정령 line, record line(s), a win-count line and buttons.
- Fix (PRESENTATION_SPECS): give every 055 block a position, size, colour and reveal time on the 640×360 up layout: card
  title, progress line, 보조 줄 and story order; the banner small-line style; the defeat cause and encouragement lines in the
  P-23 timeline; and the victory blocks in the P-25 timeline. Rewrite P-20 AC-02 to the 055 texts. Remove Esc from the card.

**R-4 Title tip line missing.** (consistency-07, testability-06)
- 055 F-029 1 leaves the tip rotation interval to PRESENTATION_SPECS ("정해진 간격(PRESENTATION_SPECS)"), and F-029 AC-01 tests
  the tip. P-63 has no tip line at all ("팁" matches only "툴팁"). It adds a "?" help button that 055 does not have.
- Fix (PRESENTATION_SPECS): add the tip line to P-63 (position, 7–8 up dim colour, interval in s, cross-fade) with a [Play]
  AC. Drop the "?" button, or record it as an addition that 055 acknowledges in F-029 1.

**R-5 Busy indicator timing contradicts 055.** (testability-04 high, consistency-08 medium; I grade it high because
both sides have hard ACs)
- P-61 / AC-01 hide the indicator until 0.20 s and expect it hidden at 0.19 s. 055 F-027 7 / AC-14 show it whenever a
  blocking clip plays, so a 0.10 s move clip fails one AC or the other. The label "아무 키: 멈춤" also differs from §16.7
  "아무 키: 멈추기".
- Fix: recommended, keep the 0.20 s delay (it avoids flicker on every step) and have **055 FEATURE_SPECS F-027 7 / AC-14**
  add "after the delay in PRESENTATION_SPECS P-61". Otherwise P-61 drops the delay. Use §16.7's label in P-61.

**R-6 Occlusion geometry fails P-43 AC-02.** (testability-08)
- P-49 l.1111 raises the sprite so its bottom edge sits 3 ap above the cell bottom. The eave covers the cell's bottom 4 ap
  (P-43 l.1012), so it hides only 1 ap of the sprite. P-43 AC-02 expects 4 ap hidden and cannot pass. P-37's 6 ap leaves
  hide about 3 ap, while AC-01 says "아래 5줄", which is loose but inconsistent.
- Fix (PRESENTATION_SPECS): state occlusion in sprite rows derived from P-49. Either make the eave 7 ap, or change AC-02 to
  1 ap. State exactly which rows P-37 hides.

## Required fixes (medium) — needed so the next tasks don't have to guess
- **M-1 Catch-up and FinishAll (P-03 l.237-242, §1.5).** "≥ 2 unstarted steps queued" cannot happen under 055's one-slot
  buffer, so AC-03 is only reachable through test injection. 055 F-027 2 asks P for a **buffer-full** rate (default 1×).
  Key the catch-up to "buffer full", or state 1×. Run end is listed as a FinishAll trigger, yet P-23/P-25 play the faint and
  boss clips, and 055 F-027 2 ignores window keys during these sequences. Remove run end from the list. Align the FinishAll
  inputs with 055 (I, P, L, Esc, E/X, right-click panel). (consistency-09, testability-02)
- **M-2 Boss appearance and banner rules (P-22, P-24).** P-24 triggers on Sleeping→any state or the first AttackResolved.
  055 F-029 5 triggers on Sleeping→Hunting, shows one banner per step (격파 > 2페이즈 > 깨어남) after that step's playback, and
  shows it before the choice windows. P-24's defeat banner starts at 0.30 s inside the clip. Align P with this, and add an AC
  for wake-up plus phase 2 in the same step. (consistency-11, testability-17)
- **M-3 Boss-floor music envelope (P-26 l.711-738, P-20 sound).** `sfx_descend_deep` (2.5 s from card-in) outlasts the
  2.20 s boss card, so AC-06 (40 % duck), AC-03 (0 from card end) and "2.0초 페이드아웃" (no start time) cannot all hold.
  Write one envelope per transition. Also, P-01 "정령 선택 → 게임" (0.4 s fade-out, no region-track start) conflicts with
  P-26's 0.6 s crossfade. P-24 and AC-03 use `bgm_moss`, which should be `bgm_moss_a`. (consistency-10/18, testability-11)
- **M-4 Music ACs need a logical clock (P-26 AC-01/02/05, P-24 AC-01/03, P-23 AC-02).** PlayMode injects dt, but
  AudioSource time follows the DSP clock, and CI may have no audio device (SoundBoard.ForceUnavailable). State that the music
  position and gains are logical values advanced by the frame dt, and phrase AC-05 in those terms. (testability-14)
- **M-5 Starter-to-game sequence (P-01, P-20 variants, P-64).** The darkening (0.40 vs 0.30) and brightening (0.50 vs 0.60)
  times conflict, and most new runs now use the "지역 도착" variant because the story shows once per profile. Make P-20 the
  only timing source. Sequence 055's 출발 confirm window (F-029 2 / AC-03) with sfx_ui_confirm and the fade. P-64 also needs
  055's keys (A/D with wrap, 1·2·3, Space) and the §16.2 role line, 2-line intro and bottom hint slots. Drop the
  no-selection state and AC-04. (testability-12, consistency-12)
- **M-6 HUD layout (P-60).** The log (x 4–224, 2 up above the party panel) and the mode indicator ("파티 패널 위 오른쪽"
  60×10) overlap. At 1024×720 (512 up wide), the centred boss bar (x 156–356) overlaps the top-left toast (x 4–204). The
  busy indicator has no extent. AC-01 cannot pass. Give absolute (x, y, w, h) at 640×360 and 512×360 up. Define the board
  safe area as one rectangle and say whether the boss-bar slot is reserved (P-07 AC-02). (consistency-14, testability-09/10)
- **M-7 Tooltip content (P-53).** P-53 moves skill power and range into a rich tooltip, while 055 F-027 AC-13 makes tooltip
  text = the CONTENT §16.7 string ("{기술 이름} ({n})"). Recommended: in 055 §16.7/AC-13, make the §16.7 string the first line
  and allow extra lines. Write the rule into both docs. (consistency-13)
- **M-8 Rebinding (R-8).** 055 now has a key settings screen (uncommitted F-027 5: rows, capture state, conflicts). P has no
  look for it. P-53 AC-01 hard-codes "(Space)". §1.8 counts 9 settings rows, but 055 adds "누르고 있으면 계속 걷기" and
  "키 설정". Add a small P feature for the rebind screen skin (P-51 chrome, capture highlight, sounds). State that all key
  hints render the current binding. Recount §1.8. (coverage-06, original-09, consistency-19)
- **M-9 StatusResisted (P-13 l.430, P-29 l.785, §9.2 #12).** Core emits StatusResisted(Weaker) for an ignored re-apply,
  which is silent with no log (ResistReason.cs, StatusRules). Under P every re-hit would pop "무효" and play `sfx_resist`.
  Set Weaker to no text, sound or particles. Use "면역" for Immune/DazeImmune, to match the log, or justify "무효".
  (consistency-16)
- **M-10 Info-panel "클릭하면" line (P-58).** 055 rejected the right-click menu (F-027 9, decision table "변형 채택"). P-58
  stays as dead conditional text with ACs in the WP6 list, and appendix A l.1675 still points to it. The adopted top line of
  the panel (F-028 AC-20) has no look anywhere. Replace P-58 with that line's style and update appendix A and §14.2.
  (consistency-02, testability-05, coverage-05, original-08 — medium overall: low-risk alone, but it leaves 067 guessing)
- **M-11 [Shot] ACs vs CI (§0.1).** The CI player tour runs at 1280×720, and `check_shots.py` is report-only with generic
  metrics; it reads no pixels at coordinates. Pixel assertions under [Shot] (P-51 AC-03, P-60 AC-03, part of P-37 AC-01,
  P-23 AC-06) can therefore never fail CI. Many [Shot] ACs also need tour poses that do not exist (a creature-clip grid,
  held floor-1 and floor-6 cards, victory, floors 3 and 7, tall grass). Use [Shot] for eye checks only. Move pixel
  assertions to [Play] (render-texture reads). Add a ShotTour pose table (name, exact state, ACs covered, owning task).
  Note check_shots' MEAN_MIN warning on black poses. (testability-13, original-07)
- **M-12 P-52 AC-02** asks for a ±1 px rendered glyph height. Batch-mode tests use the item model (AD-11), and an OS font
  size is not the glyph height. Restate it as a font-size check plus a [Shot] eye check. (original-06)
- **M-13 Content lists for the art tasks.** §11.4 has "앞 잎 2", but P-37 needs 2 variants × 2 sway frames. §11.5 lacks
  the 4 title-button 8×8 icons (P-63), 8×8 knot icons (P-54; the 16×16 knots cannot be drawn at 8 up per P-50), and the
  stairs-tag icon. It does not say whether the status and item icons are kept. Traps are listed per region but are
  region-agnostic in P-35. The 8-frame title flame exceeds DS-30's 1–4 frames, and that limit is not flagged for 057 in
  §14.2. Grass has no 50 % alternate (world-tile-variety-deco). Make §11 an exact count table per task.
  (testability-15, original-15, coverage-07/08, consistency-17)
- **M-14 §14.2 other-doc list.** Add F-021 (toast position and AC-07 still "경험치 막대 아래·로그 위") and CONTENT §14 (the
  neighbour-over-boss draw rule, which contradicts P-49 AC-03; centring; the "칩튠" music line). The F-024 HUD paragraph in
  055 still says party panel top-left and 4 log lines. That change belongs in FEATURE_SPECS (055 or a follow-up), as §14.2
  already notes. (consistency-15, testability-16)
- **M-15 Dropped recommendations still marked 채택.** ui-05 "+n 경험" (P-13 l.438 says no text for exp), ui-06 name
  highlighting (Core LogLine has no name spans), and the screens-shake Icebound reject shake (1 ap 0.3 s, not in P-11).
  Either specify them, or mark them 변형/거부 in appendix A with a reason (AC 1 of the task). (coverage-02/03/04)
- **M-16 Originality (task AC 4).** P-63's two flanking flames, "the right one flipped and starting at frame 4", reproduce
  SPD TitleScene/Fireball. Change the composition and drop the flipped, phase-offset pair. (original-03) Lower-severity
  echoes to change or record in DECISIONS: P-25's 8 rotating cream rays (SPD AmuletScene Flare), P-57 tag tints near SPD
  indicator colours, the P-12 damage-flash constants copied exactly, and the P-66 motif's 5-1-…-2-1-6-5 cadence (Amazing
  Grace). (original-11/12/13/14 — low)

## Warnings (low) — fix in the same pass if convenient
- P-04 AC-01: define t = 0 as the issue of the rejected Move, given the 055 combo wait of 0.06 s. (testability-18)
- P-55 says "남은 n턴" for action-timed statuses (dazed, asleep: `timing: actions`). Use the status timing. (testability-19)
- P-18 volume jitter: §9.3 has no column, so the rule is dead text. Add the column or drop the rule. Break the
  "가장 오래 울린" same-frame tie by request order. P-13 shortened life vs absolute-age alpha: define the fade. P-48 "떨림 ±0.03":
  name the quantity it applies to. (testability-20, coverage-11)
- §1.9 timing summary: the self/ally "+0.10" tail is not in P-31, and the boss-appearance B 0.40 row is missing.
  (consistency-21)
- P-01 "타이틀 곡 유지" after a victory (bgm_victory is playing). (consistency-22)
- P-65 drag threshold "이상" vs 055 "보다 멀리". `cursor_attack` should cover any visible wild (Approach). Remove the stale
  "055가 채택하면" conditionals. (consistency-23)
- The P-62 heading lacks [QW]. (coverage-12)
- Appendix A audio-08: mark 변형 (0.3 s / 3.0 s instead of 4–5 s). (coverage-10)
- P-13 word sprites have no art owner if 057 chooses pre-drawn words. Either state the OS font as the default, or add them
  to §11.3. Set a legibility floor for 7 up text at U = 1. (original-05)

## Pre-review findings dropped or adjusted
- consistency-17 "창 장식 조각 6종 vs 8": dropped. 6 kinds, with the button's 3 states counted as one kind, matches P-51.
- original-10 (b) P-22 cross-step replacement: not a contradiction by itself. F-029 5 orders banners only within one step.
  It is covered by M-2.
- testability-20 (1): partly refuted (missing column means jitter 0). It is kept only as dead-text cleanup.
- consistency-15 F-024 sub-point: already listed in §14.2. The F-021 and CONTENT §14 parts remain (M-14).
- testability-04 / consistency-08: merged as R-5, graded high.
- Task 063's description says "drop shadow" while §11.2 says code draws shadows. That is the Orchestrator's task wording
  to align, not a 056 defect.

## Checklist summary
1. Spec / AC: partly met. The coverage and appendix mapping are complete. AC 2 ("testable") fails for the items in R-1..R-6
   and M-1..M-12. AC 4 (originality) needs M-16.
2–3. Conventions / boundaries: P stays in presentation and defers rules to 055. The conflicts are stale assumptions about
   055, not overreach.
7. Breakage: none (doc only). verify_core is unaffected.
9. Doc task: the next tasks (057–070) could not implement R-1..R-6 without guessing or failing a 055 AC → CHANGES_REQUESTED.

---

# Round 2 — re-review after fix round 1

- Commits reviewed: d3f257d, d563c3a (fix diff `git diff 7853341 HEAD`; 7853341 already contains final 055 merged via c225a52).
- Authority for rules/texts: final 055 — FEATURE_SPECS F-024/F-027/F-028/F-029, GAME_RULES R-031, CONTENT_SPECS §16.
- Orchestrator decisions applied: key rebinding adopted (new P-67); right-click action menu rejected (P-58 replaced by the info panel '클릭하면' line).
- Result: **APPROVED_WITH_WARNINGS**

## Checks (round 2)
| Command | Result |
|---|---|
| `python3 studio/scripts/check_scope.py SpiritDepths SPIRITDEPTHS-056` | OK |
| `bash studio/scripts/verify_core.sh SpiritDepths` | PASS (3322/3322; doc-only, no regression) |
| `python3 studio/scripts/check_meta.py Games/SpiritDepths/Unity` | OK |

An independent checker re-verified every round-1 item against the fix diff. I re-checked its results and spot-checked the
key claims: the header rule that 055 wins any conflict, P-22 (banner timing and N/S kind), P-50 (U formula), §1.5/§1.9
FinishAll wording, the §11.2 070 icon row, the appendix A audio-02 row and the P-01 fader input rule. I agree with all
items below and drop none. The checker also ran these consistency checks: every P-xx AC cross-reference resolves (67
features), every cited F-0xx AC exists, appendix A has 94 rows, the catalogue has 78 sfx ids and every referenced id is in
it, the P-60 rectangles have no overlaps at W 640/512, the P-20/P-23/P-25/P-26 timelines recompute, and the key table has
29 actions.

## Round-1 items — status
| Item | Status | Note |
|---|---|---|
| R-1 skips | resolved | No skips anywhere (§1.5, P-20, P-23 AC-04, P-25 AC-04, P-33, §14.1 #2). Matches F-027 2, F-029 6/7, AC-24. |
| R-2 P-57 tags | resolved | Uses F-028's 5 tags in F-028 order; attack target marker shape defined; AC-02 geometry recomputed (358 > 328). Wording nit N-8. |
| R-3 055 text slots | resolved | P-20 card blocks, P-22 small lines, P-23 cause/encouragement lines, P-25 full layout all positioned with §16 texts. '2페이즈!' fallback removed. |
| R-4 title tip | resolved | P-63 tip line, interval, cross-fade, start index; AC-03/04 include a rebound key. |
| R-5 busy delay | resolved | P-61 has no delay ('늦춤 없음'), so it matches F-027 7/AC-14. |
| R-6 eave geometry | resolved | Occlusion is given in sprite rows; P-43 AC-02/AC-04 and §11.2 (16×6) agree. |
| M-1 … M-12 | resolved | See the checker detail. Spot-checked M-1 (§1.5 lines 145-146), M-2 (P-22 timing). |
| M-13 art list | partial (low) | 070 8×8 icon row sums to 19 (1+3+1+2+1+1+1+1+3+5) but says 20. |
| M-14 … M-16 | resolved | §14.2 follow-ups accepted. Originality changes recorded in §14.1 #15. |
| W-1 … W-7 | resolved | |

## New findings (round 2)

### Medium (fix in the next design tidy, before the implementing tasks consume these sections)
**N-1 — PRESENTATION_SPECS §1.1 (line 80) / P-50 (line 1206): full-screen frame vs virtual height.**
§1.1 places title, starter, cards, defeat and victory in a fixed 480×360 up frame, and P-67 uses a 360×300 window. P-50
guarantees only width ≥ 480 up. A window 540-719 px tall at U=2 gives a virtual height of 270-359 up (e.g. a windowed
1280×700). The frame then overflows, and how it should scale or clip is undefined. For 540 px, the result also depends on
how round(1.5) is resolved. *Impact:* an implementer has to guess for common windowed sizes. CI at 1280×720 and fullscreen
1080p are unaffected, so this does not block. *Fix:* in P-50, also take U−1 when H/U < 360 (and define the rounding
mode), or state how the frame scales or clips. Add the case to P-50 AC-01.

**N-2 — P-22 (line 687, AC-05) vs F-027 2 / F-029 AC-07: window key during a boss banner.**
P-22 opens a pending choice window only after the banner reaches alpha 0. §1.9 (line 272) says FinishAll does not clear
overlay (N) effects. F-029 AC-07 requires that I pressed during the banner ends the banner and opens only the skill-learn
window. Read literally, P-22 keeps the banner and delays the window. *Impact:* the header rule (055 wins) tells an
implementer what to do, so this is not blocking, but the P-22 text contradicts 055. *Fix:* add to P-22 that a window key
during a boss banner ends the banner in that frame and opens the pending choice window (or the requested window if none is
pending). Say what happens to a non-choice banner on I. Add a [Play] AC that mirrors F-029 AC-07.

### Low (next design tidy)
- **N-3** §1.5: say that window keys are ignored from the start of a step that contains RunEnded. Today the clips before the P-23 hero faint and before the P-25 bellcrab banner have no stated window-key behaviour.
- **N-4** P-24 AC-05: the note "같은 프레임의 요청은 마지막 것" does not fit, because bgm_boss and bgm_boss_finale come 0.40 s apart, so it is a basic crossfade from f≈0.8. Restate the AC as the state at step end. In P-26, define the basic crossfade from the current f, not from 1.
- **N-5** P-24/P-26: the 5th-floor request for bgm_moss_a at defeat + 4.30 s needs "cancelled on floor change".
- **N-6** P-30: add the body rule that matches AC-04 (remaining 'z' cleared within 0.20 s after rest ends).
- **N-7** P-01 (line 236): the fader rule (alpha ≥ 0.5 discards input) needs a story-card exception. P-20/F-029 4 accept Enter/Space/click from 1.60 s.
- **N-8** P-57: the camera moves when the target is outside the safe area, but F-028 says it moves only when the target is off screen. Align the wording or list it in §14.2 as a presentation refinement.
- **N-9** Appendix A audio-02 (line 1748): the memo "F-024 AC-07 변경(§14.2)" is stale, because P-18 3 now agrees with F-024 AC-07.
- **N-10** P-62: the '출발' button sound should defer to P-64 (with a save, the confirm sound plays on '새로 시작'). Say whether '새로 시작' also plays sfx_ui_click.
- **N-11** P-14: add the F-028 attack target to the '보일 때' bullet. The size bullet already gives it a bar at full HP.
- **N-12** P-60 floor label drops the region name that the F-024 HUD paragraph lists. Show the name or add it to §14.2.
- **N-13** Tidy: AC order in P-07 and P-53; P-34 AC-02 'radius 2' vs rule radius 3; HUD/busy-indicator visibility during S stages; the P-23 AC-06 sample point (100,340) may fall on the party panel if the HUD stays under the curtain; P-13 still says '미리 그려 둘 수 있게'.
- **M-13 rest**: 070 8×8 icon count 19 vs 20.

## Checklist (doc task)
1. Spec/AC: all four task ACs are met. Appendix A maps all 94 items, adopted features have numbers and [Play]/[Shot] ACs, the SFX catalogue covers every Core event and the music plan covers all screens, and the art direction is original (§14.1 #15).
2–3. Conventions/boundaries: only PRESENTATION_SPECS.md and the task file changed. The doc defers rules and texts to 055, and implementation to 057.
4. Invalid states: the remaining gaps are N-1 to N-3 (window size, banner/window-key, run-end window key). None blocks implementation, because the 055 authority rule or the CI resolution decides them.
7. Regression: doc only.
9. Guessing: N-1 and N-2 are the only places an implementer would need a rule. Both are bounded (055 is the authority for N-2; N-1 does not affect the CI resolution). The Orchestrator asked for APPROVED_WITH_WARNINGS unless a finding is high severity, so both are medium and must be fixed in the next design tidy, before 057's Unity tasks implement P-22/P-50.

## Verdict
**APPROVED_WITH_WARNINGS**: all 6 high and 16 medium round-1 items are resolved (M-13 has one count nit left). There
are 2 new medium findings (N-1, N-2) and 11 low ones (N-3 to N-13). Next status: COMPLETED (verification: review only).
