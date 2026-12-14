# Review: SPIRITDEPTHS-074 (design tidy 3 — follow-ups from the 057–073 reviews)

- Reviewer: code-reviewer
- **Round 3 (re-review after fix round 2)**: fix diff `git diff 5c5eec2 HEAD` (113c1f0, 68bfbb4)
- **RESULT (round 3): APPROVED_WITH_WARNINGS**

## Round 3 — checks run
| Command | Result |
|---|---|
| `check_scope.py SpiritDepths SPIRITDEPTHS-074` | OK (the diff touches only CONTENT_SPECS, FEATURE_SPECS, PRESENTATION_SPECS and the task file) |
| `verify_core.sh SpiritDepths` | PASS (3514/3514; doc-only change) |
| `check_meta.py Games/SpiritDepths/Unity` | OK |

## Round 3 — status of the round-2 findings
I checked each item myself against the fix diff and the shipped code, and I agree with all of the independent checker's verdicts.

| ID | Status | Evidence |
|---|---|---|
| R2-1 | resolved | P-15 AC-05 (2) (PRESENTATION:522) and §14.1 #40 (:1961) now take as reference the idle frame shown on the measured frame (0.15 s and 0.25 s), squashed with the same h, and compare pixel by pixel. They say the idle keeps animating during the faint. This matches the shipped code. `BoardView.Tick` advances `IdleTime` and `Frame` for every actor, including fainting ones, before `ApplyActorSprite` (BoardView.cs:278–294). `ApplyActorSprite` draws `_sprites.Get(BaseKey(a), a.Frame)` and passes it through `DecorateSprite` (BoardView.cs:812, 822). `DecorateSprite` squashes it when there is no faint clip (BoardView.Effects.cs:353–357). A test can read the frame through `BoardView.IdleFrame(id)` (BoardView.cs:219). Check (1) is unchanged and still sound. |
| R2-2 | resolved | P-28 "보이는 값" (:862) splits the cases. Floor arrival and continue/load show the rule-state HP. A bar that appears during playback shows the step-start HP plus the boss's HpChanged played so far. `HpChangedEvent` carries `Delta` and `HpAfter` (Core/Events/CombatEvents.cs:65–83), so this can be computed. It agrees with "changes on the same frame as P-14", the defeat/FinishAll/run-ending bullets, P-22 AC-08 (a), §14.1 #32 and the §14.2 075 line. No stale "first appearance = rule state" text remains. |
| R2-3 | resolved | F-028 AC-21 (g3) uses the AC-22 setup: condition-1 stop, tag shown, frostcap removed, F4. Expected: the reject line, one `sfx_reject`, 0 commands, and the tag still shown. F4 is Runtime-only with no Core command (068), so `ResumeSlot` is untouched: it clears only in `OnResult`/`OnIssued` paths or `Clear()` (ResumeSlot.cs:39–64). It agrees with §14.1 #42. Shipped `InputRouter.cs:670–676` is silent when there is no last target, which is the known gap for 068 to close, not a doc defect. |
| R2-4 | resolved | The CONTENT §16.7 F4 문구 cell is exactly "노릴 대상이 없다." (CONTENT:876) and equals `Texts.Reject(NoTarget)` (Core/Session/Texts.cs:38). The notes moved to the 거부 사유 cell, and the table keeps 2 columns. |
| M-1 nit | resolved | P-22 AC-09 (a) says "`AI=쫓음` 야생 하나". |

The diff introduces no new contradiction. The cross-references (F-024, F-028 AC-21/AC-22, CONTENT §16.7, PRESENTATION P-15/P-22/P-28 and §14.1 #32/#40/#42) agree. The resolved round-1 items (H-1, H-2, M-1, L-1, L-3, L-4) are not regressed.

## Round 3 — warnings (not blocking; fix at the next doc touch)

### W3-1 (low): the F-028 AC-21 (g) preamble still says "두 경우" although there are now three sub-cases
- **Where:** FEATURE_SPECS.md F-028 AC-21 (g). There are two spots: the preamble ("두 경우 모두 동료 흙강아지 (2,2)를 더하고 … `World.Now`와 `World.Log` 줄 수를 적어 둔다") and the closing sentence ("두 경우 모두 이어서 Space(`Wait`)를 내면 …"). The closing sentence now sits before (g3).
- **Problem:** (g3) names its own setup (the AC-22 setup, with no companion), so the intended reading is clear. A literal reader could still apply the preamble to (g3) and put a companion at (2,2), which is on the hero's travel row y = 2.
- **Impact:** Minor. A test author could add a companion that the AC does not need. Swapping with an ally would probably still let the travel happen, but that adds noise.
- **Fix:** Write "(g1)·(g2) 모두" in both spots. Optionally add `World.Now`/`World.Log` unchanged to (g3), although (g1)/(g2) already cover it.

### W3-2 (nit): two parentheticals side by side in P-15 AC-05
- **Where:** PRESENTATION_SPECS.md:522, "…(SPIRITDEPTHS-074 2회차 R2-1)(원래 그림 위아래의 …)".
- **Fix:** Merge them, or move the history tag to the end of the sentence. This is wording only.

## Open for implementation (not 074 defects)
- 068 implements P-28 played-HP (BossBarLayer) and F4 Runtime-only NoTarget (InputRouter/NoticeBoard). Shipped code still follows the old behaviour until then, as recorded in the docs as a 074 design change.

---


- Reviewer: code-reviewer
- **Round 2 (re-review after fix round 1)**: fix diff `git diff 84c5894 HEAD` (13edd2d, 76572a9)
- Shipped code compared against: this branch's `Unity/Assets/Game` (same as main for the files involved: SpriteBank, BoardView, InputRouter, BossBarLayer, MusicDirector, AudioDataTests, Texts)
- **RESULT (round 2): CHANGES_REQUESTED**

## Round 2 — checks run
| Command | Result |
|---|---|
| `check_scope.py SpiritDepths SPIRITDEPTHS-074` | OK (the fix touches only `Docs/design/` and the task file) |
| `verify_core.sh SpiritDepths` | PASS (3514/3514; doc-only change) |
| `check_meta.py Games/SpiritDepths/Unity` | OK |

## Round 2 — status of the round-1 findings
| ID | Status | Notes |
|---|---|---|
| H-1 | resolved | P-28 now says the bar shows the played HP. It changes with P-14: at the hit moment for attacks/skills, at clip start for other HpChanged. The defeat shows 0/m until the P-24 1.00 s clip ends, then the bar is cut on the next frame. The FinishAll, run-ending, phase-2 and two-boss cases are defined. P-22, §14.1 #32 and the §14.2 075 line agree. AC-04 (a)–(e) and the new AC-05 can be checked frame by frame. m = 180 = species.json. Implementation is assigned to 068, whose scope includes BossBarLayer. See NEW-1 for a small gap. |
| H-2 | resolved | F-024 row, F-028, AC-21 (g1)/(g2), CONTENT §16.7 and PRESENTATION §14.1 #42 / §14.2 all say: F4 with no attack target always shows `Texts.Reject(NoTarget)` ("노릴 대상이 없다.", Texts.cs:38) plus one `sfx_reject`. It is Runtime-only: no command, no turn, nothing in World.Log, and the resume slot is kept. The (g2) geometry is correct (d² 128 and 98, both > 72). The old behaviour is recorded as superseded and matches shipped InputRouter.cs:675 (`Target.Id ?? w.LastHeroTargetId`). See NEW-2 and NEW-3. |
| M-1 | resolved | P-22 AC-09 (a) pins speed, no choice wait, no growth clips, Space at banner 0.50 s and a 0.20 s wild melee. The timing preconditions are asserted, and `MusicDirector.Scheduled == null` exists (MusicDirector.cs:120). Nit, not blocking: "사냥 중인 야생" should be written with the AC state name `AI=쫓음`. |
| L-1 | resolved | P-50, §14.1 #39 and §14.2 "그대로 둔 것" now call the 344–687 px case an unconfirmed playtest watch item. They name the questions for playtesters and the candidate remedy. |
| L-2 | **partial** | See R2-1. The row mapping now matches `SpriteBank.Squash` exactly (SpriteBank.cs:277–293), and check (1) is sound. Check (2) is new text that does not match shipped behaviour. |
| L-3 | resolved | P-38 AC-05, §9.3 rule (2) and §14.1 #35 match `AudioDataTests.P38_EverySoundHasADecayingTail` line for line. That covers `pcm.Length/10` over the full render including echo, the 1e-9 end tie, data gain with ties, and echo sounds checked by (1) only. |
| L-4 | resolved | AC-22 now also covers rejected Approach/Travel (Icebound). "꽁꽁 얼어서 움직일 수 없다." is Texts.cs:37, and the tag is kept because ResumeSlot clears only on accepted Travel/Approach. |

## Round 2 — findings

### R2-1 (medium) — P-15 AC-05 (2) reference picture does not match shipped behaviour (L-2 not fully fixed)
- Where: PRESENTATION_SPECS.md P-15 AC-05 (line 522) "(2) … 기준 그림은 기절이 시작하는 프레임에 보이던 idle 프레임(16×16)에 …". The same wording is in §14.1 #40.
- Problem: the generated faint has no clip, so `BoardView.ApplyActorSprite` draws `_sprites.Get(BaseKey(a), a.Frame)`, and `DecorateSprite` squashes *that* sprite (BoardView.cs:812, BoardView.Effects.cs:353–357). `BoardView.Tick` keeps advancing `a.IdleTime` and `a.Frame` during the faint (BoardView.cs:280–286). With the P-06 default idle ([0,0,0,1] at 2 fps), the frame changes at 0.5 s slot boundaries. So for about 25 % of start phases, the picture at 0.15 s or 0.25 s is a squash of a *different* idle frame than the one shown at faint start.
- Impact: a Play test written from this AC fails against correct shipped code, depending on creature id and phase. Task AC 2 ("specs match the shipped behaviour or the deviation is a recorded new requirement") is not met, and the test author has to guess whether the code or the spec is wrong.
- Fix (pick one and write it in both places):
  - (a) Make the reference "the idle frame shown **on that same frame** (the idle keeps animating during the faint)". This matches the shipped code.
  - (b) Keep the start-frame reference, but pin a creature/phase where no idle flip falls in 0–0.25 s.
  - (c) Freezing the idle during the faint is a behaviour change. Record it as a new requirement with an implementing task.

### R2-2 (low) — P-28 "보이는 값" at first appearance uses post-step rule state (checker NEW-1, agreed)
- Where: PRESENTATION_SPECS.md P-28 "보이는 값" ("처음 보일 때(깨어남 클립 시작 …)의 값은 그 순간의 규칙 상태 HP다").
- Problem: during playback, World already holds the state after the step. If the boss wakes and a later clip in the same step damages it (for example an ally attack or a tick after the wake clip), the bar appears already reduced. That breaks the rule in the same section that the bar "changes on the same frame as P-14".
- Impact: rare, and AC-04/AC-05 are not affected. Still, the 068 implementer has two conflicting sentences to choose between.
- Fix: for a bar that first appears during playback, define the value as "the HP played so far": the step's start HP plus the HpChanged events already played, which equals the rule state minus the not-yet-played HpChanged. Keep the rule-state value for floor arrival and continue/load.

### R2-3 (low) — AC-21 (g) does not test "resume slot kept" (checker NEW-2, agreed)
- Where: FEATURE_SPECS.md F-028 AC-21 (g1)/(g2).
- Problem: the F-028 text, §14.1 #42 and the 068 task AC all say the F4 no-target reject keeps the resume slot. No AC step checks it. A no-op F4 could also clear the slot.
- Fix: add to (g2), or as (g3), a resume tag that is shown before F4 (for example after a condition-1 stop) and is still shown after F4.

### R2-4 (nit) — commentary inside the 문구 cell of CONTENT §16.7 (checker NEW-3, agreed)
- Where: CONTENT_SPECS.md §16.7 reject table, new F4 row.
- Problem: the 문구 column holds exact strings that people and tests copy. The new cell is "노릴 대상이 없다. (새 문구가 아니라 … — 10자)".
- Fix: leave the cell as exactly `노릴 대상이 없다.` and move the parenthetical to the 거부 사유 cell or to a bullet under the table.

## Round 2 — cross-document check
I found no new contradiction between FEATURE, CONTENT and PRESENTATION. I checked:
- P-22's FinishAll / skipped-clip bullets against P-28 FinishAll and AC-04 (e).
- P-24's 1.00 s defeat clip against "until the defeat clip ends".
- The §14.1 range 30–42 and the header.
- F-024's existing key exceptions (Q with no target, empty R), so the F4 exception is not new.
- PRESENTATION §9: non-event reject sounds follow §16.7.

I agree with all checker items. R2-1 is kept at medium because the text as written contradicts the shipped code, which is AC 2 of this task.

## Round 2 — verdict
Fix round 1 resolves H-1, H-2, M-1, L-1, L-3 and L-4. L-2 is only partly fixed: its new check (2) describes a reference picture the shipped code does not produce (R2-1). That is a spec/shipped mismatch that forces a guess, so the result is **CHANGES_REQUESTED**. Fix R2-2–R2-4 in the same small round, since each is a one-sentence change.

---

# Round 1 (history)


- Reviewer: code-reviewer
- Base commit: 30ade44 · Reviewed: e08c418, a86427d (branch worktree-agent-ac8e40431e6f2b9db)
- Shipped code compared against: main 6a5eebe (includes 073)
- **RESULT: CHANGES_REQUESTED**

## Checks run
| Command | Result |
|---|---|
| `check_scope.py SpiritDepths SPIRITDEPTHS-074` | OK (only `Docs/design/` and the task file changed) |
| `verify_core.sh SpiritDepths` | PASS (3514/3514). This is a doc-only change, so the run only shows nothing else broke. |
| `check_meta.py Games/SpiritDepths/Unity` | OK |

## Summary
The tidy covers the 7 explicit questions well and matches shipped behaviour:
- P-22/P-23: the defeat start removes boss banners with no fade.
- §0.4 now lists the 062/073 scenes.
- §9.3 records the tail rule, `sfx_alarm` reading (a), the "계산" volume 1.0, and the boss faint pitch 0.70.
- The cast outline uses the caster's element.
- Only the two bosses are drawn frontal.
- All seven 062 drifts are recorded.
- 071 NEW-A..D, 057 N-9, and the CONTENT key-name list are settled.

There is no gameplay or balance change.

The Orchestrator accepted design proposals (1) and (2) for this task, and neither one is in the design. In both places the doc writes the opposite, shipped behaviour as the rule, and a new AC (P-28 AC-04) tests the rejected behaviour. Missing (1)/(2) text is a required finding, so the result is CHANGES_REQUESTED.

## Findings

### H-1 (high): proposal (1), boss bar at the hit moment, is missing and the opposite is written as the rule
- **Where:**
  - PRESENTATION P-28, bullet "막대·n/m이 바뀌는 때와 격파 뒤"
  - P-28 AC-04
  - P-22 "건너뛴 클립의 기준 시각", last parenthesis "격파를 건너뛰었으면 보스 바는 이미 없다 — 격파한 걸음의 재생이 시작한 프레임에 사라짐"
  - §14.1 item 32
  - the §14.2 075 line "P-28 보스 바가 규칙 상태를 읽음"
- **Problem:** The text says the bar and n/m change on the frame the step's playback starts ("타격 순간을 기다리지 않는다"). It also says the bar disappears on the first frame of the defeating step. AC-04 checks "no bar from hero attack clip 0 s". The Orchestrator ruled the opposite: the bar updates at the hit moment like P-14, and on the defeating step it stays showing 0/m until the defeat clip ends. On main, `BossBarLayer.Boss()` (6a5eebe) reads Core state directly (`c.IsBoss && c.Hp > 0 && c.Ai != Sleeping`), so the accepted behaviour is new work, and no task is named for it.
- **Impact:** Implementers, QA and the 075 architect would build, test and contract the rejected behaviour.
- **Fix:**
  1. Rewrite the P-28 bullet to P-14 timing:
     - In an attack or skill clip, the bar fill and "n/m" change at the clip's hit moment (P-16 burst/beam: the shared hit moment), using the same hook as P-14.
     - In a non-attack HpChanged (status tick, hidden combat clip), they change at that clip's start.
     - Heals and regen follow the same rule.
  2. On the defeating step: at the hit moment the bar falls to 0 and shows "0/m". It stays drawn through the boss defeat clip. State which clip: the P-24 격파 blocking clip, 1.00 s (preferred, it matches the proposal wording), or the 0.50 s faint inside it. On the first frame after that clip ends, the bar is gone with no animation, and its slot stays empty (P-60).
  3. Define these edge cases:
     - FinishAll: the end state applies on the FinishAll frame. If a defeat clip was skipped, the bar is gone on that frame.
     - A defeat step that ends the run (hero defeat in the same step): the bar keeps 0/m until the defeat clip ends, and after that the P-23 HUD fade applies.
     - Phase 2: HP and portrait switch at the boss_phase clip start, or at the hit moment. Say which.
     - Continue/load: show the rule state at once.
     - Two awake bosses: the first-created boss (unchanged).
  4. Fix the P-22 parenthesis to match.
  5. Replace P-28 AC-04 with frame-exact checks, for example (5F, hero melee defeats the awake 둔덕어미):
     - "n/m" is unchanged at attack clip 0.05 s.
     - The bar shows "0/m" with an empty fill from the 0.10 s hit moment.
     - The bar is still drawn at defeat-clip 0.90 s.
     - It is not drawn on the frame after the defeat clip ends, and never again on that floor.
  6. Add a non-lethal damage AC: the value is unchanged at clip 0 and changes on the hit-moment frame.
  7. Update §14.1 #32 and the §14.2 075 line, for example: "the boss bar follows played HpChanged at the hit moment, and is removed after the defeat clip".
  8. Mark it as an SPIRITDEPTHS-074 design change (Orchestrator decision, overriding the 062 drift and review 071 W-3). Name the task that implements it in Runtime. BossBarLayer is under `Scripts/UI/`, which is in 067's scope; 064 owns the hit-moment hook. Or the Orchestrator creates a new fix task.

### H-2 (high): proposal (2), consistent F4 feedback with no visible wild, is missing and the opposite is written as the rule
- **Where:**
  - FEATURE F-028 "조준·집중과 같은 대상"
  - F-024 key table, row "집중"
  - No AC (F-028 AC-21 covers only visible targets)
  - CONTENT §16.7, PRESENTATION §14.1/§14.2 (nothing there)
- **Problem:** The text records the split behaviour as the rule. If a last hero target exists, F4 sends `Focus(last)` and Core rejects it with NoTarget, which gives a line and `sfx_reject`. If no last target exists, there is no command, no sound and no line ("소리·줄 없음 … Orchestrator 판정을 074에서 기록"). The Orchestrator accepted always showing the NoTarget line plus `sfx_reject`. On main, `InputRouter.cs` (6a5eebe, KeyAction.Focus) has `int? id = Target.Id ?? w.LastHeroTargetId; if (id.HasValue) Send(Command.Focus(id.Value), …)`, so the case without a last target is silent. That makes this new Runtime work, and no task is named for it.
- **Impact:** The accepted design change would not be built or tested. The doc also cites an "Orchestrator 판정" that was ruled for 059 (which target F4 uses) as if it covered the silence.
- **Fix:**
  1. Rewrite the F-028 sentence. Outside cursor mode, when there is no attack target (no wild in party sight), F4 always shows the reject line "노릴 대상이 없다." in the Runtime notice line and plays `sfx_reject` once, whether or not Core has a last hero target. This is the Core NoTarget text `Texts.Reject(NoTarget)`, 10 chars, within the 27-char limit.
  2. Specify the mechanism; both give the same observable result. Either:
     - (a) Runtime shows the line and sound without a Core command (no turn, World unchanged), or
     - (b) Runtime sends `Focus(last)` when one exists and shows the line itself otherwise.
     
     Preferred: (a), always, so there is one path.
  3. State that it does not clear the resume slot (F4 is not a movement command) and that the notice line is replaced by the next command, as for other reject lines (P-19).
  4. Mirror the rule in the F-024 "집중" row. Either add a row in CONTENT §16.7 or point to the Core NoTarget text.
  5. Add F-028 AC-21 (g), for example: a new run in a room with no wild in sight and no skill used yet → F4 → the newest HUD log line is exactly "노릴 대상이 없다.", one `sfx_reject` request, `World.Now` and the `World.Log` count unchanged. After using a skill on a wild that then leaves sight → F4 → the same result.
  6. Record the rule in PRESENTATION §14.1 and the §14.2 075 line (IC-21d F4 wording).
  7. Mark it as a 074 design change and name the implementing task. InputRouter is under `Scripts/Gameplay/`, which is in the scope of 064 and 068. Or the Orchestrator creates a new task.

### M-1 (medium): P-22 AC-09 (a) does not pin its timing, so the cancellation assertion is not reliable
- **Where:** PRESENTATION P-22 AC-09 (a).
- **Problem:** "격파 클립 시작 + 4.30초가 지나도 `bgm_moss_a`는 시작하지 않는다" proves the cancellation only if the hero's faint clip (P-23 0 s) starts before defeat-clip start + 4.30. Here is the timing: the boss defeat clip is 1.00 s, and the banner starts after the step's playback. A banner time up to 2.80 s is allowed, so the hero's input comes up to about 3.80 s after defeat start. The losing step's earlier clips (wild attacks) then come before the faint. Growth clips (evolution 1.40 s) in the defeating step are not excluded either. Together these can push P-23 0 s past +4.30, and by then `bgm_moss_a` has started legitimately.
- **Impact:** A valid setup fails the AC, or the test author has to invent a constraint.
- **Fix:** Pin the setup: no growth clips in the defeating step, and the hero's faint clip starts at banner 0.30–1.00 s. Or state the precondition "P-23 0초 < 격파 클립 시작 + 4.30" directly. Also assert `MusicDirector.Scheduled == null` on the P-23 0 s frame. Optionally cover the branches where the banner is in its 0.20 s fade or is queued.

### L-1 (low): proposal (3), the half-size HUD below 688 px, is labelled settled instead of being an open playtest watch item
- **Where:** PRESENTATION P-50 "경계 바로 아래의 작은 HUD는 의도한 것이다"; §14.1 item 39; §14.2 "그대로 둔 것".
- **Problem:** The Orchestrator's decision was that this stays an open playtest watch item with no spec change. The text calls it intended ("의도한 것/결과"). The watch clause exists only inside the P-50 paragraph, and nothing lists it as open.
- **Fix:** Keep the P-50 rule. Add an explicit open/playtest-watch entry in §14.2 "그대로 둔 것", next to the P-61 watch item. It should cover:
  - the symptom: heights 344–687 px give U = 1, so the HUD is drawn at half size;
  - what to ask playtesters;
  - the candidate remedy: a UI scale option.
  
  Reword #39 to "for now; playtest watch item" and point it to that entry.

  (I dropped the pre-review's extra point about the §13 ui-02 row note, the max(1, …) vs min-2 deviation. It predates 074 and is not part of this task's items.)

### L-2 (low): P-15 AC-05 defines "그림 높이" in a way that contradicts the shipped squash and the AC's own measurement
- **Where:** PRESENTATION P-15 AC-05; §14.1 item 40.
- **Problem:** The AC defines "그림 높이" as the row count of the whole 16 ap canvas including transparent rows, and says the squash shrinks the canvas to round(16 × ratio) rows. On main, `SpriteBank.Squash` keeps the h-row canvas and copies round(h × p/100) rows to its bottom, so counted with transparent rows the height is always 16. The operative check (the opaque height of a fully opaque test picture: 12 ap at 0.15 s, 8 ap at 0.25 s) is fine. For shipped art, the clause "같은 비율로 줄인 그림과 픽셀이 같아야" has no reference mapping, so a test could only copy the implementation.
- **Fix:** Reword it: the squash maps the whole 16 ap picture, transparent rows included, onto the bottom h = round(16 × ratio) rows of the unchanged 16-row canvas; the rows above become transparent. Either drop the shipped-art clause, or define the mapping: output row y of the h rows (from the top of the squashed body) takes source row min(15, floor((y + 0.5) × 16 / h)). That is the shipped rule. Update #40 to match.

### L-3 (low): P-38 AC-05 and the §9.3 tail rule (2) leave "largest layer" and ties undefined
- **Where:** PRESENTATION P-38 AC-05; §9.3 "꼬리 규칙" (2).
- **Fix:** Define these terms as main's `AudioDataTests.P38_EverySoundHasADecayingTail` already reads them:
  - layer end = start + length;
  - the last-ending layers are those within 1e-9 s of the maximum end;
  - "largest" = largest gain, and every layer tied at that gain must have Decay > 0 or be low-passed noise;
  - "last 10 %" = the last floor(N/10) samples of the full render, echo tail included.

### L-4 (low): the new resume-slot rule (a rejected new Travel/Approach keeps the slot) has no AC
- **Where:** FEATURE F-028 이어 가기 "비우는 때"; AC-22.
- **Fix:** Extend AC-22. After the condition-1 stop, click a cell with no path (NoPath), or press Q on an unseen target (NoTarget). Expected: the reject line appears and the resume tag is still shown. Then R → `Travel((15,2))` is issued again.

## New ACs checked against shipped code
| AC | Verdict |
|---|---|
| P-17 AC-06 (cast outline colour) | Testable and consistent. wellfawn (water) learns `quake_stomp` (earth burst) at Lv 11 (CONTENT). The colours match §1.3. `BoardView.CastOutlineColour` on main gives the creature's element colour, and the outline is shown while the creature is lifted. |
| P-19 AC-03 (reject line not merged) | Testable and consistent. The text is 27 chars. NoticeBoard holds a single line, and HUD merging applies only to `World.Log`. |
| P-22 AC-09 | Matches 073/062 code (EndNow at the defeat start, `CancelScheduled` in TransitionDirector, no banner or schedule on the run-ending step). (a) needs the timing pinned (M-1). |
| P-28 AC-04 | Matches the shipped code but tests the rejected behaviour. Must be replaced (H-1). |
| P-38 AC-05 | Consistent with main's AudioDataTests. Definitions are loose (L-3). |
| P-15 AC-05 | The operative check is fine. The definition sentence is misleading (L-2). |

## Required fixes before re-review
H-1 and H-2 (write accepted proposals (1) and (2) into the design, with ACs and a named implementing task), and M-1. L-1 to L-4 are recommended in the same round.
