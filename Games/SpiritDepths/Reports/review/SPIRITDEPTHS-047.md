# Review SPIRITDEPTHS-047 — P14·P15 후속 (AD-60..AD-67, W2-1)

- 리뷰 대상: `65ecc85`, `ef1a426`, `c538190` (base `68f0447`, `git diff claude/blissful-albattani-jbtdzm...HEAD`)
- 결과: **CHANGES_REQUESTED**

## 실행한 검증
| 명령 | 결과 |
|---|---|
| `python3 studio/scripts/check_scope.py SpiritDepths SPIRITDEPTHS-047` | OK |
| `bash studio/scripts/verify_core.sh SpiritDepths` | PASS — 3305/3305 (Sim은 Explicit이라 실행되지 않음) |
| `python3 studio/scripts/check_meta.py Games/SpiritDepths/Unity` | OK |
| 사전 리뷰 하니스(가짜 UnityEngine + NUnit, review 017 하니스 확장)로 Scripts/ + Tests/PlayMode/ 전체 실행 | pass 238 · **fail 1** · skip 4 — 실패는 `HudTests.F024_HudButtonsTakeTheKeyPath` (아래 R-1). 047의 새 PlayMode 시험 15개는 모두 통과 |

## 확인한 것 (문제 없음)
- **AD-63 동작 동치**: 옛 `CursorWindow.KnownLine`과 새 `Targeting.KnownLine(unseenOpen=true)`를 한 줄씩 비교했다. 길이(min(Chebyshev, Range)/Range), 격자 밖에서 멈춤, `KnownBlocker` ≡ `Known && BlocksKnownLine`(생물이 선 보이는 문은 열림), 적대 판정 `HostileToParty(c)` ≡ `MoveShapes.Hostile(hero, c)`(= `!IsParty(c)`, `SeenCreatureAt`이 null을 막음). 같은 결과다. `KnownHit`(unseenOpen=false): `InRange`가 탄에 1 ≤ Chebyshev ≤ Range를 보장하므로 길이가 같다. 옛 루프의 "막힘 → false / p == wild → true / 보이는 적대 → false"는 새 루프의 "막힘 앞에서 멈춤 / wild 칸을 넣고(탄이면 거기서 멈춤) / 보이는 적대에서 멈춤" + `Contains(wild.Pos)`와 같다(직선에 같은 칸이 두 번 나오지 않음). 따라서 ForMove, Bot, Guides 동작은 그대로다. BalanceReport 표가 같다는 것은 개발자 노트(sha256 일치)를 근거로 하고, 위 동치 분석과도 맞는다.
- `CursorWindow`에서 `using SpiritDepths.Core.Map;`를 지웠지만 Core.Map 형식을 더 쓰지 않는다(StraightLine, TileGrid 사용이 모두 없어짐). Unity 컴파일에 문제없다.
- CODING_CONVENTION §3/§4 CursorMode 별칭: 이번에 건드린 파일 중 `using UnityEngine;`과 `CursorMode`를 함께 쓰는 파일은 `InfoTests.cs`(별칭 있음)와 `CursorWindow.cs`(`SpiritDepths.Runtime.UI` 네임스페이스 안이라 별칭이 필요 없음)뿐이다. 준수함.
- W2-1: `Begin`에서 `Opened = true`, `Cancel`에서 `Opened = false`. `WindowBase.Close`는 `Opened=false`로 만든 뒤 `OnClose → Cancel`을 부른다. 재진입해도 안전하고, `IsOpen`은 override(`AwaitingCommand`)라 바뀌지 않는다. 시험 `W2_1_...`이 X·Esc·키 1·BeginFocus·idle을 다룬다.
- AD-62/65/66/67, ContentValidator, DistanceField 문서 수정: 구현과 시험이 계약대로다. 새 Core 시험(AiHpPct, DS14 recruitMin/Max, TargetingTests AD63_*)은 IC-15 ①~④를 채운다.

## 필수 수정 (Required)

### R-1 [high] 기존 PlayMode 시험 `HudTests.F024_HudButtonsTakeTheKeyPath`가 AD-64 뒤에 실패한다
- 위치: `Unity/Assets/Game/Tests/PlayMode/Screens/HudTests.cs:258-282` (실패 줄 :274). 원인: `Scripts/UI/Hud/HudLayer.cs:97-108` `UseMove`.
- 문제: 이 시험은 047 이전 규칙("hud-move-1 클릭 = 곧바로 `UseMove(1)` 제출")을 단언한다. `Corridor` 장면에서 불씨톨 Lv1의 칸 1은 `spark_flick`(탄, 사거리 4, 아직 쓰지 않음)이다. 그래서 `Wait` 뒤에도 `CursorWindow.NeedsAim`이 참이고 `BeginAim(1)`이 true를 돌려준다. 결과적으로 조준 커서만 열리고 명령은 나가지 않는다. `s.LastResult`가 그대로라 `Assert.AreNotSame(before, s.LastResult, "a command was submitted")`가 실패한다. 하니스 실행에서도 실제로 이 줄에서 실패했다.
- 영향: `unity-playmode` CI 항목이 실패한다. 수락 기준 "existing CursorTests green"과 별개로, 기존 PlayMode 스위트 전체가 녹색이어야 한다. `Tests/PlayMode/`는 이 태스크의 file_scope 안이다.
- 수정: 시험의 hud-move-1 부분을 AD-64 규칙으로 고쳐 쓴다. `Ui.Click("hud-move-1")` 뒤에 `cursor.Mode == CursorMode.Aim`, `cursor.Slot == 1`, `LastResult`와 `World.Now`가 그대로임을 단언한다. 같은 장면에서 키 1이 같은 Aim 상태를 만드는지도 비교한다("버튼 = 키 경로"라는 시험의 전제). 확정 경로는 Enter 또는 같은 숫자 키를 누른 뒤의 `Fingerprint()`/`LastResult.Reject`를 `k.Submit(Wait); k.Submit(UseMove(1))` 대신 키 경로 결과와 비교하면 된다. 이 파일에는 `using UnityEngine;`이 없으므로 맨 `CursorMode`를 써도 되지만, 나중에 추가할 때는 §3 별칭을 함께 넣는다.
- 덧붙임: 다른 PlayMode 시험 중 `hud-move-*` 클릭이 즉시 사용된다고 가정하는 것이 더 없는지 `grep -rn "hud-move" Tests/PlayMode`로 확인한다(사전 하니스 기준으로는 이 하나뿐이다).

### R-2 [medium] ForMove/KnownHit "바이트 그대로"의 핵심 분기(본 적 없는 벽 = 실제 지형)를 고정하는 시험이 없다
- 위치: `Unity/Assets/Game/Core/Query/Targeting.cs:308` `(!unseenOpen || Known(w, p))`. 시험: `Tests/EditMode/Core/Query/TargetingTests.cs` AD63_*.
- 문제: 리팩터 뒤 `KnownHit`과 `KnownLine`은 `unseenOpen` 플래그 하나로만 갈리는 같은 걷기를 공유한다. `AD63_ForMoveEqualsKnownLineWhereTheLineIsKnown`은 선의 모든 칸을 아는 장면만 써서 두 모드를 구별하지 못한다. 사전 리뷰가 확인한 결과, 조건을 `((Known(w, p) || g[p] == Tile.Door) && BlocksKnownLine(...))`로 바꿔 ForMove가 본 적 없는 벽을 열림으로 보게 해도 Core 3305/3305가 그대로 통과한다. 현재 코드는 맞다(위 동치 분석). 빠진 것은 시험이다.
- 영향: 수락 기준의 핵심("ForMove/KnownHit byte-identical", 리뷰 013 W-7)이 회귀해도 막을 시험이 없다. 실제로 맞힐 수 없는 야생이 후보로 제시될 수 있다.
- 수정: `TargetingTests`에 사례 하나를 추가한다. 주인공의 선 위, 본 적 없는 벽 뒤에 보이는 야생을 둔다. 예: `Room(12,5)`, 주인공 (2,2), 풀 (4,2)·(7,2), 벽 (6,2), 동료 (10,2)가 야생 (8,2)을 봄, 사거리 안의 탄·광선 기술. 먼저 전제로 (6,2)가 보이지도 기억되지도 않음을 단언한다. 그다음 `ForMove(w, slot).Ordered`에 그 야생이 없고(실제 지형), `Targeting.KnownLine(w, move, (8,2))`는 (6,2)를 지나 (8,2)에 닿음(본 적 없는 칸 = 열림)을 단언한다. 이 사례를 넣으면 위 변이는 실패한다.

## 경고 (Warnings — 이번 수정에 포함 권장, 필수는 아님)

- **W-1 [low] AD-65 스타터 새 런 확인 버튼의 모달 게이팅을 다루는 시험이 없다** — `Scripts/UI/Screens/StarterScreen.cs:94-95`(`!modal`), `Tests/PlayMode/Windows/MenuTests.cs:308-330`. `, !modal`을 지워도 어떤 시험도 실패하지 않는다. 계약 시험 ②는 `btn-starter-0`과 `btn-starter-back`만 요구하므로 계약 위반은 아니다. 다만 수락 기준("every behaviour item has a test that fails without it")에 못 미친다. 수정: 이어할 수 있는 저장 → `btn-new-run` → `btn-starter-0`(modal-new-run) → `Windows.Open(Settings)` → `btn-new-run-ok`와 `btn-new-run-cancel`이 `Enabled == false`이고 Click이 false(저장·기록 불변) → 닫으면 다시 켜짐.
- **W-2 [low] KnownLine의 "격자 밖 칸 앞에서 멈춤" 분기를 시험이 지나가지 않는다** — `Targeting.cs:308`, `TargetingTests.cs` 장면 4. 장면 4는 `RoomKnown`이라 기억된 테두리 벽이 늘 먼저 선을 막는다. 본 적 없는 테두리 벽은 열림이므로 KnownLine에서는 이 분기가 실제로 쓰인다. 사전 리뷰의 변이(격자 밖 칸 추가)가 46개 TargetingTests를 모두 통과했다. 수정: 지도 가장자리 옆 풀 뒤의 본 적 없는 테두리 벽 쪽으로 광선을 겨누고, 선이 마지막 격자 칸에서 끝남을 단언한다.
- **W-3 [low] F-019 AC-11 [Core] 시험이 PlayMode에 있다** — `Tests/PlayMode/Windows/MenuTests.cs:186`. 내용은 Core 전용(GameHost, MemorySaveStore, ScenarioBuilder)인데 `core-tests`(dotnet)는 이 시험을 실행하지 않는다. Core/Session·Save 시험 폴더가 scope 밖이라 개발자가 코드 주석과 노트로 밝혀 두었다. 후속 태스크에서 `Tests/EditMode/Core/Save/`(또는 Session/)로 옮긴다(`AppRig.Db(app)` → `TestContent.Db`). Orchestrator 후속 항목.
- **W-4 [low] F-021 AC-07 "잘림 없음" 판정 모델이 주석이 말하는 만큼 보수적이지 않다** — `Tests/PlayMode/Windows/InfoTests.cs:264-296`. (a) 패딩 18/16을 `UiSkin.cs:96`에서 읽지 않고 복사해 두었다. (b) 줄 높이 1.35em은 Noto Sans CJK KR(약 1.448em)보다 작다. (c) '→'와 '·'는 CJK 글꼴에서 전각인데 0.6em으로 셈한다. 지금 12개 안내문은 보정한 값으로도 모두 들어간다(최악 G01 1280×720: 92.7/100 px). 그러니 거짓 통과는 아니지만, "upper estimate"라는 주석이 사실과 다르다. 수정: 줄 높이를 1.45em 이상으로 올리고 U+00B7과 U+2000-U+27FF를 1em으로 세거나, 주석을 "근사치"로 고치고 여유 단언(≤ 0.9·textH)을 더한다. 실제 증거는 CI 스크린숏이다(개발자 노트 그대로).

## 사전 리뷰 결과 처리
contract-01은 아래 "계약 갱신 필요"로 옮겼다(코드 결함 아님). contract-02 → W-1, contract-03 → W-2, contract-04 → W-3, contract-05 + correctness-1 → W-4(같은 시험의 같은 약점이라 합쳤다), tests-unity-1 → R-1, tests-unity-2 → R-2. 기각한 항목은 없다. contract-01의 "protected ResetOpened()" 대안은 채택하지 않는다. `Begin`이 `Opened = true`를 설정해야 하기 때문이다(검증자 지적과 같다).

## 계약 갱신 필요 (다음 계약 동기화 — architect)
1. **IC-18 CursorWindow·ARCHITECTURE AD-60 ①**(INTERFACE_CONTRACTS.md:3351-3353, :3451 ②): 최종 규칙 B로 고쳐 쓴다. "`Close(WindowId.Cursor)` = 현재 고르기(X·키 1~3·HUD 기술 버튼·`BeginAim/Throw/Ribbon/Focus` 무엇으로 시작했든)의 `Cancel()`. 고르기가 없으면 아무 효과 없음. `IsOpen`은 바뀌지 않음(상시 청취자)." `WindowContext.CloseAll`의 `Cursor?.Cancel()`은 남겨 둔 안전장치라고 적는다. DECISIONS W2-1 행의 "protected 재설정" 문구도 맞춘다.
2. **IC-18 WindowBase.Opened**: `protected bool Opened { get; set; }`. setter는 protected이고, 하위 클래스가 Open/Close 밖에서 열림 상태를 시작하거나 끝낼 때 쓴다(지금은 CursorWindow만).
3. **IC-15 `Targeting.KnownLine(World, MoveDef, Pos)`**(:2506 등): "047에서 추가" 표시를 지우고 확정 계약 문구로 바꾼다. IC-18 :3371 `CursorWindow.KnownLine` 줄("047에서 지움")은 삭제한다.
4. **IC-18 `UiItem.Sprite`·`UiRoot.IconOf(UiItem)`**: "047에서 추가" 표시를 지운다. `IconOf`는 소스가 가짜 null을 돌려줄 때도 진짜 null로 바꿔 돌려준다(`s != null ? s : null`)는 점을 적는다.
5. **IC-18 `SoundBoard.BgmVolume`·`SfxVolume`**(get, private set, 0..100 clamp, 시작값 80 — AD-67): "047에서 추가" 표시를 지운다.
6. **DATA_STRUCTURE DS-14**: 새 검증 규칙 `recruitMin <= recruitMax`(두 키가 모두 있을 때만 검사, 오류 경로 `values.recruitMin`, 메시지 "recruitMin must be <= recruitMax (a > b)")를 추가한다.
7. 상단 "계약 동기화 9" 머리말(:15)의 "047에서 추가 멤버는 아직 코드에 없다" 문장을 갱신한다.

## Orchestrator 후속(이번 수정 밖)
- W-3: F-019 AC-11 시험을 Core 시험 폴더로 옮기는 태스크.
- 위 "계약 갱신 필요" 1-7.
