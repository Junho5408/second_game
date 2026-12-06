# Review — SPIRITDEPTHS-032 (계약 동기화 5, docs only)

**Result: CHANGES_REQUESTED**

Base `a900a23` → HEAD `3efe749`. Changed: `Docs/tech/{ARCHITECTURE,CODING_CONVENTION,DATA_STRUCTURE,INTERFACE_CONTRACTS}.md`, task file.

## Verification
- `check_scope.py SpiritDepths SPIRITDEPTHS-032` → OK
- `verify_core.sh SpiritDepths` → PASS (2229/2229)
- `check_meta.py Games/SpiritDepths/Unity` → OK
- Reviewer instrumentation (scratch copy, not committed): static counter in `WildBrain.PickWanderGoal`, printed by
  `AiPerfSimTests` (`dotnet test --filter FullyQualifiedName~AiPerfSimTests`, Debug):

| Config | ms/step | PickWanderGoal calls/step | wilds at end |
|---|---|---|---|
| seed 1 fl 2, 6/10 asleep | 0.132 | 0.045 | Sleeping=6 Hunting=4 |
| seed 2 fl 2, 6/10 asleep | 0.096 | 0.083 | Sleeping=6 Wandering=1 Hunting=3 |
| seed 3 fl 7, 6/10 asleep | 0.082 | 0.020 | Sleeping=6 Hunting=4 |
| seed 1 fl 2, all awake | 0.206 | 0.265 | Hunting=8 Wandering=2 |
| seed 2 fl 2, all awake | **0.392** | **1.465** | Hunting=3 Wandering=7 |
| seed 3 fl 7, all awake | 0.198 | 0.255 | Hunting=10 |
| open room 78×38 | 0.570 | 0.105 | Hunting=10 |

Call counts are deterministic. This agrees with the independent checker (seed 2 all-awake 1.47 calls/step, pick ≈38% of
Debug step cost, `StepToward` ≈47%).

## What is correct
The contract sync items (1), (3)–(6) match the code. Spot-checked: IC-18 `UiStyles`/`UiLayout` constants, `ParentOf` for
`hud-btn-*`, `UiItems.AddMeter`/`FillRect` (2 px), `ScreenFlow` semantics (ShowTitle order, `OnHostAttached`,
`StartRun` false with the confirm open, `RequestNewRun`, `PendingStarterId`), `LogWindow` Order 400 modal,
`CameraRig.SafeArea`, IC-07 index (`CreatureAt` O(1)/linear, `ReferenceEquals` in `OnCreatureMoved`, `Pos` setter),
IC-06 stamps, IC-10e event order and the 6 `ResetWildAi` fields, IC-10f `ValidateUse` order, `ExpAfter` meaning, ARCH §8
`.bak` text. AD-44's rule argument also holds: R-017 needs the whole reachable set and `Below(count)` uses its size, so a
search limit changes rules and fingerprints, and A* does not apply. Item (2) and (8) are out of scope and correctly not edited.

## Findings

### F-1 (must fix) — AD-44 frequency and cost-share figures are wrong; AC (7) "근거 수치" not met
- **Where:** `Docs/tech/ARCHITECTURE.md` AD-44 row (line ~376): "걸음당 목표 다시 뽑기 0.14~0.81번 → 걸음 비용 중 많아야
  Debug 약 0.083 ms(0.361 중 23%), Release 약 0.026 ms(0.195 중 13%)" and "비용의 2/3는 BFS가 아니라 훑기다";
  §11 line ~315 "먼저 볼 후보는 AD-44의 `PickWanderGoal` 한 번 훑기다".
- **Problem:** Measured seed 2 all-awake = 1.465 calls/step (outside the stated range). With the doc's own per-call cost
  (0.10–0.16 ms Debug) the pick share is ≈0.15 ms of ≈0.38 ms (≈38%), not ≤23%; Release ≈34%, not 13%. Cause not
  mentioned: ~7 wanderers whose step fails drop the goal (AD-08) and re-pick next turn, nearly every turn. The far-goal
  BFS in `AiActions.StepToward` (~47% Debug) is a larger cost than the scan.
- **Impact:** The decision record's numbers can't be reproduced and they understate the cost by 2–3×. The suggested follow-up
  (remove the second scan, saving ~1/3 of the pick cost, ≈0.05 ms) would leave Debug all-awake around 0.33 ms. §11 then
  points P11 at the smaller cost.
- **Fix:** Re-measure call counts per configuration (deterministic — a counter is enough) and correct the range and the
  shares. State the re-pick thrash (failed step → goal dropped → re-pick) as the main driver. Order the follow-up
  candidates by measured share (StepToward far-goal BFS / re-pick frequency / second scan). The "keep full BFS, no limit/A*"
  conclusion can stay, since it rests on the rule argument.

### F-2 (must fix) — §11 reference configuration changes the budget basis without its own decision and contradicts the §11 heading
- **Where:** `ARCHITECTURE.md` §11 paragraph after the table (line ~299), §11 heading (line 286), AD-44.
- **Problem:** The heading still says budgets are measured in Debug (`verify_core.sh`), and the target is "야생 10, 동료 2
  ≤ 0.2 ms". The new reference uses 6/10 asleep. In every measured run the 6 sleepers are still asleep after 2000 Wait
  steps, so it effectively measures about 4 active wilds. The all-awake case becomes a "stress figure" judged in Release,
  citing review 027 AC-2, which was a task acceptance criterion, not a §11 rule. The basis change is folded into a
  PickWanderGoal AD with no separate decision/DECISIONS entry. "Release 0.195 → 목표 안" is 2.5% from the limit while the doc
  states ±10% noise. My all-awake Debug runs are 0.206/0.392/0.198: two of three are at or over 0.2.
- **Impact:** This looks like goalpost-moving. P11 cannot tell which number is the budget it must report against, and the
  heading and the paragraph contradict each other.
- **Fix:** Pick one and record it explicitly. Either (a) a separate AD (and a DECISIONS line for the Orchestrator)
  that defines the reference configuration and its justification, updates the §11 heading/row to match, and states
  that sleepers do not wake in the Wait-only benchmark; or (b) keep all-awake Debug as the target and record plainly that
  it is currently exceeded (seed 2 ≈0.36–0.39 ms), with the follow-up. Don't call 0.195 Release "inside" given ±10% noise.
  Say it is at the limit.

### F-3 (must fix) — CONV §3 exhaustive list of GameHost state-changing methods omits two
- **Where:** `CODING_CONVENTION.md` line 99: "…`DeleteSave`·설정 `UpdateSettings`)뿐".
- **Problem:** `GameHost.SetGuidesEnabled(bool)` and `GameHost.ResetGuides()` (`Core/Session/GameHost.cs:153,160`,
  IC-14) are public and write the profile. The list is phrased as exhaustive ("뿐").
- **Impact:** P15 settings/guide reset would appear to violate the convention, or a reviewer may reject correct code.
- **Fix:** Add `SetGuidesEnabled`·`ResetGuides` (e.g. "설정 `UpdateSettings`·가이드 `SetGuidesEnabled`·`ResetGuides`").

### F-4 (should fix) — new CONV §1.4 hook-comment rule is violated by existing code without a note
- **Where:** `CODING_CONVENTION.md` line 38 "훅 문서 주석은 실제 거부 조건과 같게 쓴다";
  `Core/Map/DistanceField.cs:104-109`: comment says "values below 1 are rejected", code rejects `value < _gen`.
- **Impact:** The new rule contradicts current code silently. This is already follow-up (8), but the doc doesn't say so.
- **Fix:** Add "(현재 `JumpGenerationKeepingMarksForTests` 주석은 어긋남 — developer 후속)" or similar.

### M-1 (minor) — IC-10f "주인공·층이 없을 때도 같은 코드" is slightly inaccurate
- **Where:** `INTERFACE_CONTRACTS.md` line 1734.
- **Problem:** `InventoryRules.ValidateUse` checks only `w.Hero == null`. With a hero but no floor it falls through
  to the effect's `ValidateTarget`. Only `Drop` (line 127) checks `w.Floor == null`.
- **Fix:** "주인공이 없을 때(`Drop`은 층이 없을 때도) 같은 코드", or describe the actual check per command.

### M-2 (minor) — follow-ups exist only in the conversation report
- **Where:** task note "Follow-ups in report".
- **Problem:** Still open: `Scripts/UI/README.md` still says UI Toolkit (item 2); `StatusEffectTests` `_Part` comment;
  `DistanceField.JumpGenerationKeepingMarksForTests` comment; `UiNames` comment listing `modal-new-run` under "title (P14 additions)". (`ITimePhase`
  and `IStatusBehaviour` items are already fixed in code.) The task asked for them to be reported, so this is not a scope
  violation, but AGENTS §10 says to use task files/reports, not conversation.
- **Fix:** List the follow-ups in the task note (or in an "후속" line in ARCH §14 notes) so the Orchestrator can open a
  developer task from the repo.

### M-3 (info) — `static readonly` array rule is in §1.4 (Core)
Runtime `ResultScreen.LineNames` (`private static readonly string[]`) predates the rule and isn't covered. Fine as written.

## Required for re-review
F-1, F-2, F-3 fixed; F-4 noted. M-1/M-2 recommended.
