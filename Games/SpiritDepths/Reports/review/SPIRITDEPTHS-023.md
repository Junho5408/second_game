# Review: SPIRITDEPTHS-023: death-cause (DeathCause) text path, AD-35, plus IC-13 W1 fix

- Reviewer: code-reviewer
- Base: a8d7ee4 → b3b9ad7 (+ 6a41c0f status commit)
- Changed: `Docs/tech/ARCHITECTURE.md`, `CODING_CONVENTION.md`, `DATA_STRUCTURE.md`, `INTERFACE_CONTRACTS.md`, task file
- **Result: CHANGES_REQUESTED**

## Verification
| Command | Result |
|---|---|
| `check_scope.py SpiritDepths SPIRITDEPTHS-023` | OK |
| `verify_core.sh SpiritDepths` | PASS, 969/969 (docs-only, so no code change expected) |
| `check_meta.py Games/SpiritDepths/Unity` | OK |
| Cross-check against P04 code on main (1bcd520, includes the 38d4e84 merge) | see below |

An independent checker also compiled the three signature changes against a copy of main. Core compiled. The only compile errors were in `AutomationTests:351`, `LogWriterTests:48,142,219` and `RuleSetTests:113,115`. All of these are inside the §14.3 "AD-35 적용" scope (`GT/Session/`, `GT/State/`, `GT/Util/EventsSurfaceTests.cs`). I confirmed those file locations.

## What is right
- Option (a) keeps the dependency direction (ARCH §2.1). Rules write only through State (`World.EndInDefeat`/`EndInVictory`, and `DeathRecord` uses `HpCause` from Events, which State already references). Korean text stays in `Session/Texts`, which matches CODING_CONVENTION §1.7. The DS-20 `run.cause` format does not change.
- Run-end notice timing (IC-09c, ARCH §4.1 5a): it happens in `GameSession.Finish`, before `TakeEvents`/`LogWriter`. Every step path goes through `Finish`, so `RunEnded` is the last rule event and comes before the LogLines. The `Rejected` path is not affected. `GameHost.AfterStep` sees `DeathCause` and `FinalAllies` already filled.
- The first ending wins (F-001 "승리가 먼저"). `Run.Ended` turns true immediately, so the §4.2 engine stop and `ITimePhase` early return still work.
- P05, P09 and P10 call rules are stated exactly (IC-10a "사인 기록", IC-10g comment, IC-10h comment, ARCH §14 rows). The `Texts.DeathCause` argument table is updated to the species-Id form, and every input has a defined result (null or unknown Id → `Unknown`).
- The §14.3 follow-up lists every caller that has to change, with concrete tests (content names check out: 흙강아지 / 기본 공격 / 가시 함정 / 그을음).
- IC-13 W1: the immediate exceptions and the Build-time exceptions now match ScenarioBuilder/PutSpec on main, including `Phase(n)` > phase count → AOORE at Build (PutSpec.cs:336).

## Findings

### C1 (CHANGES_REQUESTED): the deferred-faint list has no defined home
- **Where:** INTERFACE_CONTRACTS IC-10a "사인 기록" (line ~1503: "미룬 쓰러짐(`deferFaint`)은 미룬 목록 항목에 세 값을 함께 담아 `ResolvePendingFaints`에서"); ARCH §4.3 step 3 ("목록에 모아 두고"); IC-07 (`World`, `PendingState`); DS-20 "저장하지 않는 것"; ARCH §14.3 "AD-35 적용".
- **Problem:** AD-35 now requires each deferred-faint entry to hold (target, cause, sourceSpeciesId, detailId) until `ResolvePendingFaints(World w)` runs. No contract says where that list lives:
  - IC-07 `World`/`PendingState` and `Core/State/*.cs` have no such member.
  - ARCH §3.2 (line 125, "행동 객체는 상태가 없다… RuleSet은 Freeze()한 뒤 여러 세션이 공유") and CODING_CONVENTION §2 line 36 forbid keeping it as an instance field on `CombatRules`.
  - `ResolvePendingFaints` takes only `World`, so the list cannot be a local passed in.
  - P05's file scope excludes `Core/State/`, so P05 cannot add it either.
  
  The list itself predates this task. But this task makes the list carry the death-cause data, and its acceptance criterion is "P05·P09가 사인을 기록하는 정확한 API(시그니처)" for every path. That makes the gap blocking.
- **Impact:** P05 cannot implement the deferred defeat path without guessing. The likely guesses (a mutable field on the shared, frozen `CombatRules`, or a static weak table) break the statelessness rule and parallel-simulation safety. Otherwise P05 has to go outside its scope.
- **Fix:** Define a step-local internal list in State and add it to the "AD-35 적용" follow-up, which already owns `G/Core/State/`. For example:
  - Add `PendingState.Faints` or `World.PendingFaints` (`internal`), with an internal entry type `PendingFaint(int targetId, HpCause cause, string sourceSpeciesId, string detailId)` and `Add` / `Clear` / read-in-order.
  - State in IC-07 that it is cleared by `ResolvePendingFaints` (and dropped when the run ends).
  - List it in DS-20 "저장하지 않는 것" (always empty between steps, like `EndPending`).
  - Add an IC-07 owner-table row (P05).
  - Add one State test (add → read in order → clear) to the §14.3 test list.

### W1 (warning): the AD-35 file count is wrong
- **Where:** ARCH §13 AD-35, last sentence: "P01 1파일·P03 4파일·P04 2파일".
- **Problem:** P03 actually touches 5 files: `ICombatRules.cs`, `NullCombatRules.cs`, `RunInfo.cs`, `World.cs` and the new `DeathRecord.cs`. It would be 6 or more if C1 adds a type or file.
- **Impact:** Low. The §14.3 scope is given as folders, so the follow-up is not blocked.
- **Fix:** Correct the count, or say "+ new DeathRecord.cs".

### W2 (warning): the AD-35 header note leaves out IC-14b
- **Where:** INTERFACE_CONTRACTS line 7 (the AD-35 change note).
- **Problem:** It lists IC-05/07/08/09c/10a/10g/10h but not IC-14b, which gained the `WorldDecoder` "EndPending은 false 그대로" sentence.
- **Impact:** Low. A reader using the header to find changed sections misses one.
- **Fix:** Add IC-14b (and the C1 additions) to the list.

### W3 (warning): IC-13 does not cover the timing of live PutSpec checks
- **Where:** INTERFACE_CONTRACTS IC-13 `PutSpec.Phase` comment (line ~1795, "(Build 시)") and the "ScenarioBuilder 검증 규칙" bullets.
- **Problem:** A live `PutSpec` returned by `SessionTestHooks.Spawn` applies `Hp`, `Next`, `Phase` and the others immediately through `Live(...)` (PutSpec.cs:277). So `Phase` on a non-boss or out of range throws at the call (PutSpec.cs:334/336), not at Build. The contract only describes builder timing. This goes beyond review 022 W1, which is fully fixed.
- **Impact:** Low. A test author who uses `Spawn(...).Phase(n)` and wraps a later call in `Assert.Throws` would guess the wrong place.
- **Fix:** Add one sentence: "Spawn이 돌려준 PutSpec은 각 메서드 호출 시 즉시 적용·검사(같은 예외 종류)".

## Required for re-review
Fix C1, and preferably W1 to W3 in the same pass. All are doc-only edits inside `Docs/tech/`.
