# 리뷰: SPIRITDEPTHS-009 P07 던전 생성·런 준비·출현 덱·재출현

- 결과: **CHANGES_REQUESTED**
- 기준 커밋: 93df9ca → 검토 커밋 d408682 (구현), a3e9b8b (메모), aa70a6a (QA 시험 분리, `qa(` 접두 — 문제 없음), 8ffc72e (상태)
- 범위: `Core/Gen/` 24개 파일 + `Tests/EditMode/Core/Gen/` 8개 파일 (+ .meta)

## 실행한 검사
- `check_scope.py SpiritDepths SPIRITDEPTHS-009` → OK
- `verify_core.sh SpiritDepths` → PASS (1254/1254)
- `dotnet test --filter TestCategory=Sim` → PASS (13/13)
- `check_meta.py Games/SpiritDepths/Unity` → OK
- 변이 시험 (스크래치 복사본, 리뷰어가 직접 실행):
  - `RespawnPhase.cs:86` `IsPartyVisible` 필터 삭제 → 1254/1254 통과
  - `RespawnPhase.cs:84` `|| d < minWalk` 삭제 → 1254/1254 통과
  - 두 필터를 함께 삭제해야 F012_AC04, R021_NoFreeFarCell 두 시험이 실패
  - `DungeonGenerator.cs:59` `SpawnRules.CreateSpawnDeck`을 시도 루프 밖으로 올림(실패한 시도의 출현 덱 뽑기가 새어 나감) → 1254/1254 통과, Sim 13/13 통과

## 잘 된 점
- IC-12 표면(`DungeonGenerator`, `IRoomPainter`, `PaintContext`, `FloorConstraints.Check`, `SpawnRules` 3개, `RespawnPhase`, `GenPreview`/`PreviewFloor`)이 계약 시그니처와 같다. 설치(`GenInstall`)는 IC-08 partial 방식, `MarkInstalled("gen")`.
- AD-03: 시도마다 `Seeds.Create(seed, Gen, a=N, b=k)`(ARCHITECTURE §213 표와 일치), `GenState.Clone()`, 시도마다 새 출현 덱, 통과한 시도만 `w.Gen`에 반영. 코드상 롤백은 맞다(아래 R3은 시험 공백).
- R-001 흐름 분리: 런 준비는 Setup 흐름만, 층 결과는 (seed, starter, N, 층 시작 시점 생성 상태)에만 의존. F-011 AC-02 Part 시험이 1·2층 플레이 차이에도 3층이 같음을 확인한다.
- QA 006 OBS-2: `IsCheckTime`이 `t.IsWhole`이 아닌 시각을 무시하고 a = 도착 시각 올림. AC-05 시험(12.5 → 73, 133) 있음.
- R-024 보장 묶음 키 0 기반(`GenState.GuaranteeKey(b, …)`), 등잔 층은 Setup 흐름 균등 1회.
- 보스 층: bosses.json 지도 그대로, 굴림 없음, 출현 덱 null·초기 수 0(F-011 AC-07, F-012 AC-06).
- 수용 기준 목록의 AC 전부에 대응 시험이 있다(F-001 AC-01/02/04, F-002 AC-05, F-010 AC-10, F-011 AC-01~09, F-012 AC-01~07, F-014 AC-01/02, F-015 AC-01~06, Perf).

## 구현자 가정 대조 (GAME_RULES / CONTENT_SPECS)
| 가정 | 판정 |
|---|---|
| 행+거리(rows+streets) 배치, 입구·출구 반대 끝 | R-020은 배치 방법을 정하지 않는다. 제약만 만족하면 된다 → 허용 |
| 방 태그(입구·출구 = room_empty로 칠함) | DS-10 "입구·출구 방은 역할이며 room_empty로 칠한다"와 일치. 단 `RoomInfo.RoomTypeId` 값은 IC-07과 다름 → W1 |
| 비밀 방에 함정·생성 야생 없음 | R-020은 함정·야생의 분포를 정하지 않고 제약만 둔다(비밀 방 칸은 걸음 거리 무한대라 ≥ 8 제약도 만족). 배치 선택의 자유 범위 → 허용 |
| 닿을 수 없는 재출현 칸 제외 | **규칙 위반** → R1 |
| 보스는 자는 중, Lv = 표시 레벨 | CONTENT §10.1/§10.2 "시작 자는 중, Lv 8/15(표시용)"과 일치 → 허용 |
| Gen 흐름 b = k | ARCHITECTURE §213 `(runSeed, Gen, a = N, b = k)`와 일치 → 허용 |

## 발견 사항 — 수정 필수

### R1 (중간, 동작) — 재출현 후보에서 닿을 수 없는 칸을 뺀다 (사전 리뷰 contract-03 + correctness-1 통합)
- 위치: `Unity/Assets/Game/Core/Gen/RespawnPhase.cs:84` `if (d == DistanceField.Unreachable || d < minWalk) continue;` (클래스 요약 17행 "unreachable cells excluded"도 같은 내용)
- 문제: GAME_RULES 공통 약속(25행)은 걸음 거리를 "경로가 없으면 무한대"로 정의한다. R-021(357행)은 "파티 시야 밖, 주인공과 걸음 거리 ≥ 10, 생물·함정 없는 바닥 칸 중 균등"만 요구한다. 그러니 닿을 수 없는 칸(무한대 ≥ 10)도 후보다. 규칙이 유한한 칸만 뜻할 때는 그렇게 적는다(R-017 돌아다님 "걸음 거리가 유한한 바닥 칸"). DECISIONS.md와 tech 문서에 이 차이를 승인한 기록이 없다. 같은 작업의 `FloorConstraints`는 Unreachable(int.MaxValue)을 ≥ minWildWalk로 취급하므로 서로 맞지 않는다.
- 영향: 숨은 비밀 문 뒤에 비밀 방이 있는 층(2~9층의 약 35%)에서는 후보 수가 달라진다. 그러면 진행 흐름 `Below(count)`가 고르는 칸과 그 뒤 진행 흐름 굴림이 규칙과 달라진다. 주인공이 아직 열리지 않은 비밀 방 안에 있으면(순간이동 함정·부적으로 갈 수 있음) 후보가 0이 되어 재출현이 생략되는데, 규칙대로라면 출현해야 한다. 사전 리뷰 탐침: 벽으로 막힌 Room(20,3)에 초기 4·생존 3이면 t=61에 `spawned=0`.
- 권장: `if (d < minWalk) continue;`로 고친다(Unreachable = int.MaxValue는 이미 ≥ minWalk). 요약 주석도 고친다. 고정 시험 추가: 주인공이 벽으로 갇혀 있어도 a+60에 벽 반대쪽에 출현. 디자이너가 지금 동작을 원하면, 개발자가 아니라 Orchestrator가 game-designer에게 R-021 수정("걸음 거리가 유한하고 ≥ 10")과 DECISIONS 기록을 맡기고, 그 동작을 고정하는 시험을 붙인다. 어느 쪽이든 고정 시험은 필요하다.

### R2 (중간, 시험) — F-011 AC-01의 근거가 순환이다. FloorConstraints에 음성 시험이 없다 (contract-02 + tests-unity-03 통합)
- 위치: `Tests/EditMode/Core/Gen/GenFixtures.cs:72`(`Violations = FloorConstraints.Check(w, f)`), `GenSimTests.cs:147` F011_AC01, `DungeonGeneratorTests.cs:349` 경량판. 생성기 쪽 `Core/Gen/FloorAttempt.cs:100`(`CheckNormal` 통과한 시도만 남김).
- 문제: 생성기는 `FloorConstraints.CheckNormal`을 통과한 시도만 남기고, AC-01 시험은 같은 검사기가 빈 목록을 내는지만 본다. 시험에서 `FloorConstraints`를 쓰는 곳은 GenFixtures.cs:72 하나뿐이고, 일부러 깨뜨린 층으로 하는 음성 시험이 없다. AC-01이 열거한 제약(고리 ≥ 1, 입구→계단 ≥ 20, 연결, 비밀 문 1, 입구–특수 방 직접 연결 없음, 함정·아이템 위치, 야생 걸음 거리 ≥ 8, 보장 자원 비밀 방 밖)을 따로 확인하는 검사가 없다. AC-03/06/09에는 `GenChecks`의 독립 검사가 있는데 AC-01에는 없다. 사전 리뷰 변이: 검사기의 고리(`rank < 1`→`< 0`), 야생 거리, 입구–특수 방, 보장 자원·비밀 방 검사를 각각 끄면 모두 통과. 생성기 `FloorAttempt.cs:747`을 `d < 1`로 바꾸고 검사기 183행도 함께 끄면 정규 1254개와 Sim 13개가 모두 통과한다. 이 주장은 구조로 재확인했다(검사기 자체를 시험하는 곳이 없음).
- 영향: 검사기에 빠진 규칙이나 틀린 규칙이 있으면, 같은 버그가 생성기에도 있을 때 AC-01이 아무것도 잡지 못한다. AC-01이 실제로 검증되지 않는다.
- 권장: (a) `FloorConstraints` 단위 시험. 생성된 층(GenFixtures.Trace)을 internal API로 고치거나 손으로 만든 FloorState로, 위반을 정확히 하나씩 넣고 `Check`가 그 메시지를 내는지 확인한다. 경우: 야생을 입구에서 7걸음 칸으로, 계단을 19걸음으로, 고리 복도를 벽으로 막기, 연결 끊긴 칸, 함정을 문·계단에서 거리 2 안으로, 아이템을 계단·함정 위로, 보장 자원을 비밀 방으로, 비밀 문 2개, 입구–특수 방 복도(대각 문 경우 포함). (b) `GenChecks`에 독립 R-020 검사를 추가한다. 최소한 Arrival 기준 `DistanceField`로 야생 걸음 거리 ≥ 8, 입구→계단 ≥ 20, 함정 거리. 이것을 Sim과 경량 AC-01 시험에서 함께 단언한다.

### R3 (중간, 시험) — 다시 생성 롤백 시험이 덱을 뽑기 전에 실패하는 시도만 본다 (tests-unity-02)
- 위치: `Tests/EditMode/Core/Gen/DungeonGeneratorTests.cs:281-297` `R020_RetriedFloorsLeaveNoTraceInDecksOrGuarantees`, Sim F011_AC09. 대상 코드 `Core/Gen/DungeonGenerator.cs:57-59`.
- 문제: `minStairsWalk=34`는 `PlaceStairs`에서 실패한다. 함정·아이템·보장·출현 덱을 뽑기 전이다. 사전 리뷰 계측에 따르면 Sim의 실패 시도 425개도 모두 배치 단계에서 실패했다. R-020(347행)이 되돌리라고 요구하는 함정 덱·생성 아이템 덱·보장 남은 수·그 층 출현 덱의 롤백은 한 번도 실행되지 않는다. 리뷰어가 직접 실행한 변이(출현 덱 생성을 루프 밖으로 올림)는 정규·Sim 시험을 모두 통과했다. 시험 이름("no trace in decks or guarantees")이 실제 범위보다 넓다.
- 영향: F-011 AC-09("다시 생성한 층 포함")와 F-012 AC-07이 롤백 경로에서는 검증되지 않는다. 나중에 리팩터링으로 롤백이 깨져도 잡히지 않는다.
- 권장: 늦게 실패하는 두 번째 시험을 추가한다. 예: `DbWith("rooms","layout.minWildWalk","26"~"30")`로 바꾸면 `PlaceWilds`가 함정·아이템·보장·출현 뽑기 뒤에 실패한다. `retried > 0`을 단언하고, 추적한 모든 층에서 Violations 빈 목록, `GenChecks.Ac09`, 출현 덱 남은 수(`= 덱 크기 − 생성 야생 수`)를 단언한다. 선택: 다시 생성하지 않은 기준 실행과 `TrapDeckAfter`를 비교한다.

### R4 (중간, 시험) — F-012 AC-04 / R-021 재출현 칸 필터가 하나씩은 고정되지 않는다 (tests-unity-01)
- 위치: `Tests/EditMode/Core/Gen/RespawnTests.cs:105-150` (Corridor 픽스처, F012_AC04), `:228` R021_NoFreeFarCellMeansNoSpawnAndNoDraw. 대상 `RespawnPhase.cs:64, 84-86`.
- 문제: Corridor에서는 걸음 거리 ≥ 10인 칸이 모두 시야 밖이기도 하고, Room(5,1)에서는 모든 칸이 가깝고 보이기도 한다. 그래서 "시야 밖"과 "걸음 ≥ 10" 중 하나만 지워도 시험이 통과한다(리뷰어 변이로 각각 확인, 둘을 함께 지울 때만 실패). R-021의 "소환물 제외"(64행), "함정 없는 칸"(85행)도 어떤 시험도 고정하지 않는다(사전 리뷰 변이).
- 영향: AC-04가 단언하는 두 조건을 각각 회귀로부터 지키지 못한다. 위 R1 수정 시에도 같은 픽스처로는 차이가 드러나지 않는다.
- 권장: 필터 하나씩을 가르는 픽스처를 만든다. (a) 걸음: 시야 밖 칸이 모두 9걸음 이하인 방 → 출현 없음, DrawCount 0. (b) 시야: 주인공과는 멀지만 동료 시야 안에 있는 칸만 남는 구성 → 출현 없음. (c) 소환물: 초기 1, 살아 있는 야생 1마리가 소환물 → 60에 출현. (d) 함정: 조건을 만족하는 유일한 칸에 함정 → 출현 없음, 뽑기 없음. (e) R1 고정 시험.

## 발견 사항 — 경고 (이번 수정 때 함께 처리 권장)

### W1 (낮음) — 입구·출구 `RoomInfo.RoomTypeId`가 null이 아니라 "room_empty" (contract-04)
- 위치: `Core/Gen/FloorAttempt.cs:110-111`, `:560` / 시험 `DungeonGeneratorTests.cs:338`.
- 문제: IC-07(INTERFACE_CONTRACTS.md:967)은 "rooms.json ID, 종류 없는 역할이면 null"이라고 한다. DS-10은 입구·출구를 "역할이며 room_empty로 칠한다"고 하므로, 종류 없는 역할에 해당하는 것은 입구·출구뿐이다. 구현은 "room_empty"를 저장하고 시험이 이를 고정한다. DS-20 `diagnostics.rooms[].type`으로 직렬화되므로 P10 저장에 그대로 드러난다.
- 권장: 입구·출구는 RoomInfo에 null을 저장하고 칠하기는 room_empty로 하며, 시험을 맞춘다. 또는 architect가 IC-07 주석을 "입구·출구는 room_empty"로 고친다(아래 계약 갱신 3). 어느 쪽이든 P10 전에 정한다.

### W2 (낮음) — `PondRoomPainter`의 변경 가능한 정적 배열 (contract-05 = tests-unity-05, 중복 통합)
- 위치: `Core/Gen/PondRoomPainter.cs:17` `private static readonly Dir[] Orthogonal = { … };`
- 문제: CODING_CONVENTION §1.4(35행)는 정적 필드를 const 또는 불변 값(읽기 전용 컬렉션)을 담은 static readonly로만 허용한다. 지금 이 배열을 바꾸는 코드는 없다.
- 권장: `Array.AsReadOnly(new[] { Dir.N, Dir.E, Dir.S, Dir.W })`(`IReadOnlyList<Dir>`), 또는 메서드 안의 지역 배열로 바꾼다.

### W3 (낮음) — AC-03 종 검사가 레벨과 무관하게 진화형을 허용 (contract-06)
- 위치: `Tests/EditMode/Core/Gen/GenChecks.cs:44`.
- 문제: `EvolvesToId`를 레벨 확인 없이 허용 집합에 넣는다. 생성기가 Lv 7 미만에서 진화시키는 버그가 생겨도 F-011 AC-03을 통과한다. 생성 코드는 공통 `SpawnRules.CreateWild`를 쓰고 F-012 AC-02/03이 진화를 따로 확인하므로 위험은 낮다.
- 권장: 종과 레벨을 짝지어 검사한다. 1단계 id는 Lv < evolveLevel일 때만, EvolvesToId는 Lv ≥ evolveLevel일 때만 허용한다. cairnhound·stormjelly처럼 카드가 진화형을 직접 뜻하는 경우는 그대로 둔다.

### W4 (낮음) — 재출현이 꺼진 층에서 야생이 모자라는 경우가 시험되지 않음 (tests-unity-04)
- 위치: `RespawnTests.cs:244` F012_AC06, 대상 `RespawnPhase.cs:32`.
- 문제: 보스 층은 InitialWildCount = 0이라 `LivingWilds >= InitialWildCount`에서 먼저 돌아온다. `!f.RespawnEnabled || f.SpawnDeck == null` 가드에 닿지 않고, 이 가드를 지워도 시험이 모두 통과한다(사전 리뷰 변이).
- 권장: 야생이 모자라지만 재출현이 꺼진 구성(Spawning 뒤 internal setter로 `RespawnEnabled=false`)을 시험한다. 60·120에 출현도 뽑기도 없어야 한다.

## 사전 리뷰 항목 처리
- 10개 모두 재확인 후 유지. 중복 둘을 합쳤다(contract-02 + tests-unity-03 → R2, contract-05 + tests-unity-05 → W2). contract-03 + correctness-1 → R1. correctness-1의 행 번호(251)는 틀렸고 실제는 84행이다.
- 버린 항목: 없음.

## 계약 갱신 필요 (Orchestrator → architect)
1. `GenerationFailedException`(공개 sealed, `InvalidOperationException` 상속, ctor `(int floor, int attempts, string lastViolation)`, `Floor`, `Attempts`). ARCHITECTURE §220에 이름만 있고 IC-12 시그니처 블록에는 없다.
2. `PaintContext` 공개 도우미. IC-12의 "/* + 배치 도우미 */" 자리를 구체화해야 한다: `int Param(string roomTypeId, string key)`, `List<Pos> FloorCells(RoomInfo room)`, `bool IsNextToDoor(Pos p)`, `bool IsInteriorConnected(RoomInfo room)`.
3. IC-07 `RoomInfo.RoomTypeId` 주석. W1에서 "room_empty" 유지를 택하면 "입구·출구는 room_empty, null 없음"으로 고친다.
4. `FloorDiagnostics.DeckDraws` 키 이름("roomDeck", "specialDeck", "trapDeck", "genCategory", "genKind:<category>", `Core/Gen/DeckKeys.cs`). P10 저장과 P11 Sim 보고가 읽으므로 IC-07/DS-20에 적어 두는 것이 좋다.
5. (R1을 지금 동작으로 유지할 때만) R-021 문구 수정과 DECISIONS 기록 — game-designer 담당.

## 결론
코드 구조, 결정성, 계약 표면은 좋다. 다만 R-021 재출현 칸 규칙에서 승인 기록 없이 벗어났다(R1). 그리고 F-011 AC-01, F-011 AC-09(다시 생성 롤백), F-012 AC-04의 시험이 실패할 수 없는 구조라서(R2~R4) 수용 기준이 실제로 검증되지 않는다. R1~R4를 고친 뒤 다시 리뷰한다. W1~W4는 같은 수정에서 함께 처리하기를 권장한다.
