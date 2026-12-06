# Review: SPIRITDEPTHS-036 — 계약 동기화 6 (P09·033·034 후속)

- Reviewer: code-reviewer
- Base: 80501ca · Head: f430a9f (branch worktree-agent-a3546152e475c77b6)
- Result: **CHANGES_REQUESTED**

## Checks run
| Command | Result |
|---|---|
| `check_scope.py SpiritDepths SPIRITDEPTHS-036` | OK (only `Docs/tech/` + own task file) |
| `verify_core.sh SpiritDepths` | PASS, 2449/2449 |
| `check_meta.py Games/SpiritDepths/Unity` | OK |

## Verified against code (no finding)
- IC-05 / AD-47 LightChanged timing (Decay only when light > 0; AddLight clamps, always emits, null → ArgumentNullException; Crossed/Band semantics; light-out damage after Decay in the same step).
- IC-06 `TileGrid.Version` (SetTile always increments, `Clone` copies Version) and DistanceField internals (`BeginBlockedSnapshot`, `MarkBlocked`, `WalkCandidateCount` 0 outside / −1 impassable start — `DistanceField.cs:172-183`, `WalkCandidateAt`, both test hooks, `ComputeForStep` ReferenceEquals fast path, snapshot lifetime).
- IC-07 PathBuffer users, IC-10g P09 public/internal surface and listener orders, IC-11, IC-13 (`Door`/`SecretDoor`/`Light` exist, `Spring` does not — marked for 037).
- AD-51 CI precedents (runs 47587431517, 47594091454), CONV §2 W-03 list updated; CONV §1.4 "알려진 위반" sentence removed.
- ARCH §11 / AD-44 / §14 033 numbers match review 033 and task-033 notes.

## Findings

### F-1 (must fix) — AD-49 / IC-10g give a false reason why `TrapRules.Reveal` cannot be reused
- Location: `Docs/tech/ARCHITECTURE.md:409` (AD-49 rationale: "Items는 함정을 드러내면 안 되므로 `Reveal`을 그대로 쓸 수 없다"); `Docs/tech/INTERFACE_CONTRACTS.md:1808` (IC-10g "숨은 함정은 드러내지 않는다(Reveal을 쓸 수 없는 이유)").
- Problem: `TrapRules.Reveal(w, cell, r)` only reveals a trap on **that same cell**, and a trap can never be on a secret-door cell: generation keeps traps `TrapClearance` away from doors/secret doors (`Gen/FloorConstraints.cs` ~412-419, `Gen/FloorAttempt.cs` ~622), and `ScenarioBuilder.Build` throws for a trap on a non-floor-like cell (`Testing/ScenarioBuilder.cs:438`; `Util/Tiles.IsFloorLike` excludes SecretDoor). Calling `Reveal` per secret door would therefore reveal no traps. The actual reasons are (a) the dependency rule — `Rules/Items` may depend on `Rules/*` only up to P08 (ARCH §2.1 row 62) and `Rules/Traps` is P09 (this is exactly what the code comment in `Rules/Items/CharmEffects.cs` MapCharmEffect says: "Items may not depend on Rules/Traps (ARCHITECTURE §2.1)"), and (b) no `RevealReason` (Manual/Search/Trigger) fits the map charm.
- Impact: The task's purpose is to make the contract state what the code does. A decision record with a false premise misleads future work — a developer who notices traps never coincide with secret doors may conclude the stated obstacle is void and route Items through `TrapRules.Reveal`, introducing the forbidden Items → Traps dependency.
- Fix: In AD-49 rationale and the IC-10g note, replace the "hidden traps" reason with the dependency rule (Items ≤ P08, Traps = P09; ARCH §2.1) plus the missing `RevealReason`. Keep "지도 부적은 숨은 함정을 드러내지 않는다" as a behaviour statement (it is correct, CONTENT §5.3), just not as the reason.

### F-2 (fix together) — AD-52 ③ call chain does not compile as written
- Location: `Docs/tech/ARCHITECTURE.md:412`, AD-52 ③: "`new ScenarioBuilder(db).RoomKnown(w, h).Light(1).Hero(…)` → `AppRig.Attach`".
- Problem: `ScenarioBuilder.Hero` returns `PutSpec`, not `ScenarioBuilder` (`Testing/ScenarioBuilder.cs:274`), so the chained value cannot be passed to `AppRig.Attach(app, b)`. IC-13 (`INTERFACE_CONTRACTS.md:2107`) writes it correctly ("`.Light(1)` + `Hero(…)` → `AppRig.Attach(app, b)`"), so the two documents disagree.
- Impact: The F-024 AC-08 test task would follow a recipe that fails to compile, or must guess which document is right.
- Fix: Write AD-52 ③ like IC-13/HudTests: keep `b = new ScenarioBuilder(db).RoomKnown(w, h).Light(1)`, call `b.Hero(…)` separately, then `AppRig.Attach(app, b)`.

### F-3 (fix together) — IC-10g ShrineListener text omits fainted-member skip
- Location: `Docs/tech/INTERFACE_CONTRACTS.md:1793` ("파티 순서로 파티원마다(어디 있든) 최대 HP까지 회복 …").
- Problem: `Rules/Survival/ShrineListener.cs:34` skips members with `Hp <= 0` (`if (m.Hp <= 0) continue;`); heal and cleanse run per member, interleaved. The text does not state the skip.
- Impact: A test author could expect a fainted member to be healed by a spring.
- Fix: Add "쓰러진 파티원(Hp ≤ 0)은 건너뛴다" and state that heal then cleanse run per member in party order.

## Summary
The sync is otherwise thorough and accurate. F-1 is a factual error in a contract/decision record whose purpose is code accuracy; F-2 is a cross-document contradiction in a test recipe. All three fixes are small and stay inside `Docs/tech/`.

---

# Re-review (fix pass 1)

- Reviewer: code-reviewer
- Base: 80501ca · Previous review: 74834bb · Head: 5ae75de (fix commits e6db0b0, 5ae75de)
- Result: **APPROVED**

## Checks run
| Command | Result |
|---|---|
| `check_scope.py SpiritDepths SPIRITDEPTHS-036` | OK |
| `check_meta.py Games/SpiritDepths/Unity` | OK |
| `verify_core.sh SpiritDepths` | PASS, 2449/2449 |

## Findings status
- **F-1 resolved.** AD-49 rationale (`ARCHITECTURE.md:409`) and the IC-10g note (`INTERFACE_CONTRACTS.md:1808`) now give the real reasons: (a) `Rules/Items` may depend on `Rules/*` only up to P08 and `Rules/Traps` is P09 (§2.1; matches the comment at `Rules/Items/CharmEffects.cs:134`), (b) no `RevealReason` fits (enum is `Manual`/`Search`/`Trigger`, `Events/RevealReason.cs`). The bracketed note that traps never sit on secret-door cells is accurate and is stated as behaviour, not as the obstacle.
- **F-2 resolved.** AD-52 ③ and the IC-13 F-024 AC-08 row both use `var b = new ScenarioBuilder(db).RoomKnown(w, h).Light(1);` + separate `b.Hero(…);` → `AppRig.Attach(app, b)`. Compiles against `ScenarioBuilder.cs:92/173/274` (`RoomKnown`/`Light` return `ScenarioBuilder`, `Hero` returns `PutSpec`). The two documents agree.
- **F-3 resolved.** IC-10g ShrineListener text now states fainted members (`Hp <= 0`) are skipped and heal → cleanse runs per member in party order; matches `Rules/Survival/ShrineListener.cs:31-38`.

The fix diff touches only these three passages plus the agent's own task file (status/notes). No new inaccuracy introduced. Acceptance criteria (1)–(4) reflected; decisions recorded as AD-47..AD-52.

## Follow-ups (outside Docs/tech, non-blocking, already on the Orchestrator list)
- `Rules/Survival/ShrineListener.cs:25` comment "Map is not a Survival dependency" is now contradicted by AD-48 — developer follow-up.
