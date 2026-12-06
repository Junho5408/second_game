# Review: SPIRITDEPTHS-042 (contract sync 8, docs only) — round 1

**Result: CHANGES_REQUESTED**

- Base: a8dfdbf · Commits reviewed: e6e92ec (docs), b3b706d (status)
- Files: Docs/tech/ARCHITECTURE.md, CODING_CONVENTION.md, DATA_STRUCTURE.md, INTERFACE_CONTRACTS.md, Tasks/SPIRITDEPTHS-042.json

## Verification
| Command | Result |
|---|---|
| `check_scope.py SpiritDepths SPIRITDEPTHS-042` | OK |
| `verify_core.sh SpiritDepths` | PASS (3195/3195, 0 skipped) |
| `check_meta.py Games/SpiritDepths/Unity` | OK |
| Name grep (`ResumeProblem`, `TryResume`, `MaxResumeDelayTurns`/`MaxResumeForcedWaits` = 64, `MaxStatBoost` = 1<<20, `MaxNextCreatureId` = 1<<30, `Texts.ItemName`, `BotRunner.Replay`/`Digest`, `Targeting.VisibleWilds`, the 040 test names cited in IC-14a/DS-20) | all present in code |

## Summary
Most of the sync is accurate and well-grounded: IC-14a (NewRun/ContinueRun via TryResume, refusal rules), IC-14b (pending.item rules, the ApplyChoice exception), DS-20 range rows (perm, override, investigateWaits, respawnsDone), the "known limits" table for 041, AD-57..59, CONV §1.4/§2 and §14.4 match the code.
However, the exact stale rule that review 040 W-A asked this task to remove ("NewRun records every decodable save") is still in IC-18 and in three ARCHITECTURE passages. The documents now contradict each other on when an abandon is recorded. That is a checklist item 9 defect (contradiction between documents) and misses the acceptance criterion "every 040 contract change reflected".

## Required changes

### R-1 (medium) — Stale NewRun/ContinueFailed rule in IC-18 and ARCHITECTURE contradicts IC-14a/AD-57 (checkers acc-save-1, acc-save-2, complete-01, complete-02: all accepted)
- Locations:
  - `INTERFACE_CONTRACTS.md:3176` (IC-18 `ConfirmNewRun`): "GameHost.NewRun(디코드 성공 시 옛 런 포기 기록, …)".
  - `INTERFACE_CONTRACTS.md:3174-3175` (IC-18 `StartRun` AD-55 note): "GameHost.NewRun이 디코드할 수 없는 저장을 포기 기록 없이 지움".
  - `ARCHITECTURE.md:266` (§9 screen flow): "확인 → GameHost.NewRun이 옛 런을 포기로 기록" (no condition), and "디코드 오류로 Corrupt가 되어도 Resumable로 남는다" as the only ContinueFailed case.
  - `ARCHITECTURE.md:424` (AD-45 ①): "확인 → GameHost.NewRun(포기 기록·저장 삭제)" (no condition).
  - `ARCHITECTURE.md:434` (AD-55 rationale): "코어는 디코드할 수 없는 저장을 기록하지 않는다".
- Problem: since 040, `GameHost.NewRun` records an abandon only when the save decodes **and** passes `TryResume` (GameHost.cs:121). `ContinueRun` also returns `Failure(Corrupt)` for decodable saves that `TryResume` refuses (GameHost.cs:145-146). IC-14a:2267-2269/2312 and AD-57 already say this. The passages above still describe the pre-040 rule.
- Impact: P15 (SPIRITDEPTHS-017, owner of AD-55) and any ScreenFlow test author read IC-18/AD-45/AD-55. They would expect `TotalRuns + 1` after confirming a new run over a decodable but refused save (for example an edited finished-run save, `W9_AFinishedRunInASaveIsCorruptAndNotRecorded`). That test would fail, or someone would "fix" GameHost back to the old rule, which is the regression review 040 W-A warned about.
- Fix: in IC-18 `ConfirmNewRun`, write "GameHost.NewRun(ContinueRun이 재개할 저장 — 디코드 Ok + TryResume 통과, AD-57 — 일 때만 옛 런 포기 기록, 그다음 저장 삭제 — R-028, IC-14a)". In IC-18 `StartRun`, ARCH §9 and AD-55, replace "디코드할 수 없는 저장 / 디코드 오류로" with "이어할 수 없는 저장(디코드 실패 또는 TryResume 거부, AD-57)". Qualify ARCH §9 and AD-45 ① "확인 → 포기 기록" with "(ContinueRun이 재개할 저장일 때만, AD-57)". Optionally add an edited finished-run save as a second AD-55 test input.

## Warnings (fix in the same pass; none would block on its own)

### W-1 (low) — DS-20 principle 3 contradicts the new `perm` row (acc-save-4: accepted)
- `DATA_STRUCTURE.md:424-426` and `INTERFACE_CONTRACTS.md:2376` principle (3): only the named test-hook fields get engine-limit bounds, and "그 밖의 필드는 규칙 범위로 검사한다". The new `perm` row (DS-20:461, IC-14b:2379) says perm's bound 2^20 is an engine limit, not the rule range (≤ HP 30 / ATK 6 / DEF 6).
- Fix: add perm to principle 3 as an explicit exception. It is not a test-hook field, but the decoder does not know item-effect registration, so it checks only the engine limit `MaxStatBoost` (040, R-8c).

### W-2 (low) — §2.1 Query dependency column lists `Ai` (acc-p11-1, complete-04: accepted, merged)
- `ARCHITECTURE.md:69`. Query has no `Core.Ai` reference. Its usings are Content, Events, Map, Rules.Combat, Rules.Recruit, Session, State and Util, and `WildAiState` lives in Events. IC-15:2410 correctly leaves Ai out, so the two dependency lists disagree.
- Fix: remove `Ai` from the row.

### W-3 (low) — Code-name precision in the "grep-checked" text (acc-save-5, acc-p11-4, complete-05: accepted, merged)
- `INTERFACE_CONTRACTS.md:2369`: "internal `CharmEffect.Choose`". It is `protected static` in the internal abstract class `CharmEffect` (CharmEffects.cs:21, 43).
- `INTERFACE_CONTRACTS.md:2547`: `Recorder` is listed under BotRunner "internal:". It is `private sealed class` (BotRunner.cs:118).
- `INTERFACE_CONTRACTS.md:2484`: the `VisibleWilds` description leaves out the `Hp > 0` filter (Targeting.cs:179).
- Fix: as stated in the three items above.

### W-4 (low) — ReferenceBot.Decide validity claim is broader than the code (acc-p11-2: accepted)
- `INTERFACE_CONTRACTS.md:2519, 2580`. Rules 0 and 1 return `ChooseItemTarget(candidates[0])` and `LearnDecision(...)` without `Valid()` (ReferenceBot.cs:101, 104). "No floor" returns a bare `Wait` (line ~132). If `Search` is rejected, rule 9 falls back to `Wait` (line ~140).
- Fix: narrow the claim to rules 2–9 (rules 0 and 1 answer the pending choice directly), and add "floor 없음 → Wait" and "Search 거부 → Wait".

### W-5 (low) — `BalanceMetric.Samples` meaning (acc-p11-3: accepted)
- `INTERFACE_CONTRACTS.md:2567`: "런(또는 층) 수". The code uses the defeat count for `death_share:*` and the starter count for `floor1_death_gap` (BalanceReport.cs:124, 137, 143-144).
- Fix: "표본 수 — 런·층·사망 수, floor1_death_gap은 스타터 수".

### W-6 (low) — Matchup comment order (complete-03: accepted)
- `INTERFACE_CONTRACTS.md:2415`: "(R-007 배율 > 보통 / < 보통 / 같음)" does not follow the order Strong/Normal/Weak. Read left to right, it maps Normal to "<" and Weak to "같음". The code is `mult > Normal ? Strong : mult < Normal ? Weak : Normal`.
- Fix: "(배율 > 보통 / 같음 / < 보통)".

### W-7 (low) — §11 QA Sim row does not name its classes (complete-06: accepted)
- `ARCHITECTURE.md` §11 "Sim 분류별 예산", QA row. "그 밖의 Qa/Qa0xx… Sim" does not let a reader build the per-category filter the section documents. A loose `~Qa0` filter would also pull in the save-fuzz row.
- Fix: list `Qa007FightFuzzTests`, `Qa008AiFuzzTests`, `Qa010FuzzTests`, `Qa011FuzzSimTests`, `Qa013LeakFuzzSimTests`, `Qa013BotPolicySimTests` and `Qa013GuideSimTests` (only the Sim-category tests in the first three). The note "(042에서 확인)" on the filter syntax could not be reproduced with `--list-tests`. That is not a doc defect.

## Dropped or downgraded
- **acc-save-3 (pending.item check order) → nit, optional.** "디코더는 이 순서로 본다" orders the numbered steps 1–4. Inside step 3 the comma-separated list does not claim an order. Every branch throws `FormatException` → `Corrupt`, so no caller-visible result differs and no implementer has to guess. Reordering step 3 (and DS-20:413) to match WorldDecoder.cs:316-335 (kind count first, then per-candidate duplicate → party → bag) is welcome but not required.

## Checklist
1. Spec/AC: mostly met. The NewRun narrowing is reflected in IC-14a/AD-57 but not in IC-18/ARCH §9/AD-45/AD-55 (R-1). The P11 surface and §11/§14 rows are present.
2–3. Conventions/boundaries: docs only, in scope. Query→Session is recorded as an accepted deviation.
4–8. N/A for code. No production code changed (verify_core still passes).
9. Doc completeness: R-1 is a contradiction between documents on a 040 rule → CHANGES_REQUESTED.
