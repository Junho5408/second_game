# Origami 데이터 구조 (v3 — v2 위에 D-3xx를 더함)

> **v3 개정: ORIGAMI-042.** v3 데이터는 맨 아래 **D-3xx** 절이 정본이다. v2 절 중 D-110(작품 5종)·D-112(44쪽 한 권)·D-113(인기 작품)·D-114(엔딩 5종)·D-120~D-123(7일 게임 상태)은 **T5부터 D-310~D-360이 대체**한다(그 전까지 v2 코드의 기록). D-101~D-105·D-111(v2 5작품의 순서 — v3에서도 한 글자도 바뀌지 않음, CONTENT §0 C-1)·D-115·D-130·D-131·D-140은 v3에서도 유효하다(D-140 최대 곱은 D-312 참고).

> 담당: architect · 기준 태스크: ORIGAMI-008, 보완 ORIGAMI-023(D-130 닫힌 방·1인칭 메모, D-131). 이전 판(ORIGAMI-002, v1 작품·런 상태)은 **대체**되었다.
> 타입 시그니처의 정본은 `INTERFACE_CONTRACTS.md`(C-1xx). 수치의 정본은 `Docs/design/CONTENT_SPECS.md`와 `GAME_RULES.md`이고, 이 문서는 그것을 코드 데이터로 옮기는 방법을 정한다.

## 0. 데이터 정의 방식 (v1 결정 A-1 유지)

- 작품·기준 접기 순서·책 설명·인기 작품표·엔딩·방 배치는 **Core의 코드 정의**(`static readonly`, 읽기 전용 컬렉션)다. JSON(`Assets/Game/Data/`)·ScriptableObject는 쓰지 않는다.
  이유: Core(netstandard2.1)에 패키지 없이 쓸 JSON 파서가 없고, 코드 정의면 dotnet 테스트가 실제 데이터로 돈다. 데이터가 작다(5작품, 7일, 5엔딩, 가구 8개).
- **기준 상태·도해 그림·판정 기준 윤곽은 하드코딩하지 않는다.** 모두 기준 접기 순서(D-111)를 Core 엔진에 적용해 계산한다(F-009 "하드코딩 윤곽 아님").
- 값 변경 순서: CONTENT_SPECS·`balance_check.py` 수정(game-designer) → 카탈로그 코드 수정 → 카탈로그 테스트(`Tests/EditMode/Core/Catalog/`) 갱신. 카탈로그 테스트가 CONTENT 표와 1:1 대조한다.

## 1. 좌표와 단위

| 공간 | 단위 | 축 | 쓰는 곳 |
|---|---|---|---|
| 종이 좌표 (paper) | 1 = 10cm, 처음 종이 [−1, 1]² | x 오른쪽, y 앉은 사람에게서 먼 쪽. 펼친 종이 위의 점(자국 `CreaseSegment`, `Facet.Paper`) | Core 전체 |
| 테이블 좌표 (world of paper) | 종이 좌표와 같은 단위 | 같은 축. 접힌 조각의 현재 위치(`Facet.World`), grab/drop, 자석, 윤곽 | Core 전체, `FoldTable` |
| 방 좌표 | 미터, 바닥 (x, z) | x 동쪽, z 북쪽(카메라에서 먼 쪽), Unity y 위 | `Core/Room`, Runtime |
| 테이블 → 월드 | `FoldTable` 루트 = 테이블 윗면 중심 (2.5, 0.75, 1.6), 배율 0.1 | 종이 (x, y) → 로컬 (x, 겹 높이, y) → 월드 (2.5 + 0.1x, 0.75 + …, 1.6 + 0.1y) | Runtime |

- 좌표·넓이는 Core에서 `double`, Unity로 넘길 때만 `float`로 바꾼다. Core에 `float` 금지.

## D-101 종이 상태 `PaperState`

| 필드 | 의미 |
|---|---|
| `Facets` | 평평한 **볼록** 조각 목록. 조각 = (World 꼭짓점들, Paper 꼭짓점들 — 같은 인덱스, Layer, FrontUp). 엔진은 World를 항상 반시계로 만든다 |
| `Creases` | 접은 자국 = **원래 종이 좌표**의 선분 목록(`CreaseSegment(A, B)`). 종이에 붙어 있어서 이후 접기·뒤집기 때 따로 옮기지 않는다. 화면 위치는 조각마다 `PaperToWorld`로 계산(C-106 `MarkPieces`) |

- 처음 종이 `PaperState.Initial`: 조각 1개, World = Paper = (−1,−1), (1,−1), (1,1), (−1,1), Layer 0, FrontUp = false(**흰 면 위**, 색 면이 아래), 자국 0.
- 조각 목록의 **순서도 상태의 일부**다(Python과 같은 순서를 유지해야 겹 동점·자석 기준점 중복 제거가 같아진다): 접기 결과 = 남는 조각(원래 순서) 뒤에 넘어간 조각(원래 순서). 뒤집기·접었다 펴기는 순서 유지.
- 예: `Fold((−1,1),(−1,−1))` 뒤 조각 2개(남은 아래 절반 Layer 0, 넘어온 위 절반 Layer 1 FrontUp true), 윤곽 [−1,1]×[−1,0](넓이 2.0), 조각 넓이 합 4.0.
- 예(F-005 AC-11): 이어서 `Crease((−1,0),(1,0))` → 조각 수 2 그대로, 자국 (0,−1)–(0,0), (0,1)–(0,0) 두 선분(합 2.0), `CreaseCount` 1.

### D-102 겹 (Layer)

- `Layer`는 조각 전체의 쌓임 순서(0 = 테이블에 닿은 맨 아래). 접기·뒤집기 뒤 항상 0..k로 빈틈없이 다시 매긴다. 엔진 규칙상 서로 다른 조각은 서로 다른 Layer를 갖는다(같은 조각에서 갈라진 움직임·남음 부분은 한쪽이 넘어가며 새 Layer를 받음).
- "그 점의 겹 수 M" = `StackCountAt(p)`(그 점을 경계 포함 1e-6으로 포함하는 조각 수). 위 N겹의 "위에서부터"는 Layer 내림차순.
- 판정(R-011)은 Layer·FrontUp·자국을 쓰지 않는다(윤곽만). Runtime 그림과 자석 가시성만 Layer를 쓴다.

### D-103 기준 순서의 상태 수 (참조 구현 출력 — 엔진 동등성 테스트 기대값)

`balance_check.py` 엔진으로 각 작품 기준 순서를 한 동작씩 적용했을 때 (조각 수, 자국 선분 수, 접은 횟수):

| 작품 | 단계별 (조각, 자국 선분, 접기) | 최종 조각 넓이 합 |
|---|---|---|
| plane | (1,1,0) (2,1,1) (3,1,2) (5,1,3) (7,1,4) (8,1,5) | 4.0 |
| house | (2,0,1) (2,2,1) (2,4,1) (4,4,2) (6,4,3) | 4.0 |
| tulip | (2,0,1) (4,0,2) (6,0,3) (8,0,4) (10,0,5) | 4.0 |
| dog | (2,0,1) (2,2,1) (2,4,1) (4,4,2) (6,4,3) (8,4,4) | 4.0 |
| cicada | (2,0,1) (4,0,2) (6,0,3) (6,4,3) (6,10,3) (8,10,4) (10,10,5) (12,10,6) (20,10,7) (28,10,8) | 4.0 |

- "자국 수"(R-007, `CreaseCount`)는 `Crease` 동작 수다(위 표의 자국 **선분** 수와 다르다: house 2단계 뒤 선분 2개 = 자국 1).
- 009는 이 표와 FEATURE_SPECS F-005 AC-12~15의 조각·겹·넓이를 정확히(개수는 같게, 넓이 ±1e-6) 재현해야 한다. 더 자세한 기대값(각 조각 꼭짓점)이 필요하면 `balance_check.py`의 `apply`/`fold`로 계산해 테스트에 넣는다(참조 구현이므로 허용).

### D-104 동작 `FoldStep`과 되돌리기 기록

| 종류 | 필드 | 뜻 |
|---|---|---|
| `Fold` | Grab, Drop, Mountain, Layers | `Fold(grab, drop, mountain, layers)`, Layers 0 = 전체 겹 |
| `Crease` | Grab, Drop, Layers | `Crease(grab, drop, layers)` |
| `Flip` | — | 뒤집기 |

- `FoldSession` 기록 = 이 종이에 적용된 `FoldStep` 목록(+ 각 직전 상태). 종이를 꺼낼 때·`Unfold` 뒤 비어 있다. `AppliedSteps`를 처음 종이에 `ApplyAll`하면 현재 상태와 같다(결정성 — 저장 D-170의 근거).

### D-105 윤곽 `Outline`

- 행 k(y = (k + 0.5)·0.001)마다 서로 겹치지 않는 정렬된 구간 [lo, hi] 목록. 넓이·무게중심·교집합은 이 표현에서 계산(C-110).
- `RecognitionCatalog`는 작품마다 "무게중심 정렬 → D4 g0..g7 꼭짓점 변환 → 주사"한 윤곽 8개를 갖는다(5 × 8 = 40개, 윤곽마다 행 수 = 세로 길이 ÷ 0.001).

## D-110 작품 (`ModelDefinition`, `ModelCatalog.Models`) — CONTENT_SPECS §1

| Order | Id | DisplayName | BasePrice | PagePrice | InitiallyOwned | Difficulty | ActionCount (Fold + Crease) | Techniques | CoverRotationDeg | 기준 윤곽 넓이 (±0.01) |
|---|---|---|---|---|---|---|---|---|---|---|
| 1 | `plane` | 종이비행기 | 6 | 0 | true | 2 | 6 (5 + 1) | 자국, 자국 자석 | 0 | 0.845 |
| 2 | `house` | 집 | 8 | 0 | true | 1 | 5 (3 + 2) | 자국 2개로 지붕 선 맞춤 | 0 | 1.500 |
| 3 | `tulip` | 튤립 | 12 | 20 | false | 2 | 5 (5 + 0) | 위 2겹 접기(꽃잎) | 45 | 1.488 |
| 4 | `dog` | 강아지 얼굴 | 18 | 50 | false | 3 | 6 (4 + 2) | 자국 교차점(턱) | 0 | 1.477 |
| 5 | `cicada` | 매미 | 26 | 150 | false | 4 | 10 (8 + 2) | 자국 2개(대각선·세로), 위 2겹(날개), 산접기 | 45 | 0.690 |

- `Techniques` 문구는 CONTENT §1 "쓰는 기법" 열을 줄인 표시용 문자열이다(content-designer가 다듬을 수 있음 — 테스트는 비어 있지 않음만 검사).

## D-111 기준 접기 순서 (`ModelDefinition.Steps`, `StepTexts`) — CONTENT_SPECS §2

표기: F(g, d[, 산][, 위 n겹]) = `FoldStep.Fold`, C(g, d) = `FoldStep.Crease`. C = (−1, −1). 기본은 골접기·전체 겹.
**k = 1 − √2, x₀ = 2·tan(π/8)은 코드에서 계산한 double**(반올림 금지). 튤립·매미의 소수 6자리 놓는 점은 **리터럴 그대로**.

| 작품 | Steps |
|---|---|
| plane | C((−1,1),(1,1)) · F((−1,1),(0,0)) · F((1,1),(0,0)) · F((−1,0),(0,k)) · F((1,0),(0,k)) · F((−x₀,−1),(x₀,−1)) |
| house | F((−1,1),(−1,−1)) · C((−1,0),(1,0)) · C((−1,−1),(−1,0)) · F((−1,0),(−0.6,−0.8)) · F((1,0),(0.6,−0.8)) |
| tulip | F((1,1),C) · F((−1,1),C) · F((1,−1),C) · F(C,(0.689655,−0.275862), 위 2겹) · F(C,(−0.275862,0.689655), 위 2겹) |
| dog | F((1,1),C) · C((−1,1),(1,−1)) · C(C,(0,0)) · F((−1,1),(−1.4,0.0)) · F((1,−1),(0.0,−1.4)) · F(C,(−0.5,−0.5)) |
| cicada | F((1,1),C) · F((−1,1),C) · F((1,−1),C) · C((−1,0),(0,−1)) · C((−1,0),(0,0)) · F(C,(0.453858,−0.108926), 위 2겹) · F(C,(−0.108926,0.453858), 위 2겹) · F(C,(−0.38,−0.38)) · F((−1,0),(−0.5,−0.5), 산) · F((0,−1),(−0.5,−0.5), 산) |

- `StepTexts[i]` = CONTENT §2 각 표의 "책 설명" 열 문장 그대로(한국어).
- 카탈로그 테스트(009): 각 단계의 `LineOnPaper`가 CONTENT §2 "선"과 ±1e-4, 각 단계의 기준 입력에 대한 `DropSnap.Snap` 종류가 "자석" 열(P/L/M/−)과 같고 접는 선이 바뀌지 않음(±1e-5, `balance_check.py recog`의 "자석" 줄).

## D-112 책 쪽 배치 (`BookLayout`) — R-010, CONTENT §3

> v2 기록: 정적 `BookLayout`은 T11(ORIGAMI-052)에서 삭제되었다(T5~T11 B1 보기 shim). 현재 쪽 배치는 D-310/C-320 `BookDefinition`(책마다 같은 공식).

- 쪽 = [0 목차][1 접기 기호] + 작품마다 카탈로그 순서로 [표지, 1단계 … N단계, 완성]. N = ActionCount.

| 작품 | 표지 | 단계 쪽 | 완성 |
|---|---|---|---|
| plane | 2 | 3~8 | 9 |
| house | 10 | 11~15 | 16 |
| tulip | 17 | 18~22 | 23 |
| dog | 24 | 25~30 | 31 |
| cicada | 32 | 33~42 | 43 |

- 총 44쪽. 단계 n의 쪽 = 표지 + n, 완성 = 표지 + N + 1. 펼침 = (짝수, 홀수). `ClampToSpread(p)`: q = clamp(p, 0, 43), 결과 q − q mod 2: −1 → 0, 17 → 16, 31 → 30, 43 → 42, 99 → 42.
- 책의 "현재 쪽"은 게임 상태(`GameSnapshot.BookPage`, 항상 짝수, `NewRun` 시 0, 닫았다 열어도 유지). 쪽 **내용**(`BookPage`)은 상태가 아니라 `BookPages.Get(쪽, 보유)`로 매번 계산한다(Runtime이 캐시).

## D-113 인기 작품 (`ModelCatalog.PopularByDay`) — CONTENT §5

| 일차 | 1 | 2 | 3 | 4 | 5 | 6 | 7 |
|---|---|---|---|---|---|---|---|
| 인기 | plane | house | tulip | house | dog | tulip | cicada |

판매가 표(R-015, 30칸)는 데이터가 아니라 `Pricing` 공식의 결과다. 테스트(010)가 CONTENT §5 표 30칸과 대조한다.

## D-114 엔딩 (`EndingCatalog.Endings`) — CONTENT §8

| Priority | Id | DisplayName | Text |
|---|---|---|---|
| 1 | E-01 | 빈손 | 종이는 다 떨어졌지만, 종이접기는 취미로 남았다. |
| 2 | E-02 | 튤립 꽃밭 | 공방 창가가 종이 튤립으로 가득 찼다. 사람들이 꽃밭 공방이라 부르기 시작했다. |
| 3 | E-03 | 종이접기 명인 | 책 없이도 손이 먼저 움직인다. 사람들은 당신을 명인이라 부른다. |
| 4 | E-04 | 종이 재벌 | 종이 한 장으로 시작해 거리의 명물 공방이 되었다. |
| 5 | E-05 | 동네 종이접기 공방 | 소박하지만 단골이 생긴 동네 공방. 다음 주도 문을 연다. |

조건은 데이터가 아니라 코드(`EndingRules.Evaluate`, C-130)다.

## D-115 튜토리얼 가이드 (`PlaneGuide.Steps`) — R-008, F-006

- plane 기준 순서 6단계에서 만든다: Number n, Kind = Steps[n−1].Kind, Grab/Drop = Steps[n−1], LineA/LineB = `LineOnPaper(StateBeforeStep(plane, n), Grab, Drop)`, Text = StepTexts[n−1], EitherSide = (n == 1 ∨ n == 6).
- 예: 1단계 Crease (−1,1)→(1,1), 선 (0,−1)–(0,1). 2단계 Fold (−1,1)→(0,0).

## D-120 게임 상태 (`OrigamiGame` 내부, `GameSnapshot`으로만 노출)

| 개념 | 스냅샷 필드 | 타입 | 시작값 (R-002) |
|---|---|---|---|
| 일차 | `Day` | int 1..7 | 1 |
| 돈 | `Money` | int ≥ 0 | 20 |
| 오늘 남은 종이 | `SheetsLeft` | int 0..5 | 5 |
| 모드 | `Mode` | `WorkshopMode` | Walking |
| 책 | `BookOpen` / `BookVisible` / `BookPage` | bool / bool / int(짝수) | false / false / 0 |
| 보유 페이지 | `OwnedModelIds` | 카탈로그 순서 목록 | plane, house |
| 첫 종이 무료 남음 | `FreeSheetAvailable` | bool | true |
| 튜토리얼 끝 | `TutorialFinished` | bool | false |
| 앉은 적 있음 | `HasSat` | bool | false |
| 테이블 위 종이 | `Sheet` | `SheetSnapshot` 또는 null | null |
| 오늘 진열 | `Display` | `DisplayedPiece` 목록(완성 순, 최대 5) | 비어 있음 |
| 완성 수 | `Completions` | `CompletionCounts` (5 × ★1~★3) | Empty |
| 실패 수 | `FailureCount` | int (구겨진 종이 + 버린 종이) | 0 |
| 총 판매액 / 총 종이값 / 총 책값 | `TotalSales` / `TotalPaperCost` / `TotalBookCost` | int | 0 / 0 / 0 |
| 오늘의 인기 작품 | `PopularModelId` | string | plane |
| 종료 | `EndReason` / `EndingId` / `IsEnded` | `RunEndReason` / string / bool | None / null / false |

- 불변식: `Money = 20 + TotalSales − TotalPaperCost − TotalBookCost`(R-020), `Money ≥ 0`.
- 스냅샷은 불변이고 수락된 명령마다 새로 만든다. 거부된 명령 뒤에는 **같은 객체**다(테스트: `Assert.AreSame` 또는 필드 비교).

### D-121 테이블 위 종이 (`SheetSnapshot`)

| 필드 | 의미 |
|---|---|
| `State` | 현재 `PaperState` (불변 — Runtime은 참조가 바뀌면 메시를 다시 만든다) |
| `FoldCount` / `CreaseCount` / `ActionCount` / `CanUndo` | `FoldSession` 값 (C-104) |
| `IsTutorial` | 런의 첫 `TakeSheet`로 나온 종이 |
| `GuideVisible` / `Guide` | 가이드 보임(C-150 정의) / 현재 가이드 단계(`PlaneGuide.Steps[ActionCount]`) |
| `GuideScores` | 가이드가 보일 때 한 동작의 단계 점수(0~100). `Undo`로 마지막 것이 지워지고 `Unfold`로 모두 지워진다 |

### D-122 진열 작품 (`DisplayedPiece`)

- (ModelId, Grade ★1~★3, Score s, Percent = floor(s·100 + 1e-9), Shape = 완성 순간의 `PaperState`). 판매대는 Shape를 그린다(기준 상태가 아니라 플레이어가 접은 모양, CONTENT §6).

### D-123 정산 (`SettlementResult`, `SaleLine`)

- `SaleLine(ModelId, Grade, Popular, Price)` × 진열 순, `Total`, `MoneyAfter`, `SettledDay`, `EndReason`, `NextPopularModelId`(계속이면 다음 날 인기, 종료면 null).
- 예(F-011 AC-03/06): 1일차 house ★2·★1·★3 → 줄 3개 (8, 4, 12), 합계 24, 정산 후 40.

## D-130 방 배치 (`RoomLayout`) — CONTENT §6, F-002

| Id | 중심 (x, z) | 폭 × 깊이 × 높이 (m) | 바닥 상자 (minX, minZ)–(maxX, maxZ) | 막음 | 상호작용 지점 |
|---|---|---|---|---|---|
| `table` | (2.5, 1.6) | 1.4 × 0.9 × 0.75 | (1.8, 1.15)–(3.2, 2.05) | 예 | (2.5, 0.8) (의자) |
| `chair` | (2.5, 0.8) | 0.5 × 0.5 × 0.45 (높이는 표시값) | — | 아니오(앉는 자리) | — |
| `bookshelf` | (0.0, 2.75) | 1.6 × 0.4 × 2.0 | (−0.8, 2.55)–(0.8, 2.95) | 예 | (0.0, 1.9) |
| `counter` | (2.5, −2.3) | 2.0 × 0.6 × 1.0 | (1.5, −2.6)–(3.5, −2.0) | 예 | (2.5, −1.5) |
| `bed` | (−3.0, 2.0) | 1.0 × 2.0 × 0.5 | (−3.5, 1.0)–(−2.5, 3.0) | 예 | (−2.0, 2.0) |
| `trash` | (3.6, 0.6) | 0.4 × 0.4 × 0.5 | (3.4, 0.4)–(3.8, 0.8) | 예 | — |
| `window` | 북쪽 벽 x = −1.8 | 1.2 × (벽) × 1.0 | — | 아니오(장식) | — |
| `door` | 남서쪽 벽 (−3.0, −3.0) | 1.0 × (벽) × 2.1 | — | 아니오(장식) | — |

- 방 안쪽 x ∈ [−4, 4], z ∈ [−3, 3], 벽 높이 2.5(수정 3차: **닫힌 방** — 네 벽 모두 2.5m, 천장·들보, 창 구멍, CONTENT §6.2). 보이지 않는 몸 반지름 0.3, 걷기 3.0 m/s, 상호작용 거리 ≤ 1.2. `CharacterHeight` 1.6은 1인칭에서 쓰지 않는다(눈높이 1.55 = Runtime `CameraRig.EyeHeight`, C-193). Core 값은 ORIGAMI-023에서 하나도 바뀌지 않았다.
- 시작·아침 위치 (−1.6, 0.0) 동쪽. 일어서면 (2.5, 0.2) 남쪽. 앉으면 (2.5, 0.8).
- 충돌: 막는 가구의 바닥 상자를 0.3만큼 넓힌 상자와 벽 [−3.7, 3.7] × [−2.7, 2.7]. 기대: (−1.6, 2.0)에서 서쪽 → x = −2.2, (0.0, 1.0)에서 북쪽 → z = 2.25, (−1.6, 0)에서 서쪽 5초 → x = −3.7.
- 판매대 진열 칸 5개: 판매대 윗면(y = 1.0) 위 x = 1.7, 2.1, 2.5, 2.9, 3.3, z = −2.3(Runtime 표시 값, 계약 아님 — content-designer가 ±0.3 조정 가능).

### D-131 표현 전용 배치 (Runtime 상수 — Core 아님, ORIGAMI-023)

밤 공방의 빛·소품·소리 위치는 규칙 상태가 아니므로 Core에 넣지 않고 Runtime 상수로 둔다(값의 정본은 CONTENT_SPECS, 계약은 C-190/C-193/C-195/C-197). 작업 번호는 실제 ID(ORIGAMI-033 정정, ARCHITECTURE §13.1).

| 무엇 | 값의 정본 | 둘 곳 (구현 작업) |
|---|---|---|
| 빛 6개(종류·위치·색·세기·범위·그림자·흔들림), 환경광 `#0A0806` | CONTENT §6.4 → 구현 값은 ARCHITECTURE §7 표(세기·벽난로 그림자·달빛이 다름, A2-30) | `Scripts/Systems/NightLights.cs` (025/028) |
| 벽·천장·들보·창 구멍·벽난로·창밖 하늘 | CONTENT §6.2·§6.6 (하늘 카드 3.2 × 2.4, 촛불 y 1.25 — DECISIONS 2026-11-29) | `Scripts/Gameplay/WorkshopView.cs` + `Systems/RoomKit`·`NightSky` (025/028) |
| 표면 질감·매끄러움·팔레트 | CONTENT §6.5 | 템플릿 복제 시 값(C-190), 가져온 모델은 `ArtImportRules` 종류 표 |
| 달력·종이 더미·책상 책·가격표·칠판 위치와 크기 | CONTENT §6.7 | `Scripts/World/*View.cs` (029) |
| 효과음 15개(반복/일회, 2D/3D, 크기, 변형 수, 언제) | CONTENT §6.9 | `Scripts/Audio/SoundIds.cs` (031) — 표를 그대로 옮기고 표 테스트로 대조 |
| 눈높이 1.55, FOV 60/50, 피치 ±80, 전환 0.6초, 시작·일어선 시선 | FEATURE_SPECS F-002/F-003, GAME_DESIGN 표현 결정 2·3 | `CameraRig`/`OrigamiApp` 상수 (027) |

- 위치는 content-designer가 CONTENT §6.1/§6.7의 허용 범위(±0.3 / ±0.05) 안에서 조정할 수 있다. 새 소품은 Core 장애물(`Obstacles`)을 늘리지 않는다(CONTENT §6.1 새 소품 규칙).

## D-140 수치 표현과 허용 오차

| 항목 | 규칙 |
|---|---|
| 돈·가격·개수 | `int`. 판매가 = 정수 곱셈 후 `/ 10000`(내림). 최대 곱 26 × 150 × 150 = 585,000 |
| 좌표·넓이·일치도 | `double`. 비교 상수: 분할 0 보정 1e-9, 조각 최소 넓이 1e-7, 포함 1e-6, 공선 1e-6, 중복 점 1e-6, 자석 동점 키 = 1e-9 반올림(`DropSnap.Key`) |
| 일치도 % | `Grading.Percent(s)` = floor(s × 100 + 1e-9) |
| 테스트 허용 오차 (FEATURE_SPECS 공통 표기) | 종이 좌표 1e-6, 넓이 1e-6, CONTENT 6자리 리터럴과의 비교 1e-4, 일치도 ±0.01, 월드 위치 ±0.05m(이동 ±0.15m) |
| 판정 경계 근처 | 경계(0.85/0.93/0.97)에서 0.01 이내인 결과는 등급·인정 여부를 단언하지 않는다(리뷰 W-6). J 표 값은 모두 0.02 이상 떨어져 있다(J-05 0.95 ± 0.002 예외, ±0.01이어도 ★2) |

## D-170 저장 데이터 (페이즈 3 예정 — 지금은 구현하지 않음)

- 페이즈 1에는 저장이 없다. 아래는 나중에 추가할 때의 형식이다(architect 작업으로 계약 추가).
- 형식: JSON. Core가 엔진 없는 DTO(`[System.Serializable]`, 공개 필드, 배열)를 만들고 Runtime이 `JsonUtility.ToJson/FromJson`과 `Application.persistentDataPath/origami_save.json`으로 읽고 쓴다.

```text
SaveData (version = 1)
  day, money, sheetsLeft, mode(Walking으로만 저장), bookPage
  ownedModelIds[]                        카탈로그 ID
  freeSheetAvailable, tutorialFinished, hasSat
  completions[]  {modelId, star1, star2, star3}
  failureCount, totalSales, totalPaperCost, totalBookCost
  display[]      {modelId, steps[]}      진열 작품 = 완성까지 적용한 동작 목록 (불러올 때 ApplyAll + Recognize로 등급 재계산)
  sheet          {steps[], isTutorial, guideSkipped} 또는 없음
  step           {kind, gx, gy, dx, dy, mountain, layers}
```

- 종이 모양은 조각 좌표가 아니라 **동작 목록**으로 저장한다(결정성 R-001: 같은 동작 → 같은 상태). 작고, 엔진 내부 표현이 바뀌어도 깨지지 않는다.
- 불러온 값은 `OrigamiGame` 명령 검사와 같은 불변식(D-120)을 확인하고, 어긋나면 새 런으로 시작한다.

---

# v3 데이터 (D-3xx) — ORIGAMI-042

정본 수치는 `Docs/design/CONTENT_SPECS.md` v3(§1 작품 표, §2 기준 순서, §3 책, §4.4 난이도, §5 가격·인기 책, §8 엔딩, §9.1 상수)와 `GAME_RULES.md` v3(R-022~R-026, 이야기 문구 R-024)이다. 이 절은 그것을 **코드 데이터로 옮기는 방법**과 런 상태·스냅숏의 정확한 내용을 정한다. 데이터는 v2와 같이 **Core 코드 정의**(`static readonly`, 읽기 전용 컬렉션)이고 JSON·ScriptableObject는 쓰지 않는다(v1 A-1 유지: 25작품·7책·4엔딩·11장면 — 작고, dotnet 시험이 실제 데이터로 돈다).

## D-310 책 (`BookDefinition`, `BookCatalog.Books`) — CONTENT §3.1·§3.2

| Order | Id | DisplayName | Price | InitiallyOwned | Sellable | Teaches (목차 1줄) | MarginBeatId | 작품 (책 순서) | PageCount | 표지 쪽 |
|---|---|---|---|---|---|---|---|---|---|---|
| 1 | `B1` | 첫걸음 | 0 | true | true | 접었다 펴기, 자국 자석 | — | plane, house, envelope, hat | 27 | 2, 10, 17, 22 |
| 2 | `B2` | 문방구 | 30 | false | true | 반 접은 직사각형, 모서리를 가운데 선으로 | — | pencil, rocket, crown, cup | 26 | 2, 8, 14, 20 |
| 3 | `B3` | 동물 얼굴 | 60 | false | true | 삼각형 기본형, 기준 자국 | `S4` | rabbit, fox, cat, dog | 28 | 2, 8, 14, 20 |
| 4 | `B4` | 바다 | 100 | false | true | 위 1겹만 접기, 연 기본형 맛보기 | — | sailboat, fish, whale, boat | 26 | 2, 7, 13, 19 |
| 5 | `B5` | 연 접기 | 200 | false | true | 연 기본형, 기준점에 맞춘 꼭짓점 | — | icecream, tie, penguin, bird | 29 | 2, 9, 16, 22 |
| 6 | `B6` | 여름밤 | 200 | false | true | 방석 기본형, 다이아몬드 기본형, 위 1·2겹 | — | blintz, tulip, star, cicada | 41 | 2, 10, 17, 29 |
| 7 | `BOSS` | 마지막 쪽 | 0 | false | false | "" | `S10` | dragon | 12 | 2 |

- 쪽 배치(책마다 같은 틀): [0 목차 (BOSS: 메모 `Note`)][1 접기 기호] + 작품마다 [표지, 1단계 … N단계, 완성]. 단계 n 쪽 = 표지 + n, 완성 = 표지 + N + 1. PageCount = 2 + Σ(N + 2). 위 표의 쪽 수·표지 쪽은 **작품이 다 들어온 뒤**의 값이다(T3 시점 B3 = [dog] → 10쪽 등; 공식 계산이므로 자료를 더하면 저절로 맞다).
- 책 합계 590(B2~B6). 가격의 정본은 CONTENT §3.1(브리프 B5 150 → 200).
- `ColorHex`: 7권이 서로 다른 색, 보유/미보유는 Runtime이 밝기로 구별(CONTENT §3.3). T3은 임시 색을 넣고 T13(content-designer)이 CONTENT §6.5 팔레트에서 확정한다(A3-13).
- 책장 순서 = Order(B1 왼쪽). 책상 위 책 = `GameSnapshot.CurrentBookId`.

## D-311 작품 (`ModelDefinition`, `ModelCatalog.Models`) — CONTENT §1·§4.4

| 필드 | 값의 출처 | 비고 |
|---|---|---|
| `Order` | `ModelCatalog.Models` 안 위치 + 1 (계산) | 리터럴로 쓰지 않는다. 카탈로그 순서 = B1 → B6 책 순서, 책 안 순서, dragon 마지막 (R-012 동점) |
| `Id` | CONTENT §1 ID (`ModelIds` 상수) | 영문 소문자 고정 |
| `DisplayName` | CONTENT §1 "이름" | |
| `BookId` | CONTENT §1 "책" | dragon = `BOSS` |
| `BasePrice` | CONTENT §1 "기본가" | dragon 0 (팔지 않음). 바뀐 v2 값: tulip 12 → 36, cicada 26 → 52 |
| `Difficulty` | CONTENT §4.4 "책 난이도" ★ 수 | dragon: §4.4의 dragon 행 |
| `Techniques` | CONTENT §1 "접기 개요" | 표시용 |
| `CoverRotationDeg` | tulip·cicada 45, 그 밖 0 | T13이 표지 보기 좋게 조정 가능(판정 무관) |
| `Steps` / `StepTexts` | CONTENT §2 표 (D-312) | `StepTexts[i]` = "책 설명" 열 그대로 |
| `ActionCount` / `FoldCount` | Steps에서 계산 | CONTENT §1 "동작 (접기 + 접었다 펴기)"와 같아야 함 (시험) |

- 기준 상태·도해·판정 기준 윤곽은 하드코딩하지 않는다(v2 원칙). `ModelDefinition.ReferenceState`/`StateBeforeStep`은 Steps를 Core 엔진(`FoldPlanner.Apply`)에 적용해 한 번 계산한다(인스턴스 `Lazy`).

## D-312 기준 접기 순서 25개의 코드 표현 — CONTENT §2, `balance_check.py` (`REF`, `V3_NEW`)

**파일**: 책마다 `G/Core/Catalog/Books/` 아래 internal 정적 클래스 하나 — `Book1.cs` … `Book6.cs`, `BossBook.cs`(dragon). 공통 도우미는 `BookAuthoring.cs`(T3). 여덟 파일 모두 T3이 만든다(작품 없는 책은 빈 목록, `BookCatalog`는 이 파일들을 읽기만 함 — ARCHITECTURE §15.8 T3). 이후 작업은 자기 책 파일만 채운다. 공개 타입 없음(네임스페이스 `Origami.Core.Catalog.Books`).

```csharp
// G/Core/Catalog/Books/BookAuthoring.cs (internal, T3 — 이후 작업은 이 API를 바꾸지 않는다)
internal sealed class ModelDraft { Id, DisplayName, BasePrice, Difficulty, Techniques, CoverRotationDeg, FoldStep[] Steps, string[] Texts }
internal sealed class BookDraft  { Id, DisplayName, Price, Teaches, MarginBeatId, ColorHex, ModelDraft[] Models }
internal static class BookAuthoring
{
    internal static readonly double T = Math.Sqrt(2) - 1;      // Python TQ = S2 − 1 (같은 연산 순서 → 같은 비트)
    internal static readonly Vec2 C = new Vec2(-1, -1), A = new Vec2(-1, 1), B = new Vec2(1, -1), TR = new Vec2(1, 1), O = new Vec2(0, 0);
    internal static Vec2 V(double x, double y);
    internal static FoldStep F(Vec2 g, Vec2 d, bool mountain = false, int layers = 0);   // = FoldStep.Fold
    internal static FoldStep Cr(Vec2 g, Vec2 d, int layers = 0);                         // = FoldStep.Crease
    internal static FoldStep[] Tri { get; }     // Python _TRI  = [F(TR, C)]
    internal static FoldStep[] Half { get; }    // Python _HALF = [F(A, (−1,−1))]
    internal static FoldStep Diag { get; }      // Python _DIAG = Cr(A, B)
    internal static FoldStep[] Kite { get; }    // Python _KITE = [Cr(B, A), F(A, (T, T)), F(B, (T, T))]
    internal static FoldStep KiteHalf { get; }  // Python _KHALF = F((1, 2*T − 1), (2*T − 1, 1))
    internal static FoldStep[] Blintz { get; }  // Python _BLZ = [Cr(C, TR), Cr(B, A), F(C, O), F(B, O), F(TR, O), F(A, O)], O = (0, 0)
    internal static FoldStep[] Concat(params object[] parts);   // FoldStep / FoldStep[]를 이어 붙임
}
```

**수치 규칙** (CONTENT §0 C-5, §2 머리말 "C# 카탈로그는 같은 식을 쓰거나 Python 값과 1e-9 안에서 같아야 한다")

| 종류 | C# 표현 | 해당 |
|---|---|---|
| v2 5작품 | **v2 D-111 그대로**(k = 1 − √2·x₀ = 2·tan(π/8) 계산값, tulip·cicada 6자리 리터럴) | plane, house, dog, tulip, cicada |
| CONTENT §2에 숫자로 적힌 놓는 점(Python `_fl`의 `_r6` 6자리 반올림 값, 또는 손으로 정한 값) | **리터럴 그대로**(표의 숫자). C#에서 대칭점을 다시 계산하거나 반올림하지 않는다 | hat (0.2, 0.2), rabbit (−1.362353, 0.430588)…, star (±0.88, ±0.88), dragon 7·8단계 (∓0.1, ∓0.1) 등 |
| t가 든 점(연 기본형·용) | **식**: `T`, `2 * T - 1`, `1 - 2 * T`, `-T` (Python과 같은 연산 순서) | whale·icecream·tie·penguin·bird·dragon의 (t, t), 연 옆 꼭짓점 (1, 2t − 1)·(2t − 1, 1), dragon 4~6단계 |
| 자석 고정값(Python `_snapfix`) | **Python `repr` 17자리 리터럴**: cup 3단계 놓는 점 (−1.0, −0.17222500000000007), 4단계 (−0.17224236271461257, −0.16686360645793874). 주석에 출처 명령(`cd Games/Origami/Docs/design && python3 -I -c "import balance_check as bc; print(bc.REF['cup'])"`) | cup만 |

- 시험(작품 묶음 작업마다): ① 각 단계 `LineOnPaper`가 CONTENT §2 "선" ±1e-4, ② 각 단계 정확 입력의 `DropSnap.Snap` 종류 = "자석" 열이고 접는 선이 바뀌지 않음(±1e-5), ③ `ActionCount`·`FoldCount` = §1, ④ 기준 순서 그대로 `Ref(m)` = m ★3(일치도 1 ± 0.005), ⑤ 새 작품과 이미 있는 작품의 일치도 = §4.1 ±0.01·< 0.81(F-009 AC-02 시험 허용 오차 — §15.8 T7·T9와 같은 경계. 콘텐츠 목표 < 0.80은 GAME_RULES D15·`balance_check.py`가 지킨다), ⑥ cup 3·4단계 놓는 점 = 위 리터럴(Python 대조 1e-9), ⑦ 위 N겹 작품(sailboat·tulip·star·cicada)은 그 단계를 전체 겹으로 바꾸면 구겨진 종이(§4.2).
- `StepTexts`는 CONTENT §2 "책 설명" 그대로. T13이 다듬으면 CONTENT·`V3_TEXT`·C# 세 곳을 같이 고친다(`check_content_tables.py` OK).
- 정수 범위: 판매가 최대 곱 52 × 150 × 150 = 1,170,000(int 안), 포화 곱 117 × 100. (D-140의 v2 값 585,000 대체.)

## D-313 책 쪽 내용 (`BookPages.Get(책, 쪽, 보유 책)`) — R-010, CONTENT §3.2

- 쪽 **내용**은 상태가 아니라 순수 함수 결과다(v2와 같음, Runtime이 (책, 쪽, 읽을 수 있음)으로 캐시). 게임 상태는 책마다 **현재 쪽**(짝수)만 가진다(D-320).
- 0쪽 `BookContents` = (책 ID, 이름, Teaches, Price, Owned, Buyable, MarginBeatId, ColorHex, Entries[작품 ID·이름·책 안 표지 쪽·기준 상태 실루엣·표지 회전]). 잠긴 책 표지의 "다음 할당량"은 Book 데이터가 아니라 Runtime이 `GameSnapshot.NextQuota`로 그린다(C-392).
- 단계 쪽 도해 계산은 v2 C-160 그대로(직전 상태 = `StateBeforeStep(n)`, 선 = `LineOnPaper`, 자석·기준점 = `DropSnap.Snap`).

## D-314 인기 책 (`BookCatalog.PopularBookByDay`) — CONTENT §5, R-015

| 일차 | 1 | 2 | 3 | 4 | 5 | 6 | 7 | 8 | 9 | 10 | 11 | 12 | 13 |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| 인기 책 | B1 | B2 | B1 | B3 | B2 | B4 | B3 | B5 | B4 | B6 | B5 | B6 | (없음) |

- 판매가 표(CONTENT §5, 24 × 3 × 2 × 3칸)는 데이터가 아니라 `Pricing`·`NightRules` 공식의 결과다. T4가 표의 기본가 리터럴로 공식 전 칸을, T9가 `ModelCatalog` 기본가로 다시 전 칸을 시험한다.

## D-315 할당량 (`RunCalendar.Quotas`) — R-022, CONTENT §9.1

| Number | Night | Amount | 누적 |
|---|---|---|---|
| 1 | 3 | 30 | 30 |
| 2 | 6 | 100 | 130 |
| 3 | 9 | 260 | 390 |
| 4 | 12 | 610 | 1000 (= `RuleConstants.DebtTotal`) |

- 장: 1장 「빚」 1~3일, 2장 「귀와 꼬리」 4~6일, 3장 「지느러미와 날개」 7~9일, 4장 「머리」 10~12일, 5 = 마지막 밤 「마지막 주름」 13일(`RunCalendar.FinalChapter`). 장 이름 문자열은 `GameTexts.ChapterName`(C-370).

## D-320 런 상태 v3 (`OrigamiGame` 내부, `GameSnapshot`으로만 노출) — R-002, R-020, R-023

**`RunData`(internal) — 장 스냅숏에 그대로 복사되는 것** (R-023 "스냅숏에 드는 것" + HasSat)

| 개념 | 스냅숏 필드 (C-351) | 타입 | `NewRun` 값 (R-002) |
|---|---|---|---|
| 일차 | `Day` | int 1..13 | 1 |
| 돈 | `Money` | int ≥ 0 | 20 |
| 오늘 남은 종이 | `SheetsLeft` | int 0..6 (13일 0) | 6 |
| 보유 책 | `OwnedBookIds` | Order 순 목록 | [B1] |
| 현재 책 | `CurrentBookId` | 책 ID (BOSS 가능) | B1 |
| 책별 현재 쪽 | `BookPage` / `PageOf(b)` | 책 7권 × 짝수 int | 모두 0 |
| 첫 종이 무료 남음 | `FreeSheetAvailable` | bool | true |
| 튜토리얼 끝 | `TutorialFinished` | bool | false |
| 앉은 적 있음 | `HasSat` | bool | false |
| 완성 수 | `Completions` | `CompletionCounts` (작품 × ★1~★3) | Empty |
| 판매 수 | `Sales` | `SalesCounts` | Empty |
| 실패 수 | `FailureCount` | int (1~12일 구겨짐 + 버림) | 0 |
| 총 판매액 / 종이값 / 책값 / 기름값 | `TotalSales` / `TotalPaperCost` / `TotalBookCost` / `TotalOilCost` | int | 0 |
| 낸 할당량 수 / 합계 | `QuotasPaidCount` / `QuotasPaidTotal` | int 0..4 / 0..1000 | 0 / 0 |
| 이야기 기록 | `StoryLog` | 장면 ID 목록 (발동 순서) | [S1, S2] |
| 등불 기름 | `LampOil` | bool | false |

**장면 상태 — 스냅숏 밖** (스냅숏 시점의 값은 늘 오른쪽 열이므로 되돌릴 때 이 값으로 둔다)

| 개념 | 필드 | 스냅숏 시점 / `RestoreChapter` 뒤 |
|---|---|---|
| 모드 | `Mode` | Walking |
| 책 펼침 | `BookOpen` | false |
| 테이블 위 종이 | `Sheet` (+ 내부 `FoldSession`·튜토리얼 종이·가이드 끔·단계 점수) | null |
| 오늘 진열 | `Display` | 빈 목록 |
| 보스 | `Boss` | null (보스 시작 안 함) |
| 종료 | `EndReason` / `EndingId` / `Epilogue` | None / null / false |

**다시 하기 — 스냅숏 밖, `RestoreChapter`가 되돌리지 않음**: 마지막 스냅숏(`RunData` 복제본 1개), 그 장 번호(`RetryChapter` 1..5), 다시 하기 횟수(`RetryCount`). `NewRun`은 셋 다 초기화(스냅숏 = 새 1장, 횟수 0).

- 파생 값(저장하지 않음): `Chapter` = `ChapterOf(Day)`, `PopularBookId` = `PopularBookId(Day)`, `NextQuota` = `NextQuota(Day)`, `OwnedModelIds` = `ModelIdsOf(OwnedBookIds)`, `BookVisible`, `BossPageAvailable`, `CanRestore`, `IsEnded`.
- 불변식: `Money = 20 + TotalSales − TotalPaperCost − TotalBookCost − TotalOilCost − QuotasPaidTotal`(R-020), `Money ≥ 0`, 모든 현재 쪽 짝수, 종료 ⇔ 엔딩 ⇔ 모드 Ended.
- `RunData.Clone()`은 목록·배열을 깊게 복사한다(`CompletionCounts`·`SalesCounts`·`PaperState`는 불변이라 참조 공유 가능). 시험: 스냅숏 필드를 모두 건드리는 런(책 2권 사기·두 책의 쪽 넘기기·튜토리얼 끝·완성·판매·실패·종이값·할당량·S4)을 4일 아침까지 진행 → (판매 없이) 6일 밤 할당량 실패(QuotaFailed, F-012 AC-04와 같은 꼴) → `RestoreChapter` 값 = 같은 명령 열을 새 게임에 4일 아침까지 다시 적용한 값(다시 하기 횟수 제외, `GameSnapshot` 공개 프로퍼티 전부). 덮어쓰기 확인(R-023 "9일 밤 할당량 실패 → 7일 아침"): 같은 런을 6일 할당량을 내고 7일 아침까지 진행 → 9일 밤 할당량 실패 → `RestoreChapter` 값 = 7일 아침까지 다시 적용한 값(7일 스냅숏이 4일 스냅숏을 대체했으므로 4일이 아님).

## D-321 진열 작품 v3 (`DisplayedPiece`)

- (ModelId, BookId, Grade ★1~★3, Score, Percent, Shape = 완성 순간의 `PaperState`, CopyIndex k, Popular, Price). k·Popular·Price는 진열 순간 `NightRules.Price(진열 + 이 작품, 오늘 인기 책)`의 마지막 값으로 정하고 바뀌지 않는다(A3-7, R-015 "놓은 뒤 바뀌지 않음"). 판매대 칸 = 진열 순서(최대 6).

## D-322 정산 v3 (`SettlementResult`, `SaleLine`, `QuotaOutcome`)

- 줄 = (ModelId, BookId, Grade, Popular, CopyIndex, Price) × 진열 순. `Total`, `Quota`(None / Paid(번호·밤·금액) / Failed(+ Shortfall)), `MoneyAfter`(할당량 뒤), `EndReason`(None / QuotaFailed / Bankrupt), `NextDay`, `NextPopularBookId`.
- 예(F-011 AC-07): 1일 [house ★2, house ★3, house ★1] → 줄 3개 k = 1·2·3, 가격 12·10·2, 합계 24, 할당량 None, 정산 후 40. F-001 AC-08 3일 밤 → 줄 0개, 0, Paid(1, 3, 30), 12, NextDay 4.

## D-325 기록과 결과 화면 (R-020 v3, F-012 AC-08)

| 기록 | 필드 | 종료 전에 끝난 런(보스 전)의 값 |
|---|---|---|
| 최종 돈 | `Money` | |
| 작품별·등급별 완성 수 | `Completions` | |
| 작품별 판매 수 | `Sales` | |
| 실패 수 | `FailureCount` | |
| 총 판매액·종이값·책값·기름값 | `TotalSales`·`TotalPaperCost`·`TotalBookCost`·`TotalOilCost` | |
| 보유 책 | `OwnedBookIds` | |
| 낸 할당량 수·합계 | `QuotasPaidCount`·`QuotasPaidTotal` | |
| 다시 하기 횟수 | `RetryCount` | |
| 보스 기록 | `Boss.SheetsUsed`·`LampsLost`·`Hits`·`DragonGrade` | `Boss` null → "없음" |

- 예(F-012 AC-08): F-001 AC-05 런(Bankrupt) = 최종 돈 0, 실패 11, 판매액 0, 종이값 20, 낸 할당량 0, 다시 하기 0, 용 등급 없음.

## D-335 엔딩 (`Endings.EndingCatalog`) — R-018 v3, CONTENT §8

| Priority | Id | DisplayName | Retry | 조건 (코드 `EndingRules`) |
|---|---|---|---|---|
| 1 | `BAD-1` | 빚 | Chapter | QuotaFailed ∨ Bankrupt |
| 2 | `BAD-2` | 접힌 밤 | LastNight | BossLost |
| 3 | `TRUE` | 날아오른 용 | None | BossWon ∧ 용 ★3 ∧ 보유 책 6 |
| 4 | `GOOD` | 새벽 | None | BossWon |

- `Text` = GAME_RULES R-018 표의 문구(= CONTENT §8) 그대로, 덧붙는 줄 `EpilogueText` = 「공방의 등불은 그 뒤로도 꺼지지 않았다.」(GOOD·TRUE ∧ 돈 ≥ 300). 문구의 따옴표 「」는 GAME_RULES 표기이며 코드 문자열에는 넣지 않는다(본문만). 엔딩 문구 4개 + 덧붙는 줄 = 188자(R-024 글 분량).

## D-340 이야기 장면 (`Story.StoryCatalog.Beats`) — R-024

| Order | Id | Trigger (TriggerNumber / TriggerBookId) | Kind | Rereadable | Text |
|---|---|---|---|---|---|
| 1 | S1 | DayMorning (1) | Overlay | 예 | R-024 S1 문구 |
| 2 | S2 | DayMorning (1) | Prop | 아니오 | "" |
| 3 | S3 | QuotaPaid (1) | Overlay | 예 | R-024 S3 |
| 4 | S4 | BookFirstOpen ("B3") | Margin | 아니오 | R-024 S4 |
| 5 | S5 | QuotaPaid (2) | Overlay | 예 | R-024 S5 |
| 6 | S6 | DayMorning (8) | Prop | 아니오 | "" |
| 7 | S7 | QuotaPaid (3) | Overlay | 예 | R-024 S7 |
| 8 | S8 | QuotaPaid (4) | Overlay | 예 | R-024 S8 |
| 9 | S9 | BossIntro | Overlay | 아니오 | R-024 S9 |
| 10 | S10 | BossPhase2 | Overlay | 아니오 | R-024 S10 |
| 11 | S11 | BossWin | Overlay | 아니오 | R-024 S11 |

- 문구는 GAME_RULES R-024 표의 「」 안 본문 그대로(낫표 제외). 문구 있는 9개 합 339자(F-015 AC-01 시험 — 낫표를 빼고 `string.Length`로 셈: S1 80 · S3 20 · S4 45 · S5 26 · S7 21 · S8 42 · S9 72 · S10 23 · S11 10, ORIGAMI-042가 GAME_RULES 표에서 잰 값).
- 발동 기록은 `RunData.StoryLog`(스냅숏 안) — 되돌린 뒤 같은 조건이 다시 일어나면 다시 발동한다(R-024). 발동 지점은 C-350(NewRun, 정산의 할당량·새 아침, Interact(bookshelf)·OpenBook의 B3, StartBoss, 보스 Finish).
- 덮개 대기열·편지 다시 보기는 `ScreenFlow` 상태(스냅숏 밖, A3-5).

## D-350 보스 상태 (`Boss.BossState`) — R-025, R-026, CONTENT §9.4

| 필드 | 시작값 (`BossRules.Start`) | 바뀌는 때 |
|---|---|---|
| `Phase` | Demands | Hp가 0이 된 `Finish` → Dragon |
| `Hp` | 12 (`RuleConstants.BossHp`) | 맞힘마다 −★(0에서 멈춤) |
| `Lamps` | 3 | 틀림마다 −1 (꺼지는 순서: 벽난로 → 판매대 등불 → 침대 촛불, Runtime) |
| `SheetsLeft` / `SheetsTotal` | 9 / 9 (기름 있으면 11 / 11) | `TakeSheet` −1 |
| `Demands` | `DemandList(판매 수)` 4개 | 바뀌지 않음 |
| `DemandIndex` / `CurrentDemandId` | 0 / Demands[0] | 맞힘마다 다음(순환) / Dragon이면 null |
| `Hits` / `SheetsUsed` / `LampsLost` | 0 | 맞힘 / 종이 / 틀림 |
| `DragonGrade` | None | 승리 때 ★2·★3 |
| `Won` / `Lost` | false | 용 ★2 이상 / 등불 0 ∨ (종이 0 ∧ 테이블 빔) |

- 보스 상태는 스냅숏 밖이다(보스 전야 스냅숏은 보스 전). `BAD-2 → RestoreChapter` = 13일 아침, 보스 null, 기름 없음(F-016 AC-10).

## D-360 시험 시작 상태 (`RunSetup` → `new OrigamiGame(setup)`) — FEATURE "공통 표기", A3-8

입력 (d, M, 책, 판매 수) → d일 아침 걷기 상태:

| 필드 | 값 |
|---|---|
| 일차 / 돈 / 보유 책 / 판매 수 | d / M / 책(Order 순) / 판매 수 (없으면 Empty) |
| 오늘 남은 종이 | d == 13 ? 0 : 6 |
| 낸 할당량 | `RunCalendar.PaidBefore(d)`: 수 = 개수, 합계 = 금액 합 |
| 총 책값 | Σ 보유 책 값 |
| 총 판매액 / 총 종이값 | x = M − 20 + 총 책값 + 낸 할당량 합계; x ≥ 0이면 (x, 0), 아니면 (0, −x) — 돈 불변식이 서게 |
| 총 기름값·실패 수·완성 수 | 0 / 0 / Empty |
| 이야기 기록 | [S1, S2] + 낸 할당량 번호의 영수증(S3·S5·S7·S8 순) + (d ≥ 8이면 S6), **표 순서**(S4 없음) |
| 그 밖 | `NewRun` 값 (첫 종이 무료 남음, 튜토리얼 끝 아님, 앉은 적 없음, 현재 책 B1·쪽 0, 기름 없음) |
| 마지막 스냅숏 | 이 상태, 장 = `ChapterOf(d)` (13 → 5), 다시 하기 0 |

- 예: `Day(12, 610, {B1})` → 낸 할당량 3번·390, 총 판매액 = 610 − 20 + 0 + 390 = 980, 이야기 [S1, S2, S3, S5, S6, S7]. `Day(2, 0, {B1})` → 총 판매액 0, 총 종이값 20(시험 시작 상태일 뿐 — 실제 1일에는 첫 장 무료라 종이값이 최대 10이므로 놀이로는 닿지 않는다. 돈 불변식 0 = 20 + 판매 0 − 종이 20 − 책 0 − 할당량 0은 성립). `Eve(150, {B1}, {plane 10, house 3})` → 13일, 남은 종이 0, 낸 할당량 4번·1000, 이야기 [S1, S2, S3, S5, S6, S7, S8].

## D-370 저장 (v3: 없음)

- D18: 디스크 저장·불러오기는 v3 범위 밖(자르기 목록의 자동 저장). 장 다시 하기는 D-320의 메모리 스냅숏만. 나중에 저장을 넣으면 D-170 방침(JSON DTO, 종이 = 동작 목록)에 `RunData` 필드(D-320 표)와 마지막 스냅숏·다시 하기 횟수를 더한다(architect 작업).
