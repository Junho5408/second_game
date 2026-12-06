# Review — SPIRITDEPTHS-037

**Result: APPROVED_WITH_WARNINGS**

Base 947a8ea · commits 0246ea8 (A), 374080e (B), dde4b35 (C), d1f124a (D), 3ad16d4 (REVIEW) · reviewer: code-reviewer

## Verification (run by the reviewer)

| Command | Result |
|---|---|
| `python3 studio/scripts/check_scope.py SpiritDepths SPIRITDEPTHS-037` | OK |
| `bash studio/scripts/verify_core.sh SpiritDepths` | PASS — 2493/2493 (baseline 2449 + 44) |
| `dotnet test Games/SpiritDepths/Core.Tests --filter TestCategory=Sim` | 29/29 pass. `[Sim] F-011 AC-10: seeds 1–200 × floors 1–4·6–9 = 1600 floors checked, 496 with a secret room, violations 0` |
| `python3 studio/scripts/check_meta.py Games/SpiritDepths/Unity` | OK |
| AiStepEquivalence goldens: 48 `0x…UL` lines at base vs (Tests + SimTests) at HEAD, sorted diff | identical (8 quick + 40 Sim) |
| `git diff 947a8ea -- Qa/Qa011RuleTests.cs` | only the two allowed tests changed |

## Checklist

1. **Spec / AC** — (A) `ItemRules.ValidateEquip` follows R-022: slot → member → same kind (InvalidItemTarget) → BagFull. `MovePolicy.ForTravel(World, Pos destination)` blocks `Tile.Spring` unless it is the destination. `SpringDry` is never blocked. It is used by `AutoRules.Plan`, which is the only path for ValidateTravel, CanTravelStep and TravelStep, so the start check gives NoPath, and the per-step checks (`GameSession` pre-check and `Automation.CheckStop`) give condition 7 (NoStep). No RNG change: the policy adds one tile read and no draw. There are no other Travel or ForTravel users in Core or Scripts. Auto-explore is out of scope in v1, and the bot does not exist yet. Behaviour matches GAME_RULES R-019 "샘터 피해 가기" and R-022 "같은 종류 매듭", and F-023 AC-14 (a)–(e) plus condition 7.
   (B) `ScenarioBuilder.Spring` reuses `Terrain()` and has the same checks as the other setters (tested). (C) Every listed AC has a test named after it, and the names match the AC numbers in FEATURE_SPECS (F-008 AC-12a/b, AC-13; F-011 AC-10; F-013 AC-26 a–f, 27, 28, 29, 30 a–c; F-016 AC-11 a–d, 12 a/b, 13; F-017 AC-10..12; F-023 AC-14 a–e + Cond7). (D) All five cleanup items are present.
2. **Conventions** — Core has no UnityEngine. The new Sim files are fully `#if`-wrapped with `Explicit`. One assert outside the allowlist (W-5).
3. **Boundaries** — Survival → Map `using` is consistent with AD-48. No new module dependency.
4. **Null / invalid** — `ForTravel` keeps the null check. The spring read is short-circuited after `TerrainBlocked`, which handles out-of-bounds cells.
5. **Performance** — one extra tile compare per BFS cell. Negligible.
6. **Duplication** — none of note. The Sim checker has its own BFS on purpose, as an independent oracle.
7. **Regression risk** — `ForTravel(World)` is removed. Its only production caller (SessionCommandHandlers) and the test callers (ArrivalAndCostTests) were updated. Qa011's two rewritten tests assert the new rule at the same or higher precision: exact path, time, spring unused, HP unchanged, and the destination-use case. For Equip they check reject + Fingerprint/time via `AssertRejected`, plus knot, DEF and time. They are not weakened.
8. **Tests** — the ACs are covered, and the key behaviour changes are mutation-sensitive: removing the spring clause or the same-kind check fails TravelSpringTests, KnotTests and Qa011. The gaps are listed below. None leaves a specified behaviour wrong.

## Warnings (non-blocking — fix in a follow-up task)

**W-1 (medium) — the Equip check order "same kind before BagFull" is not pinned.**
`Tests/EditMode/Core/Rules/Items/KnotTests.cs:59-81` (`F013_AC29_EquippingTheSameKindAsTheWornKnotIsRejected`) and `Qa/Qa011RuleTests.cs` `Knots_FullBag_SameKindEquipRejected…`. The implementation at `Core/Rules/Items/ItemRules.cs:90-92` is correct. In both AC-29 setups the old knot always fits back (bag sturdy ×1 empties the slot; the full bag has a sturdy stack of 3 with room), so the result is InvalidItemTarget whatever the order. The pre-review mutation moved BagFull above the same-kind check, and the whole suite stayed green. Impact: a later refactor could reorder the checks, against GAME_RULES R-022 line 421, without any test failing. Fix: add a case with a full bag where the sturdy stack is at its max of 20 (`Bag("sturdy_knot", 20).FillBag()`) and the hero wears sturdy: `Equip(0, hero)` → `InvalidItemTarget`. Optionally add the same setup with a different worn kind → BagFull.

**W-2 (low) — F-008 AC-12 (a) "마지막 본 칸 (1,1)" is not asserted.**
`Tests/EditMode/Core/Rules/Recruit/RecruitTests.cs:459-497`. The Fleeing→Hunting change at time 0 is asserted, but `c.LastSeen` is not. Caveat: `Submit` returns after the wild's own time-0 turn, whose sight refresh sets LastSeen to the visible hero, so an assert after `Submit` checks the AC clause literally but cannot isolate a fault in `RecruitRules.Fail`. Fix: add `Assert.AreEqual(new Pos(1, 1), c.LastSeen)` right after the ribbon `Submit`, which checks the AC clause literally. To pin the fail path itself, add a direct `RecruitRules`-level check of LastSeen right after a failed recruit of a fleeing wild.

**W-3 (low) — the oracle for the F-017 AC-12 last clause is weak.**
`Tests/EditMode/Core/Rules/Traps/TrapTests.cs:387-408`. The hidden state of the arrived floor is compared with a second session that runs the same Descend/arrival path, not with "the generation result for (run seed, starter, floor)". A deterministic arrival-time change to hidden state that makes no RNG draw and no event would change both sides equally. The forced-roll count, the unchanged Progress state and the zero-reveal-event asserts cover the likely regressions. Fix: compare `FloorSecrets` with a generation reference (`GenPreview`/`GenFixtures.Trace` as F-011 AC-02 uses), or at least assert that every trap is Hidden and that the secret-door count equals the generator's.

**W-4 (low) — the F-011 AC-10 checker self-test never breaks condition ③.**
`Tests/EditMode/Core/Gen/SecretRoomEscapeSimTests.cs:179-207`. The `EachBrokenConditionIsReported` cases are corner, split, doorBehindPillars and twoDoors. None asserts "unreachable from the entrance through the door" or "not on the secret room's ring". The ring case is mostly covered by the distance-1 check. The checker code itself reads correctly: all three R-020 conditions, Walk from `f.Arrival` with the secret door passable, ring and corner math. Fix: add a `doorCutOff` case that walls the cells outside door (3,19) → expect "unreachable from the entrance". Optionally add an off-ring door case.
Related note: condition ② walks from `inner[0]` over any passable cell, including cells outside the room. It is confined only if the room really is sealed. A room with a split interior plus a second, non-secret opening would pass ②. The AC wording asks for connectivity among the room's own floor cells. Restricting the walk to `Inside(room, ·)` cells would make ② exact.

**W-5 (low) — `Assert.IsInstanceOf` is not on the CODING_CONVENTION §2 (W-03) allowlist.**
`Tests/EditMode/Core/Rules/Items/CharmTests.cs:261`. It exists in Unity's NUnit 3.5, and the PlayMode tests use it, so a compile break is unlikely. It is still a convention deviation in a Core test. Fix: use `var e = rule[changed + 1] as SecretDoorRevealedEvent; Assert.IsNotNull(e, …)`, or have the architect add `IsInstanceOf` to the allowlist.

**W-6 (low) — the light F-011 AC-10 tests are compiled out under Unity.**
`SecretRoomEscapeSimTests.cs:155-208`. `SecretRoomEscapeCheckTests` (not Sim) sits inside the file-wide `#if !UNITY_5_3_OR_NEWER`. It runs in verify_core but never in Unity EditMode. CODING_CONVENTION §2 (AD-22) puts the light 1–3 seed companion in an unwrapped, non-Explicit file. Fix: move `Escape/Walk/Inside` into an internal helper and the checker tests (plus a 1–3 seed generated-floor check) into an unwrapped `Gen/SecretRoomEscapeTests.cs` (gen_meta).

## Notes (no action required)

- **F-011 AC-10 floor domain.** The Sim covers floors 1–4·6–9 (1600 floors). The AC says 2–4·6–9 (1400). Floor 1 never has a secret room, so the secret-room count (496) and the 0 violations are unaffected, and the task description said "층 1~9". If the report should match the AC wording exactly, quote 1400 for the AC domain.
- **F-023 AC-14 condition-7 test.** The wild is injected with `Testing.Spawn` between two steps, so the stop comes from the `GameSession.Continue` pre-check (`CanTravelStep`), not from `CheckStop` after a step. The test is mutation-sensitive to the spring rule: without the rule the hero would step. The setup reading is acceptable.
- **F-017 AC-12** compares against a descent after three waits. It is listed under W-3; the implementer flagged this reading.
- **F-008 AC-12a** sets `TraitFleeUsed`/`FleeUntil` directly through the internal setters. IC-13 has no notation for them, and the brief allowed this.

## 계약 갱신 필요 (architect — INTERFACE_CONTRACTS sync, Docs/tech outside this task's scope)

1. **IC-09b** (`INTERFACE_CONTRACTS.md:~1401`). Replace `ForTravel(World w)` with `public static Func<Pos, bool> ForTravel(World w, Pos destination)`. This is a replacement, not an overload. Add "목적지가 아닌 마르지 않은 빛샘(Tile.Spring)" to the blocked set; a dried spring is floor.
2. **IC-10g** `ValidateEquip` comment (`:~1775`). Add the same-kind rule (InvalidItemTarget) and the check order slot → member → same kind → BagFull.
3. **IC-13** (`:~1985`, notation table `:~2088`). Mark `ScenarioBuilder.Spring(params (int x, int y)[] cells)` as implemented by 037 (it was "037이 추가 예정"), with the notation row `b.Spring((x,y), …)`. Build checks are the same as for the other terrain setters.

## Status

Verification items: `core-tests`, `review` (no `qa`, no `unity-*`) → **COMPLETED** (`review=pass`).
