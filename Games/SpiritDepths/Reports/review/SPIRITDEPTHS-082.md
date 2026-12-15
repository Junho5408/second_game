# Review: SPIRITDEPTHS-082 — 080 리뷰 후속: HUD 풀 재사용·전리품 캐시 갱신 테스트

- Result: **APPROVED**
- Base: 6da1755 · Head: 4e629f0 · Branch: worktree-agent-a0f7102e13c148846
- Verification items: review, unity-compile, unity-playmode → next status AWAITING_UNITY

## Checks run
| Command | Result |
|---|---|
| `check_scope.py SpiritDepths SPIRITDEPTHS-082` | OK |
| `git diff 6da1755 --stat` | 2 files: `Tests/PlayMode/Windows/HudFollowUpTests.cs` (+181/-11), task file |
| `verify_core.sh SpiritDepths` | PASS (3611/0/0) |
| `check_meta.py Games/SpiritDepths/Unity` | OK (no new files) |
| Independent checker: PlayMode stub harness (real Runtime + Core sources) | HudFollowUpTests 10/0, 3 new tests pass |
| Independent checker: mutation probes (scratch copy, restored) | see below |

## Acceptance criteria
1. **W-1** — `W1_APoolSlotHandedToAnotherItemIsReset`: BusyRoom, `Testing.SetHp` to MaxHp drops the low-HP cover (premise asserted: cover gone, `Assert.Less(PoolUsed, used)`), then danger/attack/loot buttons are checked for ClickThrough false, Sprite null, Alpha 1 (plus SpriteKey/Tint/TextColor/Clip/Fill/FontPx/Outline/Visible/Enabled/OnClick/Tooltip), and `Ui.Click(HudTagDanger)` is accepted. Mutation "remove `ResetItem` in `HudLayer.NewItem`" → fails ("hud-tag-danger takes clicks"). Met.
2. **W-2** — `W2_TheLootTagFollowsAnIdentification`: hero on an unidentified dew pile, drinks the same kind from the bag (one command, identification and unchanged pile asserted); loot icon SpriteKey = `ItemIcons.Key`, sprite = `Board.ItemSprite`, tooltip = `HudTexts.LootTip(Texts.ItemName…)` and no longer contains the colour name. Mutation "remove step check in `Tip`" → fails. Removing the step check in `LootPicture` alone survives; this is an equivalent mutant (`ItemIcons.Key` / `BoardView.ItemSprite` depend on `def.Unidentified`, category and the run's `AssignedName`, never on `IdentifyState`), so the criterion "LootPicture/Tip" is satisfied by the `Tip` kill. `W2_TheLootTagFollowsANewRun` (seed 1 → seed 4, different colour name and picture asserted as premises) kills "remove world+step checks in `LootPicture`". Met.
3. **W-4** — reflection guard now uses `Public | NonPublic | Instance` for fields and asserts no property of `UiItem` is writable. Probes: unreset `internal` field → fails ("Hidden is reset"); auto-property / explicit setter → fails ("has a setter"). Met.
4. **W-5** — `dangerClick` is captured before the 120-frame loop and compared after it; a per-frame new delegate makes it fail (the in-loop per-item check fires first, which is fine). Met.
5. **Conventions** — all three new tests boot through `Boot()` (sets `Ui.ScreenSize` 1280×720); only W-03 allowlisted asserts (AreEqual/AreNotEqual/AreSame/IsTrue/IsFalse/IsNull/IsNotNull/Less/Greater, `CollectionAssert.Contains`, `StringAssert.Contains`); every test ends with a fingerprint check (W1 replays `SetHp` on a bare session; identification replays `Command.UseItem(slot)` via the new optional `params Command[]` of `AssertRulesUnchanged`; new-run checks both sessions). The helper change is backward compatible and weakens no existing assertion. Met.

## Checklist
- Scope / boundaries: test-only, inside file_scope; no production code touched.
- Null/invalid states: helpers assert `IsNotNull` before dereferencing found items.
- Unity pitfalls: `Sprite` compared with `==` inside `IsTrue` (Unity equality, not `AreEqual` on UnityEngine.Object) — correct. No C# 10+ syntax.
- Performance: n/a (tests).
- Duplication: `AssertLootTag` helper shared by both W-2 tests; acceptable.
- Breakage risk: none to existing tests; Unity compilation and PlayMode are left to CI (`unity-compile`, `unity-playmode`).

## Findings
None blocking. Informational only (no action required):
- N-1 `HudFollowUpTests.cs` W-5 loop: the `AreSame(dangerClick, …)` after the loop is now able to fail, but in practice the per-item `clicks[i]` check inside the loop trips first. Acceptable — the criterion only requires that it can fail.
- N-2 `W2_TheLootTagFollowsANewRun`: the world check and step check in `LootPicture` back each other up (a new session has a new `LastResult`), so removing only the world check survives. Not required by the criterion.
