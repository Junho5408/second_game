# QA: SPIRITDEPTHS-010 (P08 성장·영입·가방 명령·식별)

**Result: FAIL (FIX_REQUIRED)**. Every acceptance criterion passes. One confirmed defect, BUG-SPIRITDEPTHS-010-1 (review W-5), has **Low** severity. Following the Orchestrator's instruction for this task ("W-5 … report it as a bug if the test fails; any real bug → FIX_REQUIRED"), the task goes back for a one-line fix. The bug's reproduction test is committed and currently fails: `verify_core` shows 1 failure in 2199 tests until the fix lands. **Do not merge before the fix.**

Scope tested: branch `worktree-agent-a653a17ce88f0ba16` at `baf8255` (implementation `77faee3`, review `baf8255`). Specs used:
- GAME_RULES R-002, R-009 (꽁꽁), R-012–R-015, R-022, R-023, R-029
- FEATURE_SPECS F-006 AC-03, F-007, F-008, F-013 (P08 part), F-014
- CONTENT §2, §5, §6, §11
- DECISIONS 2026-12-06: an empty or out-of-range bag slot is rejected with InvalidItemTarget (commit `60a50b2` on the Orchestrator branch); design 029 R-002 (the cost is paid after the effect)

Production code was not modified. The new tests are in `Unity/Assets/Game/Tests/EditMode/Core/Qa/Qa010*.cs`:
- Fixtures, Growth, Recruit, Bag, Identify, Fuzz: 118 test cases in the normal run, plus 1 Explicit Sim test.
- They use the real default rule set (`Qa008.DefaultWith`). `Qa010.NoAi()` removes only the brains. The developer's `GrowthFixtures` are not used.
- R-012 and R-015 reference formulas, CONTENT §11 cumulative table and hand stat formulas (`Qa007.HandMaxHp`) are typed from the specs, not read from the code.

## Verification

| Command | Result |
|---|---|
| `bash studio/scripts/verify_core.sh SpiritDepths` | **FAIL 1 / 2199** (2081 before QA + 118 QA cases). The only failure is `W5_RecruitedTraitFleer_HasNoWildFleeFlag`, which is BUG-SPIRITDEPTHS-010-1 |
| `dotnet test Games/SpiritDepths/Core.Tests --filter "TestCategory=Sim"` | PASS 25/25 (24 earlier + `Fuzz_Sim_200Seeds_400Steps_WithReplay`), 1 min 50 s |
| `dotnet test … --filter "TestCategory=Sim&FullyQualifiedName~Qa010"` | PASS, 28 s. Totals are in the fuzz section below |
| `python3 studio/scripts/check_meta.py Games/SpiritDepths/Unity` | OK (6 new `.meta` from `gen_meta.py`) |
| `python3 studio/scripts/check_scope.py SpiritDepths SPIRITDEPTHS-010 --role qa` | OK |
| Mutation probe on a scratch copy outside the repo (not committed), `Qa010*` only | 11 of 12 mutants killed. The 12th is equivalent with the current data (table below) |

### Mutation probe

| Mutation | Killed by |
|---|---|
| M1 / W-2: status bonus without dazed | `R015_ChanceGrid…` ×3, `R015_StatusBonusRows("dazed")`, `R015_RollBoundary(… "dazed", 80)` |
| M2 / W-2: status bonus without icebound | `R015_ChanceGrid…` ×3, `R015_StatusBonusRows("icebound")`, `R015_RollBoundary(… "icebound", 80)` |
| M3 / W-6: `ClearCooldown` emptied | `R013_RelearnedMoveHasNoCooldown_ByChoice`, `…_ByEmptySlot` |
| M4 / W-6: no `UpdateMemory` on recruit success | `R015_Success_TheNewAllysSightEntersPartyMemoryAtOnce(True)` |
| M5 / W-6: `ResetWildAi` emptied | `R015_Success_FullStateAndEventOrder` |
| M6: kill experience given to allies before the hero | 4 tests (hand sequence, 90-kill model, decay, queue order) |
| M7: decay row off by one (`>=` instead of `>`) | `R012_KillExp_EveryReceiverAndWildLevel…`, hand sequence, 90-kill model |
| M8: no identification by elimination | `R023_Elimination…` ×2, `R023_RealRuns…` ×30 |
| M9: ally cap `>` instead of `>=` | hand sequence, 90-kill model, `R014_CappedAlly…`, fuzz smoke (ally Lv > hero Lv) |
| M10: PartyFull at 3 allies | `R015_RejectCodes_AndTheirOrder`, fuzz smoke (3 allies) |
| M12: no memory update after PickUp | `R022_DropMergesWithASameKindTop_AndPilesAreLifo` |
| M11: evolve at every level-up (no "once" flag) | Not killed. This mutant is **equivalent** with today's data, because a second-stage species has no `evolvesTo`. The developer's AC-07 log-count test has the same limit |
| Fix check: `c.TraitFleeUsed = false;` added to `ResetWildAi` | All 118 QA cases pass, so the proposed fix is enough for BUG-1 |

## Review hand-over items

| Item | Status | Evidence |
|---|---|---|
| W-2 (medium): no tests for the dazed and icebound bonus | **Covered** | `R015_StatusBonusRows`: dazed 35, icebound 35, asleep+dazed 35, dazed+icebound 35 (the bonus counts once), burn 20, scared+slowed 20. `R015_ChanceGrid_HpStatusLevel_MatchesTheHandFormula`: hero Lv 1/2/4 × wild Lv 1–8 × every HP from 1 to max × 10 status sets × AI 자는 중 on/off. That is 6 × 10 × 8 × (12…37 HP) ≈ 12 000 cells, compared with `clamp(20 + floor((100 − hp%)·6/10) + bonus − 10·max(0, Δlv), 5, 95)` and the hand-computed wild max HP. `R015_RollBoundary`: Roll(chance) succeeds and Roll(chance + 1) fails at 20, 80 (dazed), 80 (icebound), 44, 5 (lower clamp) and 95 (upper clamp: max HP 150, HP 1 → hp% 0). Kills M1 and M2 |
| W-5 (low): `ResetWildAi` keeps `TraitFleeUsed` | **Confirmed → BUG-SPIRITDEPTHS-010-1** | `W5_RecruitedTraitFleer_HasNoWildFleeFlag` fails (below). I found no gameplay consequence: no production path turns an ally back into a wild, and the AI damage listener ignores allies. The flag stays in the fingerprint and in the save JSON |
| W-6 (low): steps no test pins down | **Covered** | ClearCooldown: a relearned move with an old cooldown entry (ready at t50) is usable at once, both through a choice (ash_wave) and through an empty slot (cinder_nip). Other moves keep their cooldowns (40, 30). ResetWildAi: a hunting wild with LastSeen, AiGoal, InvestigateWaits 2 and FleeUntil t9, once recruited, has every wild-AI field equal to an ally created with `Put` (BrainId, Ai, AiGoal, LastSeen, InvestigateWaits, FleeUntil). UpdateMemory: Room(12,3) cell (10,2) is in the wild's sight (65 ≤ 72) and outside the hero's (82). After a successful recruit it is remembered at once, with its item; after a failure it is not. Kills M3, M4 and M5 |
| W-7 (low): duplicate or split tests (developer files) | No coverage gap | This is about test structure in the developer's own files, so I left those files alone. One real gap was near it: R-009 "꽁꽁: 아이템 가능" was tested only through UseItem. `R009_IceboundHeroCanPickUpAndDrop` adds it: PickUp and Drop are accepted while icebound (1.0 each) and Move is rejected (Icebound) |
| W-4b (low): shown name built in two places | **Covered** | `R023_RealRuns_ShownNameEqualsLogName…` (30 real runs): for all 13 unidentified kinds, `Identification.DisplayName` equals `Texts.ItemName` before and after identification. The 7 dew names are distinct, the 6 charm names are distinct, and none shows the real name before identification |
| W-8 (`ExpGained.ExpAfter` = before the cap) | Observed, not a bug | The spec does not define this value, and nothing reads it yet. It stays a contract question for the architect |

## Acceptance criteria

"Dev" means a developer test that I read against the spec and that passes. "QA" means a new independent test.

| AC | Result | Evidence |
|---|---|---|
| IC-10d/e/f surface, GrowthSlot (AD-31), KillRewards experience, ribbon `IItemEffect`, install markers | PASS | Dev `P08InstallTests`. QA runs everything on the real default rule set: `s.Testing.GiveExp` goes through the installed growth slot, and kills go through KillRewards |
| Learn queue AD-16 (evolution events before learn events) | PASS | QA `R014_EvolutionHappensRightAfterLv7_ThenTheLearnQueue`: sparknut Lv4 + 175 → Lv9. Event order: ExpGained, (LeveledUp, HpChanged) ×3, Evolved, HpChanged(Evolve), (LeveledUp, HpChanged) ×2, MoveLearned(hearth_glow), LearnChoiceRequired(ash_wave). Levels 5–9; max HP 60 (by hand); HP stays full |
| F-007 AC-01–07, 09–14 | PASS | Dev tests, with the hand values re-checked. QA adds the following |
| ↳ R-012 distribution | PASS | `R012_KillExp_EveryReceiverAndWildLevel…`: all 400 level pairs. `R012_CumulativeTable_FromLv1` (19 cases): exactly cum(L) gives Lv L with 0 exp; cum(L) − 1 gives Lv L−1 with need − 1. `R012_HandComputedKillSequence…`: 17 kills, each row computed by hand in the test (ally cap 12 → 9, cap lifting after the hero's level-up in the same kill, 50 % rows, 0 % row). `R012_NinetyKills_ThreeMembers…`: 90 pseudo-random kills with a hero and 2 allies; after every kill all three members' level and exp match the reference model, through all three evolutions. `R012_DecayUsesEachReceiversOwnLevel` (2 and 5). `R012_AWildKilledByABurnTickGivesExperience` (no killer, R-012 "원인 무관"). `R012_Lv20…` |
| ↳ R-013 queue | PASS | `R013_TwoMembersWaiting…`: both members reach Lv11 from one kill. The queue is hero then ally, and only the hero's `LearnChoiceRequired` is shown at first. LearnChoice for the ally is rejected (InvalidChoice) while it is the hero's turn, and after the hero skips, the hero is rejected too. No time passes between the choices. After the last answer, time resumes up to the hero's turn. `R013_OneMemberTwoQueuedChoices_InLevelOrder` (ash_wave, then boulder_ram replaces it). `R013_InvalidSlot…` (−1, 4, 99, unknown member). `R013_ChoiceFromATimeEvent…`: a burn kill at t1 creates the choice, and no creature acts at t1 until it is answered |
| ↳ R-029 LearnPending | PASS | `R029_LearnPending_RejectsEveryOtherCommandKind`: 21 commands, all rejected as LearnPending, including ChooseItemTarget (before NoChoicePending), bad bag slots (before InvalidItemTarget), Throw/Equip (not yet installed, before NotSupported), Release, Focus, Descend and Travel. Fingerprint, time and state are unchanged |
| ↳ R-014 timing | PASS | `R014_CappedAllyEvolvesOnlyWhenTheCapLifts`. `R014_FirstStageAboveTheEvolveLevel…`: a clodpup ally at Lv8 evolves at Lv9, and the cairnhound Lv9 move (quake_stomp) is queued in the same gain. `R014_NoEvolutionForSecondOrSingleStage` (cairnhound, frostcap to Lv12). `R014_SparknutToLv20_EvolvesExactlyOnce` (19 level-ups, 1 evolution) |
| F-008 AC-01–06, 08–11 | PASS | Dev tests. QA adds the chance grid and boundaries (W-2 above) and `R015_Success_FullStateAndEventOrder`. In that test: the recruit joins at the end of the recruit order; Lv min(3, 2) = 2; exp 0; no wild correction (max HP by hand); HP keeps its ratio; all statuses are removed and daze immunity starts at t1; the cooldown (t7) and Next 2.5 are kept; moves are kept; event order is ItemUsed → RecruitAttempted → HpChanged → StatusRemoved ×2 → VisionChanged. Failure: `R015_Failure_WakesAndHunts_OtherStatusesStay` removes only asleep (dazed and icebound stay), AI → 쫓음 with last seen cell = the hero, order ItemUsed → RecruitAttempted → StatusRemoved → AiStateChanged. A hunting wild gets no state events. `R015_RejectCodes_AndTheirOrder` checks the order NoTarget → NotRecruitable → PartyFull: a far boss gives NoTarget; an adjacent boss with the party full gives NotRecruitable; summon, boss cell, empty cell, no target, ally, hero and unknown Id are covered; after a release the same wild can be recruited, and the order becomes [old ally, recruit]. `R016_FocusOnTheRecruitIsReleased` (AI on): FocusChanged(null), and the new ally cannot be focused. Release: a knot goes into a full bag when a stack of the same kind has room (19 → 20); with 20 it drops on the hero's cell (BagOverflow). Releasing the same ally twice gives NoTarget. Release without a knot emits AllyReleased → CreatureRemoved → VisionChanged |
| F-013 AC-01, 02, 11, 21, 22, 25 | PASS | Dev tests. QA `Qa010BagTests` checks: 45 items fill 20 / 20 / 5; same-kind slots fill first in slot order, then the first empty slot; with a full bag and two partial stacks, 3 are taken and 2 stay on the floor; BagFull depends only on the **top** stack; Drop onto a same-kind top merges (the floor has no limit of 20); LIFO with three stacks; picking up 35 fills 20 + 15; memory is cleared when the cell empties. Empty and out-of-range slots (−1, 1, 15, 16, 1000, int.MinValue) are rejected as InvalidItemTarget for both Drop and UseItem, as DECISIONS requires. `R022_RandomDropPickUpWalk…` runs 40 layouts × 60 steps: item counts are conserved per kind (bag plus all floor piles), every stack stays 1..20, every accepted action costs 1.0, and rejections change nothing |
| F-006 AC-03 (in full) | PASS | Dev `InventoryTests.F006_AC03_*`, plus QA `R009_IceboundHeroCanPickUpAndDrop` |
| R-023 identification (F-014 groundwork) | PASS | `R023_IdentificationSurvivesDescend…`: identification survives a real Descend command; a new run with the same seed starts with nothing identified and the same names. `R023_Elimination_EveryPossibleLastKind`: for each of the 13 possible last kinds, it is identified exactly at the second-to-last identification (event `ByElimination`), never earlier, and the other category is untouched. `R023_UseItemIdentifies…`: ItemUsed → ItemIdentified before the effect; the 6th dew kind used also identifies the 7th; 1.0 per use. A rejected use identifies nothing. Identification is part of the fingerprint |
| R-001 determinism | PASS | `R001_SameSeedSameCommands…` (seeds 3, 17, 41): a scripted mix of Exp, evolution, choices, recruits on the seed's own progress flow, kills, drops, pick-ups and release gives the same fingerprint and the same event sequence. Every fuzz seed is also replayed (below) |

## Fuzz (real generation + full default rule set + growth/recruit/bag driver)

`Fuzz_Sim_200Seeds_400Steps_WithReplay` (Explicit, Sim) and `Fuzz_Smoke_TenSeeds_150Steps_WithReplay` (always runs).

Set-up per seed:
- real floors 1–9 and the 3 starters;
- hero level from random experience (0–350), very tough in 2 of 3 seeds;
- 0–2 allies at most the hero's level (some with knots);
- 1–3 weak or asleep wilds next to the hero;
- a random bag that is sometimes full;
- items under the hero.

Driver:
- Commands: Wait, Move, UseMove, PickUp, Drop (slots −1..16), ribbon (adjacent wild by Id or cell, a random creature, a random slot), Release (ally or any creature), LearnChoice. A pending choice is answered validly 70 % of the time; 15 % of the time the answer must be rejected as InvalidChoice, and 15 % of the time another command must be rejected as LearnPending. LearnChoice and ChooseItemTarget with no choice pending must be rejected as NoChoicePending. Also party orders, Focus, Travel to the stairs and Descend.
- Stimuli between steps: `GiveExp` to a random member, identification, a new weak wild, items under the hero, a shortcut to the stairs.

Invariants checked after every step:
- no exception;
- party ≤ 3 (allies ≤ 2), and sides match the ally list;
- ally Lv ≤ hero Lv;
- Lv 1..20 with exp 0..need − 1 (0 at Lv 20);
- 1 ≤ HP ≤ max while the run is on;
- bag stacks 1..20;
- AwaitingLearnChoice ⇔ a learn choice is pending, and the queue is empty while awaiting a command;
- learn requests belong to party members only;
- no creature knows a move twice;
- a successful recruit is an ally at no more than the hero's level, and a failed one stays a wild;
- chance 5..95;
- no wild gains experience;
- forced rejections give the exact expected reason;
- sampled rejections leave the fingerprint unchanged.

Each seed is replayed: same per-step signatures and same final fingerprint.

200-seed totals:

| Measure | Value |
|---|---|
| Steps | 54 060 (29 755 accepted, 24 305 rejected) |
| Recruits | 736 succeeded, 1 296 failed |
| Releases | 588 |
| Learn choices answered | 426 |
| Forced rejects as expected | 98 LearnPending, 83 InvalidChoice |
| Pick-ups / drops | 1 911 / 1 914 |
| Floors descended | 313 |
| Level-ups / evolutions | 294 / 20 |
| Faints | 1 937 |
| Kinds identified | 1 090 |
| Runs ended | 101 |
| Max hero Lv | 20 |
| Reject mix | NoTarget 6 175, Blocked 3 748, NothingHere 3 368, InvalidItemTarget 4 157, NotOnStairs 2 391, NoChoicePending 1 591, NotSupported 930, OnCooldown 597, NoPath 504, NotRecruitable 326, PartyFull 159, BagFull 102, LearnPending 98, InvalidChoice 83, NoMove 56, Icebound 20 |

**0 invariant failures, 0 replay differences.**

## Bugs

### BUG-SPIRITDEPTHS-010-1 — a recruited ally keeps the wild-only `TraitFleeUsed` flag (review W-5)

- **Affected feature:** R-015 recruit success (`RecruitRules.ResetWildAi`), IC-10e. The class comment says "a recruited ally equals one created as an ally".
- **Severity:** Low. No gameplay effect found: no production path turns an ally back into a wild, and `AiOnDamageListener` handles wilds only. The stale `true` does stay in the fingerprint and the save JSON (`WorldJson` `"traitFleeUsed"`). So a recruit that once trait-fled and one that never did differ in saved state while behaving the same.
- **Preconditions:** a species with a 도망 임계 (staticfluff or stormjelly, 25 %) whose trait flee has happened as a wild.
- **Reproduction** (`Qa010RecruitTests.W5_RecruitedTraitFleer_HasNoWildFleeFlag`, default rules without brains):
  1. Room(5,5), bag ribbon 1. Hero sparknut Lv1 at (1,1). Ally staticfluff Lv1 created as an ally at (1,2). Wild staticfluff Lv1 at (2,1) with HP 9 of 12.
  2. `Roll(1, 90)`, then `Move(E)`. The bump does 7 damage, leaving 2/12 ≤ 25 %, so the wild trait-flees (`TraitFleeUsed = true`, AI 도망).
  3. `Roll(1)`, then `UseItem(0, wild)`. The recruit succeeds: Side Ally, `FleeUntil` null, AI fields reset.
- **Expected:** `TraitFleeUsed` equals the created ally's value (false), like every other wild-only AI field that `ResetWildAi` resets.
- **Actual:** `TraitFleeUsed == true`.
- **Evidence:**
  ```
  Failed W5_RecruitedTraitFleer_HasNoWildFleeFlag
    W-5: a recruited ally's wild-only TraitFleeUsed must equal a created ally's (false)
    Expected: False
    But was:  True
  ```
  On a scratch copy, adding the one line `c.TraitFleeUsed = false;` to `ResetWildAi` makes all 118 QA cases pass.
- **Reproducibility:** 100 % (deterministic).
- **Suggested fix:** that one line in `RecruitRules.ResetWildAi`. The QA test above becomes the regression test.

## Observations (not defects)

1. **R-015 literal "실패 → AI 쫓음":** this also ends a trait 도망 early. `R015_Failure_OnATraitFleeingWild_Hunts` pins the literal rule. `FleeUntil` is left set after such a failure, but nothing reads it (the wild is no longer 도망 and `TraitFleeUsed` stays true). If design wanted "a fleeing wild keeps fleeing", that is a GAME_RULES question for game-designer. The current behaviour matches the text.
2. **W-8:** `ExpGained.ExpAfter` is the value before the cap and before level-ups (for example 22 while the real value is 19). The meaning is not in IC-05, and nothing reads it yet.
3. **Equivalent mutant M11:** the evolve-once flag cannot be tested with today's species data (no 3-stage line). It is correct by reading.

## Untested areas

- Real dew and charm effects: insight dew and the ally cap (F-013 AC-12/20), the tempering charm with evolution (F-007 AC-08), identify-charm choices (F-014 AC-04/07/08), thrown dews identifying their kind. These are P09. QA used stand-in effects only for the UseItem → identify order.
- Boss kill experience 40 (R-012) and save/restore of the learn queue, item choice and identification (R-028). These are P10.
- Unity presentation of level-up, choice and recruit UI. No `unity-*` items on this task.
- F-014 AC-02 (colour spread over 100 seeds, Sim) was not re-run. QA checked distinct names and the same assignment for the same seed over 30 real seeds.

## Re-test after the fix (2026-12-06)

**Result: PASS** → COMPLETED. The verification list is `core-tests`, `review`, `qa`. It has no `unity-*` item, so a passing QA completes the task.

Scope: `d2a4430`, the fix plus the developer's regression test `R015_ARecruitHasTheWildAiFieldsOfAPutAlly`, and `dc80ffc`, review APPROVED. Since `bba1362` the only production change is the single line `c.TraitFleeUsed = false;` and its doc comment in `RecruitRules.ResetWildAi` (`git diff --stat bba1362 HEAD`: RecruitRules.cs, RecruitTests.cs, the review report and the task file).

| Command | Result |
|---|---|
| `dotnet test … --filter "W5_RecruitedTraitFleer…\|R015_ARecruitHasTheWildAiFieldsOfAPutAlly"` | PASS 2/2 |
| `bash studio/scripts/verify_core.sh SpiritDepths` | PASS 2200/2200 |
| `dotnet test Games/SpiritDepths/Core.Tests --filter "TestCategory=Sim"` | PASS 25/25 (1 min 53 s), including `Fuzz_Sim_200Seeds_400Steps_WithReplay` |
| Qa010 fuzz totals | Same as the first pass: 54 060 steps, 736 recruits, 0 invariant failures and 0 replay differences. The fix does not change any fuzz signature |
| `python3 studio/scripts/check_meta.py Games/SpiritDepths/Unity` | OK |
| `python3 studio/scripts/check_scope.py SpiritDepths SPIRITDEPTHS-010 --role qa` | OK |

BUG-SPIRITDEPTHS-010-1 is **closed**. Every acceptance criterion still passes. The observations and untested areas above are unchanged.
