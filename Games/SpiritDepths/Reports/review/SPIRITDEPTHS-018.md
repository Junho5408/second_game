# Review: SPIRITDEPTHS-018 — Contract sync 1 (IC-01 to IC-05 ← accepted P01 public surface)

- Reviewer: code-reviewer
- Base commit: 414a579 · Reviewed: 04f3be6 (doc), 33a81a5 (task status), merge c50387d · HEAD code includes the P01 fix pass (c192554)
- Result: **APPROVED_WITH_WARNINGS**

## Checks run
| Command | Result |
|---|---|
| `python3 studio/scripts/check_scope.py SpiritDepths SPIRITDEPTHS-018` | OK |
| `git diff 414a579 c50387d` | only `Docs/tech/INTERFACE_CONTRACTS.md` (+130/−29) and the task file (status/notes) |
| `bash studio/scripts/verify_core.sh SpiritDepths` | PASS (503 passed, 0 failed) |
| `python3 studio/scripts/check_meta.py Games/SpiritDepths/Unity` | OK |
| Script: IC-05 table vs `Core/Events/*Events.cs` constructors | 49/49 events have exactly one public ctor `(GameTime time, <table fields in table order, camelCase>)`. `EventKind` order = table order (49). Every `Kind` returns the event's own `EventKind`. All 5 list fields use `EventLists.Copy` (null → empty). |

## Review 003 "계약 갱신 필요" table → contract (each row checked against HEAD code)
| Review 003 item | Where recorded | Code at HEAD | OK |
|---|---|---|---|
| `ContentDb.BossMusicId` | IC-03 ContentDb | `ContentDb.cs:94` | yes |
| `TryGetElement/Species/Move/Status/Item/Trap/Region/RoomType` | IC-03 ContentDb (all 8, null → false / d = null) | `ContentDb.cs:128-135, 151-156` | yes |
| `ElementChart(ring, strong, normal, weak)` + `Strong/Normal/Weak` | IC-03 | `ElementChart.cs:14-33`. **L-03 fix is in code**: both arguments are validated (ring or plain, null → ArgumentException) before the plain rule. This matches the documented behaviour. | yes |
| Public ctors on definition classes, param order = field order; `ContentError`, `ContentException`, `BalanceDef` | IC-03 ctor-rule block + per-class entries | I checked all 25 listed definition ctors against the IC-03 field lists. Order and camelCase names (`@base`, `@params`) match, each class has one ctor, and the ctors do no validation (list/dictionary args go through `ContentLists.Of`: read-only, null → empty). `ContentDb` ctor is `internal`. | yes |
| Constants `PlainId`, `BumpId`, `Unchosen1/2`, `GrowthBlock.Zero` | IC-03 | `ElementDef.cs`, `MoveDef.cs:22`, `FloorDef.cs:27-28`, `GrowthBlock.cs` | yes |
| `Pos ==/!=`, `ChoiceRef ==/!=`, `TargetRef.ToString`, `ChoiceRef.ToString` | IC-01, IC-04 | `Pos.cs`, `ChoiceRef.cs` (Ordinal ItemId), `TargetRef.cs` (`#5` / `(4,2)` / `none`) | yes |
| `JsonException(message,line,column)` / `(message,jsonPath)`; `MakeString(null)` → ArgumentNullException | IC-02 | `JsonException.cs` (message prefixes, Line/Column 0, JsonPath "" match), `JsonValue.cs:196-229` | yes |
| `Command` unused fields −1 + `ToString` format list | IC-04 "Command 세부" + format table | `Command.cs:19-21` (all defaults), `ToString` cases match the table row by row, including `UseMove(1)` with no cell, `UseItem(3)` for `TargetRef.None`, `ChooseItemTarget(spark_dew)` | yes |
| Event ctor rule (one public ctor, `(GameTime time, fields)`, list read-only copy, null → empty) | IC-05 ctor-rule block | script check above | yes |
| `SpawnReason`, `ResistReason` | IC-05 enum block | exact members | yes |
| `HpCause` + `Recruit`; "영입" in HpChanged causes | IC-05 enum block + HpChanged row | **`HpCause.Recruit` is in code** (`HpCause.cs`, last member). HpChanged row lists 영입. | yes |
| `MoveKind`, `RemoveReason`, `RemovalReason`, `PlaceReason`, `LightBand`, `RevealReason`, `AutoStopReason` full lists | IC-05 enum block | every member and order matches; `AutoStopReason` explicit values 1..7 then implicit 8..11 match | yes |

The task's three acceptance criteria are met.

## Other contract semantics (no unintended change)
The diff adds a few items that were not in the review-003 table. All of them describe current code and none changes an existing rule:
- `DeckCard` ctor exceptions and the `internal` setter on `Remaining` (`DeckCard.cs`).
- `MakeArray`/`MakeObject` null rules (`JsonValue.cs:202-229`), and `JsonObjectBuilder.Add(key, JsonValue null)` → JSON null (`JsonObjectBuilder.cs`).
- `TargetRef`/`ChoiceRef` field values for kinds that do not use them, and `TargetRef.None = default`.
- `ContentDb` "the first definition of an ID wins" (`AddFirst`), plus null id → KeyNotFoundException / false.
- `Starters` "= file order". The validator enforces this (`ContentValidator.cs:481-489`).
- `ContentError` null args → "" and `ToString` without a path.
- `BalanceDef.Get(null)` → KeyNotFoundException.

The new enum annotations (`LightBand` Dim ≤ 100 / Out = 0, `RunResult` Abandon is a host record only, `MoveKind.Place`, `ResistReason` log rule) repeat what the existing IC-05 table rows already say, so they do not contradict them. The only lines removed are the vague "(Move·Item 등도 같은 TryGet 형태)" and the inline `ToString` examples, and both are now covered by the explicit lists. I found no contradiction with DATA_STRUCTURE (DS-1 plain rule; species never use plain, so the plain-defender → Normal rule is consistent) or with GAME_RULES R-015 (the recruit HP change).

## Findings
| ID | Severity | Location | Problem | Impact | Recommendation |
|---|---|---|---|---|---|
| W-01 | Low | `INTERFACE_CONTRACTS.md` IC-02 `JsonObjectBuilder` | The `Add` key rules are not stated. In code (`JsonObjectBuilder.cs:27-29`), a duplicate key → `ArgumentException` and a null key → `ArgumentNullException`. The contract states the matching rule only for `MakeObject`. | Small. A save/profile implementer can infer it from `MakeObject`, and nothing in review 003 required it. | In the next contract sync, add `// 중복 키 → ArgumentException, key null → ArgumentNullException` to `Add`. |
| W-02 | Info | IC-05 `AutoStoppedEvent` row and the auxiliary enum block | The full `AutoStopReason` declaration now appears twice. The two copies are identical today. | The copies could drift apart in a later edit. | Optional: change the table row to point to the enum block. |

Neither finding blocks a later task or forces it to guess.

## Checklist
1. Spec/AC: met (see the table above).
2. Conventions: doc-only change in the architect-owned file. No code changed.
3. Boundaries: scope OK.
4. Null/invalid states: the null rules are now documented for every P01 public entry point I checked.
5. Performance: n/a.
6. Duplication: W-02.
7. Breakage risk: none. Code is untouched and tests pass.
8. Tests: n/a (doc task). The C-03 ctor-order test in code covers the IC-05 ctor rule.
9. Doc completeness: P04 and the Runtime can build, compare and print Commands/Events without guessing.
