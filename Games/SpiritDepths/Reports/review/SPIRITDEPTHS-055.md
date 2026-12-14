# Review SPIRITDEPTHS-055: Feel overhaul design A (input and turn-rhythm rules, screen texts)

- Reviewer: code-reviewer
- Base: 2cffac9, reviewed commits c43cbf6 and 68e7544
- Changed: GAME_DESIGN.md, GAME_RULES.md (R-003, R-010, R-019, R-028, R-030, new R-031), FEATURE_SPECS.md (F-001, F-016, F-018, F-019, F-020, F-023, F-024, new F-027 to F-029, decision table, architect section), CONTENT_SPECS.md (§12 G02/G12, §14, new §16)
- PRESENTATION_SPECS.md is written by the parallel task 056. Its absence here is not a finding.

## RESULT: CHANGES_REQUESTED

The work is large and mostly well built. Every `input-*` item and every screens/audio-11 item has a row in the decision table. Core and Runtime changes are separated for the architect. F-024 AC-04 was rewritten. The Korean texts are original, follow the particle rule (no 이/가 or 을/를 after variables) and fit the 32/24-character limits (I checked them with a script). Most Core ACs are concrete. Rest with sleeping wilds, Move-with-pickup and Approach each have setups, times and event orders.

Several rule gaps still force an implementer or QA to guess (checklist item 9). R-1 to R-7 below are each medium severity, and doc tasks treat a guess-forcing gap as CHANGES_REQUESTED. R-8 concerns scope against the user's directive.

## Verification

| Command | Result |
|---|---|
| `check_scope.py SpiritDepths SPIRITDEPTHS-055` | OK |
| `verify_core.sh SpiritDepths` | PASS (3322/3322, docs-only change) |
| `check_meta.py Games/SpiritDepths/Unity` | OK |
| `git diff 2cffac9 --stat` | 4 design docs + own task file only |

## Required fixes (medium)

**R-1. Stop condition 2 is a state in Core but a transition in the docs. The relaxed Rest rule exposes the difference.** (pre-review consistency-2, confirmed)
- Location: GAME_RULES R-010 (new Rest acceptance), R-031 ③ "조건 2는 … 인접해질 때만", FEATURE_SPECS F-023 condition 2 "인접해짐", F-027 멈춤 사건 ②.
- Problem: `Core/Session/Automation.cs:61` stops on any wild at Chebyshev 1, whether or not it is visible and whether or not it was adjacent before. F-027 ② and R-031 ③ describe a transition ("직전에 인접하지 않던 … 인접해짐"). The new R-010 accepts Rest with a visible sleeping wild adjacent, which the old rule never allowed. Under Core's state reading that Rest stops after one wait with "야생이 바로 옆", so the relaxation has no effect. Under the transition reading the hero rests up to 200 turns next to the wild. The same split decides whether Approach stops after its first step when a non-target wild is already adjacent at the start.
- Fix: in F-023 condition 2, say whether it is a state or a transition and whether unseen wilds count. Add Core ACs: (a) Rest with a visible sleeping wild adjacent at T0, with the expected end time and reason; (b) Approach with a non-target wild adjacent at the start. If the transition reading is chosen, list it as a Core change in the architect section, because current code and the existing Travel ACs rely on the state reading.

**R-2. Stairs click when an item lies on the stairs.** (consistency-3 and testability-06 are the same finding, merged)
- Location: R-031 ②, R-019 "Travel 변형" and arrival PickUp.
- Problem: items can end up on the down-stairs through Drop, a throw landing there, a wild's drop or a fallen ally's knot. `Travel(cell, 내려가기)` "uses the whole Travel rule", and that rule includes the arrival `PickUp`. R-031 ② then descends "at that moment" if no wild is visible. The spec does not say: whether the pickup happens; whether the visibility check comes before or after the 1.0 pickup time (a wild can appear, or the run can end, during it); or whether BagFull still descends.
- Fix: write the order into R-031 ②, for example: arrival → PickUp (R-019) → at the next command request, if no wild is visible and no stop or run end occurred, `Descend`; BagFull still descends. Add an F-028 Core AC (an AC-09 variant with an item on (9,2)) giving the event order and the time.

**R-3. When a buffered input is turned into a command.** (testability-04, confirmed)
- Location: F-027 2 ("버퍼 한 칸에 넣는다 … 버퍼의 명령을 낸다"), F-028 click rule 3, Space PickUp/Wait choice, Q.
- Problem: click rule 3 (Move or Approach), Space (PickUp or Wait) and Q (the current attack target) depend on state. During playback Core has already advanced while the board still shows the old positions. The spec does not say whether the command is resolved at input time (from the displayed state or from Core) or at the input-ready frame. A click on a wild drawn mid-move can become Approach, Move or Travel depending on that choice.
- Fix: say that the buffer stores the raw input (key, clicked cell or button) and that the click rule, Space and Q are evaluated against session state at the input-ready frame (or choose otherwise, but say so). Add an AC: during a step in which a wild moves from distance 2 to adjacent, click its new cell → `Move(…, 줍기)`, not `Approach`.

**R-4. Window keys during auto actions and blocking screens, and input during the final step of an auto action.** (testability-05 medium, plus consistency-1 low, merged)
- Location: F-027 2, the bullet on window-opening input and the next bullet on auto actions; F-023 AC-09; F-029 3, 4 and 6.
- Problem: (a) F-027 2 says window keys always finish the playback and open the window. The next bullet and F-023 AC-09 say any input during an auto action only stops it. Whether I pressed during Travel stops it AND opens the bag is undecided. (b) Input that arrives while the step that ended the auto action (arrival, rest full, the Approach attack) is still playing is not classified as stop-only or buffered. (c) F-029 3, 6 and AC-04/06 override the window-key rule for the floor-change card, the lore card and the defeat staging, but F-027 2 has no back-reference and calls those clips "막는 클립", so read alone it says I skips the lore card.
- Fix: add one sentence for each of (a) and (b), each with an AC. In F-027 2, list the exceptions (floor-change card, region lore, defeat staging, and the victory screen if R-7 adds a lock) where window keys are ignored.

**R-5. Buffer and hold ACs give no key timings.** (testability-02, confirmed)
- Location: F-024 AC-04, F-027 AC-03 (also AC-04 and AC-05).
- Problem: the 0.06 s combination wait and hold-repeat, which is on by default, change what these ACs produce. A second D pressed less than 0.06 s before the clip ends is not yet a command at the "very frame" the clip ends. A first D still held when input becomes ready triggers a repeat Move by itself. In AC-03, D followed by S within 0.06 s combines to 남동, so the hero ends at (3,3) instead of (2,3). Each test passes or fails depending on how the tester scripts the keys.
- Fix: give explicit press and release times, for example "each key released within 0.03 s; the second D pressed ≥ 0.1 s before the clip ends; S pressed ≥ 0.06 s after D was released". Alternatively, state that these ACs run with hold-repeat off and taps released inside the combination window.

**R-6. Boss defeat banner versus level-up, evolution and the learn window in the same step.** (testability-09, confirmed)
- Location: F-029 5, F-026 (the learn window opens automatically), F-027 2 (buffer discarded when a selection window opens).
- Problem: killing 둔덕어미 gives 40 XP to every party member. That usually means level-ups, sometimes evolution, and a LearnPending window in the same step. The banner comes "after the step's playback", but its order against the growth effects and the auto-opened window is not defined. This is a key feel moment.
- Fix: define the order, for example: growth clips → defeat banner → selection window opens after the banner. Extend AC-07 with a party that gets a learn prompt from the boss XP.

**R-7. Attack target versus F-022 remembered target, and the board marker.** (testability-07 and coverage-02, both confirmed)
- Location: F-028 "공격 대상" ("Core의 '직전 대상'은 바꾸지 않는다"), F-024 F4 row, decision-table row input-auto-target-indicators.
- Problem: (a) After Tab to B, the attack tag shows B but `1`,`1` fires at A, because F-022's default stays the Core remembered target. The F4 row ("현재 조준/커서 대상") is not reconciled with the attack target. The analysis asked that Tab cycle "the camera and the remembered target", and the spec drops both parts without a reason. (b) The persistent reticle is half of the item. No rule says the attack target is marked on the board or when the mark moves or disappears. The row hands only "그림" to PRESENTATION_SPECS, and task 056 is scoped to tags, not to this behaviour, so the marker can be lost between the two tasks.
- Fix: (a) make the Tab or tag choice the preferred default aim target for F-022 and the F4 target (a Runtime override passed into aiming), or state why they stay separate. Decide on the camera pan, or reject it with a reason. (b) Add the rule: while an attack target exists, the board marks it; the mark follows the target, moves on Tab, Q or a tag click, and disappears when there is no target; shape in PRESENTATION_SPECS. Extend AC-21 accordingly.

## Scope against the user's directive (medium; designer fix plus Orchestrator decision)

**R-8. Key rebinding rejected.** (testability-01 and original-01 were high, consistency-5 and coverage-01 medium; merged and rated medium)
- Location: decision-table row input-keymap-rebind, F-024 범위 밖, F-027 5, GAME_DESIGN 하지 않을 것.
- My judgement: the task text explicitly lets the designer decide "whether rebinding is in scope", and its AC allows "reject with reason". Adopting the new genre defaults removes the main pain (SPD muscle memory), so this is not high. The reason given ("작은 인디 범위를 넘는다", kept from the old GAME_DESIGN scope line) is still weak:
  1. The user asked for every recommendation to be applied (DECISIONS 2026-12-14, "권장안대로 전부 수정").
  2. The same table moves zoom into scope under that directive.
  3. The same task already adds two profile settings and settings rows.
  4. All bindings already live in one table (`Scripts/Systems/InputReader.cs`).
  5. Task 067 still lists input-keymap-rebind ("keymap per task dA").

  Pre-review consistency-5 called the reason circular. I drop that claim: "키 재설정" was already out of scope at the base commit, and 055 only added the parenthetical.
- Fix (choose one):
  - (a) Preferred: specify minimal rebinding. One action→key table stored in the profile. A Settings page with one row per action and "press a key" capture. On conflict the two bindings swap. A "기본값으로" button. Say how two-key diagonals and hold-repeat use the rebound direction keys. ACs: a rebound key issues the command and the old key does not; the binding survives a restart; reset restores the F-024 table.
  - (b) Keep the rejection, give a concrete player-facing reason, and add an explicit note to the decision table that this deviates from the "apply all" directive and needs the Orchestrator's DECISIONS entry and the user's confirmation. In both cases require that bindings be defined as one action→keys table, so rebinding can be added later without touching the mapping logic.
- Orchestrator follow-up: record the outcome in DECISIONS and correct the item list of task 067.

**Right-click action menu: accepted.** The "클릭하면: <할 일>" top line in the info panel delivers the recommendation's stated purpose (teaching click semantics) and keeps the 0.2 s direct panel (F-020 AC-05). F-020 already shows every object on a cell in one panel. Orchestrator follow-up (original-02, low): task 067's title ("…우클릭 메뉴…") and description ("right-click context menu") still promise the menu. Update them to "정보 패널 '클릭하면' 줄 (F-027 9, F-028 AC-20)".

## Warnings (low; fix in the same pass where cheap)

- **W-1** (consistency-4 and testability-08, merged): F-029 AC-08 cites "F-001 AC-11의 그을음 패배 구성". The setup is in F-023 AC-11. Fix the reference and spell out the expected encouragement line.
- **W-2** (consistency-6): the "함께 고칠 기술 문서" list for task 057 is incomplete. Also list: IC-18 ProcessFrame step 2 (`Player.FinishAll` on any input during an auto action); `Submit`/AD-64 HUD buttons (`FinishAll` before each button command, whereas buttons are now buffered); `InputMapper.ClickCommand`, `Map` and `TryWindow` (old click rule, old keys such as R = rest and Q/E/Z/C diagonals, X-only examine); the ARCHITECTURE timings line (0.12/0.06/0.2 s, now in PRESENTATION_SPECS).
- **W-3** (consistency-7): (1) F-028 AC-18 (a) says "AC-14 구성에서" but uses `Room*(20,1)`, so give the hero position (1,1) explicitly. (2) §16.6 기록 줄: write the four lines out separately; the '·'-joined template conflicts with the 32-character limit. (3) The input-zoom-pan row says zoom came from "GAME_DESIGN 범위 밖"; it was in F-024 범위 밖. (4) Add R-031 to F-023's 관련 규칙 line and to its mapping-table row.
- **W-4** (testability-03, partly refuted as in the pre-review): the hold-repeat intent is clear. Still, F-027 2 says every game key outside input-ready goes into the buffer, which conflicts with "adding a key while walking only changes the repeat direction". Say that during an active repeat, presses and releases only change the held set. Say what W pressed while D is held does when repeat is off. Add an AC for "걷는 중 키 하나 추가".
- **W-5** (testability-11): §16.7 "인접 칸 · 아이템 → 클릭하면: 가서 줍기" is wrong while a wild is visible, because R-031 ① (c) suppresses the pickup. Choose "이동하기" in that case and add it to F-028 AC-20.
- **W-6** (testability-12): the stairs hint after a direction-key entry has no AC. Say whether hold-walking stops on the stairs and whether swaps or repeated passes show the hint again.
- **W-7** (testability-13 and coverage-03): adopted rows silently drop parts of the recommendations: hold-delay speed levels; the multi-object chooser for examine; long-press/right-click info on the skill buttons; the camera pan on Tab (see also R-7). Add a one-line reason to each row's 근거, or adopt the part.
- **W-8** (testability-14): a saved zoom offset of −1 applied on a smaller screen (auto 1) is undefined. State effective stage = max(1, auto + offset), say whether the saved value is kept, and add the case to AC-15.
- **W-9** (testability-15): the victory screen has no input lock like the defeat staging (F-029 6), so mashing keys during the defeat banner can hit "다시 하기". Add the same lock and include it in AC-09.

## Pre-review findings dropped or changed

- consistency-5: the "circular reason" claim is dropped (see R-8). The rest is merged into R-8.
- testability-01 and original-01 are downgraded from high to medium: the task delegated the decision and allowed a reasoned rejection.
- testability-06 is merged into R-2, and testability-08 into W-1 (duplicates).
- consistency-1 is merged into R-4 as part (c).

## Checklist summary

1. Spec and AC: all four task ACs are addressed in form. Completeness is limited by R-1 to R-7.
2. Conventions: docs only. Every change is marked "SPIRITDEPTHS-055에서 바뀐 동작". IP principle respected; the texts are original.
3. Boundaries: the Core and Runtime split is explicit. The bot is unchanged (R-031, R-010 근거), and balance values are unchanged.
4. Invalid states: see R-1, R-2, R-4 and R-6.
5. and 6. Not applicable (docs).
7. Breaking changes: the old behaviour of F-024 AC-04, F-016 AC-05 and F-019 AC-06 was rewritten consistently. Stale tech-doc passages: W-2.
8. Tests: the Core ACs are good. The Unity buffer ACs need timings (R-5).
9. Implementable without guessing: not yet (R-1 to R-7).
