# Review: SPIRITDEPTHS-023: death-cause (DeathCause) text path, AD-35, plus IC-13 W1 fix (re-review)

- Reviewer: code-reviewer
- Round 2 (re-review after fix pass 1): f51bb15 → 51ac4d1 (+ 2a6e26d status commit). Full change since base: a8d7ee4 → 2a6e26d
- Changed in fix pass: `Docs/tech/ARCHITECTURE.md`, `DATA_STRUCTURE.md`, `INTERFACE_CONTRACTS.md`, task file
- **Result: APPROVED_WITH_WARNINGS**

## History
- **Round 1 (f51bb15): CHANGES_REQUESTED.** One blocking finding: C1, the deferred-faint list (which now carries the AD-35 cause fields) had no State home. `CombatRules` is stateless (ARCH §3.2), `ResolvePendingFaints(World)` takes only `World`, and P05's scope excludes `Core/State/`. Three warnings: W1, the AD-35 P03 file count was wrong; W2, the IC header note left out IC-14b; W3, IC-13 did not cover the timing of checks on a live `PutSpec`. The approved parts were option (a) (rules → State, text in Session/Texts), the run-end notice in `GameSession.Finish`, first ending wins, exact P05/P09/P10 calls, the `Texts.DeathCause` table, the §14.3 follow-up, and the IC-13 fix for review 022 W1.

## Verification (round 2)
| Command | Result |
|---|---|
| `check_scope.py SpiritDepths SPIRITDEPTHS-023` | OK |
| `verify_core.sh SpiritDepths` | PASS, 969/969 (docs-only change) |
| `check_meta.py Games/SpiritDepths/Unity` | OK |
| Checked against `PutSpec.cs` on main (claude/blissful-albattani-jbtdzm, 93df9ca) | see X-1 |
| `grep` for 미룬/PendingFaint/deferFaint across `Docs/` | consistent: every mention points to `World` (State) |

## Round-1 items
| Item | Status | Evidence |
|---|---|---|
| C1: no home for the deferred-faint list | **Resolved** | IC-07 `World`: `PendingFaints` (in order, the buffer itself), `AddPendingFaint` (first entry per TargetId wins, null → ANE), `TakePendingFaints` (returns a copy and clears). New internal `PendingFaint(targetId, cause, sourceSpeciesId, detailId)` in `State/PendingFaint.cs`. `EndInDefeat`/`EndInVictory` also clear the list. Owner-table row added (P05 only). DS-20 "저장하지 않는 것" lists it. ARCH §4.3 step 3, AD-35 ⑥ and the IC-10a "사인 기록" and `ResolvePendingFaints` comments agree with each other. §14.3 "AD-35 적용" adds `PendingFaint.cs` to the State scope, with tests for order, dedupe, take-then-empty, cleared by EndInDefeat, and encode unchanged. P05 can now implement the deferred defeat path without guessing and without leaving its scope. Taking a copy before processing also makes "stop when the run ends" safe when an `EndIn…` call clears the list partway through. |
| W1: P03 file count | Resolved | AD-35 now reads "P03 6파일 — ICombatRules·NullCombatRules·RunInfo·World + 새 DeathRecord·PendingFaint" |
| W2: header note left out IC-14b | Resolved | Header line 7 now includes the deferred-faint list in IC-07 and "IC-14b 복원(EndPending false)" |
| W3: live PutSpec check timing | Resolved (one sentence overclaims; see X-1) | `PutSpec.Phase` comment and a new "진행 중 PutSpec" bullet. `Next`, `Phase` and `Hp` timing match the code. |

## Findings (round 2)

### X-1 (warning): the live `PutSpec` bullet says live `Stats` checks HP, but it does not
- **Where:** `Docs/tech/INTERFACE_CONTRACTS.md` IC-13, bullet "진행 중 `PutSpec`" (~line 1841): "`Hp`/`Stats` 뒤 HP가 1..최대 HP 밖 → `InvalidOperationException`".
- **Problem (confirmed in code):** On main, `PutSpec.Stats` goes to `Live(ApplyStats)`, and `ApplyStats` only does `c.Override = _stats; if (!_hp.HasValue) c.Hp = c.MaxHp;`. It never calls `CheckHp`. `Creature.Override` is a plain `internal set` (Creature.cs:133) and does not clamp HP. So `s.Testing.Spawn(...).Hp(30).Stats(10, null, null, null)` leaves HP 30 above MaxHp 10, and nothing is thrown. The builder paths are correct: `ApplyAfterCreate` calls `CheckHp`, and `ApplyToExisting` applies `Hp` last.
- **Impact:** Low. A test written from this sentence (`Assert.Throws` around a live `Stats` call) would fail, or a test could quietly run with HP above the maximum. No P05/P09 implementation path depends on it.
- **Fix:** Either narrow the sentence, for example "`Hp(n)`이 그 시점 최대 HP 기준 1..최대 HP 밖 → InvalidOperationException; live `Stats`는 HP를 검사하지 않음(`Hp` 없이 부르면 HP를 새 최대로 채움) — `Stats`를 `Hp`보다 먼저 부를 것", or make live `ApplyStats` call `CheckHp`. The code change is a follow-up developer task, because `Core/Testing/` is outside this task's docs scope. Either option can be bundled into the "AD-35 적용" task or the next IC-13 touch.

## 계약 갱신 필요 (follow-ups for the Orchestrator)
- **"AD-35 적용" developer task (ARCH §14.3) before P05.** Scope: `G/Core/Events/CreatureEvents.cs`, `G/Core/State/` (now includes `DeathRecord.cs` and `PendingFaint.cs`), `G/Core/Session/GameSession.cs`, `G/Core/Session/Texts.cs`, `GT/Util/EventsSurfaceTests.cs`, `GT/State/`, `GT/Session/`. The contracts in IC-05/07/08/09c/10a/10g/10h/14b are marked "아직 코드에 없음" until that task lands. Known compile breaks it must fix: `AutomationTests:351`, `LogWriterTests:48,142,219`, `RuleSetTests:113,115`.
- **Sentences for the P05/P09 task descriptions (from the round-1 report, still valid):**
  - P05: on a hero HP-0 with failed revive, call `w.EndInDefeat(cause, source?.SpeciesId, detailId)` with the values of the damage that brought HP to 0. Deferred faints go through `w.AddPendingFaint(new PendingFaint(...))`, and `ResolvePendingFaints` calls `w.TakePendingFaints()`. Never write `Run.Result`/`DeathCause` or emit `RunEndedEvent`.
  - P09: pass `detailId` (trap Id for `Trap`, null for Light/Burn ticks) to `ApplyDamage`.
- **X-1:** narrow the IC-13 live-PutSpec HP sentence, or add `CheckHp` to live `ApplyStats` (developer, `Core/Testing/PutSpec.cs`).

## Conclusion
The blocking item C1 is fixed, and the death-cause path is fully specified for P05/P09/P10 and the AD-35 follow-up. The only thing left is a small overclaim in an IC-13 test-hook sentence (X-1), so this is approved with warnings. Verification is `review` only → COMPLETED.
