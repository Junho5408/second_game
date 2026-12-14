# Review SPIRITDEPTHS-055: Feel overhaul design A (input and turn-rhythm rules, screen texts)

## Round 3 (re-review after fix round 2)

- Reviewer: code-reviewer
- Reviewed: `git diff 2835166 HEAD` (fix commit 21d084a, status commit 8fdbc0d). It changes FEATURE_SPECS.md, GAME_RULES.md, CONTENT_SPECS.md and the agent's own task file.
- Fix round 2 made two deliberate changes: the N-8 rule change, where R-010 (나) now counts only visible adjacent wilds, and a new Core rejection text for EnemyInSight. I judged both on their merits and accept both (see N-8).
- The attack-target marker shape belongs to PRESENTATION_SPECS (task 056), so its absence here is not a finding.

### RESULT: APPROVED_WITH_WARNINGS

N-1 and N-2 (both medium) are resolved, and so are N-3 to N-8 (all low). No high or medium problem is left, and no new one was introduced. Two low items remain (NEW-1, NEW-2). Neither forces an implementer to guess a rule, so they go to the next design tidy task. I checked the independent checker's results against the docs and agree with every item, severities included. I dropped none.

### Verification (round 3)

| Command | Result |
|---|---|
| `check_scope.py SpiritDepths SPIRITDEPTHS-055` | OK |
| `verify_core.sh SpiritDepths` | PASS (3322/3322, docs-only change) |
| `check_meta.py Games/SpiritDepths/Unity` | OK |

### Round-2 items

| Item | Status | Note (verified myself) |
|---|---|---|
| N-1 (medium) | resolved | FEATURE_SPECS.md:722 (F-027 8) now ignores only two inputs: (가) +1 when the offset is already +1, or −1 when it is already −1; (나) −1 when auto + offset ≤ 1. Every other input changes the offset even if the stage stays the same, and the rule includes the example "자동 1, 저장된 −1, 휠 위 → 0, 단계 1". All of AC-15 (:747) agrees, including the case "조정값 0·높이 360에서 휠 아래 → 무시". The deadlock is gone. |
| N-2 (medium) | resolved | F-027 2 (:689) now lists the 벼락종게 defeat banner as an exception, says that no window opens after the run ends, and says that the other boss banners are not exceptions. A new bullet (:690) says a window key during staging that leaves a pending selection opens only the selection window. F-027 AC-24 (:756), F-029 AC-07 (:854, I during the 둔덕어미 banner → only the learn window) and AC-09 (:856, I or Esc during the final banner → nothing opens and the banner runs its full length) agree with the rule. |
| N-3 | resolved | The action is renamed to "기다리기/발밑 줍기" everywhere. The key-table note says only " · " with spaces separates actions. Grep finds no remaining "기다리기·발밑". |
| N-4 | resolved | The set of bindable keys and the keys ignored during capture are listed. Modifier keys are ignored both in game and during capture. Every numpad key now has a function (Enter confirms only inside a window or the cursor; 0 . * / do nothing). Backspace and Delete do nothing outside capture. The typo is fixed. |
| N-5 | resolved | F-028 AC-21 has a base setup, and each sub-case starts again from it. I checked the numbers in sub-cases (c) to (f) and they are consistent. |
| N-6 | resolved | The decision table rows (:873-874) now cite AC-09~13·23·24·26 and AC-14~19·25. |
| N-7 | resolved | CONTENT_SPECS.md:875 says that tip 4 and G12 leave out the adjacent case on purpose and that QA should not file it. |
| N-8 (rule change) | resolved, accepted | GAME_RULES R-010 (나) (:237-238) now counts only visible wilds at distance 1. I accept this change: (1) Rest is no longer refused on information the player cannot see. (2) The stateless reference bot rests only when no wild is visible. Under the round-1 rule, an unseen adjacent wild would have rejected the bot's Rest every turn and time would not advance. Now Rest is accepted and stops after one wait by condition 2. Both (가) and (나) count only visible wilds, so the rationale's claim that the bot is unchanged is now true. The false claim that adjacent cells are always visible is gone. F-023 condition 2 (:518) says adjacent wilds are almost always visible, gives the AD-58 door cell as the exception, and still counts that case. F-016 AC-16 (:396) uses a visible sleeping wild. EnemyInSight is used only by Rest in Core (SessionCommandHandlers.cs:34), so the new rejection text that mentions resting is safe. |

### Warnings (low; for the next design tidy task)

**NEW-1. The new EnemyInSight rejection text is long.**
- Location: CONTENT_SPECS.md:873, "깨어 있는 적이 보이거나 바로 옆에 적이 있어서 쉴 수 없다." (34 characters).
- Problem: the 32-character limit (CONTENT :670) covers cards, banners, story and result lines, not log or rejection lines, so this is not a formal violation. Still, it is far longer than the other rejection texts in Texts.cs (10 to 19 characters), and it appears in the log strip (F-024 AC-03).
- Impact: it may wrap or be cut off in the log strip. This is cosmetic.
- Fix: shorten it, for example to "적이 깨어 있거나 바로 옆에 있어서 쉴 수 없다." (27 characters), or state that log and rejection lines have no length limit.

**NEW-2. The unseen-adjacent branch of R-010 (나) has no AC.**
- Location: GAME_RULES.md:238 (Rest is accepted next to an unseen adjacent wild, then stops after one wait by condition 2).
- Problem: no AC covers this case, and the docs do not show a concrete setup that reaches it (the AD-58 door cell is only described as rare).
- Impact: QA cannot test it without building a setup on its own. The rule itself is clear, so the implementer does not have to guess.
- Fix: add a Core AC with a concrete door-cell setup (Rest accepted, one wait, stop reason = condition 2, time 1), or state that the case is covered only by the rule text.

### Orchestrator follow-ups (unchanged from round 1)
- Record the R-8 (a) outcome in DECISIONS. Correct task 067: its item list still has input-keymap-rebind, and its title or description still mentions a right-click menu.
- Turn NEW-1 and NEW-2 into items of the next design tidy task.

---


## Round 2 (re-review after fix round 1)

- Reviewer: code-reviewer
- Reviewed: `git diff 0fc5a58 HEAD` (fix commit 31a8208, status commit f5d1e66). It changes the 4 design docs and the agent's own task file.
- Orchestrator ruling: R-8 option (a), adopt minimal key rebinding. The rejection of the right-click action menu is accepted. The attack-target marker shape belongs to PRESENTATION_SPECS (task 056), so its absence here is not a finding.

### RESULT: CHANGES_REQUESTED

The fix round is thorough. All of R-1 to R-8 and W-1 to W-7 and W-9 are resolved. W-8 is only partly resolved. I checked the independent checker's results against the docs and agree with every item, severities included. Two of the new problems are medium. Each is a direct contradiction between a rule and another rule or an AC, so the implementer has to guess (checklist item 9). Both are one-sentence fixes. The low items can be fixed in the same pass.

### Verification (round 2)

| Command | Result |
|---|---|
| `check_scope.py SpiritDepths SPIRITDEPTHS-055` | OK |
| `verify_core.sh SpiritDepths` | PASS (3322/3322, docs-only change) |
| `check_meta.py Games/SpiritDepths/Unity` | OK |

### Round-1 items

| Item | Status | Note (verified myself) |
|---|---|---|
| R-1 | resolved | F-023 condition 2 is now a state and ignores visibility. "인접해짐/인접해질" appears nowhere in the docs. R-010 (나) refuses Rest when any wild is adjacent, and its rationale is at GAME_RULES:238. F-016 AC-16 and F-028 AC-25 were added. |
| R-2 | resolved | R-031 ② gives the order: arrival stop, then PickUp, then the descend check with (a) to (c) (GAME_RULES:532-535). BagFull still descends. F-028 AC-24 covers this. |
| R-3 | resolved | The buffer holds raw input. Commands are resolved from session state at the input-ready frame (FEATURE_SPECS:688). AC-22 covers this. |
| R-4 | resolved | (a) A window key during an auto action stops it and opens the window. (b) Input during the final step is ignored. (c) The exception list exists (FEATURE_SPECS:689-694). AC-23 and AC-24 cover these. See N-2. |
| R-5 | resolved | A key-timing block was added and is referenced by the buffer ACs. |
| R-6 | resolved | Playback, then the banner, then the selection window (FEATURE_SPECS:833). AC-07 was extended. The learn-prompt party is generic, which is acceptable. |
| R-7 | resolved | The attack target is the preferred default for F-022 and F4. The marker rule and the camera pan are in. AC-21 was extended. See N-5. |
| R-8 | resolved (option a) | F-027 5 now has the key table, capture, swap, clear, cancel, reset, the profile, a fallback, and rebound direction keys. AC-25 to AC-27 were added. No stale "out of scope" text remains. See N-3 and N-4. |
| W-1 to W-7, W-9 | resolved | Checked against the diff. |
| W-8 | partial | The max(1, auto + offset) formula and the kept offset are in. The same edit introduced N-1. |

### Required fixes (medium)

**N-1. The zoom "ignore" rule contradicts F-027 AC-15, and as written a player cannot zoom in again.**
- Location: FEATURE_SPECS.md:719 (F-027 8, "바꿔도 확대 단계가 그대로인 입력(자동 1에서 조정 0 → −1)은 무시한다") and :744 (AC-15, "휠 위 → 조정값 0, 단계 1").
- Problem: at auto 1 with a saved offset of −1, a wheel-up moves the offset from −1 to 0. The stage stays 1, so the rule says to ignore the input. AC-15 says to apply it. If the rule is followed literally, the offset is stuck at −1 on that screen. The player has to scroll up twice to reach stage 2, and the first scroll is always ignored. That is a deadlock.
- Impact: the implementer has to choose between the rule and the AC. Either the code fails the AC, or the game ships the deadlock.
- Fix: narrow the ignore rule. For example: "a decrease is ignored when auto + offset ≤ 1 (the stage would stay 1); an increase at offset +1, or a decrease at offset −1, is ignored". Every other change is applied even if the stage does not change. Keep AC-15 as written.

**N-2. Window keys during the final boss's defeat banner (the run has ended), and during a banner that a pending selection follows.**
- Location: FEATURE_SPECS.md:690 (F-027 2, exception list, "보스 배너(F-029 5)는 예외가 아니다"), :838 (F-029 7, "그 앞의 격파 배너 동안의 입력도 … 버린다"), :753 (F-027 AC-24, "F-029 AC-08·09의 연출 동안 I·Esc → 창·메뉴가 열리지 않는다").
- Problem: (1) By F-027 2, I or Esc during the 벼락종게 defeat banner ends the banner and opens the bag or menu on a run that has already ended. F-029 7 drops input during that banner, but it is worded as a buffer rule, and window keys are never buffered. AC-24 counts the AC-09 staging, which includes that banner, as locked. The documents give two different answers. (2) The 둔덕어미 banner when LearnPending follows: F-029 5 says the selection window opens after the banner. F-024 says keys go to the selection window while a selection is pending. F-027 2 says a window key ends the banner and "opens the window". Which window opens is not stated.
- Impact: the behaviour at the victory moment is undefined, and a bag could open on an ended run. Whether the selection window can be bypassed is also undefined.
- Fix: in F-027 2, add the final boss's defeat banner (the run has ended) to the exception list, or reword "승리 화면 연출" to include that banner. Add one sentence: "a window key during a banner followed by a pending selection ends the banner and opens only the selection window". Add one sentence to AC-07 (I during the 둔덕어미 defeat banner with LearnPending, so the learn window opens and the bag does not) and one sentence to AC-09 (I during the 벼락종게 defeat banner, so nothing opens).

### Warnings (low; fix in the same pass)

- **N-3** FEATURE_SPECS.md:590/602 and CONTENT §16.7:811: the action name "기다리기·발밑 줍기" contains "·", which the key-table note defines as the separator between actions. Rename the action (e.g. "기다리기/발밑 줍기"), or say that only " · " with spaces separates actions.
- **N-4** FEATURE_SPECS.md:707-713 (F-027 5): (1) The set of keys that capture accepts is undefined: modifier keys alone, CapsLock, OS keys, punctuation. (2) Whether modifiers are ignored (does Shift+Z count as Z?) is not stated. The only explicit case is Shift+'.'. (3) Numpad 0 and numpad Enter are listed as fixed keys, but no function is given for them. (4) Typo: "나중에 는 동작" should read "나중에 생기는 동작". Fix: one sentence each.
- **N-5** FEATURE_SPECS.md:809 (F-028 AC-21): the sub-cases run in sequence with no reset. After Q, A is hit and awake. The later sub-cases ("Tab으로 B → 1", and "고른 대상이 없을 때 F4 → A") then start from an unclear state, and after the earlier Tabs the "no chosen target" state cannot be reached. Mark each sub-case as starting from the original setup.
- **N-6** FEATURE_SPECS.md:863-864 (decision table): the input-stairs-step row is missing F-028 AC-24 and AC-26, and the input-click-enemy-attack row is missing AC-25.
- **N-7** CONTENT_SPECS.md:689 (tip 4) and :424 (G12): the player texts do not mention that Rest is refused when a wild is adjacent (R-010 (나)). This is acceptable as a simplification. Optionally add "바로 옆에 적이 없으면", or note that it is intentional so that QA does not file it.
- **N-8** GAME_RULES.md:242 (R-010 rationale): "주인공 옆 칸은 … 늘 보이므로(R-004)" is not stated in R-004. The AD-58 door case suggests an adjacent creature can be unseen. The rules themselves stay unambiguous because (나) and condition 2 ignore visibility. Soften the claim, or state the adjacency visibility in R-004.

### Orchestrator follow-ups (unchanged from round 1)
- Record the R-8 (a) outcome in DECISIONS. Correct task 067: its item list still has input-keymap-rebind, and its title or description still mentions a right-click menu.

---

## Round 1 (history)


- Reviewer: code-reviewer
- Base: 2cffac9, reviewed commits c43cbf6 and 68e7544
- Changed: GAME_DESIGN.md, GAME_RULES.md (R-003, R-010, R-019, R-028, R-030, new R-031), FEATURE_SPECS.md (F-001, F-016, F-018, F-019, F-020, F-023, F-024, new F-027 to F-029, decision table, architect section), CONTENT_SPECS.md (§12 G02/G12, §14, new §16)
- PRESENTATION_SPECS.md is written by the parallel task 056. Its absence here is not a finding.

### RESULT (round 1): CHANGES_REQUESTED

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
