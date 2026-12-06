# QA: SPIRITDEPTHS-007 (P05 전투 · 상태 · 기술)

**Result: PASS (cloud)** → AWAITING_UNITY. The verification list has `unity-compile` and `unity-editmode`, so `qa=pass` and both Unity items are `pending` until a `unity` run covers SpiritDepths.

Scope tested: the branch `worktree-agent-aa8501a14f150e13e` at `a488e8e` (implementation `c9689db`, `3e2e0a5`, fix `3815666`). The specs used are GAME_RULES R-002, R-005 to R-010 and R-027, CONTENT_SPECS §1 to §4, FEATURE_SPECS F-002 to F-006, and IC-10a/b/c. Contract deviations D-1 to D-5 were ratified in `Docs/DECISIONS.md` (main, 2026-12-06), so they are treated as the spec. Review: `Reports/review/SPIRITDEPTHS-007.md` (APPROVED_WITH_WARNINGS).

Production code was not modified. All new tests are under `Unity/Assets/Game/Tests/EditMode/Core/Qa/Qa007*.cs`. Expected values come from my own transcription of the spec tables (species stats, element ring, the move table, the status table), not from the code or the JSON.

## Verification

| Command | Result |
|---|---|
| `bash studio/scripts/verify_core.sh SpiritDepths` | PASS, 1580/1580 (the developer's 1383 plus 197 QA tests) |
| `dotnet test Core.Tests --filter "TestCategory=Sim"` | PASS, 1/1: `Sim_500RandomFightsKeepTheInvariants`, 4 s (500 fights, 18 253 steps, 7 237 accepted commands, 6 941 attack resolutions, 933 faints, 333 defeats, 1 330 status applications) |
| `python3 studio/scripts/check_meta.py Games/SpiritDepths/Unity` | OK |
| `python3 studio/scripts/check_scope.py SpiritDepths SPIRITDEPTHS-007 --role qa` | OK |
| Mutation probe on a scratch copy (outside the repo, not committed) | 13 of 15 mutations are caught by the QA tests. The other 2 are equivalent (see below) |

**Mutation probe.** One mutation per run, with the `Qa007*` tests only:

| Mutation | QA tests failing |
|---|---|
| `HitRules.Damage` loses its minimum of 1 | 1 |
| Element immunity check removed | 8 |
| Effect roll allowed on a fainted target | 3 |
| Status tick phase skips the t0 + d tick | 5 |
| Target sort reversed | 5 |
| Effectiveness always 100 | 2 |
| AD-27: aim recorded for bursts too | 1 (the new burst-with-cell test) |
| Daze immunity `<` → `<=` | 1 |
| Re-application: equal duration restarts | 1 |
| Boss halving rounds up | 3 |
| STAB always 100 | 2 |
| Burn tick loses its minimum of 1 | 1 |
| Cooldown starts at N − 1 | 96 |
| `ResolvePendingFaints` loses its `Run.Ended` check | 0: equivalent, because `ResolveFaint` repeats the check |
| `ApplyEffects` loses its `Run.Ended` check | 0: equivalent in P05, because faints from hits are deferred, so the run cannot end between hit ② and effect ③ |

## Acceptance criteria

| Item | Status | Evidence |
|---|---|---|
| IC-10a/b/c surface; `MoveShapes` in Combat | PASS | The QA tests compile against `MoveUse.Validate/ValidateMove/Targets/Execute`, `MoveShapes.Area/InRange`, `HitRules.*`, `ICombatRules`, `IStatusRules` and `IStatusBehaviour` (with the D-3 signatures). `Qa007InstallTests.QaRulesMirrorTheDefaultP05Install` shows that the default rule set holds the same P05 types |
| §4.3 faint handling and the order of DamageListeners, KillRewards and IReviver | PASS | `R008_BurstFaintsResolveAfterAllTargetsByDistanceThenCreation`: 4 wilds in mixed creation order, hits and faints both in the order w2, w3, w1, w4, every faint after the last AttackResolved, the spare roll unused, PendingFaints empty. The developer's FaintTests cover the listener, reward and reviver order. I re-ran them and did not duplicate them |
| AD-35 death cause through the session | PASS | `R027_DeathCauseNamesTheKillerAndMove` ×4 ("흙강아지 · 기본 공격", "서리토 · 온기 훔치기", "불씨톨 · 불티 튕기기", "찌릿솜 · 정전기 톡"). It also covers `R027_BurnDeathAtATimeEventStopsTheRestOfThatTime` ("그을음"), `R027_HeroAndAllyFallingToOneBurstHeroFirstEndsTheRunOnce` ("돌무지견 · 쿵쿵 발구름") and `R027_AllyCloserFaintsFirstThenTheHeroEndsTheRun` ("번쩍깃새 · 지지직 고리"). Each case has exactly 1 RunEnded as the last rule event, Run.Result Defeat, PendingFaints empty, and later commands rejected with RunEnded and no second RunEnded |
| AD-27 `LastHeroTargetId` | PASS | `AD27_SetByAimedBoltAndBeamHitOrMissAndKeptAfterTheTargetFaints`: a miss sets it, a beam sets it, and a fainted target is not cleared. `AD27_UnchangedByBurstBumpEmptyAimRejectionsAndOthersMoves`: a beam at an empty cell, a burst, an OnCooldown or NoTarget rejection, and a bump leave it unchanged, and the ally's and wilds' aimed bolts never write it. `AD27_BurstSelfAndAllyMovesGivenAWildCellStillLeaveItUnchanged` covers the same with a wild cell passed to a burst or ally move |
| Install markers `combat`, `status`, `moves`; 11 statuses registered; ValidateBehaviours | PASS | `Qa007InstallTests` (StatusBehaviour: no errors, all 11 IDs). For move effects, only `summon` is unregistered, as D-2 allows (P10). The developer's `DS16_TheContentsP05EffectTypesAreRegistered` covers this |
| **M1**: F-002 AC-02; F-004 AC-01·02·03·06·07·08·12 | PASS | `Qa007AcceptanceSpotTests.F004_AC01_AC02_AC03_*` and `F004_AC06_AC07_AC09_AC11_*` re-run the spec text as written. AC-08 and AC-12 are covered by `R003_R009_IceboundBlocksMoveButNotBumpAndAsleepEndsOnDamage` (always-hit means no hit roll) and `R007_SessionPathHitsMatchTheHandFormula` (no effectiveness line for neutral hits). The developer's tests pass |
| **M2**: F-001 AC-08; F-002 AC-03·04·07·08; F-003 AC-04·08·11 | PASS | Developer tests pass. `R002_R009_CostMultipliers` independently checks hasted 0.5, slowed 2.0, both 1.0, fast + hasted move 0.25, fast + slowed move 1.0, and fast + both 0.5 |
| F-004 AC-04·05·11 | PASS | `F004_AC04_AC05_AC10_*` (16 with the "상성 유리!" line, 6 with HP 5 and the "상성 불리…" line, 19 with the resonance knot) and `F004_*AC11*` (guarded 5, empowered 8) |
| F-005 AC-01~14·16·17, AC-15(b) | PASS | `Qa007MoveCatalogTests` covers all 31 moves. QA also re-ran AC-06 and AC-17 (beam on and off the axis: exact hit order and the Area cells), AC-11 (drain 18 and 12), AC-12 (30 burns, 31 does not) and AC-16 (snow_lull: hit, no V, 꾸벅잠 4, damage 0). AC-14 (cooldown across floors) is covered by the developer's test only. AC-15(a) (drop roll) belongs to P09 |
| F-006 AC-01~12 (C-03) | PASS | `Qa007StatusMatrixTests` and `F006_AC07_FractionalReapplyHpSequence` (HP 24 at 1, then 23, 22, 21 at 2.5, 3.5 and 4.5). `F006_AC12_HeroBurnDeathFirstTheAllyTickIsNotProcessed` (the ally stays at HP 1, last ally 흙강아지). AC-10 (status survives Descend) is covered by the developer's test only. AC-03's UseItem clause belongs to P08 (review W-5) |
| F-008 AC-07 | PASS | Developer test passes |

## Independent checks added (8 files, 197 tests + 1 Explicit Sim)

| File | What it checks |
|---|---|
| `Qa007Fixtures.cs` | QA rule set (session install plus the P05 objects), hand formulas for R-005 to R-007 transcribed from the spec, a reflection-based event describer, and `Qa007FuzzBrain` (random valid move, bump, step or wait, using the progress stream) |
| `Qa007DamageMatrixTests.cs` | **Damage matrix.** 4 orientations (hero→wild, wild→hero, ally→wild, wild→ally) × 8 × 8 species (all 5 elements) × 3 level pairs × 11 moves (all elements, plain bump, melee, bolt, beam, burst, with and without an effect roll) × V {90, 97, 100, 110} × empowered and guarded = **33 792 hits**. Each hit's AttackResolved damage and E, the HP loss, the final ATK and DEF, and the roll count are checked against the hand formula (decimal arithmetic, one floor). **Hit matrix**: 2 orientations × 64 pairs × 3 moves × soaked on either side; roll = chance hits, roll = chance + 1 misses with nothing further rolled; water species stay unsoaked. **R-005 max HP / ATK / DEF / AGI** for 14 species × 5 levels × hero, ally and wild (wild HP × 75/100, ATK × 70/100, nothing else scaled). Also the worked example (clodpup Lv5 30/7/11/5), bosses unscaled (180/13/13/3, 360/22/20/7), the R-007 worked examples plus a 72 576-point formula sweep, the data element chart against the ring, STAB 125/150/100, and session-path hits with the "상성" lines |
| `Qa007MoveCatalogTests.cs` | All 31 moves.json entries against the CONTENT §3 table (element, shape, range, power, accuracy, cooldown, effect). Every move is usable without exception by the hero (session, 12 seeds) and by a wild (MoveUse, 12 seeds) against a target at the range edge. The checks cover AttackResolved only for attack shapes (D-1), cost 1.0, cooldown ready at t + N, self statuses, and the spring_mend heal. The cooldown window is per move: rejected at t + N − 1 with an unchanged fingerprint, accepted at t + N. Range edges: R + 1 orthogonal and diagonal, the user's own cell, no cell, an empty in-range cell, and NoMove for slots 0, 2 (empty) and 4. Also: bolts stop at walls and closed doors, pass grass and allies; a beam continues past the aimed cell to R; a burst needs sight and skips allies. burrow_call gives NotSupported (D-2), and a direct Execute of it does not throw |
| `Qa007StatusMatrixTests.cs` | statuses.json against the R-009 table. Immunity for each of the 11 statuses × 3 sides × 5 elements plus 2 bosses (element, boss, wild-only scared). Boss halving floor(d/2), at least 1, for d ∈ {1, 2, 3, 4, 5, 7}. **Lifecycle** of each turns status with t0 ∈ {0, 1, 2.5, 3.25} × d ∈ {1, 3}: present exactly in [t0, t0 + d), ticks exactly at t0 + 1 … t0 + d (burn and regrowth only), one StatusRemoved(Expired) at t0 + d, burn and regrowth amounts. Also: tick minimum 1, regrowth capped at max, boss burn 3 and 7, a chain of 7 fractional re-applications (ticks only at 1 and 5), equal or shorter re-application gives Weaker with t0 unchanged, the action statuses' max rule, the **daze immunity window** (immune at 0.25 and 4.75 after S = 0, applies at 5; S = the start of the last dazed action; removal by Remove starts the window at Now; boundaries 25.25 immune and 25.5 applies for S = 20.5), soaked AGI floor 0 and burn removal, empowered and guarded floors, cost multipliers, icebound with bump allowed and asleep woken by damage |
| `Qa007FaintAndTargetTests.cs` | Multi-target faint order, the effect roll only for the survivor of a mixed burst, a miss rolls nothing more, a chance-100 effect still rolls, an immune target still uses the roll, hero/ally deaths from one burst in both orders, the death causes above, the R-002 stop on a burn death, and AD-27 |
| `Qa007AcceptanceSpotTests.cs` | Spec-text re-runs of F-004 AC-01 to AC-07, AC-09 to AC-11; F-005 AC-06, AC-11, AC-12, AC-16, AC-17; F-006 AC-07, AC-12 |
| `Qa007InstallTests.cs` | The QA rule set mirrors the default P05 install; the content's status IDs are all registered |
| `Qa007FightFuzzTests.cs` | **Determinism**: 3 seeds × a fixed 200-command script against a 7-creature arena (random wild and ally brains). The full event trace (every public property of every event) and the fingerprint after each step are equal between runs, and a different progress seed diverges. **Fuzz**: random arenas (walls, water, grass, 0 to 2 allies, 1 to 4 wilds, about 1 in 6 a boss, random or default moves, starting statuses through the rules) with state-aware random hero commands. After every step it checks: no exception; HP in [0, MaxHp] for every creature and every HpChanged; no 0-HP creature left before the run ends; PendingFaints empty; time never goes back; RunEnded at most once, exactly once when the run ended, and `Run.Ended` ⇔ state RunEnded; a rejected command leaves the fingerprint unchanged; no duplicate status; no element, boss or wild-only immune status present; no turns status past its end once time events are done; no action status with 0 actions; hits deal at least 1; misses deal 0; no creature faints twice; after the end commands are rejected with RunEnded. 40 fights run in the normal suite, 500 in `[Explicit, Category("Sim")]` |

## Bugs

None found. No failing acceptance criterion and no Critical or High defect.

## Observations (not defects; for the Orchestrator and design)

- **O-1 (design note).** `quick_current` costs its user 0.5 for the action that applies hasted, because the status is in force from t0 = Now and the action time is paid at the end of `MoveUse.Perform`. This is consistent with R-009 "[t0, t0+d)", but R-002 and F-005 do not say it explicitly. `R008_EveryMoveIsUsableByTheHeroAgainstAValidTarget` documents the current behaviour. If design wants the hasting action itself to cost 1.0, that is a rules change.
- **O-2 (design question, Low).** A burst can bring the hero and an ally to 0 HP at the same time. If the hero comes first in target order (equal distance, so party order), the run ends and the ally's pending faint is dropped, as IC-10a requires ("나머지 버림"). The ally then stays in the party at HP 0, and `Run.FinalAllySpeciesIds` lists it as the last ally ("puddlit" in `R027_HeroAndAllyFallingToOneBurstHeroFirstEndsTheRunOnce`). This matches the F-006 AC-12 precedent: a member whose faint was not processed counts as present. It is not asserted, so design can choose either reading.
- **O-3.** `MoveUse.ValidateMove` does not check that the creature knows the move. This is by design, because it is the AI/boss API by move ID. P06 brains must pass only known moves.

## Untested here

- `unity-compile` and `unity-editmode` have not run yet: they need a `unity` workflow run whose job list contains `unity (SpiritDepths)` on a commit that contains this branch.
- F-005 AC-14 and F-006 AC-10 (cooldowns and statuses across Descend) are covered by the developer's tests only, which pass. QA did not re-run them because the fuzz stays on one floor.
- Kill rewards, drops, the reviver lamp and boss scripts are only fakes and slots in P05 (P08, P09, P10). The fuzz uses the Null implementations.
- Real AI (P06): the fuzz brains are random stand-ins, so balance and feel are not judged here.
