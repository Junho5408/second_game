# 리뷰: SPIRITDEPTHS-009 P07 던전 생성·런 준비·출현 덱·재출현 (재리뷰, 2차)

- 결과: **APPROVED_WITH_WARNINGS**
- 기준 커밋: 93df9ca. 이번 검토 범위: bfc6417(Orchestrator, R1 결정) → 3f44450(수정 1회차) → 1395a86(상태)
- 수정 범위: `Core/Gen/` 4개 파일(FloorAttempt, FloorConstraints, PondRoomPainter, RespawnPhase), `Tests/EditMode/Core/Gen/` 7개 파일(새 파일 FloorConstraintsTests.cs, HandFloor.cs와 각 .meta 포함)

## 이력
- 1차(5bf953e): CHANGES_REQUESTED. 필수 수정 R1~R4(재출현에서 닿을 수 없는 칸 제외, FloorConstraints 순환 검증, 늦은 실패 롤백 시험 없음, 재출현 필터 미고정), 경고 W1~W4.
- 2차(이 보고서): 필수 수정 R1~R4와 W2~W4는 해결됐다. W1은 Orchestrator 결정에 따라 코드를 그대로 두었고, 계약 쪽 처리가 아직 남아 경고로 유지한다.

## 실행한 검사
- `check_scope.py SpiritDepths SPIRITDEPTHS-009` → OK
- `verify_core.sh SpiritDepths` → PASS (1299/1299)
- `dotnet test --filter TestCategory=Sim` → PASS (13/13)
- `check_meta.py Games/SpiritDepths/Unity` → OK
- 변이 시험. 스크래치 복사본에서 Gen 시험 108개를 돌렸다. 모든 변이가 잡혔다(1차에서는 M1, M2, M6이 통과했다).

| # | 변이 | 결과 |
|---|---|---|
| M1 | RespawnPhase `IsPartyVisible` 필터 삭제 | 시험 1개 실패 |
| M2 | RespawnPhase `d < minWalk` 필터 삭제 | 시험 6개 실패 |
| M3 | 닿을 수 없는 칸 제외를 되살림(1차 코드) | 시험 1개 실패 |
| M4 | 소환물 제외(`!IsSummon`) 삭제 | 시험 1개 실패 |
| M5 | 함정 칸 필터 삭제 | 시험 1개 실패 |
| M6 | 출현 덱 생성을 시도 루프 밖으로 올림 | 시험 1개 실패 |
| M7 | FloorConstraints 고리 검사 `rank < 0` | 시험 1개 실패 |
| M8 | FloorConstraints 야생 걸음 거리 검사 끔 | 시험 1개 실패 |
| M9 | `CheckEntranceSpecial` 호출 삭제 | 시험 3개 실패 |
| M10 | 생성기 `DoorFree` 무력화(모서리 문 허용) | 시험 4개 실패 |
| M11 | 재출현 가드 `!f.RespawnEnabled` 삭제 | 시험 1개 실패 |

## 1차 지적 사항 처리
| 항목 | 상태 | 근거 |
|---|---|---|
| R1 닿을 수 없는 재출현 칸 | 해결 | `RespawnPhase.cs:84`가 `if (d < minWalk) continue;`로 바뀌었다(Unreachable = int.MaxValue ≥ minWalk). 클래스 요약 주석도 고쳤다. 고정 시험 `R021_UnreachableCellsAreCandidates_WalledInHero`는 벽 반대쪽 출현과 걸음 거리 Unreachable을 단언한다. Orchestrator 결정은 DECISIONS.md에 기록돼 있다(1a5f6fb, 메인 브랜치. 이 작업 브랜치에는 아직 병합되지 않았다). M3로 확인했다. |
| R2 FloorConstraints 순환 검증 | 해결 | 손으로 만든 층 `HandFloor`와 `FloorConstraintsTests`를 추가했다. 위반을 하나씩 넣는 TestCase가 23개이고, 경계 시험(야생 8걸음, 계단 걸음), 보스 층 시험이 있다. 독립 검사기 `GenChecks.R020`(자체 BFS와 방 그래프, FloorConstraints를 호출하지 않음)은 경량 AC-01 시험과 Sim AC-01에서 함께 단언된다. 이 독립 검사기가 실제 버그(모서리에서 맞닿은 두 문으로 복도가 합쳐짐)를 찾았고, 생성기와 FloorConstraints가 함께 고쳐졌다. M7~M10으로 확인했다. |
| R3 늦은 실패 롤백 | 해결 | `R020_LateFailingAttemptsAfterDrawsLeaveNoTrace`는 minWildWalk=26으로 `wilds:` 단계 실패를 만든다. 실패한 시도가 출현 덱과 생성 덱을 실제로 뽑았음을 단언하고(`late > 0`), 상태 = 시작 상태 + 통과한 시도만임을 단언한다. `R020_AllAttemptsFailingLateThrowsAndChangesNothing`도 추가됐다. M6으로 확인했다. |
| R4 재출현 필터 개별 고정 | 해결 | 걸음, 시야(동료 시야), 소환물, 함정, 생물, 바닥 아닌 칸 필터마다 시험이 하나씩 있다. "≥ 10" 경계를 포함으로 고정하는 대조 시험도 있다. M1, M2, M4, M5로 확인했다. |
| W1 입구·출구 RoomTypeId | 미해결(결정상 유지) → 경고 W1 | 아래 참고 |
| W2 정적 배열 | 해결 | `PondRoomPainter.cs:17`이 `IReadOnlyList<Dir>` + `Array.AsReadOnly`로 바뀌었다. |
| W3 진화형 레벨 짝 | 해결 | `GenChecks.FromDeck(cards, id, level)`가 레벨을 함께 검사한다. 시험 `W3_AcCheckPairsEvolvedFormsWithTheirLevel`이 추가됐다. |
| W4 재출현 꺼짐 가드 | 해결 | `R021_RespawnOffOrNoDeckMeansNoSpawnEvenWhenShort`를 추가했다. M11로 확인했다. |

## 새 변경 검토 (모서리 문 수정)
- `FloorAttempt.Carve`는 이제 문이 다른 문(비밀 문 포함)과 8방향으로 닿지 않게 고른다. 세로 연결을 먼저 판다. 자리가 없으면 시도를 버리고 다시 생성한다(AD-03). R-003은 "대각선은 모서리 벽과 무관하게 허용"이므로, 모서리에서 맞닿은 두 문은 실제로 두 복도를 잇는다. 이 수정은 규칙에 맞다.
- `FloorConstraints.CheckEntranceSpecial`은 방 내부 밖의 통행 가능 칸(복도와 문)을 8방향 BFS로 묶는다. 한 덩어리가 입구 방과 특수 방에 동시에 닿으면 위반이다. 이전의 문 단위 검사와 복도 단위 검사를 이 검사 하나가 대신하고, 사용하지 않게 된 코드도 지웠다.
- 시도별 흐름은 그대로 `Seeds.Create(seed, Gen, N, k)`이므로 결정성은 유지된다. 생성 결과는 바뀌지만, 생성 결과를 고정한 다른 작업의 기대값은 없다(정규 1299개와 Sim 13개 통과).
- 성능: `DoorFree`는 문 후보마다 9칸만 보고, `CheckEntranceSpecial`은 O(칸 수)다. Perf 시험이 통과했다.

## 독립 검사자 발견 사항 판정
- **X-01 (유효, 낮음)**: W1이 계약과 어긋난 채 남아 있다는 지적을 확인했다. `INTERFACE_CONTRACTS.md:967`은 여전히 "종류 없는 역할이면 null"이라고 적혀 있다. `FloorAttempt.cs:608`은 입구·출구에 `r.TypeId`(= `RoomPainterCatalog.Empty` "room_empty")를 저장한다. 이 작업 브랜치의 DECISIONS.md에는 W1 결정 기록이 없고, 1a5f6fb에는 R1 기록만 있다. 개발자 결함이 아니라 계약과 절차의 공백이다. 경고 W1로 유지한다.

## 남은 경고

### W1 (낮음, 계약) — 입구·출구 `RoomInfo.RoomTypeId` = "room_empty", IC-07은 null
- 위치: `Core/Gen/FloorAttempt.cs:608`(`new RoomInfo(..., r.TypeId, ...)`), `Docs/tech/INTERFACE_CONTRACTS.md:967`
- 문제: 구현과 시험은 "room_empty"를 고정한다. 계약은 null이라고 한다. Orchestrator가 코드를 유지하기로 했지만, 그 결정이 DECISIONS.md에 없고 IC-07도 고쳐지지 않았다.
- 영향: P10(저장)이 DS-20 `diagnostics.rooms[].type`을 구현할 때 계약과 구현 중 어느 쪽을 따를지 추측해야 한다.
- 권장: Orchestrator가 DECISIONS.md에 기록하고, architect 작업으로 IC-07 주석을 "입구·출구는 room_empty, null 없음"으로 고친다. P10 시작 전에 처리한다(아래 계약 갱신 3).

### W5 (정보) — R1 결정 기록이 아직 이 작업 브랜치에 없음
- 1a5f6fb(DECISIONS.md R-021 기록)는 메인 브랜치에만 있다. 이 브랜치를 병합하면 함께 맞춰진다. 별도 조치는 필요 없고, 병합할 때 확인하면 된다.

## 계약 갱신 필요 (Orchestrator → architect)
1. `GenerationFailedException`(공개 sealed, `InvalidOperationException` 상속, ctor `(int floor, int attempts, string lastViolation)`, `Floor`, `Attempts`). ARCHITECTURE §220에 이름만 있고 IC-12 시그니처 블록에는 없다.
2. `PaintContext` 공개 도우미. IC-12의 "/* + 배치 도우미 */" 자리를 구체화해야 한다: `int Param(string roomTypeId, string key)`, `List<Pos> FloorCells(RoomInfo room)`, `bool IsNextToDoor(Pos p)`, `bool IsInteriorConnected(RoomInfo room)`.
3. IC-07 `RoomInfo.RoomTypeId` 주석을 "입구·출구는 room_empty, null 없음"으로 고치고 DECISIONS에 기록한다(W1, X-01). **P10 전 필수.**
4. `FloorDiagnostics.DeckDraws` 키 이름("roomDeck", "specialDeck", "trapDeck", "genCategory", "genKind:<category>", `Core/Gen/DeckKeys.cs`)을 IC-07/DS-20에 적는다. P10 저장과 P11 Sim 보고가 읽는다.
5. (해결됨) R-021 재출현 후보: Orchestrator가 "문언대로, 닿을 수 없는 칸 포함"으로 결정해 DECISIONS에 기록했다(1a5f6fb). game-designer 수정은 필요 없다.
6. (선택) R-020 생성 구현 메모: "문은 다른 문과 8방향으로 닿지 않는다"는 R-020 제약이 아니라 생성기의 선택이다. 대각 이동 규칙(R-003) 때문에 필요하다는 점을 ARCHITECTURE §14.3 메모로 남기면 좋다.

## 결론
R1~R4와 W2~W4는 해결됐다. 변이 시험 11개가 모두 잡혀서, 1차에서 실패할 수 없던 수용 기준 시험(F-011 AC-01·AC-09, F-012 AC-04)이 이제 실제로 검증한다. 남은 것은 계약과 절차 항목 W1(X-01)뿐이고, 코드 결함은 아니다. 이 작업에는 `qa` 항목이 있으므로 다음 단계는 QA다.
