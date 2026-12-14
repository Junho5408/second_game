# Review: SPIRITDEPTHS-074 (design tidy 3 — follow-ups from the 057–073 reviews)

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
