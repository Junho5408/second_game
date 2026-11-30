# Origami 인터페이스 계약 (v3 — v2 계약 위에 C-3xx를 더함)

> **v3 개정: ORIGAMI-042.** v3 신설·교체 계약은 아래 **「v3 계약 (C-3xx)」** 절이다. v2 계약 중 C-120(카탈로그)·C-130(경제)·C-150/C-151(게임)·C-160(책 쪽)·C-170(문구)·C-171(화면 흐름)·C-180(방)은 C-320·C-330·C-350/C-351·C-321·C-370·C-371·C-380이 **T5부터 대체**한다(그 전까지 v2 코드가 그대로 돌고, T3·T4는 C-3xx의 새 표면만 더한다 — ARCHITECTURE A3-2). C-101~C-110(접기·판정)·C-140(튜토리얼)·C-190~C-198(Runtime)은 v3에서도 유효하며, Runtime 보완은 C-392~C-399. 이전 순서·shim은 ARCHITECTURE §15.5·§15.6.
>
> **ORIGAMI-056 동기화(v3 T11 이후)**: §15.6의 Runtime 호환 shim은 T11(ORIGAMI-052)에서 **모두 삭제**되었다(`grep -rn Obsolete G/Core` 0). 아래 계약에서 `[shim T5→T11]` 줄은 지우고 "삭제됨(기록)" 주석으로만 남겼다. C-1xx 중 위에서 "대체"된 절(C-120 등)은 v2 기록이며 현재 공개 표면이 아니다.

> 담당: architect · 기준 태스크: ORIGAMI-008. v1 계약 C-001~C-031(ORIGAMI-002)은 **폐기**되었다(v1 코드는 ORIGAMI-014에서 삭제, ARCHITECTURE §10).
> v2 계약 번호는 C-1xx다. public 시그니처는 고정이다. 구현자는 private/internal 멤버를 자유롭게 추가할 수 있지만
> public 표면을 바꾸거나 늘리려면 계약 변경 요청(Orchestrator → architect)이 필요하다. 각 구현 작업은 자기 계약의 public 표면을
> 리플렉션 테스트(`<모듈>SurfaceTests`)로 고정한다(v1 `SurfaceContractTests`와 같은 방식).
> 시그니처의 `IReadOnlyList<T>`는 읽기 전용 복사본(`ReadOnlyCollection<T>`)이다. "null 가능"이라고 쓰지 않은 참조 반환값은 null이 아니다.

## 계약 목록

| ID | 이름 | 위치 (`Unity/Assets/Game/…`) | 구현 작업 |
|---|---|---|---|
| C-101 | `Vec2` | `Core/Geometry/` | 009 |
| C-102 | `Facet`, `CreaseSegment`, `PaperState` | `Core/Folding/` | 009 |
| C-103 | `FoldLine`, `FoldError`, `FoldPlan`, `FoldPlanner`, `FoldStep`, `FoldStepKind` | `Core/Folding/` | 009 |
| C-104 | `FoldSession` | `Core/Folding/` | 009 |
| C-105 | `LineOnPaper` (도해·가이드 선) | `Core/Folding/` | 009 |
| C-106 | `DropSnap`, `SnapResult`, `SnapKind`, `MarkPiece` (R-021) | `Core/Folding/` | 009 |
| C-107 | `FoldGesture` (잡기·겹 수·놓기) | `Core/Folding/` | 009 |
| C-108 | `FoldTexts` (접기 관련 한국어 문구) | `Core/Folding/` | 009 |
| C-110 | `Outline`, `D4`, `Similarity`, `RecognitionCatalog`, `Recognizer`, `RecognitionResult`, `Grade`, `Grading` | `Core/Recognition/` | 009 |
| C-120 | `ModelIds`, `ModelDefinition`, `ModelCatalog`, `EndingIds`, `EndingDefinition`, `EndingCatalog`, `InteractTargets`, `BookLayout`, `BookPageKind` | `Core/Catalog/` | 009 |
| C-130 | `RuleConstants`, `Pricing`, `CompletionCounts`, `RunEndReason`, `EndingRules` | `Core/Economy/` | 010 |
| C-140 | `GuideStep`, `PlaneGuide`, `StepScore`, `StepScoring` | `Core/Tutorial/` | 010 |
| C-150 | `OrigamiGame` 명령과 거부 순서 | `Core/Game/` | 010 |
| C-151 | `WorkshopMode`, `RejectReason`, `CommandResult`, `SaleLine`, `SettlementResult`, `DisplayedPiece`, `SheetSnapshot`, `GameSnapshot` | `Core/Game/` | 010 |
| C-160 | `BookPages`, `BookPage`, `StepDiagram`, `CoverInfo`, `ContentsEntry` | `Core/Book/` | 011 |
| C-170 | `GameTexts`, `HudData` | `Core/Texts/` | 011 |
| C-171 | `ScreenFlow`, `GameKeys`, `Overlay`, `FlowMessage`, `MessageKind`, `SheetChange`, `SheetChangeKind` | `Core/Screens/` | 011 |
| C-180 | `RoomLayout`, `Box`, `FurnitureSpec`, `RoomMotion`, `Interaction` | `Core/Room/` | 014 |
| C-190 | `Materials`, `MaterialTemplate`, `MeshFactory`, `RoomKit`, `Flicker`, `NightSky`, `NightLights`, `PostVolume` (+ Editor `TemplateMaterials`) | `Scripts/Systems/`, `Editor/` | 012 (템플릿·월드 UV: 023 계약, 025/028 구현) |
| C-191 | `PointerFrame`, `IFoldTableHost`, `FoldTableGuide`, `FoldTableChangeKind`, `FoldTable`, `PaperMeshBuilder` | `Scripts/Folding/` | 012 → 028(종이 재질) → 029(`PaperToWorld`·종이 경계. `ScreenPosition`·애니메이션 끝 일련번호는 만들지 않음) |
| C-192 | `IBookHost`, `BookPanel`, `DiagramRaster` | `Scripts/Book/` | 013 |
| C-193 | `InputFrame`, `InputReader`, `CursorPolicy`, `OrigamiApp`, `FoldHostAdapter`, `CameraRig`, `WorkshopView` (1인칭, `CharacterView` 삭제) | `Scripts/Gameplay/` | 014 → 025 → 027·028 → 029(`Workshop.WorldProps`)·031(`Sound`) |
| C-194 | `OrigamiGui` (HUD = 동전 + 돈, 가운데 점, 스킨, 화면 크기 맞춤 `GuiLayout`) | `Scripts/UI/` | 014 → 027·029 → 034 |
| C-195 | `WorldProps`, `CalendarView`, `PaperStackView`, `DeskBookView`, `PriceTagsView`, `BoardView`, `PropPlacement`, `PropSlide` (월드 소품) | `Scripts/World/` | 029 (가격표 색 034) |
| C-196 | 아트 에셋 파이프라인 (가져온 결과의 약속, Editor `ArtImportRules`) — 옛 C-195 | `Editor/`, `Art/` | 017 → 023 |
| C-197 | `SoundIds`, `SoundRequest`, `SoundBoard` (효과음) | `Scripts/Audio/`, `Audio/` | 031 (파일 030, 가져오기 규칙 033) |
| C-198 | `ShotPoses`, `ShotTour` (CI 스크린숏) | `Scripts/Systems/` | 022 (포즈 표: 025·027·028) |
| **C-320** | v3 카탈로그: `BookIds`, `BookDefinition`, `BookCatalog`, `ModelDefinition` v3, `ModelCatalog` v3, `ModelIds` 25, `BookPageKind` + `Note`, `InteractTargets.Door` | `Core/Catalog/` (+ 내부 `Core/Catalog/Books/`) | T3 → T5 → T6·T7~T9 |
| **C-321** | v3 책 쪽: `BookPages.Get(bookId, page, ownedBookIds)`, `BookPage` v3, `BookContents`, `ContentsEntry` v3 | `Core/Book/` | T3 → T5 → T11 |
| **C-330** | v3 경제: `RuleConstants` v3, `Pricing` + 포화, `RunEndReason` v3, `CompletionCounts` v3, `SalesCounts` | `Core/Economy/` | T4 → T5 |
| **C-331** | 진행: `RunCalendar`, `QuotaInfo`, `NightRules`, `SaleItem`, `PricedSale`, `QuotaStatus`, `QuotaOutcome`, `NightOutcome` | `Core/Run/` | T4 |
| **C-335** | 엔딩: `EndingIds`, `RetryKind`, `EndingDefinition`, `EndingCatalog`, `EndingResult`, `EndingRules` | `Core/Endings/` | T4 |
| **C-340** | 이야기: `StoryBeatIds`, `StoryTriggerKind`, `StoryBeatKind`, `StoryBeat`, `StoryCatalog` | `Core/Story/` | T4 |
| **C-350** | `OrigamiGame` v3 명령·거부 순서 (R-002~R-026) | `Core/Game/` | T5 → T6 |
| **C-351** | v3 결과·스냅숏 타입 (`GameSnapshot`, `CommandResult`, `SettlementResult`, `SaleLine`, `DisplayedPiece`, `WorkshopMode` + `Boss`, `RejectReason` v3) | `Core/Game/` | T5 → T6 |
| **C-355** | 보스: `BossPhase`, `BossState`, `BossTurnKind`, `BossTurn`, `BossRules` | `Core/Boss/` | T6 |
| **C-360** | `RunSetup` (시험 시작 상태 `Day`/`Eve`) | `Core/Game/` | T5 |
| **C-370** | `GameTexts` v3, `HudData` v3 | `Core/Texts/` | T5 → T6 |
| **C-371** | `ScreenFlow` v3 (이야기·편지 덮개, 다시 하기, 보스 키), `Overlay` v3 | `Core/Screens/` | T5 → T6 → T11 |
| **C-380** | 방 v3: 문 지점, `Interaction.Nearest(pos, day)` | `Core/Room/` | T5 |
| **C-392** | Runtime 책 화면 v3 (`IBookHost` v3, `BookPanel` 책등 줄·잠긴 책) | `Scripts/Book/` | T10 |
| **C-393** | Runtime 공방 통합 v3 (문·13일 테이블·보스 모드·다시 하기 뒤 위치) | `Scripts/Gameplay/` | T10 → T11 → T12 |
| **C-394** | `OrigamiGui` v3 (이야기 카드·편지 목록·정산 할당량 줄·결과 버튼·기름 버튼·보스 HUD) | `Scripts/UI/` | T10 → T11 → T12 |
| **C-395** | 월드 소품 v3 (달력 13칸·칠판 인기 책·가격표 포화·책등 6·이야기 소품) | `Scripts/World/` | T10 → T11 |
| **C-397** | 효과음 v3 (`coin` 사건 추가, `hit`, `lamp_out`, 이야기 덮개 `paper_unfold`) | `Scripts/Audio/`, `Audio/` | T10 → T11 → T12 (파일 T13) |
| **C-399** | 보스 연출 (`BossView`: 창 그림자·HP 조각·용의 몸·새벽빛) + `NightLights` 등불 API | `Scripts/Boss/`, `Scripts/Systems/` | T12 |

**공통(Core)**: C# 9 / netstandard2.1, `UnityEngine` 비참조, 시계·난수·정적 가변 상태 금지(R-001). 좌표는 `double`. 돈·가격·개수는 `int`.
**예외 정책**: 플레이어 명령(`OrigamiGame`, `ScreenFlow`의 명령 메서드)은 규칙 위반으로 예외를 던지지 않는다(R-019, 거부 반환).
접기 엔진의 무효 접기도 예외가 아니라 `FoldPlan.Valid == false` + `FoldError`다. 순수 함수의 **잘못된 인자**(null, 범위 밖)는 아래에 적은 `ArgumentException` 계열을 던진다.
**참조 구현 동등성**: C-102~C-107은 `Docs/design/balance_check.py`의 같은 이름 함수(`_split`, `plan`, `fold`, `crease`, `flip`, `_hinged`, `_overlap_len`, `_overlap_area`, `mark_pieces`, `visible`, `landmarks`, `snap`, `line_on_paper`)를
**같은 순서·같은 상수·같은 비교 연산자**로 옮긴다. 아래 알고리즘 설명과 Python이 다르면 Python이 정본이다(리뷰가 대조한다).

---

## C-101 `Vec2` (`Origami.Core.Geometry`)

Fold3DSpike `Vec2`를 그대로 복사하고 네임스페이스만 바꾼다.

```csharp
public readonly struct Vec2 : IEquatable<Vec2>
{
    public readonly double X; public readonly double Y;
    public Vec2(double x, double y);
    // + - (단항 -) * (스칼라 양쪽), Length, LengthSq, Normalized((0,0) 유지), Perp (-y, x)
    public static double Dot(Vec2 a, Vec2 b); public static double Cross(Vec2 a, Vec2 b);
    public static double Distance(Vec2 a, Vec2 b); public static Vec2 Lerp(Vec2 a, Vec2 b, double t);
    public static Vec2 ClosestOnSegment(Vec2 p, Vec2 a, Vec2 b);
    // Equals = 비트 단위 X==X && Y==Y, GetHashCode, ToString = InvariantCulture "(x, y)" 소수 3자리
}
```

---

## C-102 종이 상태 (`Origami.Core.Folding`) — 데이터 의미는 DATA_STRUCTURE D-101~D-103

```csharp
public sealed class Facet
{
    public Facet(IEnumerable<Vec2> world, IEnumerable<Vec2> paper, int layer, bool frontUp);
    //   목록을 복사한다. null → ArgumentNullException, 개수 < 3 또는 world/paper 개수 다름 → ArgumentException.
    //   방향은 검사하지 않는다(엔진 출력은 항상 world 반시계, 테스트가 만드는 날것의 상태는 아무 방향 허용 — 판정은 방향 무관).
    public IReadOnlyList<Vec2> World { get; }   // 테이블 위 위치(종이 좌표 단위)
    public IReadOnlyList<Vec2> Paper { get; }   // 같은 인덱스의 펼친 종이 위 점
    public int Layer { get; }                   // 전체 쌓임 순서, 0 = 맨 아래
    public bool FrontUp { get; }                // 색 면(앞면)이 위. 처음 종이는 false(흰 면 위)
    public double SignedArea();                 // world 다각형 부호 넓이(반시계 +)
    public double Area { get; }                 // |SignedArea|
    public bool Contains(Vec2 p, double eps = 1e-6);         // Python Facet.contains: 모든 변에서 Cross(b−a, p−a) ≥ −eps (world 반시계 가정)
    public bool StrictlyContains(Vec2 p, double eps = 1e-6); // Python Facet.strictly: Cross(b−a, p−a)/|b−a| > eps (모든 변)
    public Vec2 PaperToWorld(Vec2 paperPoint);  // Python to_world: 처음 세 꼭짓점의 아핀 사상
}

public readonly struct CreaseSegment : IEquatable<CreaseSegment>
{
    public CreaseSegment(Vec2 a, Vec2 b);
    public Vec2 A { get; } public Vec2 B { get; }   // 원래(펼친) 종이 좌표
    public double Length { get; }
}

public sealed class PaperState
{
    public static PaperState Initial { get; }    // 조각 1개 [−1,1]², world = paper = (−1,−1),(1,−1),(1,1),(−1,1), Layer 0, FrontUp false, 자국 0. 같은 불변 인스턴스
    public PaperState(IEnumerable<Facet> facets, IEnumerable<CreaseSegment> creases);
    //   목록 복사. facets null → ArgumentNullException, 조각 0개 → ArgumentException. creases null = 자국 없음.
    public IReadOnlyList<Facet> Facets { get; }
    public IReadOnlyList<CreaseSegment> Creases { get; }
    public int MaxLayer();                       // 조각 Layer 최댓값
    public double TotalArea();                   // Σ |조각 넓이| (접어도 4.0)
    public int StackCountAt(Vec2 p);             // Contains(p, 1e-6)인 조각 수 = 그 점의 겹 수 M
    public int TopFacetAt(Vec2 p);               // Contains(p, 1e-6)인 조각 중 Layer 최대의 인덱스, 없으면 −1
    public bool TrySnapGrab(Vec2 p, double cornerRadius, double edgeRadius, out Vec2 grab, out bool isCorner);
    //   시험판과 같음: 꼭짓점 ≤ cornerRadius 중 가장 가까운 것(같은 거리면 나중 것) → 변 위 최근접점 ≤ edgeRadius → 종이 위면 p → 실패 false
    public double FlipAxisX();                   // 모든 world 꼭짓점 x의 (최소+최대)/2
}
```

- 불변: 생성 뒤 바뀌지 않는다. 모든 엔진 연산은 새 `PaperState`를 만든다. 그래서 스냅샷·미리보기·되돌리기 기록이 상태를 공유해도 안전하고, Runtime은 **참조가 바뀌었을 때만** 메시를 다시 만든다.

---

## C-103 접기 엔진 (`Origami.Core.Folding`) — R-007

```csharp
public readonly struct FoldLine
{
    public FoldLine(Vec2 point, Vec2 normal);           // normal은 정규화해 저장
    public Vec2 Point { get; } public Vec2 Normal { get; }   // Normal: 움직이는 쪽(잡은 점 쪽, 음수) → 남는 쪽(양수)
    public Vec2 Direction { get; }                      // Normal.Perp
    public double Side(Vec2 p);                         // Dot(p − Point, Normal), |값| < 1e-9 이면 0 (Python Line.side)
    public double RawSide(Vec2 p);                      // 0 보정 없는 값 (자석 L 거리용, Python abs(_dot(q − pt, n)))
    public Vec2 Reflect(Vec2 p);                        // p − 2·RawSide(p)·Normal
    public double Distance(Vec2 p);                     // |RawSide(p)|
    public static FoldLine FromGrabDrop(Vec2 grab, Vec2 drop);   // Point = (g+d)/2, Normal = (d−g) 정규화
}

public enum FoldStepKind { Fold = 1, Crease = 2, Flip = 3 }

public sealed class FoldStep     // 기준 순서·되돌리기 기록·저장용 동작 하나 (불변)
{
    public static FoldStep Fold(Vec2 grab, Vec2 drop, bool mountain = false, int layers = 0);
    public static FoldStep Crease(Vec2 grab, Vec2 drop, int layers = 0);
    public static FoldStep Flip();
    public FoldStepKind Kind { get; } public Vec2 Grab { get; } public Vec2 Drop { get; }
    public bool Mountain { get; } public int Layers { get; }     // Flip은 Grab/Drop (0,0), false, 0
}

public enum FoldError
{
    None = 0,
    DragTooShort,       // "조금 더 끌어 주세요"        (거리 < MinDrag)
    NothingGrabbed,     // "잡은 곳에 종이가 없어요"     (layers ≥ 1인데 grab을 포함하는 조각 없음)
    NothingToFold,      // "접히는 부분이 없어요"        (움직이는 집합 비어 있음)
    LineOutsidePaper,   // "접는 선이 종이 밖이에요"     (남는 조각 없음)
    InvalidLayers,      // layers < 0 (UI는 만들지 않음, 문구 "")
}

public sealed class FoldPlan     // 불변 결과. Valid == false면 Error만 의미 있고 목록은 비어 있으며 Result는 null
{
    public bool Valid { get; } public FoldError Error { get; }
    public bool IsCrease { get; } public Vec2 Grab { get; } public Vec2 Drop { get; }
    public bool Mountain { get; } public int Layers { get; }
    public FoldLine Line { get; }
    public bool Partial { get; }                        // 움직인 조각 수 < 잡은 쪽 조각 수 (Python partial)
    public IReadOnlyList<Facet> Moving { get; }         // 움직이는 부분, 접기 전 위치·겹 (애니메이션 시작)
    public IReadOnlyList<Facet> Static { get; }         // 남는 부분, 접기 전 겹
    public IReadOnlyList<Facet> Moved { get; }          // 접은 뒤의 움직인 부분 (Result 안의 같은 객체). 접었다 펴기는 비어 있음
    public IReadOnlyList<CreaseSegment> NewCreases { get; }   // 접었다 펴기가 남긴 자국(접기는 비어 있음)
    public PaperState Result { get; }
}

public static class FoldPlanner
{
    public const double MinDrag = 0.03;      // GAME_RULES MIN_DRAG
    public const double HingeMin = 0.02;     // GAME_RULES HINGE_MIN
    public const double SideEps = 1e-9;      // Python EPS
    public const double MinArea = 1e-7;      // Python MIN_AREA
    public const double ContainsEps = 1e-6;

    public static FoldPlan PlanFold(PaperState state, Vec2 grab, Vec2 drop, bool mountain, int layers);
    public static FoldPlan PlanCrease(PaperState state, Vec2 grab, Vec2 drop, int layers);
    public static PaperState Flip(PaperState state);
    public static PaperState Apply(PaperState state, FoldStep step);
    //   step 하나를 적용. 무효 접기 → InvalidOperationException(FoldError를 메시지에). 기준 순서 계산용(카탈로그·책·테스트).
    public static PaperState ApplyAll(IEnumerable<FoldStep> steps, PaperState start = null);   // start null = Initial
    // state/steps null → ArgumentNullException (모든 메서드)
}
```

### 움직이는 집합 정하기 (Python `plan`) — `PlanFold`/`PlanCrease` 공통

0. `layers < 0` → `InvalidLayers`.
1. `Distance(grab, drop) < MinDrag` → `DragTooShort`.
2. `L = FoldLine.FromGrabDrop(grab, drop)`.
3. **분할** (각 조각 i, 인덱스 순, Python `_split`): 꼭짓점마다 `s = L.Side(w)`.
   - 음수가 하나도 없으면 → (움직임 없음, 남음 = **원래 조각 그대로**). 양수가 하나도 없으면 → (움직임 = 원래 조각, 남음 없음). (모든 s = 0이면 앞의 경우 = 남음.)
   - 그 밖: 꼭짓점을 돌며 `s ≤ 0`이면 움직이는 쪽에, `s ≥ 0`이면 남는 쪽에 넣고, 부호가 **엄격히** 바뀌는 변(`s_i < 0 < s_j` 또는 `s_i > 0 > s_j`)에서 `t = s_i / (s_i − s_j)`로 world·paper를 같이 보간한 점을 양쪽에 넣는다.
     한 쪽 부분이 꼭짓점 3개 미만이거나 |넓이| ≤ `MinArea`이면 그 쪽은 없음으로 보고 **원래 조각 전체**를 다른 쪽으로 보낸다(시험판 C#과 다름 — Python이 정본). 두 부분 모두 원래 조각의 Layer·FrontUp.
4. `grabSide` = 움직이는 부분이 있는 조각 인덱스(오름차순). 움직이는 집합 `mv = grabSide`.
5. `layers ≥ 1`이면(**위 N겹**): `stack` = `Contains(grab, 1e-6)`인 조각을 Layer 내림차순으로(같은 Layer는 인덱스 오름차순).
   `stack`이 비면 → `NothingGrabbed`. `layers < stack.Count`이면 `mv` = stack의 앞 `layers`개 중 움직이는 부분이 있는 것, 그다음 **닫힘**:
   더 늘지 않을 때까지 `grabSide`의 각 j(오름차순, mv에 없는 것)에 대해, mv의 어떤 i와 `Hinged(m_i, m_j, L)` 이거나 (`m_j.Layer > m_i.Layer` 그리고 `OverlapArea(m_i, m_j) > MinArea`)이면 j를 넣는다. (m = 움직이는 부분)
   `layers ≥ stack.Count`이면 전체 겹과 같다.
6. `mv`가 비면 → `NothingToFold`.
7. `Moving` = mv에 든 조각의 움직이는 부분(인덱스 순). `Static` = 인덱스 순으로, mv에 든 조각은 남는 부분(있으면), 안 든 조각은 **원래 조각**. `Static`이 비면 → `LineOutsidePaper`.
8. `Partial = mv.Count < grabSide.Count`.

- `Hinged(a, b, L)` (Python `_hinged`): a의 각 변 (a.W[i], a.W[i+1]) 중 두 끝 모두 `L.Side == 0`인 변은 건너뛰고, 남은 각 변의 **paper** 선분과 b의 각 **paper** 변의 `OverlapLen ≥ HingeMin`이면 true.
- `OverlapLen(a, b, c, d)` (Python `_overlap_len`): u = b − a, lu = |u|. lu < 1e-9 이거나 |Cross(u, c−a)|/lu > 1e-6 이거나 |Cross(u, d−a)|/lu > 1e-6 이면 0. 아니면 t1 = Dot(c−a, u)/lu, t2 = Dot(d−a, u)/lu, 결과 = min(lu, max(t1,t2)) − max(0, min(t1,t2)).
- `OverlapArea(a, b)` (Python `_overlap_area`): a.world(반시계로 맞춤)를 b.world(반시계로 맞춤)의 각 변으로 Sutherland–Hodgman 자르기(Cross ≥ 0 유지, 엄격한 부호 변화에서 교점). 3점 미만이면 0, 아니면 |넓이|.

### 접기 결과 (Python `fold`)

- 모든 조각(Moving + Static)의 Layer 최대 maxA·최소 minA, Moving의 최대 maxM·최소 minM.
- 출력 = Static 복사(같은 순서) 뒤에 넘어간 조각(Moving 순서).
- 산접기 + Partial: Static 중 Layer ≥ minM인 것은 Layer += maxM − minM + 1.
- 넘어간 조각 Layer: 골접기 `maxA + 1 + (maxM − f.Layer)` · 산접기 + Partial `minM + (maxM − f.Layer)` · 산접기 + 전체 `minA − 1 − (f.Layer − minM)`.
  World = `L.Reflect`를 **역순** 꼭짓점에 적용(반시계 유지), Paper = 역순, FrontUp 반전.
- 마지막에 서로 다른 Layer 값을 오름차순 0, 1, 2…로 다시 매긴다(Python `rank`). 자국 목록은 그대로.

### 접었다 펴기 결과 (Python `crease`)

- 같은 1~8단계 뒤, Moving의 각 조각의 각 변 (W[i], W[i+1]) 중 두 끝 모두 `L.Side == 0`인 변마다 `CreaseSegment(Paper[i], Paper[i+1])`를 (조각 순, 변 순으로) 만든다.
- `Result` = 조각 목록은 입력과 같은 객체·순서, 자국 = 기존 자국 + 새 자국. `Moved`는 빈 목록.

### 뒤집기 (Python `flip`)

- cx = `FlipAxisX()`, mx = `MaxLayer()`. 각 조각(순서 유지): World = 역순 꼭짓점의 (2·cx − x, y), Paper = 역순, Layer = mx − Layer, FrontUp 반전. 자국 그대로(종이 좌표라 같이 뒤집힌다).

---

## C-104 `FoldSession` (`Origami.Core.Folding`) — 종이 한 장의 상태와 되돌리기

```csharp
public sealed class FoldSession
{
    public FoldSession();                        // State = PaperState.Initial, 기록 비움
    public PaperState State { get; }
    public int FoldCount { get; }                // 현재 상태에 적용된 Fold 수 (R-007 "접은 횟수")
    public int CreaseCount { get; }              // 적용된 Crease 수 (R-007 "자국 수", 여러 선분이어도 1)
    public int ActionCount { get; }              // FoldCount + CreaseCount (R-008 가이드 단계 기준, Flip 제외)
    public bool CanUndo { get; }                 // 기록이 비어 있지 않음 (Undo·Unfold 허용 조건, R-007)
    public IReadOnlyList<FoldStep> AppliedSteps { get; }   // 기록 순서의 동작 (Undo로 줄고 Unfold로 비워짐)
    public FoldPlan Fold(Vec2 grab, Vec2 drop, bool mountain, int layers);   // 무효면 상태 불변, plan 반환
    public FoldPlan Crease(Vec2 grab, Vec2 drop, int layers);
    public void Flip();                          // 항상 적용, 기록에 추가
    public bool Undo();                          // 기록 비었으면 false(불변). 아니면 마지막 Fold/Crease/Flip 하나 취소(자국·횟수 포함)
    public bool Unfold();                        // 기록 비었으면 false(불변). 아니면 Initial, 횟수 0, 기록 비움
}
```

---

## C-105 `LineOnPaper` (`Origami.Core.Folding`) — 도해·가이드에 그리는 접는 선 (Python `line_on_paper`)

```csharp
public static class LineOnPaper
{
    public static bool TryGet(PaperState state, Vec2 grab, Vec2 drop, out Vec2 a, out Vec2 b);
}
```
- L = FromGrabDrop, d = (−L.Normal.Y, L.Normal.X). 각 조각 world(반시계로 맞춤)로 매개변수 구간 [−10, 10]을 Cyrus–Beck으로 자르고(분모 |den| < 1e-12 이면 num < −1e-9일 때 그 조각 제외), t1 > t0 + 1e-9인 조각의 구간 끝을 모은다.
  a = Point + d·min, b = Point + d·max(이 순서). 모은 것이 없으면 false. 결과는 반올림하지 않는다(`CONTENT_SPECS.md` §2 "선"은 6자리 반올림 값 — 테스트는 ±1e-4로 비교).

---

## C-106 놓기 자석 (`Origami.Core.Folding`) — R-021 (Python `mark_pieces`, `visible`, `landmarks`, `snap`)

```csharp
public enum SnapKind { None = 0, Guide = 1, Point = 2, Line = 3, Mark = 4 }   // GAME_RULES 표기 −, (튜토리얼), P, L, M

public readonly struct SnapResult
{
    public Vec2 Point { get; }        // 고친 놓는 점
    public SnapKind Kind { get; }
    public int AnchorCount { get; }   // 강조할 기준: Guide/Point 1(그 점), Line 2(두 기준점, 정렬된 앞·뒤), Mark 2(자국 선분 양 끝), None 0
    public Vec2 AnchorA { get; } public Vec2 AnchorB { get; }
}

public readonly struct MarkPiece { public Vec2 A { get; } public Vec2 B { get; } public int FacetIndex { get; } }   // 테이블 위(world) 자국 조각

public static class DropSnap
{
    public const double SnapPoint = 0.06, SnapLine = 0.04, SnapMark = 0.04, LinePairMin = 0.2;   // GAME_RULES
    public const double GuideSnap = 0.08;                                                       // 튜토리얼 목표 자석 (Fold3DSpike)
    public static IReadOnlyList<MarkPiece> MarkPieces(PaperState state);
    public static bool IsVisible(PaperState state, Vec2 q, int facetIndex);
    public static IReadOnlyList<Vec2> Landmarks(PaperState state);
    public static SnapResult Snap(PaperState state, Vec2 grab, Vec2 drop);
    public static SnapResult Snap(PaperState state, Vec2 grab, Vec2 drop, Vec2 guideDrop);   // 가이드가 보일 때
    public static double Key(double v);   // = Math.Round(v, 9, MidpointRounding.ToEven) — 동점 비교 키 (Python round(v, 9))
}
```

- `MarkPieces`: 조각 순 × 자국 순. 조각 paper 다각형(넓이 > 0이 아니면 역순)으로 자국 선분 a→b(d = b − a)를 Cyrus–Beck으로 [0,1] 안에서 자른다(|den| < 1e-12이면 num < −1e-9일 때 제외, 아니면 건너뜀; den > 0이면 t0 = max, 아니면 t1 = min).
  t1 − t0 > 1e-6이면 `MarkPiece(PaperToWorld(a + d·t0), PaperToWorld(a + d·t1), 조각 인덱스)`.
- `IsVisible(q, f)`: f가 아닌 조각 g 중 `g.Layer > f.Layer` 이고 `g.StrictlyContains(q, 1e-6)`인 것이 없으면 true.
- `Landmarks`: (1) 모든 조각의 world 꼭짓점(조각 순·꼭짓점 순) (2) 각 MarkPiece의 A, B 중 보이는 것 (3) MarkPiece 쌍 (i < j)의 교점: den = Cross(b−a, d−c), |den| < 1e-9면 건너뜀, t·u가 [−1e-9, 1+1e-9] 안이고 교점이 i 또는 j 조각에서 보이면 추가. 마지막에 이미 있는 점과 1e-6 이하로 가까운 점은 버린다(먼저 나온 것 유지).
- `Snap` (먼저 맞는 것 하나, 한 번만):
  0. (guideDrop 판) `Distance(drop, guideDrop) ≤ GuideSnap` → (guideDrop, Guide).
  1. lms = Landmarks 중 `Distance(q, grab) > 1e-6`. 그중 `Distance(q, drop) ≤ SnapPoint`인 것을 (Key(거리), Key(x), Key(y)) 최소로 → (q, Point).
  2. `Distance(grab, drop) < 1e-9` → (drop, None).
  3. L = FromGrabDrop(grab, drop). cand = lms 중 `L.Distance(q) ≤ SnapLine`(lms 순서). 모든 쌍(cand 순서의 i < j) 중 `Distance ≥ LinePairMin`인 쌍을 (Key(x), Key(y)) 순으로 정렬해 (앞, 뒤)로 두고
     (Key(거리 합), Key(앞.x), Key(앞.y), Key(뒤.x), Key(뒤.y)) 최소 쌍 → 놓는 점 = 앞–뒤 직선에 대한 grab의 대칭점(Python `_refl_ab`), (점, Line, 앞, 뒤).
  4. 각 MarkPiece에서 drop의 최근접점 q(선분 매개변수 [0,1]로 자름), d = 거리 ≤ SnapMark 이고 `IsVisible(q, 조각)`인 것을 (Key(d), Key(q.x), Key(q.y)) 최소로 → (q, Mark, 조각 A, B).
  5. (drop, None).
- 순수 함수, 결정적. Core 명령(`Fold`/`Crease`)은 자석을 적용하지 않는다 — 자석은 입력 단계(`FoldGesture`)에서만 쓴다(R-021 예외 상황).
- 기대(F-005 AC-16): plane 1단계 후 grab (−1,1), d (0.03,0.2) → Mark (0,0.2). plane 1·2단계 후 grab (1,1), d (0.04,−0.03) → Point (0,0). house 1~3단계 후 grab (−1,0), d (−0.62,−0.78) → Line (−0.6,−0.8). house 1단계만 → None. 각 작품 기준 입력은 자석 뒤에도 같은 접는 선(±1e-5).

---

## C-107 `FoldGesture` (`Origami.Core.Folding`) — 끌기 한 번의 입력 상태 (F-005 기대 동작)

```csharp
public sealed class FoldGesture
{
    public const double GrabCornerRadius = 0.16, GrabEdgeRadius = 0.08;   // Fold3DSpike 잡기 자석
    public static FoldGesture TryBegin(PaperState state, Vec2 pointer);   // TrySnapGrab 실패면 null. state null → ArgumentNullException
    public Vec2 Grab { get; }
    public bool GrabbedCorner { get; }
    public int StackCount { get; }       // 잡을 때의 StackCountAt(Grab) = M (끄는 동안 고정)
    public int Layers { get; }           // 0 = 전체, 1..M−1 = 위 n겹. 시작 0
    public SnapResult Drop { get; }      // 시작: (Grab, None)
    public void CycleLayers(int notches);
    //   M ≤ 1이면 항상 0. 아니면 Layers = ((Layers + notches) mod M + M) mod M  (전체 → 위 1 → … → 위 M−1 → 전체)
    public SnapResult MoveTo(PaperState state, Vec2 pointer);                    // Drop = DropSnap.Snap(state, Grab, pointer)
    public SnapResult MoveTo(PaperState state, Vec2 pointer, Vec2 guideDrop);    // 가이드 표시 중
    public FoldPlan Preview(PaperState state, bool mountain, bool crease);
    //   crease ? PlanCrease(state, Grab, Drop.Point, Layers) : PlanFold(state, Grab, Drop.Point, mountain, Layers)
}
```

- 놓을 때 Runtime은 `Preview`와 **같은 인자**(Grab, Drop.Point, mountain, Layers)로 host의 Fold/Crease를 부른다. 그래서 미리보기와 결과가 같다.
- 기대(F-005 AC-18 Core 부분): 다이아몬드 기본형에서 (−1,−1)을 잡으면 StackCount 6, `CycleLayers(1)` 두 번 → Layers 2, `FoldTexts.LayerLabel(2, 6)` = "겹: 위 2 / 6".

## C-108 `FoldTexts` (`Origami.Core.Folding`)

```csharp
public static class FoldTexts
{
    public static string ErrorMessage(FoldError error);     // C-103 표의 문구, None·InvalidLayers → ""
    public static string LayerLabel(int layers, int stackCount);   // layers 0 → "겹: 전체", n ≥ 1 → "겹: 위 {n} / {stackCount}"
    public const string CreaseLabel = "접었다 펴기";
}
```
(Runtime 접기 테이블이 Core 규칙·문구 모듈(011)을 기다리지 않도록 여기 둔다. `GameTexts`는 이것을 그대로 쓴다.)

---

## C-110 판정 (`Origami.Core.Recognition`) — R-011~R-013, F-009

```csharp
public enum Grade { None = 0, Star1 = 1, Star2 = 2, Star3 = 3 }

public static class Grading
{
    public const int MatchMin = 85, Grade2Min = 93, Grade3Min = 97;   // GAME_RULES (%)
    public static int Percent(double score);        // floor(score × 100 + 1e-9)
    public static Grade FromPercent(int percent);   // ≥97 ★3, ≥93 ★2, ≥85 ★1, 그 밖 None
    public static Grade FromScore(double score);    // FromPercent(Percent(score))
}

public static class D4
{
    public const int Count = 8;
    public static Vec2 Apply(int g, Vec2 p);
    //   g0 (x,y) g1 (−y,x) g2 (−x,−y) g3 (y,−x) g4 (−x,y) g5 (−y,−x) g6 (x,−y) g7 (y,x). 범위 밖 → ArgumentOutOfRangeException
}

public sealed class Outline      // 볼록 다각형들의 합집합을 행 주사로 표현 (불변)
{
    public const double RowStep = 0.001;
    public static Outline FromPolygons(IEnumerable<IReadOnlyList<Vec2>> polygons);   // 방향 무관
    public static Outline FromState(PaperState state);                               // 모든 조각 World
    public double Area { get; }
    public Vec2 Centroid { get; }
    public static double IntersectionArea(Outline a, Outline b);
}

public static class Similarity
{
    public static double Centered(PaperState a, PaperState b);   // = R-011 일치도 s (0..1): 두 윤곽을 각자 무게중심으로 옮기고, b에 D4 8개를 적용한 IoU의 최댓값
}

public sealed class RecognitionCatalog
{
    public RecognitionCatalog(IEnumerable<KeyValuePair<string, PaperState>> references);
    //   순서 = 카탈로그 순서(동점 우선순위). null → ArgumentNullException, ID null/빈 문자열/중복 또는 상태 null → ArgumentException.
    //   생성 시 각 기준 윤곽을 무게중심으로 옮긴 뒤 D4 8개 변환의 Outline을 미리 계산한다.
    public IReadOnlyList<string> ModelIds { get; }
    public double Score(PaperState player, string modelId);   // 모르는 ID → ArgumentException
}

public sealed class RecognitionResult
{
    public string ModelId { get; }      // 인정된 작품, 구겨진 종이면 null
    public Grade Grade { get; }         // 구겨진 종이면 None
    public bool IsPiece { get; }        // ModelId != null
    public double Score { get; }        // = BestScore
    public int Percent { get; }         // = Grading.Percent(BestScore)
    public string BestModelId { get; }  // 가장 비슷한 후보 (후보가 없으면 null)
    public double BestScore { get; }    // 후보 없으면 0
}

public static class Recognizer
{
    public static RecognitionResult Recognize(PaperState state, IEnumerable<string> ownedModelIds, RecognitionCatalog catalogue);
    //   null → ArgumentNullException. 후보 = 카탈로그 순서로, owned에 든 ID만(모르는 ID·중복 무시).
    //   최고 = 점수가 **엄격히 큰** 것만 갱신(동점 = 카탈로그 앞 작품, R-012). IsPiece ⇔ Grading.FromScore(BestScore) ≠ None.
}
```

### 행 주사 적분 (A2-3, ARCHITECTURE §9)

- 행: 정수 k에 대해 y_k = (k + 0.5)·h, h = `RowStep`. 다각형마다 k = floor(minY/h − 0.5) … ceil(maxY/h − 0.5).
- 한 행에서 볼록 다각형의 구간: 각 변 (a, b)가 `(a.Y ≤ y < b.Y) 또는 (b.Y ≤ y < a.Y)`이면 교점 x를 구해, 교점이 2개 이상이고 max > min이면 [min, max].
- 행마다 구간을 (lo, hi) 오름차순 정렬해 `lo ≤ 현재 hi`이면 합친다. 넓이 = h·Σ(hi − lo). 무게중심 x = h·Σ(hi² − lo²)/2 ÷ 넓이, y = h·Σ(hi − lo)·y_k ÷ 넓이.
- 교집합 넓이 = 같은 k의 두 구간 목록을 병합해 겹친 길이의 합 × h.
- `Similarity.Centered(a, b)`: A = a의 World 다각형을 −Centroid(A)만큼 옮겨 다시 주사, B도 같게. g = 0..7마다 B의 **꼭짓점**에 `D4.Apply(g, ·)`를 적용해 주사하고 IoU = I ÷ (넓이A + 넓이gB − I). 최댓값.
- `RecognitionCatalog`는 B 쪽(기준 8개)을 미리 들고 있고, `Recognize`는 플레이어 윤곽을 한 번만 주사한다.
- 정확도: 정확값과 ≤ 0.002(ARCHITECTURE §9 프로토타입), MATCH_ERROR_MAX 0.005·`CONTENT_SPECS.md` §4 ±0.01 충족.

### 기대 (F-009)

- AC-01: J-01~J-18이 §4 표의 결과(작품/구겨진 종이, 등급)이고 일치도가 ±0.01. AC-02: 작품끼리 표 ±0.01, 대각선 밖 모두 < 0.85.
- AC-03: 기준 상태를 (+0.3, −0.2) 이동·90° 회전·좌우 반전한 **날것의 상태**(테스트가 `new PaperState(...)`로 꼭짓점을 직접 바꿈) → 1.0 ±0.01.
- AC-04: `Grading.FromScore` 0.97 → ★3, 0.969 → ★2, 0.93 → ★2, 0.929 → ★1, 0.85 → ★1, 0.849 → None. AC-05: 같은 기준 상태를 가진 가짜 작품 A, B(순서 A, B) → A. AC-06: 100회 반복 동일(비트 단위).
- **금지(리뷰 W-6)**: 강아지 1~5단계(턱 없이, 0.849) 결과를 단언하는 테스트를 만들지 않는다. 지름길 결과(강아지 1단계 뺌 0.867, 매미 2·7단계 뺌 0.892)는 "< 0.91"만 단언할 수 있다.

---

## C-120 카탈로그 (`Origami.Core.Catalog`) — 값은 DATA_STRUCTURE D-110~D-115 (= CONTENT_SPECS)

> **v2 기록 — 현재 표면 아님.** C-320이 대체했다. 아래 중 `ModelDefinition.PagePrice`·`InitiallyOwned`, `ModelCatalog.PopularByDay`·`PopularModelId`, v2 `EndingIds`·`EndingDefinition`·`EndingCatalog`는 T5(ORIGAMI-047)에서, 정적 `BookLayout`(T5~T11 동안 B1 보기 shim)은 T11(ORIGAMI-052)에서 **삭제**되었다. 현재 쪽 배치는 `BookDefinition`(C-320)이다.

```csharp
public static class ModelIds { public const string Plane = "plane", House = "house", Tulip = "tulip", Dog = "dog", Cicada = "cicada"; }

public sealed class ModelDefinition      // 불변
{
    public int Order { get; }                         // 1..5 (카탈로그 순서 = 판정 동점 순서)
    public string Id { get; } public string DisplayName { get; }
    public int BasePrice { get; } public int PagePrice { get; } public bool InitiallyOwned { get; }
    public int Difficulty { get; }                    // 책 표시 ★ 수
    public string Techniques { get; }                 // 표지 "쓰는 기법" 문구
    public IReadOnlyList<FoldStep> Steps { get; }     // CONTENT §2 기준 순서
    public IReadOnlyList<string> StepTexts { get; }   // CONTENT §2 "책 설명" (Steps와 같은 길이)
    public int ActionCount { get; }                   // = Steps.Count (책 동작 수)
    public int FoldCount { get; }                     // Steps 중 Fold 수
    public double CoverRotationDeg { get; }           // 표지·완성 그림 회전 (튤립·매미 45, 그 밖 0)
}

public static class ModelCatalog
{
    public static IReadOnlyList<ModelDefinition> Models { get; }      // 카탈로그 순서
    public static ModelDefinition Find(string id);                    // 없거나 null → null
    public static int IndexOf(string id);                             // 없으면 −1
    public static PaperState ReferenceState(string id);              // ApplyAll(Steps). 모르는 ID → ArgumentException
    public static PaperState StateBeforeStep(string id, int stepNumber);   // 1-based: 1 → Initial, N+1 → ReferenceState. 범위 밖 → ArgumentOutOfRangeException
    public static RecognitionCatalog Recognition { get; }            // 5종 기준 상태로 만든 판정 카탈로그 (static readonly Lazy, 스레드 안전, 결정적)
    public static IReadOnlyList<string> PopularByDay { get; }        // [0] = 1일차
    public static string PopularModelId(int day);                    // 1..7 밖 → ArgumentOutOfRangeException
}

public static class EndingIds { public const string EmptyHanded = "E-01", TulipGarden = "E-02", Master = "E-03", Tycoon = "E-04", LocalWorkshop = "E-05"; }
public sealed class EndingDefinition { public string Id { get; } public int Priority { get; } public string DisplayName { get; } public string Text { get; } }
public static class EndingCatalog { public static IReadOnlyList<EndingDefinition> Endings { get; } public static EndingDefinition Find(string id); }

public static class InteractTargets
{
    public const string Table = "table", Bookshelf = "bookshelf", Counter = "counter", Bed = "bed";
    public static IReadOnlyList<string> All { get; }       // table, bookshelf, counter, bed (R-004 동점 순서)
    public static bool IsValid(string target);             // Ordinal 비교, null → false
}

public enum BookPageKind { Contents = 0, Symbols = 1, Cover = 2, Step = 3, Complete = 4 }

// [삭제됨 — T11, ORIGAMI-052] public static class BookLayout (v2 44쪽 한 권 배치: ContentsPage, SymbolsPage, PageCount, CoverPage, KindOf, ModelAt, StepAt, ClampToSpread)
//   → 대체: BookCatalog.Find(b)의 BookDefinition 같은 이름 멤버 (C-320)
```

- 기준 순서의 수치 표기(D-111): 종이비행기의 k = 1 − √2, x₀ = 2·tan(π/8)는 **계산값**(반올림 없음), 튤립·매미의 놓는 점은 CONTENT §2의 **6자리 리터럴**(Python `_tip`이 `_r6`로 반올림한 값)을 쓴다. 그래야 J 값·AC 넓이가 Python과 같다.

---

## C-130 경제 (`Origami.Core.Economy`) — R-015, R-017, R-018, R-020

```csharp
public static class RuleConstants
{
    public const int TotalDays = 7, StartMoney = 20, PaperCost = 2, DailySheets = 5;
    public const int GradePctStar3 = 150, GradePctStar2 = 100, GradePctStar1 = 60;
    public const int PopularPct = 150, NormalPct = 100, PriceDivisor = 10000;
    public const int EmptyHandedMoney = 20, TulipGardenCount = 12, TycoonMoney = 600;
}
public static class Pricing
{
    public static int GradePct(Grade grade);                         // None → ArgumentOutOfRangeException
    public static int SalePrice(int basePrice, Grade grade, bool popular);   // floor(base × GradePct × (150|100) / 10000)
    public static int SalePrice(string modelId, Grade grade, int day);       // 그날 인기 작품이면 popular. 모르는 ID → ArgumentException, day 1..7 밖 → ArgumentOutOfRangeException
}
public sealed class CompletionCounts : IEquatable<CompletionCounts>   // v1과 같은 구조, v2 카탈로그 5종 × ★1~★3
{
    public static readonly CompletionCounts Empty;
    public int Get(string modelId, Grade grade);    // 모르는 ID·None → 0
    public int Total(string modelId);
    public CompletionCounts With(string modelId, Grade grade, int count);   // 모르는 ID·None → ArgumentException, count < 0 → ArgumentOutOfRangeException
    public CompletionCounts Increment(string modelId, Grade grade);
}
public enum RunEndReason { None = 0, Completed = 1, Bankrupt = 2 }
public static class EndingRules
{
    public static string Evaluate(RunEndReason reason, int finalMoney, CompletionCounts counts);
    //   reason None → ArgumentOutOfRangeException, counts null → ArgumentNullException.
    //   E-01 (Bankrupt 또는 money ≤ 20) → E-02 (tulip Total ≥ 12) → E-03 (5종 모두 ★3 ≥ 1) → E-04 (money ≥ 600) → E-05
}
```

---

## C-140 튜토리얼 (`Origami.Core.Tutorial`) — R-008, F-006

```csharp
public sealed class GuideStep
{
    public int Number { get; }               // 1..6
    public FoldStepKind Kind { get; }        // 1단계 Crease, 2~6단계 Fold
    public Vec2 Grab { get; } public Vec2 Drop { get; }
    public Vec2 LineA { get; } public Vec2 LineB { get; }   // LineOnPaper(StateBeforeStep(plane, n), Grab, Drop)
    public bool EitherSide { get; }          // 1단계·6단계만 true (A2-9)
    public string Text { get; }              // plane StepTexts[n−1]
}
public static class PlaneGuide
{
    public const int StepCount = 6;
    public static IReadOnlyList<GuideStep> Steps { get; }    // ModelCatalog plane 기준 순서에서 생성 (static readonly)
}
public sealed class StepScore
{
    public int Score { get; }               // 0..100
    public double CreaseOffset { get; } public double AngleErrorDeg { get; }
    public double GrabError { get; } public double DropError { get; }
    public bool WrongSide { get; } public bool KindMismatch { get; }
}
public static class StepScoring
{
    public const double OffsetTolerance = 0.25, AngleTolerance = 20.0;
    public static StepScore Evaluate(GuideStep target, FoldStepKind kind, Vec2 grab, Vec2 drop);
    //   Fold3DSpike FoldScoring.Evaluate와 같은 공식(이상 선 = FromGrabDrop(target.Grab, target.Drop), 오프셋 = LineA·LineB의 플레이어 선 거리 평균,
    //   점수 = round(100 × (0.5·pos + 0.5·ang)), WrongSide면 절반, EitherSide면 거울 짝 오차 비교). kind ≠ target.Kind → Score 0, KindMismatch true.
}
```

---

## C-150 `OrigamiGame` (`Origami.Core.Game`) — 공방 규칙 상태

```csharp
public sealed class OrigamiGame
{
    public OrigamiGame();                          // = NewRun 직후 상태
    public GameSnapshot Snapshot { get; }          // 불변. 명령이 **수락**될 때만 새 객체로 바뀐다 (거부 시 같은 참조)
    public CommandResult NewRun();
    public CommandResult Interact(string target);
    public CommandResult StandUp();
    public CommandResult OpenBook();
    public CommandResult CloseBook();
    public CommandResult TurnPage(int page);
    public CommandResult BuyPage(string modelId);
    public CommandResult CloseCounter();
    public CommandResult Sleep(bool yes);
    public CommandResult TakeSheet();
    public CommandResult Fold(Vec2 grab, Vec2 drop, bool mountain, int layers);
    public CommandResult Crease(Vec2 grab, Vec2 drop, int layers);
    public CommandResult Flip();
    public CommandResult Undo();
    public CommandResult Unfold();
    public CommandResult Finish();
    public CommandResult Discard();
    public CommandResult SkipGuide();
}
```

### 거부 순서와 동작 (R-019: 모든 명령은 RunEnded → WrongMode 먼저, `NewRun` 제외. 거부 = 상태·스냅샷 참조 불변)

| 명령 | 검사 순서 (첫 사유로 거부) | 수락 시 |
|---|---|---|
| `NewRun` | 없음 | R-002 상태(D-120 시작값). 진행 중 종이·진열·튜토리얼 상태 폐기, 엔딩 판정 없음 |
| `Interact(t)` | RunEnded → WrongMode(≠Walking) → UnknownTarget(`!InteractTargets.IsValid`) → (bed만) SheetOnTable | table → Seated(책 닫힘), bookshelf → Bookshelf, counter → Counter, bed → SleepConfirm |
| `StandUp` | RunEnded → WrongMode(≠Seated) | Walking, 책 닫힘, 종이 그대로 |
| `OpenBook` | RunEnded → WrongMode(≠Seated) | 책 펼침(이미 펼침이면 변화 없이 수락) |
| `CloseBook` | RunEnded → WrongMode(Seated·Bookshelf 아님) | Seated: 책 닫힘(멱등). Bookshelf: Walking |
| `TurnPage(p)` | RunEnded → WrongMode(책이 안 보임: Bookshelf 또는 Seated+펼침이 아님) | 현재 쪽 = `BookLayout.ClampToSpread(p)` |
| `BuyPage(m)` | RunEnded → WrongMode(책 안 보임) → UnknownModel(null/""/미지) → AlreadyOwned → NotEnoughMoney(돈 < 가격) | 돈 −가격, 총 책값 +가격, 보유 추가 |
| `CloseCounter` | RunEnded → WrongMode(≠Counter) | Walking |
| `Sleep(yes)` | RunEnded → WrongMode(≠SleepConfirm) | no: Walking. yes: 정산(아래) |
| `TakeSheet` | RunEnded → WrongMode(≠Seated) → SheetOnTable → NoSheetsLeft → NotEnoughMoney(유료이고 돈 < 2) | 새 `FoldSession`. 첫 종이(FreeSheetAvailable)면 무료 + 튜토리얼 종이, 아니면 돈 −2·총 종이값 +2. 남은 종이 −1 |
| `Fold(g,d,m,n)` | RunEnded → WrongMode(≠Seated) → NoSheet → InvalidFold(n < 0 → `FoldError.InvalidLayers`; g·d 좌표 중 하나라도 NaN·무한대 → `FoldError.NothingToFold`; 그 밖 엔진 FoldError) | 적용. 가이드가 보였으면 단계 점수 기록 |
| `Crease(g,d,n)` | 같음 | 같음 (자국) |
| `Flip` | RunEnded → WrongMode → NoSheet | 적용 |
| `Undo` / `Unfold` | RunEnded → WrongMode → NoSheet → NothingToUndo(기록 빔) | 적용. 단계 점수를 남은 동작 수만큼으로 자름 / 비움 |
| `Finish` | RunEnded → WrongMode → NoSheet → NoFolds(FoldCount 0) | `Recognizer.Recognize(state, 보유, ModelCatalog.Recognition)`. 작품: 진열 추가(D-122), 완성 수 +1. 구겨진 종이: 실패 +1. 종이 사라짐. 튜토리얼 종이면 튜토리얼 끝 |
| `Discard` | RunEnded → WrongMode → NoSheet | 실패 +1, 종이 사라짐, 튜토리얼 종이면 튜토리얼 끝 |
| `SkipGuide` | RunEnded → WrongMode(≠Seated) → NoGuide(가이드가 안 보임 — 종이 없음 포함, A2-10) | 이 종이의 가이드 끔(다시 켤 수 없음) |

- **좌표 방어**(ORIGAMI-010 W-1, DECISIONS): `Fold`/`Crease`는 n 검사 다음, 엔진 호출 전에 `grab`·`drop`의 X·Y가 모두 유한한지 본다. NaN·±∞가 하나라도 있으면
  `InvalidFold` + `FoldError.NothingToFold`로 거부한다(예외 없음, 세션·스냅샷 불변, 단계 점수 기록 없음). Runtime 포인터는 이런 값을 만들지 않으므로 방어용이다.
  문구는 `FoldTexts.ErrorMessage(NothingToFold)` = "접히는 부분이 없어요".
- **가이드 보임** = 종이가 튜토리얼 종이 ∧ 이 종이에서 `SkipGuide` 안 함 ∧ `ActionCount < 6`. 그때 가이드 단계 = `PlaneGuide.Steps[ActionCount]`.
  가이드가 보이는 상태에서 Fold/Crease가 수락되면 `StepScoring.Evaluate(그 단계, 종류, g, d)`를 기록한다(Flip은 기록 없음).
- **정산**(`Sleep(yes)`, R-016): 진열 순서대로 `SaleLine(id, grade, popular = id == PopularModelId(오늘), price = Pricing.SalePrice(…))`, 합계를 돈·총 판매액에 더하고 진열 비움.
  오늘이 7일차면 종료(Completed, 일차 7 유지). 아니면 일차 +1, 남은 종이 5, Walking, 그 뒤 돈 < 2이면 종료(Bankrupt). 종료면 모드 Ended, EndingId = `EndingRules.Evaluate`.
  `CommandResult.Settlement` = `SettlementResult(정산한 일차, lines, total, 정산 후 돈, EndReason, 계속이면 다음 날 인기 작품 ID, 종료면 null)`.
- 불변식: 돈 ≥ 0, 돈 = 20 + 총 판매액 − 총 종이값 − 총 책값(R-020), 0 ≤ 남은 종이 ≤ 5, 1 ≤ 일차 ≤ 7, 현재 쪽 짝수.
- 결정성: 같은 명령 열 → 같은 스냅샷 값(F-001 AC-08). 기준 상태·판정 카탈로그는 `ModelCatalog` 공유 인스턴스.

## C-151 결과·스냅샷 타입 (`Origami.Core.Game`) — 모두 불변, 목록은 읽기 전용 복사본

```csharp
public enum WorkshopMode { Walking = 1, Seated = 2, Bookshelf = 3, Counter = 4, SleepConfirm = 5, Ended = 6 }
public enum RejectReason { None = 0, RunEnded, WrongMode, UnknownTarget, SheetOnTable, NoSheetsLeft, NotEnoughMoney,
                           NoSheet, InvalidFold, NothingToUndo, NoFolds, NoGuide, UnknownModel, AlreadyOwned }

public sealed class CommandResult
{
    public bool Accepted { get; }
    public RejectReason Reason { get; }              // 수락이면 None
    public FoldError FoldError { get; }              // InvalidFold일 때 엔진 사유(layers < 0 → InvalidLayers), 그 밖 None
    public FoldPlan Plan { get; }                    // 수락된 Fold/Crease의 계획, 그 밖 null
    public RecognitionResult Recognition { get; }    // 수락된 Finish, 그 밖 null
    public StepScore GuideScore { get; }             // 가이드 단계 점수가 기록된 Fold/Crease, 그 밖 null
    public SettlementResult Settlement { get; }      // 수락된 Sleep(yes), 그 밖 null
}
public sealed class SaleLine { public string ModelId { get; } public Grade Grade { get; } public bool Popular { get; } public int Price { get; } }
public sealed class SettlementResult
{
    public int SettledDay { get; } public IReadOnlyList<SaleLine> Lines { get; } public int Total { get; } public int MoneyAfter { get; }
    public RunEndReason EndReason { get; } public string NextPopularModelId { get; }   // 종료면 null
}
public sealed class DisplayedPiece
{
    public string ModelId { get; } public Grade Grade { get; } public double Score { get; } public int Percent { get; }
    public PaperState Shape { get; }                 // 완성 순간의 플레이어 종이 상태 (판매대 표시)
}
public sealed class SheetSnapshot
{
    public PaperState State { get; }
    public int FoldCount { get; } public int CreaseCount { get; } public int ActionCount { get; } public bool CanUndo { get; }
    public bool IsTutorial { get; }
    public bool GuideVisible { get; }
    public GuideStep Guide { get; }                  // GuideVisible이면 현재 단계, 아니면 null
    public IReadOnlyList<StepScore> GuideScores { get; }   // 현재 동작에 대응하는 기록 (Undo로 줄어듦)
}
public sealed class GameSnapshot
{
    public int Day { get; } public int Money { get; } public int SheetsLeft { get; }
    public WorkshopMode Mode { get; } public bool BookOpen { get; } public bool BookVisible { get; } public int BookPage { get; }
    public IReadOnlyList<string> OwnedModelIds { get; }     // 카탈로그 순서
    public bool FreeSheetAvailable { get; }                 // 런의 첫 종이를 아직 안 꺼냄
    public bool TutorialFinished { get; }                   // 튜토리얼 종이를 완성/버림
    public bool HasSat { get; }                             // 이번 런에서 Interact(table)이 한 번 이상 수락됨 (걷기 안내 F-013)
    public SheetSnapshot Sheet { get; }                     // 테이블 위 종이, 없으면 null
    public IReadOnlyList<DisplayedPiece> Display { get; }   // 오늘 진열 (완성 순)
    public CompletionCounts Completions { get; }
    public int FailureCount { get; } public int TotalSales { get; } public int TotalPaperCost { get; } public int TotalBookCost { get; }
    public string PopularModelId { get; }                   // 오늘
    public RunEndReason EndReason { get; } public string EndingId { get; }   // 진행 중이면 None / null
    public bool IsEnded { get; }
}
```

---

## C-160 책 쪽 내용 (`Origami.Core.Book`) — R-010, F-007, F-008, CONTENT §3

```csharp
public static class BookPages
{
    public static BookPage Get(int page, IEnumerable<string> ownedModelIds);
    //   page 범위 밖 → ArgumentOutOfRangeException, owned null → ArgumentNullException. 순수 함수(결정적, 같은 입력 = 같은 값)
}
public sealed class BookPage
{
    public int Index { get; } public BookPageKind Kind { get; }
    public string ModelId { get; }                    // 0·1쪽 null
    public bool Sealed { get; }                       // 보유하지 않은 작품의 Step/Complete 쪽
    public int StepNumber { get; } public int StepTotal { get; }   // Step 쪽만 (1-based / ActionCount), 그 밖 0
    public string StepLabel { get; }                  // "n / N", Step 쪽만, 그 밖 ""
    public StepDiagram Diagram { get; }               // Step 쪽이고 봉인 아님, 그 밖 null
    public CoverInfo Cover { get; }                   // Cover 쪽만 (봉인 없음 — 표지는 항상 보임)
    public PaperState CompleteShape { get; }          // Complete 쪽이고 봉인 아님 (기준 상태), 그 밖 null
    public IReadOnlyList<ContentsEntry> Contents { get; }   // 0쪽만 (5개), 그 밖 빈 목록
}
public sealed class StepDiagram
{
    public FoldStep Step { get; }
    public PaperState Before { get; } public PaperState After { get; }     // 직전 상태(자국 포함) / 동작 뒤 (오른쪽 아래 작은 그림)
    public int BeforeFolds { get; } public int BeforeCreases { get; }
    public Vec2 LineA { get; } public Vec2 LineB { get; }                   // LineOnPaper(Before, Grab, Drop)
    public SnapKind Magnet { get; }                                         // DropSnap.Snap(Before, Grab, Drop).Kind (책 기준 입력)
    public IReadOnlyList<Vec2> Anchors { get; }                             // Magnet Point → [점], Line → [앞, 뒤], 그 밖 [] (도해의 작은 원)
    public string Text { get; }                                             // StepTexts
}
public sealed class CoverInfo
{
    public string ModelId { get; } public string Name { get; } public PaperState Silhouette { get; } public double RotationDeg { get; }
    public int Difficulty { get; } public int ActionCount { get; } public string Techniques { get; }
    public int BasePrice { get; } public int PagePrice { get; } public bool Owned { get; } public bool Buyable { get; }   // Buyable = !Owned
}
public sealed class ContentsEntry { public string ModelId { get; } public string Name { get; } public bool Owned { get; } public int PagePrice { get; } public int CoverPage { get; } }
```
- 기대(F-007 AC-02): 6쪽 = plane 4단계: Before의 FoldCount 2·CreaseCount 1(BeforeFolds 2, BeforeCreases 1), LineA/LineB ≈ (0,1)·(−0.8284,−1)(순서 무관 비교 허용), Step.Grab (−1,0), Drop (0,−0.4142), Fold·골·전체, StepLabel "4 / 6". 3쪽 Step.Kind Crease. 21쪽 Step.Layers 2.
- 접기 기호 쪽(1쪽)의 내용은 고정 그림이라 데이터가 없다(Kind = Symbols). Runtime이 기호를 그린다.

---

## C-170 문구 (`Origami.Core.Texts`) — F-013, F-010, F-011, F-012

```csharp
public sealed class HudData { public int Day { get; } public int Money { get; } public int SheetsLeft { get; } public string PopularName { get; } public IReadOnlyList<string> Lines { get; } }
public static class GameTexts
{
    public static string ModelName(string modelId);                    // 카탈로그 이름, 모르면 ""
    public static string RejectMessage(RejectReason reason, FoldError foldError);
    //   SheetOnTable "테이블 위 종이를 먼저 완성하거나 버리세요" · NoSheetsLeft "오늘은 종이를 다 썼어요. 침대에서 쉬세요" · NotEnoughMoney "돈이 모자라요"
    //   NoFolds "아직 접지 않았어요" · NothingToUndo "되돌릴 것이 없어요" · AlreadyOwned "이미 가진 페이지예요" · InvalidFold → FoldTexts.ErrorMessage(foldError)
    //   NoSheet/NoGuide/WrongMode/UnknownTarget/UnknownModel/RunEnded/None → ""   (무음: 토스트 없음. NoSheet는 ORIGAMI-011 W-1, DECISIONS)
    //   InvalidFold의 FoldTexts 문구: None·InvalidLayers → "" (제스처는 음수 겹을 만들지 않음), NaN 좌표 → NothingToFold 문구 (C-150)
    public static HudData Hud(GameSnapshot s);        // Lines: "N일차 / 7", "돈 N원", "오늘 남은 종이 N / 5", "오늘의 인기: 이름" (+ 앉음+종이: "접은 횟수 N · 자국 N")
    public static string InteractPrompt(string target);   // "E: 앉기" / "E: 책 읽기" / "E: 판매대 보기" / "E: 잠자기", 그 밖 ""
    public const string WalkHint = "WASD/방향키로 걸어 작업 테이블로 가세요";
    public const string TakeSheetHint = "Space: 종이 꺼내기";
    public const string PostTutorialHint = "이제부터 접는 법은 책에서만 볼 수 있어요. 앉아서 B 또는 책장에서 E";
    public static string RecognitionLine(RecognitionResult r);   // "이름 ★n (일치도 xx%)" / "구겨진 종이 (가장 비슷한 작품: 이름 xx%)"
    public static string GuideTitle(GuideStep step);             // "종이비행기 n / 6" (+ Crease면 " — Ctrl을 누른 채 놓으세요")
    public static IReadOnlyList<string> SettlementLines(SettlementResult r);   // 줄 형식: 아래 표
    public static IReadOnlyList<string> CounterLines(GameSnapshot s);          // 줄 형식: 아래 표
    public static IReadOnlyList<string> ResultLines(GameSnapshot s);           // 줄 형식: 아래 표
}
```
- 문구의 정본은 FEATURE_SPECS F-013·CONTENT_SPECS §6·§8. 숫자는 `CultureInfo.InvariantCulture`, 자릿수 구분 기호 없음. 금액 = `N원`.
- 등급 표기는 **"★n"(별 하나 + 숫자, n = 1..3)** 이다(R-012 표기, DECISIONS). 등급 None은 빈 문자열.
- 화면 줄 형식(ORIGAMI-011 구현, `GameTextsTests`가 고정 — ORIGAMI-011 N-1, DECISIONS). 줄은 위에서 아래 순서, `[…]`는 조건부 줄, `이름` = `ModelName(id)`:

| 함수 | 줄 (순서대로) |
|---|---|
| `SettlementLines(r)` | `{정산한 일차}일차 정산` → 판매 줄마다 `이름 ★n P원`(인기 작품이면 뒤에 ` (인기)`), 판매가 없으면 `팔린 작품이 없어요` 한 줄 → `합계 N원` → `정산 후 돈 N원` → 마지막 한 줄: 계속이면 `내일의 인기: 이름`, Completed면 `7일이 모두 지났어요`, Bankrupt면 `돈이 모자라 공방 문을 닫았어요` |
| `CounterLines(s)` | `{일차}일차 판매대` → `오늘의 인기: 이름` → 진열 순서대로 `이름 ★n 일치도 xx% · 오늘 팔면 P원`(P = `Pricing.SalePrice(id, grade, 일차)`), 진열이 비면 `진열된 작품이 없어요` 한 줄 → `합계 예상 N원`(P의 합) |
| `ResultLines(s)` | [엔딩이 있을 때만: 엔딩 이름, 엔딩 문구 — 두 줄] → `최종 돈 N원` → `ModelCatalog.Models` 순서로 작품마다 `이름: ★3 a · ★2 b · ★1 c` → `실패 N` → `총 판매액 N원` → `총 종이값 N원` → `총 책값 N원` |

- 세 함수와 `Hud`·`RecognitionLine`·`GuideTitle`은 인자가 null이면 `ArgumentNullException`. 반환 목록은 읽기 전용 복사본.
- 책 화면 전용 표시 라벨은 이 클래스에 없다 — Runtime `BookTexts`(C-192, DECISIONS).

## C-171 화면 흐름 (`Origami.Core.Screens`)

```csharp
[Flags] public enum GameKeys
{
    None = 0, Escape = 1 << 0, Enter = 1 << 1, Interact = 1 << 2, TakeSheet = 1 << 3, Discard = 1 << 4, Undo = 1 << 5,
    Unfold = 1 << 6, Flip = 1 << 7, Book = 1 << 8, SkipGuide = 1 << 9, StandUp = 1 << 10, PageLeft = 1 << 11, PageRight = 1 << 12,
}
public enum Overlay { None = 0, PauseMenu, ConfirmNewRun, Settlement, Result }
public enum MessageKind { None = 0, Reject, Recognition, Info }
public readonly struct FlowMessage { public int Serial { get; } public MessageKind Kind { get; } public string Text { get; } }
public enum SheetChangeKind { None = 0, Taken, Folded, Creased, Flipped, Undone, Unfolded, Removed, Reset }
public readonly struct SheetChange { public int Serial { get; } public SheetChangeKind Kind { get; } public FoldPlan Plan { get; } public PaperState Previous { get; } }

public sealed class ScreenFlow
{
    public ScreenFlow();                                 // 내부 OrigamiGame 생성 (= NewRun 상태), Overlay None
    public GameSnapshot Snapshot { get; }                // 내부 게임의 Snapshot
    public Overlay Overlay { get; }
    public SettlementResult PendingSettlement { get; }   // Overlay Settlement일 때, 그 밖 null
    public FlowMessage Message { get; }                  // 가장 최근 메시지 (Serial 증가로 새 메시지 감지)
    public SheetChange LastSheetChange { get; }
    public bool WalkHintVisible { get; }                 // Walking ∧ !HasSat
    public bool TakeSheetHintVisible { get; }            // Seated ∧ Sheet == null ∧ FreeSheetAvailable (런의 첫 종이 전)
    public bool PostTutorialHintVisible { get; }         // 튜토리얼 종이 Finish/Discard 직후 ~ 다음 TakeSheet·OpenBook·Interact(bookshelf) 수락까지

    public bool ProcessKeys(GameKeys keys, string interactCandidate);   // 아래 표. 무언가 했으면 true
    // 게임 명령 (Overlay ≠ None이면 Core를 부르지 않고 WrongMode 거부 — A2-11). 반환은 Core 결과 그대로.
    public CommandResult Interact(string target); public CommandResult StandUp(); public CommandResult ToggleBook();
    public CommandResult OpenBook(); public CommandResult CloseBook(); public CommandResult TurnPage(int page); public CommandResult TurnPageBy(int delta);
    public CommandResult BuyPage(string modelId); public CommandResult CloseCounter(); public CommandResult Sleep(bool yes);
    public CommandResult TakeSheet(); public CommandResult Fold(Vec2 grab, Vec2 drop, bool mountain, int layers);
    public CommandResult Crease(Vec2 grab, Vec2 drop, int layers); public CommandResult Flip(); public CommandResult Undo();
    public CommandResult Unfold(); public CommandResult Finish(); public CommandResult Discard(); public CommandResult SkipGuide();
    // 덮개 조작
    public void OpenPause();             // Walking ∧ Overlay None일 때만
    public void ClosePause();            // PauseMenu/ConfirmNewRun → None
    public void RequestNewRun();         // PauseMenu → ConfirmNewRun
    public void ConfirmNewRun();         // ConfirmNewRun 또는 Result → NewRun, Overlay None
    public void AcknowledgeSettlement(); // Settlement → 종료면 Result, 아니면 None
}
```

- 메시지: 거부 결과 중 `GameTexts.RejectMessage`가 빈 문자열이 아닌 것 → (Reject, 문구). `Finish` 수락 → (Recognition, `RecognitionLine`). 그 밖 명령은 메시지를 바꾸지 않는다.
- `Sleep(yes)` 수락 → Overlay Settlement, PendingSettlement 설정. `NewRun` → Overlay None, SheetChange Reset.
- 종이 변화(`LastSheetChange`, Serial +1): TakeSheet → Taken, Fold → Folded(Plan), Crease → Creased(Plan), Flip → Flipped, Undo → Undone, Unfold → Unfolded, Finish/Discard → Removed, NewRun → Reset. `Previous` = 명령 직전 종이 상태(없으면 null).
  `FoldHostAdapter`는 Folded/Creased/Flipped를 같은 이름으로, 나머지를 `Replaced`로 옮긴다.
- `ProcessKeys`: 눌린 키 중 우선순위 **Escape > Enter > Interact > TakeSheet > Discard > Undo > Unfold > Flip > Book > SkipGuide > StandUp > PageLeft > PageRight**의 가장 높은 키 하나만 본다. 그 키가 현재 상황에서 아무 의미가 없으면 그 프레임은 아무 일도 없다(false).

| 상황 | Escape | Enter | Interact (E) | TakeSheet (Space) | Discard (X) | Undo (Z/⌫) | Unfold (R) | Flip (F) | Book (B) | SkipGuide (G) | StandUp (Q) | PageLeft / PageRight (← / →) |
|---|---|---|---|---|---|---|---|---|---|---|---|---|
| Overlay Settlement | — | AcknowledgeSettlement | — | — | — | — | — | — | — | — | — | — |
| Overlay Result (또는 Mode Ended) | — | ConfirmNewRun | — | — | — | — | — | — | — | — | — | — |
| Overlay PauseMenu | ClosePause | RequestNewRun | — | — | — | — | — | — | — | — | — | — |
| Overlay ConfirmNewRun | ClosePause | ConfirmNewRun | — | — | — | — | — | — | — | — | — | — |
| Walking | OpenPause | — | Interact(candidate) (null이면 —) | — | — | — | — | — | — | — | — | — |
| Seated | — (끌기 취소는 Runtime) | Finish | — | TakeSheet | Discard | Undo | Unfold | Flip | ToggleBook | SkipGuide | StandUp | 책 펼침이면 TurnPageBy(∓2) |
| Bookshelf | CloseBook | — | CloseBook | — | — | — | — | — | CloseBook | — | — | TurnPageBy(∓2) |
| Counter | CloseCounter | — | CloseCounter | — | — | — | — | — | — | — | — | — |
| SleepConfirm | Sleep(false) | Sleep(true) | — | — | — | — | — | — | — | — | — | — |

(— = 의미 없음. 거부된 명령도 "무언가 했음"으로 true를 반환하고 메시지 규칙을 따른다.)

---

## C-180 방 (`Origami.Core.Room`) — R-004, F-002, CONTENT §6 (값은 DATA_STRUCTURE D-130)

```csharp
public readonly struct Box { public double MinX { get; } public double MinZ { get; } public double MaxX { get; } public double MaxZ { get; } public Box(double minX, double minZ, double maxX, double maxZ); }
public sealed class FurnitureSpec { public string Id { get; } public Vec2 Center { get; } public double Width { get; } public double Depth { get; } public double Height { get; } public bool Blocks { get; } }
public static class RoomLayout
{
    public const double MinX = -4, MaxX = 4, MinZ = -3, MaxZ = 3, WallHeight = 2.5;
    public const double CharacterRadius = 0.3, WalkSpeed = 3.0, InteractRange = 1.2, CharacterHeight = 1.6;
    public static Vec2 StartPosition { get; }        // (−1.6, 0.0), 동쪽(+x)을 봄
    public static Vec2 ChairPosition { get; }        // (2.5, 0.8) 앉은 위치
    public static Vec2 StandUpPosition { get; }      // (2.5, 0.2), 남쪽을 봄
    public static IReadOnlyList<FurnitureSpec> Furniture { get; }
    public static IReadOnlyList<Box> Obstacles { get; }      // Blocks인 가구의 바닥 상자
    public static Vec2 InteractPoint(string target);         // 모르는 대상 → ArgumentException
}
public static class RoomMotion
{
    public const double MaxSubstep = 0.05;
    public static Vec2 Step(Vec2 position, Vec2 move, double dt);
}
public static class Interaction
{
    public static string Nearest(Vec2 position);   // 범위 안 대상 ID, 없으면 null
}
```
- `Step`: dt ≤ 0 → position. move 성분을 [−1, 1]로 자르고 길이 > 1이면 정규화(대각선 같은 속도), 길이 < 1e-6 → position. dt를 ⌈dt / MaxSubstep⌉개 같은 조각으로 나눠 각 조각에서
  x를 먼저 `x + m.X·WalkSpeed·조각` 으로 옮기고 벽 [MinX + r, MaxX − r]로 자른 뒤, 장애물을 r만큼 넓힌 상자 안(경계 제외)에 들면 이동 방향의 상자 면(minX − r 또는 maxX + r)으로 되돌린다. 그다음 z를 같은 방식으로.
- `Nearest`: `InteractTargets.All` 순서로 거리 d를 구해 k = `Math.Round(d, 9, MidpointRounding.ToEven)` ≤ 1.2인 것 중 k 최소, 같으면 앞 순서(table > bookshelf > counter > bed). (Room은 Folding을 참조하지 않는다.)
- 기대: F-002 AC-02/03/04/04b의 수치가 `Step`만으로 나온다(dotnet). 예: 시작에서 move (1,0), dt 1.0 → x = 1.4. (−1.6, 2.0)에서 (−1,0) 2초 → x = −2.2.
- 입력 방어(구현에 있던 동작, 리뷰 ORIGAMI-014 W-3): dt > 600초 → 600초(`MaxSimulatedTime`, private), move의 NaN 성분 → 0. 계약 문구 보완이며 동작 변경 없음.
- 1인칭(ORIGAMI-023): **API 변경 없음.** `Step`의 move는 월드 (x, z) 방향 그대로이고, 시선 기준 → 월드 변환은 Runtime이 한다(C-193 3단계). "캐릭터" = 보이지 않는 몸, `CharacterRadius` 0.3은 몸 반지름. `CharacterHeight` 1.6은 1인칭에서 쓰지 않는다(눈높이 1.55는 Runtime `CameraRig.EyeHeight`). 새 월드 소품은 `Obstacles`를 늘리지 않는다(CONTENT §6.1 새 소품 규칙).

---

## C-190 Systems (`Origami.Runtime.Systems`) — 구현 012·019·022·025·028 (ORIGAMI-033 동기화)

```csharp
public static class Materials
{
    public static Material Lit(Color color);     // "Legacy Shaders/Diffuse" → "Standard" → Unlit 셰이더 (사용 가능 검사, 로그 없음) — 오버레이·대체 경로 전용
    public static Material Unlit(Color color);   // "Sprites/Default" → "UI/Default" → "Legacy Shaders/Diffuse". 색 > 1 허용 = 발광 카드(HDR)
    // ORIGAMI-023 추가 (구현 ORIGAMI-025):
    public const string TemplatePrefix = "MatTemplates/";             // = Editor TemplateMaterials.ResourcesPrefix
    public static bool HasTemplate(MaterialTemplate template);        // Resources에 템플릿이 있음
    public static Material FromTemplate(MaterialTemplate template, Color color);   // 복제본. 없으면 Lit(color) + 경고 1번
}
public enum MaterialTemplate { Plain = 0, Normal, MetalGloss, Fade, Paper }   // 이름 = Editor TemplateMaterials 이름("Plain", "Normal", …)
public static class MeshFactory
{
    public static Mesh Box(Vector3 size);                      // 중심 원점, 면마다 UV 0~1 (기존)
    public static Mesh Box(Vector3 size, float metresPerTile); // ORIGAMI-023 추가(구현 025): 월드 크기 UV — 면의 UV = 면 크기(m) / metresPerTile (질감이 늘어나지 않음). 노멀맵용 tangent 포함
    public static Mesh Quad(Vector2 size);                     // ORIGAMI-023 추가(구현 025): +z를 보는 1장 판(발광 카드·달빛 줄기·밤하늘·달력·꼬리표), UV 0~1
    public static Mesh Cylinder(float radius, float height, int segments = 24);   // 바닥 중심 원점
    public static Mesh Sphere(float radius, int segments = 16);
    public static Mesh Capsule(float radius, float height, int segments = 16);    // 1인칭 전환 후 미사용(삭제는 하지 않음)
}
```
- `GameObject.CreatePrimitive`·Collider·Rigidbody·Physics API 금지(ARCHITECTURE §7). 만든 Mesh/Material은 만든 컴포넌트가 `OnDestroy`에서 파괴.
- **템플릿 재질**(ARCHITECTURE §14.5): 빌드·테스트 실행 전에 Editor `TemplateMaterials`가 `Assets/Game/Scenes/Generated/Resources/MatTemplates/<이름>.mat`을 만든다.
  `FromTemplate`은 `new Material(Resources.Load<Material>(TemplatePrefix + 이름))`(복제, `hideFlags = DontSave`) 후 `_Color` = color. 키워드는 템플릿 것을 그대로 둔다.
  호출자는 질감(`mainTexture`, `_BumpMap`, `_MetallicGlossMap`)·`_Glossiness`·`_Metallic`·`mainTextureScale`만 바꾼다. **새 키워드를 켜지 않는다**(빌드에 그 변형이 없을 수 있음) — 다른 조합이 필요하면 architect 작업으로 템플릿을 추가한다.
  `Shader.Find("Standard")`는 쓰지 않는다. 캐시: 템플릿 원본은 정적 사전에 한 번 로드(파괴 금지), 복제본은 호출자 소유.

| 템플릿 | 키워드 | 쓰는 곳 (025·028, 월드 소품은 029) | 기본값 |
|---|---|---|---|
| `Plain` | 없음 | 질감만 있는 코드 상자, 놋쇠 띠(`_Metallic` 0.8·`_Glossiness` 0.55를 호출자가 설정) | 매끄러움 0.15 |
| `Normal` | `_NORMALMAP` | 벽돌·회벽·바닥 널·들보·문·창틀·벽난로·러그 | 0.2 |
| `MetalGloss` | `_NORMALMAP`, `_METALLICGLOSSMAP` | 금속 광택 맵이 있는 코드 소품(드묾) | `_GlossMapScale` 0.55 |
| `Fade` | `_ALPHABLEND_ON` (Standard Fade) | 유리판(코드로 만든 창 유리 등) | 0.9, 알파 0.3 |
| `Paper` | `_NORMALMAP` | 접는 종이(앞면·뒷면 submesh마다 복제, `_Color` = 지금의 앞/뒤 색), 진열 작품 | 0.1 |

- Standard는 **정점 색을 쓰지 않는다**. 종이의 접힌 선 어둡게 하기는 지금의 자국 선 오버레이(`Materials.Unlit`, C-191 `AddCreaseLines`)로 하고, 종이 메시의 정점 색에 기대지 않는다.
- 발광(램프 갓·불꽃·숯불·촛불·등불 유리·달 원판): `MeshFactory.Quad` + `Materials.Unlit(색 × 2~6)`. Standard `_EMISSION`은 쓰지 않는다(템플릿에도 없음).
- 이름 일치 검사: `MaterialTemplate` 값 이름 = `TemplateMaterials.All` 이름인지 보는 테스트(ORIGAMI-025, PlayMode에서 리플렉션으로 확인, QA 025 #8).

**ORIGAMI-025·028 구현 추가 (023 계약에 없던 공개 멤버 — 기존 멤버 변경 없음):**

```csharp
public static class Materials
{
    public static string TemplateKey(MaterialTemplate template);      // TemplatePrefix + 이름 (예 "MatTemplates/Paper")
    public const string BumpMapProperty = "_BumpMap", MetallicGlossMapProperty = "_MetallicGlossMap",
        GlossinessProperty = "_Glossiness", GlossMapScaleProperty = "_GlossMapScale";
    public const float PaperSmoothness = 0.1f;                        // CONTENT §6.5
    // FromTemplate 복제 + Resources 맵: albedoKey → mainTexture, normalKey → _BumpMap, metalGlossKey → _MetallicGlossMap
    // (null·없는 키는 건너뜀 — 평평해질 뿐 쓸 수 있음), _Glossiness = smoothness. 키워드를 켜지 않는다. 호출자 소유 (028)
    public static Material Textured(MaterialTemplate template, Color color, string albedoKey, string normalKey, float smoothness,
        string metalGlossKey = null);
    // 주인공 종이: Textured(Paper, color, ArtKeys.PaperFibreAlbedo, ArtKeys.PaperFibreNormal, 0.1), 이름 "Paper <RRGGBB>".
    // FoldTable(앞·뒤 submesh)과 판매대 진열 칸이 쓴다. 호출자 소유 (028)
    public static Material PaperSheet(Color color);
}
public static class MeshFactory
{
    // 월드 크기 UV + tangent의 세운 원기둥(장작·휴지통·초, 028): 옆 u = 호 길이 / tile, v = 높이 / tile, 뚜껑 (x, z) / tile
    public static Mesh Cylinder(float radius, float height, float metresPerTile, int segments = 24);
}
public sealed class RoomKit : IDisposable   // 028: 한 화면(WorkshopView)이 만든 코드 방 부품의 소유자
{
    public RoomKit(Transform root);
    public Transform Root { get; } public int MeshCount { get; } public int MaterialCount { get; }
    public Mesh Track(Mesh m); public Material Track(Material m); public Texture2D Track(Texture2D t);   // 소유 등록 (그대로 반환)
    public Material Lit(Color c); public Material Unlit(Color c);
    public Material Surface(MaterialTemplate template, Color tint, string albedoKey, string normalKey, float smoothness,
        string metalGlossKey = null);                                                                   // 소유한 Textured
    public GameObject Part(string name, Mesh mesh, Material mat, Vector3 localPosition, Quaternion localRotation,
        Transform parent = null, bool shadows = true);                                                  // 그림자 드리움·받음 기본
    public GameObject Box(string name, Vector3 size, Vector3 centre, Material mat, float metresPerTile, Transform parent = null);
    public GameObject BoxAlongX(…같은 인자…);   // 질감 v가 x 방향(가로 띠: 상인방·창턱), (y, x, z) 상자를 z축 90° 회전
    public GameObject BoxAlongZ(…같은 인자…);   // 질감 v가 z 방향(남북 들보), (x, z, y) 상자를 x축 90° 회전
    public GameObject Cylinder(string name, float radius, float height, Vector3 bottom, Material mat, float metresPerTile,
        Quaternion? rotation = null, Transform parent = null, int segments = 24);
    public GameObject Card(string name, Vector2 size, Vector3 centre, Quaternion rotation, Color color, Texture texture,
        Transform parent = null);                                                                       // Unlit 카드(HDR 허용), 그림자 없음
    public GameObject CombinedBoxes(string name, IReadOnlyList<(Vector3 size, Vector3 centre, float yaw)> boxes, Material mat,
        float metresPerTile, Transform parent = null);                                                  // 상자들을 메시 하나로(재질당 그리기 1번). 빈 목록 → null
    public void Dispose();                                                                              // 만든·등록한 메시·재질·질감 파괴 (멱등)
}
public static class Flicker   // 028: 고정 시드 흔들림 순수 함수 (R-001 — 규칙 상태와 무관)
{
    public static float Sample(int seed, float time, float minHz, float maxHz);   // [−1, 1]: 사인 3개(가중 0.5/0.3/0.2), 주파수·위상은 시드로. 비유한 time → 0, min > max → 바꿈
    public static float Scale(float baseValue, float amplitude, int seed, float time, float minHz, float maxHz);   // base × (1 + amp × Sample), ≥ 0
}
public static class NightSky   // 028: 창밖 하늘 질감 (CONTENT §6.6)
{
    public const int Width = 256, Height = 192, StarCount = 40, Seed = 28;
    public static readonly Vector2 MoonUv /* (0.76, 0.74) */; public const float MoonRadius = 0.04f, DuskHeight = 0.45f;
    public static readonly Color Top /* #070B16 */, Horizon /* #1C2A4A */, MoonColor /* #DDE6F5 */, Dusk /* #3A2A3F */;
    public static Texture2D CreateSky(Vector2? moonUv = null);   // 위 → 지평선 그라데이션 + 별 40개(고정 배치) + 달 원판. 호출자 소유
    public static Texture2D CreateDuskBand();                    // 저녁 띠 #3A2A3F: 아래 불투명 → DuskHeight에서 0. 호출자 소유
}
public static class NightLights   // 025 책상 구석 → 028 방 전체 (ARCHITECTURE §7 "조명" 표가 값의 요약)
{
    public const int PixelLightCount = 6, MaxShadowedLights = 2;
    public const float ShadowDistance = 12f, ShadowStrength = 0.9f, ReflectionIntensity = 0.1f;
    public static readonly Color Ambient;                          // #0A0806
    public const string DeskLampName = "DeskLamp", LampGlowName = "LampGlow", FireplaceName = "Fireplace",
        LanternName = "CounterLantern", CandleName = "BedCandle", AccentName = "TealAccent";
    public static readonly Vector3 PaperCentre /* (2.5, 0.75, 1.6) */, DeskLampPosition, LampGlowPosition, FirePosition, LanternPosition, CandlePosition;
    public const float DeskLampIntensity, DeskLampRange, DeskLampAngle, LampGlowIntensity, LampGlowRange,
        FireIntensity, FireRange, FireFlicker, FireMinHz, FireMaxHz, LanternIntensity, LanternRange,
        CandleIntensity, CandleRange, CandleFlicker, CandleMinHz, CandleMaxHz;   // (값 생략 — ARCHITECTURE §7 표)
    public const int FireSeed = 6, CandleSeed = 4;
    public static readonly Color DeskLampColor, FireColor, CandleColor, LanternColor, MoonColor /* 창 카드용, Light 없음 */, AccentColor;
    public static readonly Vector3 ProbeCentre /* (0, 1.25, 0) */, ProbeSize /* (8, 2.5, 6) */;
    public const int ProbeResolution = 128; public const float ProbeIntensity = 0.8f; public const string ProbeName = "RoomReflectionProbe";
    public sealed class Spec
    {
        public string Name { get; } public LightType Type { get; } public Vector3 Position { get; } public Quaternion Rotation { get; }
        public Color Color { get; } public float Intensity { get; } public float Range { get; } public float SpotAngle { get; }
        public bool Shadows { get; } public float Flicker { get; } public float FlickerMinHz { get; } public float FlickerMaxHz { get; }
        public int FlickerSeed { get; }
        public float IntensityAt(float time);                      // 흔들림이 없으면 Intensity, 있으면 Flicker.Scale(...)
    }
    public static IReadOnlyList<Spec> Lights { get; }              // 6행, 만드는 순서(DeskLamp, LampGlow, Fireplace, CounterLantern, BedCandle, TealAccent)
    public static Spec Find(string name);                          // 없으면 null
    public static Light Create(Spec spec, Transform parent);       // 그림자 빛 = Soft + ForcePixel, 나머지 None + Auto
    public static ReflectionProbe CreateReflectionProbe(Transform parent);   // 호출자가 방을 다 만든 뒤 RenderProbe() 한 번
    public static void ApplyGlobalSettings();                      // 품질·환경광·반사·안개 (값이 다를 때만 씀)
}
public sealed class PostVolume : MonoBehaviour   // 025 (값: ARCHITECTURE §7 "후처리 볼륨" 표)
{
    public const string ObjectName = "PostVolume"; public const int Layer = 0; public const float Priority = 10f;
    public const float PostExposure = 0.75f, Temperature = 5f, Saturation = -10f;
    public const float BloomIntensity = 1.5f, BloomThreshold = 1.5f, BloomSoftKnee = 0.5f;
    public const float VignetteIntensity = 0.4f, VignetteSmoothness = 0.4f;
    public const float AmbientOcclusionIntensity = 0.3f, AmbientOcclusionRadius = 0.25f;
    public static readonly Color VignetteColor;                     // #090604
    public PostProcessVolume Volume { get; } public PostProcessProfile Profile { get; }
    public ColorGrading Grading { get; } public Bloom Bloom { get; } public Vignette Vignette { get; } public AmbientOcclusion AmbientOcclusion { get; }
    public static PostVolume Create(Transform parent);              // 주인 WorkshopView. 프로필·설정은 OnDestroy에서 파괴
}
```
- `ArtKeys`(C-196 키 상수, 유일한 위치)는 밤 세트 모델 14개(`Models`)·질감 31개(`Textures`)·질감 반복 크기(`…Tile`, m)와 `RemovedSetPrefixes`(`Workshop/`, `Characters/`, `Surfaces/WoodFloor`, `Surfaces/PlasterWall` — 어떤 키도 이것으로 시작하지 않음, 시험)를 가진다(028).
- 값(세기·색·위치)은 계약이 아니라 조정 손잡이다 — 바꿀 때 ARCHITECTURE §7 표와 `Scripts/Systems/README.md`를 같이 고친다. 계약은 이름·개수·한도(빛 6, 그림자 ≤ 2, 반사 탐침 1번 렌더)다.
- 이 표면은 `Systems`가 Core·UnityEngine·PPv2만 참조한다는 규칙(ARCHITECTURE §2)을 지킨다. `Materials.PaperSheet`가 `ArtKeys`를 쓰는 것은 같은 모듈 안이다.

## C-191 접기 테이블 (`Origami.Runtime.Folding`) — F-005, F-006 AC-09

```csharp
public struct PointerFrame
{
    public bool HasPaperPoint; public Vector2 PaperPoint;         // 마우스가 가리키는 종이 평면 위 점 (종이 좌표). OrigamiApp이 ScreenToPaper로 채우거나 테스트가 직접 넣음
    public bool LeftDown, LeftHeld, LeftUp;                       // 왼쪽 버튼 (이번 프레임 눌림 / 누르고 있음 / 뗌)
    public bool RightHeld; public Vector2 RightDragDelta;         // 시점 회전 (픽셀)
    public float Wheel;                                           // mouseScrollDelta.y
    public bool LayerUp, LayerDown;                               // ] / [
    public bool Shift, Ctrl, Escape;
    public bool OverGui;                                          // 마우스가 IMGUI 버튼·책 위 (잡기·확대 금지)
}
public readonly struct FoldTableGuide { public Vec2 Grab { get; } public Vec2 Drop { get; } public Vec2 LineA { get; } public Vec2 LineB { get; } public bool IsCrease { get; } public FoldTableGuide(Vec2 grab, Vec2 drop, Vec2 lineA, Vec2 lineB, bool isCrease); }
public enum FoldTableChangeKind { None = 0, Replaced, Folded, Creased, Flipped }

public interface IFoldTableHost
{
    PaperState Sheet { get; }                      // 테이블 위 종이, 없으면 null
    bool InputEnabled { get; }                     // false면 FoldTable은 포인터를 무시하고 끌기를 취소 (앉음이 아님·덮개 열림)
    bool TryGetGuide(out FoldTableGuide guide);    // 튜토리얼 가이드가 보일 때만 true
    int ChangeSerial { get; }                      // 종이가 바뀔 때마다 증가
    FoldTableChangeKind ChangeKind { get; }        // 마지막 변화 종류
    PaperState ChangePrevious { get; }             // 마지막 변화 직전 상태 (뒤집기 애니메이션용, 없으면 null)
    bool Fold(Vec2 grab, Vec2 drop, bool mountain, int layers, out FoldError error);
    bool Crease(Vec2 grab, Vec2 drop, int layers, out FoldError error);
}

public sealed class FoldTable : MonoBehaviour
{
    public const string ObjectName = "FoldTable";
    public const float PaperScale = 0.1f;                         // 종이 1 = 0.1m
    public const float FoldDuration = 0.4f, CreaseDuration = 0.6f, FlipDuration = 0.6f;
    public void Bind(IFoldTableHost host);                        // null 가능(연결 해제)
    public void SetTablePose(Vector3 tableTopCenter);             // 종이 루트 위치 (기본 (2.5, 0.75, 1.6))
    public void ProcessFrame(PointerFrame pointer, float dt);     // 입력·미리보기·애니메이션·메시 갱신. 자체 Update 없음
    public bool ScreenToPaper(Camera camera, Vector2 screenPosition, out Vector2 paperPoint);   // 광선–평면(맨 위 겹 높이)
    public void GetSeatedCameraPose(out Vector3 position, out Quaternion rotation);          // 궤도(오른쪽 끌기·휠 확대) 결과의 월드 자세
    public void FinishAnimationNow();
    public bool IsDragging { get; } public bool IsAnimating { get; }
    public FoldGesture Gesture { get; }                           // 끄는 중이면 현재 끌기, 아니면 null
    public string CursorLabel { get; }                            // 끄는 중: Ctrl이면 FoldTexts.CreaseLabel, 아니면 LayerLabel. 그 밖 ""
    public SnapKind CurrentSnap { get; }                          // 끄는 중 놓기 자석 종류 (초록 표시)
    public bool GuideMarkersVisible { get; }                      // 노란 공·초록 원·빨간 점선이 렌더링 중 (host 가이드가 있을 때만)
    public int PaperVertexCount { get; }                          // 정적 종이 메시 꼭짓점 수 (테스트용)
    public int CreaseLineCount { get; }                           // 그려진 자국 선분 수 (MarkPieces 중 보이는 부분)
    public FoldError LastError { get; }                           // 마지막으로 놓았는데 무효였던 사유 (토스트용), 없으면 None
}
```
- 끌기: `LeftDown ∧ HasPaperPoint ∧ !OverGui ∧ InputEnabled ∧ !IsAnimating` → `FoldGesture.TryBegin`. 끄는 동안 `MoveTo`(가이드가 있으면 guideDrop 판), 휠/[ ] → `CycleLayers(±1)`(A2-8), 미리보기 = `Preview(sheet, Shift, Ctrl)`.
  `LeftUp` 또는 `!LeftHeld` → 미리보기가 유효하면 host.Fold/Crease(같은 인자), 아니면 LastError. `Escape` → 끌기 취소(host 호출 없음).
- host의 `ChangeSerial`이 바뀌면: 자기가 낸 Fold/Crease의 결과면 그 계획으로 애니메이션(접기 0.4초, 접었다 펴기 0.6초 = 접혔다 펴짐), `Flipped`면 `ChangePrevious`에서 0.6초 뒤집기, 그 밖은 즉시 다시 그림.
- 012 PlayMode 테스트는 `FoldSession`을 감싼 테스트 전용 host(테스트 폴더 안)로 `ProcessFrame`을 직접 부른다(프레임 대기 없음, dt를 넘김).

**ORIGAMI-028 구현 추가 (주인공 종이 재질, DECISIONS 2026-11-29 — 기존 멤버 변경 없음):**

```csharp
public sealed class FoldTable : MonoBehaviour
{
    public Material PaperFrontMaterial { get; }   // 앞(색) submesh: Materials.PaperSheet(앞 색). 정적 시트와 접히는 날개가 공유, 이 테이블이 소유·파괴
    public Material PaperBackMaterial { get; }    // 뒤(흰) submesh: Materials.PaperSheet(흰색). 템플릿이 없으면 둘 다 Materials.Lit 대체
    public const string SheetRendererStatic = "Static", SheetRendererFlap = "Flap";   // 시트 렌더러 이름(정적 시트, 접히는 날개)
}
```
- 종이 메시 submesh 2(가장자리 음영)는 `Materials.Unlit`. 다른 컴포넌트는 시트 렌더러의 재질을 바꾸지 않는다(025의 `WorkshopView` 이름 결합은 028에서 삭제).

**ORIGAMI-023 추가 (1인칭·월드 소품·효과음, 기존 멤버 변경 없음) — 구현 상태(ORIGAMI-036 동기화): `PaperToWorld`·`TryGetPaperWorldBounds`는 ORIGAMI-029가 구현했다. 계획했던 `PointerFrame.ScreenPosition`(029)과 `AnimationEndSerial`/`AnimationEndKind`(031)는 범위 제약으로 **만들지 않았다**(DECISIONS 2026-11-29 029·031 행). 대신 쓰는 방법은 아래:**

```csharp
public sealed class FoldTable : MonoBehaviour
{
    public Vector3 PaperToWorld(Vector2 paperPoint, int layer = 0);   // 종이 좌표 → 월드 (루트 + 로컬 (x, PaperMeshBuilder.LayerTop(max(0, layer)), y) × 0.1). 구현 029
    public bool TryGetPaperWorldBounds(out Bounds bounds);           // 테이블 위 종이의 월드 AABB (아래). 종이 없음 → false. 구현 029
    internal PointerFrame LastPointer { get; }                       // 029: 마지막 ProcessFrame의 포인터 (WorkshopView가 WorldProps에 넘김). 계약 아님
    internal int TopLayer { get; }                                   // 029: 보이는 종이의 맨 위 겹(종이 없음 0) = ScreenToPaper가 만나는 높이. 계약 아님
}
// PointerFrame: 위 첫 코드 블록의 필드 그대로 (ScreenPosition 없음)
```
- `PaperToWorld`: `SetTablePose`의 루트 기준. 종이 (x, y) → 로컬 (x, 높이, y) × 0.1(§7 좌표). 순수 계산(렌더러 경계를 읽지 않음) — 월드 소품(C-195)과 테스트가 쓴다.
- `TryGetPaperWorldBounds`: 조각 꼭짓점(`Facet.World`)의 최소·최대 → 월드. 대상 = 지금 종이 + 애니메이션 중이면 그 시작 모양(움직이는·정지 조각) + 끄는 중 유효한 미리보기의 결과(`Moved`). y 범위는 가장 낮은 겹 바닥(`LayerBottom`) ~ 가장 높은 겹 위(`LayerTop`). 호출자가 여유(+0.01 m)를 더한다(C-195 겹침 규칙).
- **만들지 않은 멤버 대신**:
  - 책상 책 클릭(C-195)은 `ScreenPosition` 대신 카메라 위치에서 `PaperToWorld(pointer.PaperPoint, TopLayer)`를 지나는 광선을 쓴다. `PaperPoint`는 `ScreenToPaper`가 같은 마우스 광선으로 만든 점이라 같은 광선이다(광선이 종이 평면을 아래로 만나지 않으면 `HasPaperPoint` = false → 책 클릭 없음).
  - 효과음(C-197)의 "접기 애니메이션 끝"은 기존 `IsAnimating`으로 판단한다: Folded/Creased 수락 → 소리 대기, `IsAnimating == false`인 첫 관찰에서 요청(`FinishAnimationNow`도 다음 관찰에서 끝으로 보임). 새 신호 없음.
- **잡기 우선**(F-007 AC-06, DECISIONS 2026-11-29): 왼쪽 누름이 들어온 프레임에 `ProcessFrame` 뒤 `IsDragging == true`면 그 누름은 접기 잡기다. 책상 위 책 클릭(C-195)은 그 누름을 무시한다. 새 멤버 없이 이 순서로 정한다.

```csharp
public static class PaperMeshBuilder   // Fold3DSpike PaperMeshBuilder/OverlayBuilder/SphereMesh 이식 (네임스페이스 변경, Build 인자 형식 1곳 변경 + 자국 선 그리기)
{
    public const float BaseY = 0.003f, LayerGap = 0.0035f, Thickness = 0.002f;
    public static float LayerTop(int layer); public static float LayerBottom(int layer);
    public static Vector3 Identity(double x, double z, float y);
    public static Mesh NewMesh(string name);
    public static float Build(Mesh mesh, IReadOnlyList<Facet> facets, VertexXform xf, bool topOnly, bool edges, float yOffset, Color edgeColor);
    //   시험판은 IList<Facet>. Core v2가 IReadOnlyList<Facet>를 내주므로 IReadOnlyList로 바꿈 (ORIGAMI-012 N-2). 동작 같음:
    //   facets(null = 빈 메시)를 xf(null = Identity)로 옮겨 채우고 가장 낮은 꼭짓점 y(비면 0)를 돌려줌. mesh null → ArgumentNullException
    // 추가:
    public static void AddCreaseLines(OverlayBuilder overlay, PaperState state, float halfWidth, Color color);   // DropSnap.MarkPieces의 보이는 부분만
}
```

## C-192 책 화면 (`Origami.Runtime.Book`) — F-007, F-008

```csharp
public interface IBookHost
{
    int CurrentPage { get; }                         // 펼침 왼쪽(짝수) 쪽
    IReadOnlyList<string> OwnedModelIds { get; }
    int Money { get; }
    void TurnPage(int page);                         // ScreenFlow.TurnPage
    void BuyPage(string modelId);                    // ScreenFlow.BuyPage
}
public sealed class BookPanel : MonoBehaviour
{
    public void Bind(IBookHost host);
    public void Prepare();                           // 현재 펼침의 BookPage 2개와 텍스처를 준비 (OnGUI 밖에서 호출 가능, 캐시)
    public void Draw(Rect area);                     // OnGUI 안에서만. 두 쪽·목차 버튼·사기 버튼·← → 버튼
    public BookPage LeftPage { get; } public BookPage RightPage { get; }     // 마지막 Prepare 결과 (오른쪽이 없으면 null — 43쪽 다음)
    public Texture2D DiagramTexture(int page);       // 그 쪽의 도해/실루엣 텍스처, 그림 없는 쪽 null
    public void ClickContents(string modelId);       // 목차 항목 버튼과 같은 동작: host.TurnPage(CoverPage)
    public void ClickBuy(string modelId);            // 사기 버튼과 같은 동작: host.BuyPage
    public void ClickTurn(int delta);                // ← → 버튼과 같은 동작: host.TurnPage(CurrentPage + delta)
}
public static class DiagramRaster
{
    public static Texture2D Render(StepDiagram diagram, int size);    // 직전 상태(겹 순서대로 앞면 색/뒷면 흰색, 경계선, 자국 선) + 접는 선(골/산/접었다 펴기) + 화살표 + "위 n겹" + 기준점 원
    public static Texture2D RenderShape(PaperState shape, double rotationDeg, bool grey, int size);   // 표지 실루엣·완성 그림
}
```
- 버튼 핸들러는 `Click…` 메서드만 부른다(테스트가 같은 메서드를 직접 호출). 텍스처는 `(쪽, 보유 목록)` 키로 캐시하고 `OnDestroy`에서 파괴.
- 의존(ORIGAMI-013 구현, ARCHITECTURE §2): `Origami.Core.Book`·`Catalog`·`Folding`·`Geometry`(도해 래스터화)와 `Origami.Runtime.UI.KoreanFont`(글꼴, `Draw` 안에서만).
  `Origami.Core.Game`·`Screens`는 모른다 — 상태는 `IBookHost`로만 받는다.
- 책 화면 표시 문구는 `internal static class BookTexts`(`Scripts/Book/`)에 있다(DECISIONS, ORIGAMI-013 W-1). CONTENT §3 고정 문장
  (`봉인됨 — 표지에서 페이지를 사세요`, `판매대에서 기본 N원`, 목차 `보유` / `N원`)은 명세를 그대로 복사하고 PlayMode 테스트가 자기 문자열로 확인한다.
  그 밖 라벨(`난이도 ★…`, `동작 N번`, `기법: …`, `기본가 N원`, `페이지 가격 N원`, `가진 돈 N원`, 접기 종류·`위 n겹` 표기, 기호 설명, `← 앞`/`뒤 →`, `사기`, `목차`, `접기 기호`, `이름 완성`, 쪽 번호)은 표시 전용이다.
  게임 규칙 문구(거부·판정·정산·HUD)는 계속 Core `GameTexts`/`FoldTexts`(C-170, C-108).
- ORIGAMI-023: **API 변경 없음.** 1인칭·책상 책 클릭은 `ScreenFlow.ToggleBook`으로 들어오고(C-195), `BookPanel`은 스킨(029)만 바뀐다.

## C-193 공방 통합 — 1인칭 (`Origami.Runtime.Gameplay`) — F-002, F-003 AC-05~07 (ORIGAMI-023 개정, 구현 ORIGAMI-027 1인칭 · ORIGAMI-028 강조 모양·흔들림)

1인칭, 몸 없음(GAME_DESIGN "시점과 공간", F-002). `CharacterView`·`CharacterClips`는 ORIGAMI-027에서 **삭제**했다. Core는 바꾸지 않는다(C-180·C-150·C-171 그대로).
구현 상태(ORIGAMI-036 동기화): 아래 멤버는 모두 코드에 있다. ORIGAMI-029·031의 차이(DECISIONS 2026-11-29 029·031 행):
`WorldProps`는 `OrigamiApp`이 아니라 `WorkshopView`의 자식이고(`app.Workshop.WorldProps`), `SoundBoard`는 자식이 아니라 앱 GameObject의 컴포넌트다(`app.Sound`).

```csharp
public struct InputFrame
{
    public Vector2 Move;        // 시선 기준(변경): x = 오른쪽(D/→ +1, A/← −1), y = 앞(W/↑ +1, S/↓ −1). 반대 키 동시 = 0
    public Vector2 Look;        // 추가: (Δ요°, Δ피치°) = 마우스 축 × InputReader.LookSensitivity. +x = 오른쪽(요 +), +y = 위(피치 +). 세로 반전 없음
    public bool Unfocused;      // 추가: 창이 포커스를 잃음. InputReader = !Application.isFocused. 테스트는 true를 넣어 F-002 AC-09를 흉내 낸다
    public GameKeys Keys;       // 그대로
    public PointerFrame Pointer;   // 그대로 (C-191, ScreenPosition은 만들지 않음)
}
public static class InputReader
{
    public const float LookSensitivity = 2.0f;   // 도 / 축 단위 (레거시 "Mouse X"/"Mouse Y" = 픽셀 × 0.1). 고정값 하나, 설정 메뉴 없음
    public static InputFrame Read(OrigamiApp app);   // 레거시 Input만. Look은 app.CursorLocked일 때만 채움(그 밖 0)
}
public static class CursorPolicy   // 새 파일 Scripts/Gameplay/CursorPolicy.cs
{
    public static bool Locked(WorkshopMode mode, Overlay overlay);   // mode == Walking && overlay == Overlay.None
    public static void Apply(bool locked);                           // Cursor.lockState = locked ? Locked : None; Cursor.visible = !locked
}

public sealed class OrigamiApp : MonoBehaviour
{
    public const string ObjectName = "[Origami]";
    public const float PitchLimit = 80f;                       // 피치 [−80, 80]
    public const float AimDistance = 3.0f;                     // 가운데 점 금색 판정 최대 거리 (m)
    public static OrigamiApp Instance { get; }                 // 그대로
    public static OrigamiApp EnsureInstance();                 // 그대로
    public ScreenFlow Flow { get; }                            // 그대로
    public FoldTable Table { get; } public BookPanel Book { get; }
    public CameraRig CameraRig { get; } public WorkshopView Workshop { get; }
    // WorldProps는 여기 없음 → Workshop.WorldProps (C-195, 029)
    public SoundBoard Sound { get; }                           // 추가 (C-197, 구현 031): 이 GameObject의 컴포넌트 (자식 아님)
    // 삭제: CharacterView Character
    public Vector2 CharacterPosition { get; }                  // 보이지 않는 몸의 바닥 위치 (x, z) — 이름은 테스트 호환으로 유지
    public float CharacterYaw { get; }                         // 도 [0, 360), 0 = 북(+z), 90 = 동(+x). 이제 시선 요
    public float CharacterPitch { get; }                       // 추가: 도 [−80, 80], + = 위
    public bool CursorLocked { get; }                          // 추가: 이번 프레임에 적용한 잠금 = !frame.Unfocused ∧ CursorPolicy.Locked(mode, overlay)
    public string InteractCandidate { get; }                   // 그대로: Walking ∧ Overlay None일 때 Interaction.Nearest(R-004), 그 밖 null
    public bool CrosshairVisible { get; }                      // 추가: Walking ∧ Overlay None (F-003 AC-05)
    public bool CrosshairOnTarget { get; }                     // 추가: 후보가 있고 CameraRig.CentreRay가 후보 상자(WorkshopView.TryGetTargetBounds)와 AimDistance 안에서 만남
    public void ProcessFrame(InputFrame frame, float dt);      // Update는 ProcessFrame(InputReader.Read(this), Time.deltaTime)만
    public void SetCharacterPosition(Vector2 xz, float yaw);   // 그대로 (피치 0)
    public void SetCharacterPose(Vector2 xz, float yaw, float pitch);   // 추가 (테스트·배치, 피치는 ±80으로 자름)
}
public sealed class FoldHostAdapter : IFoldTableHost { public FoldHostAdapter(ScreenFlow flow); }   // 그대로
public sealed class CameraRig : MonoBehaviour
{
    public const float EyeHeight = 1.55f, WalkFieldOfView = 60f, SeatedFieldOfView = 50f, BlendDuration = 0.6f;
    public const float WalkNearClip = 0.1f, SeatedNearClip = 0.01f;
    // 삭제: WalkOffset, LookOffset, FollowSharpness, SitTransition (3인칭 추적)
    public void Tick(float dt);
    public bool InSeatedView { get; }                          // 앉음 ∧ 전환 끝
    public bool Blending { get; }                              // 추가: 앉기·일어서기 0.6초 전환 중
    public Ray CentreRay { get; }                              // 추가: 마지막 Tick 뒤 카메라의 화면 가운데 광선 (ViewportPointToRay(0.5, 0.5))
}
public sealed class WorkshopView : MonoBehaviour
{
    public void Refresh(GameSnapshot snapshot);                // 그대로
    public int DisplayedPieceCount { get; } public int TrashBallCount { get; }   // 그대로
    public bool TryGetTargetBounds(string target, out Bounds bounds);   // 추가: 상호작용 대상의 월드 상자 (아래)
    public void SetHighlight(string target);                   // 추가: 강조할 대상 (null = 없음)
    public string Highlighted { get; }                         // 추가: 지금 강조 중인 대상, 없으면 null
    public void Tick(float dt);                                // 추가(028): 흔들림 시계 진행(음수·NaN·무한 → 0) + 벽난로·촛불 세기·불꽃 카드 크기 적용. 주인이 프레임마다 1번 (7단계)
                                                               //   029: 이어서 WorldProps 프레임(아래 7단계). 흔들림이 멈춰 있어도(FlickerFrozen) 소품은 dt로 움직임
    public WorldProps WorldProps { get; }                      // 추가(029, C-195): 자식 "WorldProps". 부모 OrigamiApp을 찾으면 Bind(app.Flow, app.Table)
    // UpdateCutaway(Vector2)는 삭제 (닫힌 방, 걷기 중 문 가림 없음 — CONTENT §6.2)
}
```

### CursorPolicy 진리표 (F-002 AC-08: 12칸, 테스트가 모두 단언)

| `WorkshopMode` \ `Overlay` | `None` | `PauseMenu` | `ConfirmNewRun` | `Settlement` | `Result` |
|---|---|---|---|---|---|
| `Walking` | **true** | false | false | false | false |
| `Seated` | false | false | false | false | false |
| `Bookshelf` | false | false | false | false | false |
| `Counter` | false | false | false | false | false |
| `SleepConfirm` | false | false | false | false | false |
| `Ended` | false | false | false | false | false |

- 설계 표의 "덮개 열림" 열 = `Overlay != None` 네 가지 모두(테스트는 6 모드 × 5 덮개 값 = 30칸을 단언하므로 12칸을 포함한다). 정의되지 않은 enum 값 → false.
- 함수는 모드·덮개만 본다(전환 중 여부·포커스는 입력이 아님). 포커스는 `OrigamiApp`이 덮어쓴다: `CursorLocked = !Unfocused ∧ Locked(...)`. `Apply`는 값이 바뀐 프레임에만 부른다(배치 모드에서도 예외 없음).

### `ProcessFrame` 순서 (구현 027, 7단계 `Tick` 028, 소품 029, 소리 031)

0. **포커스**: `frame.Unfocused`이면 이 프레임의 `Move`·`Look` = 0, `CursorLocked = false`(같은 프레임에 풀림, AC-09). 키·포인터는 그대로 처리한다(덮개 버튼은 커서가 풀려 있어야 누를 수 있음).
1. 키: 그대로(덮개가 없고 `Table.IsDragging`이면 키를 넘기지 않음, 아니면 `Flow.ProcessKeys(frame.Keys, InteractCandidate)`).
   책 닫기·Esc(DECISIONS 2026-11-29 책 닫기 정정 두 행, Core `ScreenFlow.ProcessKeys`): 앉음에서 책 = B(`ToggleBook`) 또는 오른쪽 "책" 버튼(`ToggleBook`), 책상 책 클릭(C-195). 앉음의 Esc는 `ProcessKeys`가 무시하고 `PointerFrame.Escape`로 테이블 끌기만 취소한다(책·일시정지와 무관). 책장에서는 Esc·E·B 또는 "닫기" 버튼 = `CloseBook`. 일시정지는 걷는 중 Esc.
2. 모드 변화(`SyncMode`): Walking → Seated = 몸을 `RoomLayout.ChairPosition`(2.5, 0.8)으로, 카메라 앉기 전환 시작. Seated → Walking(`Stand`) = 몸 (2.5, 0.2), 요 180, 피치 0, 일어서기 전환 시작. 새 날·새 런 = 몸 (−1.6, 0.0), 요 90, 피치 0, 카메라 즉시(전환 없음). 책장·판매대·잠자기 확인 = 몸·시선 그대로.
3. 걷기: `Walking ∧ Overlay None ∧ !CameraRig.Blending ∧ !Unfocused`일 때만.
   시선: `CursorLocked`이면 요 = (요 + Look.x) mod 360(음수 → +360), 피치 = clamp(피치 + Look.y, −80, 80).
   이동: 요 ψ(라디안)에서 앞 = (sin ψ, cos ψ), 오른쪽 = (cos ψ, −sin ψ) — 월드 move = Move.x·오른쪽 + Move.y·앞(피치는 쓰지 않음) → `RoomMotion.Step(pos, move, dt)`(길이 > 1 정규화는 Core가 함 → 대각선 같은 속도). 실제 움직인 거리 = |새 위치 − 이전 위치|(발소리 C-197).
4. `Table.ProcessFrame`(포인터는 앉음일 때만, 그대로).
5. `CameraRig.Tick(dt)`(`CameraRigSuspended`이면 건너뜀, 그대로).
6. 조준·강조: 후보 = `InteractCandidate`. `Workshop.SetHighlight(후보)`. `CrosshairOnTarget = 후보 ≠ null ∧ TryGetTargetBounds(후보, out b) ∧ b.IntersectRay(CentreRay, out d) ∧ d ≤ AimDistance`(광선 시작이 상자 안이면 맞음).
7. `Workshop.Refresh`(스냅샷 참조가 바뀌었을 때, 안에서 `WorldProps.Show(snapshot)`), `Workshop.Tick(dt)`(흔들림, 028). `Workshop.Tick`이 끝에서 `WorldProps.Refresh(Table.LastPointer, CameraRig.Camera, dt)`를 부른다(C-195: 소품 갱신·겹침 피하기·책상 책 클릭, 029). `OrigamiApp`은 `WorldProps`를 직접 부르지 않는다.
8. `Sound.UseListener(CameraRig.Camera)` → `Sound.Observe(WalkedLastFrame)` → `Sound.Tick(dt)`(C-197, 031). `WalkedLastFrame`(internal) = 3단계에서 실제로 움직인 거리(걷지 않은 프레임 0).
9. `CursorPolicy.Apply(CursorLocked)`(바뀐 때), GUI `Refresh(dt)`.

- 이 순서와 `dt` 주입 때문에 PlayMode 테스트는 `ProcessFrame`을 정해진 dt(예: 0.02초 × 50번 = 1초)로 불러 F-002·F-003 수치를 검증한다. 테스트는 `InputReader`를 쓰지 않는다(배치 모드에서 `Application.isFocused`가 false일 수 있음).

### 카메라 (`CameraRig.Tick`)

- 걷기(전환 아님): 위치 = (x, 1.55, z) **정확히**(추적·지연·흔들림 없음), 회전 = `Quaternion.Euler(−피치, 요, 0)`(roll 0), FOV 60, 가까운 자르기 0.1.
- 앉기 전환: 시작 = 전환 시작 프레임의 카메라 자세·FOV, 목표 = `Table.GetSeatedCameraPose`(매 프레임 다시 읽음)·FOV 50. s = smoothstep(t / 0.6) = 3u² − 2u³로 위치 `Lerp`, 회전 `Slerp`, FOV `Lerp`. 가까운 자르기는 전환 시작부터 0.01.
- 일어서기 전환: 시작 = 앉은 자세, 목표 = (2.5, 1.55, 0.2)·요 180·피치 0·FOV 60, 같은 smoothstep. 끝나면 가까운 자르기 0.1.
- `Blending` 동안 시선·이동 입력은 무시(3단계). F-003 AC-06: 0.3초 시점 위치는 시작·도착 모두에서 0.05m보다 멀다(smoothstep 0.5 지점).
- Bootstrap 카메라(직교)는 처음 Tick에서 원근으로 바꾼다(그대로).

### 대상 선택 — 물리 없음, `Bounds.IntersectRay` (critique A10)

- `TryGetTargetBounds(target)`: Core `RoomLayout.Furniture`의 바닥 상자 × 높이(바닥 y 0 ~ `Height`)로 만든 월드 `Bounds`. `table`은 테이블 상자와 `chair` 상자의 합. 모르는 대상·null → false. **렌더러 경계가 아니라 Core 수치**라서 모델이 바뀌어도 같고, 테스트가 dotnet 수치로 계산할 수 있다.
- E 대상은 시선과 상관없이 R-004(`Interaction.Nearest`)다(GAME_DESIGN 표현 결정 1). 광선은 점의 색·크기만 바꾼다.
- 강조(상태 027, 모양 028): 대상 렌더러의 `MaterialPropertyBlock` `_Color` = 기본 색 × **(1.25, 1.145, 1.02)**(= 밝기 +25 %, `#FFC27A` 쪽 35 %, CONTENT §6.3). 기본 색은 그 렌더러의 색 보정 값(예: 책상 (0.80, 0.74, 0.70)) — 공유 머티리얼 수정 금지. `table` 강조 = 책상 + 의자.

### 테스트 훅 정리 (F-002·F-003·F-014 QA ORIGAMI-021)

| 확인할 것 | 훅 |
|---|---|
| 포커스 잃음 (F-002 AC-09) | `InputFrame.Unfocused = true` → 같은 프레임 `CursorLocked == false`, 위치 ±0.01 정지. 다음 프레임 `false`로 → 다시 잠금 |
| 시선 (AC-07) | `InputFrame.Look`, `CharacterYaw`, `CharacterPitch` |
| 커서 표 (AC-08) | `CursorPolicy.Locked` 표 테스트 + `CursorLocked`(실제 진행) |
| 카메라 (AC-06, F-003 AC-06) | `Camera.main`(또는 리그 카메라) 위치·회전·FOV, `CameraRig.Blending`, `InSeatedView` |
| 가운데 점·강조 (F-003 AC-05) | `CrosshairVisible`, `CrosshairOnTarget`, `Workshop.Highlighted`, 화면 문구 `OrigamiGui.VisibleLines` |
| 효과음 (F-014) | `Sound.Requests`, `Sound.Count(id)`, `Sound.LoopSource(id)` (C-197) |
| 스크린숏 상태 | 내부 `DebugApplyState(seated, sheet, day, displayPieces = 0)`(029: 판매대 진열 작품 0..5를 공개 명령으로 채움, DECISIONS 2026-11-29 029 범위 행 — 가격표가 CI 샷에 보이게. 끝에서 `Sound.Rebaseline()` = 무음), `CameraRigSuspended`(그대로, C-198), `WorkshopView.FlickerFrozen`(internal, 028) |
| 월드 소품 (029) | `Workshop.WorldProps`의 보기들(C-195), internal `WorldProps.BookClicks`·`BookPressed`, `FoldTable.LastPointer`·`TopLayer` |
| 조명·방 (028) | internal `WorkshopView.Lights`·`DeskLamp`·`FireLight`·`Post`·`Probe`·`ReflectionRenderCount`·`FlickerTime`·`LoadedModelKeys`·`TintOf`/`BaseTintOf` (`InternalsVisibleTo("Origami.Tests.PlayMode")`로 시험이 읽음, 계약 아님 — 바꿔도 계약 변경이 아니지만 그 시험을 같이 고친다) |

## C-194 `OrigamiGui` (`Origami.Runtime.UI`) — 유일한 `OnGUI` (ORIGAMI-023 개정, 구현 ORIGAMI-027 가운데 점·걷기 안내 · ORIGAMI-029 HUD·스킨 · ORIGAMI-034 화면 크기 맞춤)

```csharp
public sealed class OrigamiGui : MonoBehaviour
{
    public void Bind(OrigamiApp app);                      // 그대로
    public IReadOnlyList<string> VisibleLines { get; }     // 그대로: 마지막 Refresh의 화면 문구(HUD·안내·토스트·덮개) — 테스트용
    public void Refresh(float dt);                         // 그대로
    public bool PointerOverGui(Vector2 screenPosition);    // 그대로
    public string HudMoneyText { get; }                    // 추가(구현 029): 왼쪽 아래 동전 옆 숫자. 걷기·앉음 ∧ 덮개 없음 → 돈(예 "20"), 그 밖 ""
}
```
- **걷기·앉음 화면 HUD = 동전 아이콘 + 돈 숫자 한 줄**(F-013 AC-03). `VisibleLines`의 HUD 부분은 그 숫자 한 줄뿐이고, "일차"·"남은 종이"·"인기"가 들어간 줄은 어떤 걷기·앉음 시점에도 없다.
  `GameTexts`·`HudData`(Core)는 바꾸지 않는다 — GUI가 `HudData.Lines`를 그리지 않고 `Snapshot.Money`만 쓴다. 앉음의 "접은 횟수 N · 자국 N" 줄과 버튼, 커서 옆 겹 표시, 안내·토스트·덮개는 그대로.
- 걷기 안내 둘째 줄 "마우스: 둘러보기"는 Runtime 표시 문구 `WorkshopTexts.LookHint`(internal const, `Scripts/UI/WorkshopTexts.cs` — 029가 `OrigamiGui`에서 옮김, 리뷰 027 W-1). 시험은 상수를 읽는다.
- **화면 크기 맞춤(ORIGAMI-034, 리뷰 029 W-7)**: 규칙 하나 = internal `GuiLayout`(순수 함수). GUI 단위 = 화면 높이의 1/720(`GuiLayout.Scale` = min(높이 / `RefHeight` 720, 폭 / `MinWidth` 960) — 4:3보다 좁은 화면에서만 폭이 정함), `GUI.matrix` 균등 배율로 적용. GUI 공간 = 화면 전체(`GuiLayout.Space`, 높이 ≥ 720·폭 ≥ 960, 예 1920×1080 → 1280×720)이고 모든 상자는 화면 가장자리에 붙는다. 글은 자르지 않고 `GuiLayout.Wrap`으로 상자 폭에 맞춰 줄을 바꾼다. 위치·크기 상수는 계약이 아니다(`Scripts/UI/README.md`).
- 가운데 점: `app.CrosshairVisible`일 때만. 지름 = 4 × Screen.height / 1080 px, `#E9E7E1`·불투명도 0.8. `app.CrosshairOnTarget`이면 8 × Screen.height / 1080 px, `#F9CA20`. 화면 정가운데(GUI.matrix 배율과 무관하게 화면 픽셀로 계산).
- 스킨(029): 코드로 만든 `GUISkin` 하나(plan D6: 호두색 패널 `#2E170A` 92%, 놋쇠 1px 테두리 `#EFDDA1`, 글 `#E9E7E1`, 제목 금색, 책·대화 패널 종이색 `#E9E2D0`). 모든 한글은 `KoreanFont.Get`(그대로). IMGUI는 PPv2 뒤에 그려지므로 빛 번짐·색 보정을 받지 않는다(의도).
- 그리기 순서(그대로 + 점): HUD(동전·돈) → 가운데 점 → 앉음 버튼 → 책 → 커서 옆 겹 표시 → 토스트 → 덮개.

## C-195 월드 소품 보기 (`Origami.Runtime.World`, 새 폴더 `Scripts/World/`) — F-007 AC-06, F-010 AC-06, F-011 AC-07, F-013 AC-03 (ORIGAMI-023 신설, 구현 ORIGAMI-029, ORIGAMI-036 동기화)

방 안 물건이 정보를 보여 준다(CONTENT_SPECS §6.7). **기존 Core 읽기 API만** 쓴다 — Core 변경 0(025~029는 `git diff --stat Core/`가 비어야 함). 글자는 숫자(0~9)·"×"·"."와 아이콘만, 코드로 그린 `Texture2D`(쪽마다 캐시, `OnDestroy`에서 파괴).
028이 만든 것(029가 이어서 씀): 칠판 판 (2.5, 1.65, −2.97) 0.80 × 0.55, 앞면 z = −2.98, 책상 위 소품 배치(`Scripts/Gameplay/README.md`), 시트 재질은 `FoldTable` 소유(C-191). 연출 값은 `Scripts/World/README.md`.

**소유 (029 구현, DECISIONS 2026-11-29 029 범위 행)**: `WorldProps`는 `OrigamiApp`이 아니라 `WorkshopView`의 자식 GameObject `WorldProps`다(`app.Workshop.WorldProps`). `WorkshopView`가 부모 `OrigamiApp`(`GetComponentInParent`)을 찾으면 한 번 `Bind(app.Flow, app.Table)`, `Refresh(snapshot)`에서 `Show`, `Tick(dt)`에서 `Refresh(app.Table.LastPointer, app.CameraRig.Camera, dt)`를 부른다(C-193 7단계). 앱 없이 만든 `WorkshopView`(시험)는 스냅샷만 보여 준다. World는 Gameplay를 모른다.

```csharp
public enum PropPlacement { Home = 0, Slid, Hidden }
public static class PropSlide                                  // 겹침 피하기 순수 규칙 (시험용 공개)
{
    public static PropPlacement Target(Rect? paper, Rect home, int outward, float limitOffset, out float offset);
    public static float Step(float current, float target, float speed, float dt);
}
public sealed class WorldProps : MonoBehaviour
{
    public const float PaperMargin = 0.01f;                    // 종이 경계 여유 (m)
    public const float BookMinX = 1.875f, StackMaxX = 3.1f;    // 밀려날 수 있는 끝(책상 끝 1.8 / 3.2 − 소품 반폭)
    public const float SlideSpeed = 3.0f;                      // m/s (가장 긴 밀림 0.405m < 0.15초)
    public void Bind(ScreenFlow flow, FoldTable table);        // WorkshopView가 한 번 (Gameplay 타입을 받지 않음 — 순환 없음). 둘 다 null 가능
    public void Show(GameSnapshot snapshot);                   // 스냅샷 참조가 바뀐 때만 각 보기에 (null → 1일·종이 0·가격표 0)
    public void Refresh(PointerFrame pointer, Camera camera, float dt);   // C-193 7단계: Show(flow 스냅샷) → 겹침 피하기 → 책 클릭 → 가격표 튀어나옴. camera = 리그 카메라(null → 책 클릭 없음)
    public CalendarView Calendar { get; } public PaperStackView PaperStack { get; } public DeskBookView DeskBook { get; }
    public PriceTagsView PriceTags { get; } public BoardView Board { get; }
}
public sealed class CalendarView : MonoBehaviour   { public static readonly Vector3 HomeCentre; /* (3.99, 1.50, 0.0) */ public int ShownDay { get; } public int CrossCount { get; } public int CircledCell { get; } public bool HasStar { get; } public Vector3 Center { get; } public void Show(int day); }
public sealed class PaperStackView : MonoBehaviour { public static readonly Vector3 HomeCentre; /* (2.72, 0.76, 1.6) */ public int SheetCount { get; } public string TagText { get; } public Vector3 TagCenter { get; } public PropPlacement Placement { get; } public float Offset { get; } public Bounds Bounds { get; } public static Rect HomeFootprint { get; } public void Show(int sheetsLeft); }
public sealed class DeskBookView : MonoBehaviour   { public static readonly Vector3 HomeCentre, Size; /* (2.28, 0.765, 1.6), (0.15, 0.03, 0.21) */ public Vector3 Center { get; } public Bounds Bounds { get; } public PropPlacement Placement { get; } public float Offset { get; } public static Rect HomeFootprint { get; } public bool HitTest(Ray ray); }
public sealed class PriceTagsView : MonoBehaviour  { public const int SlotCount = 5; public int TagCount { get; } public IReadOnlyList<string> Texts { get; } public IReadOnlyList<int> Stars { get; } public IReadOnlyList<bool> PopularPrice { get; } public void Show(GameSnapshot s); public void Tick(float dt); }
public sealed class BoardView : MonoBehaviour      { public string ShownModelId { get; } public string MultiplierText { get; } public void Show(string modelId); }
```
- 각 보기의 그 밖 공개 상수(크기·위치·튀어나옴 0.2초 등)는 코드가 정본이고 계약이 아니다(`Scripts/World/README.md`).

| 보기 | 자료 (Core 읽기 API) | 바뀌는 때 | 규칙 |
|---|---|---|---|
| 달력 | `Snapshot.Day` | `Day`가 바뀐 프레임 | `CrossCount` = Day − 1(칸 1..Day−1에 X), `CircledCell` = Day, 7칸에 별 아이콘(`HasStar`), 위치 (3.99, 1.50, 0.0) 동쪽 벽(§6.7의 3.95에서 허용 ±0.05 안, 벽 4.0에서 1 cm) |
| 종이 더미 | `Snapshot.SheetsLeft` (0..5) | 스냅샷이 바뀐 프레임(`TakeSheet` 다음 프레임 안) | `SheetCount` = SheetsLeft, `TagText` = 그 숫자(0이면 "0"), 집 위치 (2.72, 0.76, 1.6), 꼬리표 z = 1.47 |
| 책상 책 | `Snapshot.Mode`, `BookOpen` | 매 프레임 | 집 위치 (2.28, 0.765, 1.6), 0.15 × 0.21 × 0.03 |
| 가격표 | `Snapshot.Display[i]`(`ModelId`, `Grade`), `Snapshot.Day`, `Snapshot.PopularModelId` | `Display` 참조 또는 `Day`가 바뀐 프레임 | 칸 i(x = 1.7 + 0.4·i, y 1.0, z −2.05)에 1개, `Texts[i]` = `Pricing.SalePrice(ModelId, Grade, Day)`의 숫자, `Stars[i]` = 등급 별 수(1~3), `PopularPrice[i]` = ModelId == PopularModelId(숫자 주홍 `#C0301C` + 2 px 밑줄, `WorldPalette.PopularRed` — DECISIONS 2026-11-29 가격표 색 행, ORIGAMI-034. 그 밖 숫자는 잉크 `#2E170A`). 정산 뒤 0개 |
| 칠판 | `Snapshot.PopularModelId`, 실루엣 = `BookPages.Get(BookLayout.CoverPage(id), 빈 목록).Cover`(`Silhouette`, `RotationDeg`) → `DiagramRaster.RenderShape(…, grey: false, 256)` | `Day`가 바뀐 프레임 | `ShownModelId` = PopularModelId(보유와 무관), `MultiplierText` = `RuleConstants.PopularPct`로 만든 "×1.5" |

- 위치 AC(F-007 AC-06, F-013 AC-03)는 **종이 없음 또는 새 종이** 상태에서 잰다(DECISIONS 2026-11-29). 새 종이(±1, 월드 x ∈ [2.4, 2.6]) + 여유 0.01은 집 위치의 책(x ∈ [2.205, 2.355])·종이 더미(x ∈ [2.62, 2.82])와 겹치지 않는다.
- **종이와 겹칠 때 (리뷰 ORIGAMI-021 W-6, DECISIONS 2026-11-29)**: 매 프레임 `Table.TryGetPaperWorldBounds(out P)`(C-191)의 x·z를 `PaperMargin`만큼 넓힌 사각형과 소품의 위에서 본 사각형(집 위치 기준)을 비교한다.
  1. 겹치지 않음 → 목표 오프셋 0(`Home`).
  2. 겹침 → 목표 = 겹치지 않게 되는 가장 작은 **바깥쪽** x 이동(책은 −x, 종이 더미는 +x). 그 위치의 중심이 끝(`BookMinX` / `StackMaxX`) 안이면 `Slid`.
  3. 끝까지 가도 겹침 → `Hidden`: 렌더러를 끈다(종이 더미는 꼬리표도). 흐리게(반투명) 하지 않는다 — Standard Fade 변형과 정렬 문제를 피하고 결정적이게.
  - 현재 오프셋은 목표로 `SlideSpeed`로 직선 이동(즉시 아님, 0.15초 안). `Hidden`은 목표가 정해진 프레임에 바로 적용하고, 다시 겹치지 않으면 같은 속도로 돌아온다. 종이가 없으면 목표 0.
  - 경계는 Core 상태가 아니라 화면의 종이(애니메이션 중이면 시작·끝 모양의 합)다. 규칙 상태는 바뀌지 않는다.
- **책 클릭(F-007 AC-06)**: 앉음 ∧ 덮개 없음 ∧ `Pointer.HasPaperPoint` ∧ `!Pointer.OverGui`에서, 광선 = 카메라 위치 → `Table.PaperToWorld(Pointer.PaperPoint, Table.TopLayer)`(C-191 "만들지 않은 멤버 대신" — `ScreenPosition` 없이 같은 마우스 광선). `LeftDown` 프레임에 `ProcessFrame` 4단계 뒤 `Table.IsDragging == false`(종이를 잡지 않음)이고 `DeskBook.HitTest(광선)`이면 "누름 시작", 이어서 `LeftUp` 프레임에 다시 `HitTest`가 참(이고 끄는 중이 아님)이면 `Flow.ToggleBook()`(= B: 닫혀 있으면 `OpenBook`, 펴져 있으면 `CloseBook`). 누른 곳에 종이(잡기 판정)가 있으면 종이가 우선하고 책은 열리지 않는다. 종이에서 시작한 끌기를 책 위에서 놓아도 접기로만 처리된다. `Hidden`이면 `HitTest` = false. 걷기 중에는 장식(E 대상 아님, Core 대상 추가 없음).
- 소품 배치는 §6.1 새 소품 규칙(가구 상자 안/위, 벽에서 0.15 이하, 머리 위 2.0 이상)을 따르고 Core 장애물을 늘리지 않는다. 모든 소품은 C-190 템플릿 재질 또는 `Unlit`(숫자·아이콘 카드)만 쓴다.
- 테스트(029): 1~7일 달력 각각, 종이 더미 5→4→0, 가격표 예 "8"(★2)·"4"(★1)·"12"(★3, F-011 AC-03), 칠판 1~7일 = CONTENT §5, 겹침 3단계(새 종이 Home / 오른쪽으로 길게 접은 종이 → 종이 더미 Slid / 책상 끝까지 덮는 종이 → Hidden), 책 클릭과 잡기 우선, 기본 접기 시점·시작 시점의 뷰포트 위치(카메라 화면비 16/9).
- 계획했던 `PointerFrame.ScreenPosition`은 만들지 않았다(029 범위에 `PointerFrame.cs`·`InputReader.cs` 없음, DECISIONS 2026-11-29). 테스트는 `PaperPoint`(책 위를 지나는 점)를 직접 넣는다.
- 책이 열려 있을 때 책상 책 클릭으로 닫기는 책 화면이 책상 책을 가리지 않을 때만 된다(`OverGui`). 닫기의 기본 수단은 C-193 1단계(앉음 B·"책" 버튼, 책장 Esc·E·B·"닫기")다(DECISIONS 2026-11-29 F-007 AC-06 행).

## C-196 아트 에셋 파이프라인 (Editor `Origami.EditorTools.ArtImportRules`, ORIGAMI-017 → 개정 ORIGAMI-023) — ARCHITECTURE §14

(ORIGAMI-023 이전 번호는 C-195. 코드 주석의 "C-195" 아트 인용은 이 절을 뜻한다 — 다음에 그 파일을 고치는 작업이 번호를 바꾼다.)
코드 API가 아니라 **가져온 결과에 대한 약속**이다. Runtime과 PlayMode 테스트는 이것에만 기대고 `ArtImportRules`를 참조하지 않는다(Editor 전용 어셈블리).

| 약속 | 내용 |
|---|---|
| 로드 | `Resources.Load<GameObject>("<Set>/<Name>")` = 모델 프리팹(루트, 자식에 `MeshFilter`+`MeshRenderer` 또는 `SkinnedMeshRenderer`). `Resources.Load<Texture2D>("<Set>/<Name>")` = 텍스처(Default 형식·Sprite 아님, 밉맵, Repeat, Bilinear, aniso 2) |
| 텍스처 크기 | 세트(`Art/` 바로 아래 폴더)로 정한 크기 등급: `Surfaces*` 1024, `Paper` 512, `Props*` 512, `PropsSmall*` 256, 그 밖(옛 세트) 1024 (`maxTextureSize`) |
| 텍스처 종류 | 접미사(대소문자 무시) `_NormalGL`·`_nor_gl`·`_Normal`·`_nrm` = NormalMap(선형). `_MetalGloss` = 선형(R 금속, A 매끄러움). `_Albedo`·`_BaseColor`·`_Diffuse`·`_diff`·`_Color`·접미사 없음 = sRGB 색. `_nor_dx`·거칠기·AO·높이 등은 연결하지 않음(커밋하지 않음) |
| 머티리얼 (새 세트) | 모든 슬롯이 모델의 하위 에셋, 셰이더 "Standard". **재질마다** 이름으로 종류를 정해 매끄러움/금속: 나무 0.2/0, 돌·벽돌·회벽 0.05/0, 천 0.05/0, 종이 0.1/0, 금속(놋쇠 등) 0.55/0.8, 유리 0.9/0 + **Fade**(`_ALPHABLEND_ON`, 큐 3000, 불투명 원본은 알파 0.3), 그 밖 0.15/0. 발광 끔 |
| 머티리얼 (옛 세트 `_PipelineSample`·`Workshop`·`Characters`) | ORIGAMI-017 그대로: `_Metallic` 0, `_Glossiness` 0.15, Fade 없음. `Workshop`·`Characters` 파일은 ORIGAMI-032가 지운다(키는 028에서 `ArtKeys`·시험에서 이미 빠짐) |
| 맵 연결 | 모델 폴더의 `<재질 이름>_<접미사>.<png/jpg/jpeg/tga>`, 없으면(유리 제외) `<모델 파일 이름>_<접미사>`. `_MainTex`·`_BumpMap`·`_MetallicGlossMap`에 넣고 `_NORMALMAP`·`_METALLICGLOSSMAP`을 맵 유무대로 켜고 끈다. 재질 이름의 [A-Za-z0-9_-] 밖 글자는 '_' |
| 크기·원점 | 파일 단위 → 미터 그대로(배율 1). 원점·크기는 키트마다 다름 → 호출자가 `ModelFit`으로 맞춘다(ARCHITECTURE §14.7) |
| 물리 | Collider 없음, 카메라·조명 없음 |
| 애니메이션 | 애니메이션이 있는 모델은 루트에 `Animation`(Legacy), `Animator` 없음. 클립 `legacy == true`, 이름은 take 이름의 마지막 `|` 뒤. 재생 방법은 ARCHITECTURE §14.6 (1인칭 전환 뒤 게임에서 쓰는 애니메이션 모델은 없음) |
| 샘플 키 | `_PipelineSample/Chair`(정적), `_PipelineSample/PaperSwatch`(256×256), 밤 세트 `Props/Desk`. `Characters/Crafter` 애니메이션 검사는 ORIGAMI-028에서 삭제(게임에 애니메이션 모델 없음, ARCHITECTURE §14.2). `_PipelineSample/CasualMale`은 019에서 삭제됨 |
| 런타임 키 목록 | `Systems/ArtKeys`(C-190): `Models` 14개·`Textures` 31개가 모두 로드됨(PlayMode `AssetPipeline/WorkshopAssetsTests`), `RemovedSetPrefixes`로 시작하는 키 없음 |

검증: 규칙별 Editor 테스트 `Tests/EditMode/ArtImport/`(생성한 작은 텍스처·OBJ), 가져온 결과 `Tests/PlayMode/AssetPipeline/`·`ArtSet/`(CI).
소리 파일 가져오기의 약속은 C-197 "가져오기"(별도 `Editor/AudioImportRules`).

## C-197 효과음 (`Origami.Runtime.Audio`, 새 폴더 `Scripts/Audio/`) — F-014, CONTENT_SPECS §6.9 (ORIGAMI-023 신설, 구현 ORIGAMI-031(완료), 파일 ORIGAMI-030(완료), 가져오기 규칙 ORIGAMI-033, ORIGAMI-036 동기화)

(작업 번호 정정, ORIGAMI-033: 이 절의 옛 "029" = 파일 작업 ORIGAMI-030, 옛 "030" = 연결 작업 ORIGAMI-031 — ARCHITECTURE §13.1 대응표.)

소리는 규칙 상태를 바꾸지 않는 표현 계층이다(R-001). **검증은 "소리 요청 기록"과 AudioSource 설정으로** 하고, 실제 들리는 크기는 재지 않는다(CI에 오디오 장치가 없을 수 있음, 리뷰 ORIGAMI-021 W-5).

```csharp
public static class SoundIds
{
    public const string AmbRoom = "amb_room", AmbFire = "amb_fire", Step = "step", Chair = "chair", PaperTake = "paper_take",
        PaperFold = "paper_fold", PaperCrease = "paper_crease", PaperFlip = "paper_flip", PaperUnfold = "paper_unfold",
        PaperCrumple = "paper_crumple", FinishChime = "finish_chime", Book = "book", PageTurn = "page_turn", Coin = "coin", Sleep = "sleep";
    public static IReadOnlyList<string> All { get; }      // CONTENT §6.9 표 순서
    public static int Variants(string id);                 // 표의 변형 수 (모르는 id → 0)
    public static float Volume(string id);                 // 표의 크기 0~1 (모르는 id → 0)
    // 031 추가:
    public const float ReferenceLevelDb = -20f;            // 표 크기가 기준으로 삼는 파일 크기 (dBFS, 가장 큰 100 ms RMS "Max100")
    public static bool IsLoop(string id);                  // amb_room / amb_fire → true
    public static float FileLevelDb(string id);            // 그 id 파일의 Max100 (Audio/CREDITS.md: 대부분 −20, step·paper_crumple·finish_chime −22, coin −23.5, 반복 소리 = 기준). 모르는 id → 기준
    public static float PlayVolume(string id);             // 실제 AudioSource 크기 = min(1, Volume × 10^((ReferenceLevelDb − FileLevelDb)/20)). 모르는 id → 0
}
public readonly struct SoundRequest
{
    public SoundRequest(string id, int variant, int frame, double time, bool played);
    public string Id { get; } public int Variant { get; }  // 1부터, 차례로 돌림(1, 2, …, n, 1, …). 예외: book은 펴기 1·닫기 2 고정. 모르는 id → 0
    public int Frame { get; } public double Time { get; }  // Observe 호출 번호(첫 호출 전 0), Tick에 준 dt 누적 (초)
    public bool Played { get; }                            // 클립이 로드되어 PlayOneShot 했음 (없으면 false, 기록은 남음)
}
public sealed class SoundBoard : MonoBehaviour
{
    public const string FireObjectName = "FireSound";      // 031: 3D 불 소리 GameObject 이름
    public const string ResourcesFolder = "Audio/";        // Resources 키 = "Audio/<id>_<변형>" (예 "Audio/step_3"), 반복 소리는 "Audio/<id>"
    public const float StepDistance = 0.7f, CoinInterval = 0.12f, PauseVolumeScale = 0.3f;
    public static readonly Vector3 FirePosition = new Vector3(-3.85f, 0.45f, -1.4f);
    public const float FireMinDistance = 1f, FireMaxDistance = 8f;
    public const int MaxRequests = 4096;                   // 031 (리뷰 W-1): Requests에 남기는 최대 개수, 넘으면 가장 오래된 것부터 버림
    public void Bind(ScreenFlow flow, FoldTable table, Camera listenerCamera, Transform loopParent = null);
                                                          // OrigamiApp이 만들 때 한 번 (Gameplay 타입을 받지 않음). loopParent = 불 소리의 부모 (앱은 Workshop을 줌, null → 이 GameObject, 처음 한 번만)
    public void UseListener(Camera camera);               // 031: 그 카메라에 AudioListener 정확히 1개(없으면 붙임). null·같은 카메라 → 아무것도 안 함. ProcessFrame 8단계가 매 프레임 리그 카메라로 부름
    public Camera ListenerCamera { get; }                 // 031: 리스너를 단 카메라 (없으면 null)
    public void Rebaseline();                             // 031: 기준값·대기 소리·예약 동전·걸은 거리를 잊음 → 다음 Observe는 기준값만. DebugApplyState가 부름
    public void Observe(float walkedMetres);              // ProcessFrame 8단계: flow·table 상태 변화 → 일회성 요청 (아래 표)
    public void Tick(float dt);                           // 예약된 동전 소리 진행, 일시정지 크기
    public void Play(string id);                          // 일회성 요청 1개 (기록 + 재생 시도). null·빈 id·반복 소리 id → 무시(기록 없음)
    public IReadOnlyList<SoundRequest> Requests { get; }  // 일회성 요청 기록 (반복 소리 제외), ClearRequests 뒤부터, 최근 MaxRequests개
    public int TotalRequests { get; }                     // 031: ClearRequests 뒤 전체 요청 수 (버린 것 포함)
    public void ClearRequests();                          // 기록·TotalRequests만 비움 (변형 차례·예약 동전·시계는 계속)
    public int Count(string id);                          // Requests 중 id 개수
    public AudioSource LoopSource(string id);             // amb_room / amb_fire 소스, 그 밖 null
    public float MasterVolume { get; }                    // 1, 일시정지 덮개 열림이면 0.3
    public static float Attenuation(AudioSource source, float distance);   // 소스 설정(Linear / Logarithmic / Custom, min/max, spatialBlend)으로 계산한 거리 감쇠 0~1
    public static string ClipKey(string id, int variant); // 031: "Audio/step_3", 반복 소리는 "Audio/amb_fire"
}
```
- **배치 (031, DECISIONS 2026-11-29 소리 연결 행)**: `SoundBoard`는 `OrigamiApp` GameObject의 **컴포넌트**다(자식이 아님 — 앱의 자식 목록은 방·테이블·책·리그 그대로, 기존 시험 유지). 일회성 소스와 2D `amb_room`은 이 GameObject에, 3D `amb_fire`는 `Workshop` 아래 자식 `FireSound`(위치 `FirePosition`)에 있다. 자체 `Update` 없음.

| 요청 | 관찰하는 변화 (이전 프레임과 비교, 모두 기존 Core 읽기 API) |
|---|---|
| `step` | 3단계에서 실제로 움직인 거리 누적 ≥ 0.7m마다 1번(나머지 이월). 막혀 움직이지 않으면 0. 걷기가 아닌 프레임·모드 변화·날 변화(몸을 옮기는 순간이동)는 누적을 0으로 |
| `chair` | `Snapshot.Mode` Walking → Seated, Seated → Walking |
| `paper_take` | `Flow.LastSheetChange.Serial` 증가 ∧ `Kind == Taken` |
| `paper_fold` / `paper_crease` | `LastSheetChange` 새 값 ∧ `Kind == Folded` / `Creased` → 소리 **대기**, `Table.IsAnimating == false`인 첫 관찰(같은 프레임 포함)에서 요청 = 테이블 애니메이션 0.4 / 0.6초 끝. 흐름에 직접 낸 접기(애니메이션 없음)는 바로. 대기 중 새 시트 변화가 오면 대기 소리를 먼저 낸다. (계획했던 `AnimationEndSerial`은 만들지 않음, C-191) |
| `paper_flip` | `LastSheetChange` 새 값 ∧ `Kind == Flipped`(수락 시점) |
| `paper_unfold` | `LastSheetChange` 새 값 ∧ `Kind ∈ {Undone, Unfolded}` (`Reset` = 새 런은 소리 없음) |
| `finish_chime` | `Kind == Removed` ∧ `Snapshot.Display.Count` 증가 |
| `paper_crumple` | `Kind == Removed` ∧ `Snapshot.FailureCount` 증가 (`Discard`, `Finish` → 구겨진 종이) |
| `book` | `Snapshot.BookVisible` 바뀜(앉아서 펴기·닫기, 책장 읽기 열기·닫기). 변형 고정: 펴기 = `book_1`(원본 bookOpen), 닫기 = `book_2`(bookClose) — 차례 돌림 아님 |
| `page_turn` | `BookVisible` 유지 ∧ `Snapshot.BookPage` 바뀜 |
| `coin` | `OwnedModelIds.Count` 증가 → 1번(`BuyPage` 수락). `Flow.PendingSettlement`가 새 객체(참조 비교) → `Lines.Count`번을 0, 0.12, 0.24…초에 예약(`Tick`에서 요청·기록) |
| `sleep` | `PendingSettlement`가 새 객체 (= `Sleep(yes)` 수락) |

- 거부된 명령은 스냅샷·`LastSheetChange`가 바뀌지 않으므로 요청 0(R-019). 끌기 취소(Esc)·막힌 이동도 0. 첫 관찰·새 런(시트 변화 `Reset`)·날이 줄어듦·`Rebaseline`(= `DebugApplyState`) 직후의 관찰은 기준값만 잡고 요청하지 않는다.
- 한 관찰 사이에 명령이 여러 개면 마지막 시트 변화만 보인다(게임은 한 프레임에 종류마다 명령 1개).
- 반복 소리: `amb_room`(2D, `spatialBlend` 0)은 컴포넌트가 깰 때, `amb_fire`(3D, `spatialBlend` 1, `rolloffMode` **Linear**, min 1·max 8, `dopplerLevel` 0, 위치 `FirePosition`(= `NightLights.FirePosition`, 벽난로 점광 위치))는 첫 `Bind` 때 `loop = true`, `playOnAwake = false`로 만들고 클립이 있으면 `Play()`한다. 크기 = `PlayVolume`(반복 소리는 보정 없음: 0.20 / 0.70) × `MasterVolume`.
- 일회성 크기 = `PlayOneShot(clip, PlayVolume(id))`, 소스 크기 = `MasterVolume`. 값 표는 `Scripts/Audio/README.md`(step 0.441, paper_crumple 0.755, finish_chime 0.629, coin 0.898, 그 밖 표 크기 그대로).
  `Attenuation`(Linear) = 1(d ≤ min), 1 − (d − min)/(max − min)(min < d < max), 0(d ≥ max) → 1m 1.0 > 6m 0.286(F-014 AC-01).
  3D는 모노 파일(ORIGAMI-030: 28개 모두 Vorbis 모노 44.1 kHz, `amb_room` 12 s·`amb_fire` 24 s(`Audio/CREDITS.md`), 합계 539,464 B).
- **가져오기 (ORIGAMI-033, `Editor/AudioImportRules`, ARCHITECTURE §14.10)**: `Assets/Game/Audio/Resources/Audio/` 바로 아래 `amb_*` 파일(반복 소리)은 `AudioClip.loadType == DecompressOnLoad` — `AudioClip.GetData`가 표본을 준다(PlayMode `AudioSet` 이음새 시험). 일회성 `<id>_<n>`은 Unity 기본(load type을 약속하지 않음). 그 밖(형식 Vorbis·품질·샘플 레이트)은 Unity 기본. `SoundBoard`는 load type에 기대지 않는다.
- `AudioListener`는 `Bind`/`UseListener`로 받은 카메라(리그 카메라)에 정확히 1개(없으면 붙인다). 리그가 카메라를 늦게 얻어도 8단계의 `UseListener`가 붙인다. PlayMode의 "2 audio listeners" 경고는 자동 앱과 시험 리그가 카메라를 하나씩 가져서 생기는 시험 전용이다(리뷰 031 W-3, 플레이어 로그 0개).
- 일시정지 덮개(`Overlay.PauseMenu`·`ConfirmNewRun`)가 열려 있으면 `AudioListener.volume`이 아니라 소스 크기 × `MasterVolume`(0.3). 창 포커스를 잃었을 때: 코드는 소리를 멈추지 않고 `Application.runInBackground`도 바꾸지 않는다(`ProjectSettings.asset`이 없어 Unity 기본값). F-014의 "포커스를 잃어도 소리는 계속"이 실제로 되는지는 그 기본값에 달려 있고 **검증되지 않았다** — F-014 AC-06 플레이테스트 항목(리뷰 031 W-4). 바꿔야 하면 ProjectSettings를 다루는 architect 작업으로.
- 클립이 없으면(파일 누락) 요청은 기록되고 `Played = false`. 파일(ORIGAMI-030) 28개가 다 있으므로 게임에서는 알려진 id의 `Played`가 참이다(배치 모드에서 실제로 들리는지는 단언하지 않음). 시험: `Tests/PlayMode/Audio/SoundBoardTests.cs`(CI 22/22, QA ORIGAMI-031).
- 테스트 방법(F-014): AC-01 = `LoopSource`의 `loop`·`spatialBlend`·`rolloffMode`·min/max·위치 + `Attenuation(1) > Attenuation(6)`, `isPlaying`은 `!Application.isBatchMode`일 때만 단언(배치 모드는 기록만). AC-02 = W 1초(0.02 × 50) 뒤 `Count(step) ∈ [3, 5]`, 벽에 막힌 1초 뒤 0. AC-03 = `ClearRequests` 뒤 `Sit`·`TakeSheet`·FoldTable 끌기(0.4초 애니메이션 끝까지 프레임 진행)·`Finish`(구겨짐) → 각 1번, 종이 없을 때 `Undo` 거부 → 0. AC-04 = 정산 뒤 0.6초 진행 → `coin` 5번, 진열 0개 정산 0번, `BuyPage` 수락 1번·거부 0번. AC-05(크기·출처)는 ORIGAMI-030의 파일 검사(완료).

## C-198 CI 스크린숏 (`Origami.Runtime.Systems.ShotTour`, `ShotPoses`) — ORIGAMI-022, 데이터 계약 ORIGAMI-023, 구현 025·027·028 (ORIGAMI-033 동기화)

```csharp
public static class ShotPoses
{
    public const float EyeHeight = 1.55f, FieldOfView = 60f;   // 선 샷의 FOV. SeatedCamera 샷은 리그의 앉은 FOV 50(027)
    public sealed class Pose
    {
        public Pose(string name, Vector3 position, Vector3 lookAt, bool seated = false, bool sheet = false, int day = 1,
                    bool seatedCamera = false, bool post = true, bool deferred = false, int display = 0);   // display: 029
        public string Name { get; } public Vector3 Position { get; } public Vector3 LookAt { get; }
        public bool Seated { get; } public bool Sheet { get; } public int Day { get; }
        public bool SeatedCamera { get; } public bool Post { get; } public bool Deferred { get; }
        public int Display { get; }                                // 029 (리뷰 W-2): 판매대 진열 작품 수 0..5 (가격표가 샷에 보이게)
    }
    public static IReadOnlyList<Pose> All { get; }
}
public sealed class ShotTour : MonoBehaviour   // 공개 상수·Report/Entry 필드는 022 구현 그대로
{
    public const string Argument = "-origami-shots";
    public static string ParseArgument(string[] args);
    public static ShotTour Begin(string dir, bool captureScreen, bool quitWhenDone);
    public bool IsDone { get; } public Report Result { get; } public string OutputDirectory { get; }
    // 025 추가: _rt 샷 = HDR 렌더 텍스처에 그린 뒤 8비트 sRGB로 복사 (리뷰 022 W-1)
    public const string RenderTextureSuffix = "_rt";
    public const RenderTextureFormat CaptureFormat = RenderTextureFormat.DefaultHDR;   // 지원하지 않으면 ARGB32
}
```

**지금의 포즈 표 (`ShotPoses.All`, 투어 순서 — 정본은 코드):**

| # | `Name` | 위치 → 보는 점 (선 샷) / 상태 | 추가한 작업 |
|---|---|---|---|
| 1 | `door` | (−2.9, 1.55, −2.5) → (1.0, 0.9, 1.2) | 022 |
| 2 | `desk` | (2.5, 1.55, 0.15) → 책상 (2.5, 0.8, 1.6) | 022 |
| 3 | `seated` | 앉음 + 종이, `SeatedCamera`(접기 시점) | 022 |
| 4 | `counter` | (2.5, 1.55, −0.8) → (2.5, 1.0, −2.3), 진열 3개(`display: 3`) | 022, 진열 029 |
| 5 | `bed` | (−1.4, 1.55, 0.4) → (−3.0, 0.5, 2.0), 2일째 | 022 |
| 6 | `desk_nopost` | `desk`와 같음, 후처리 끔 | 022 |
| 7 | `desk_deferred` | `desk`와 같음, Deferred | 022 |
| 8 | `seated_deferred` | `seated`와 같음, Deferred | 022 |
| 9 | `walk_start` | 시작 위치 (−1.6, 1.55, 0.0) → 동쪽 수평 (−0.6, 1.55, 0.0) | 027 |
| 10 | `fireplace` | (−1.6, 1.55, −1.4) → 서쪽 벽 벽난로 (−4.0, 0.7, −1.4) | 028 (리뷰 W-1) |
| 11 | `door_inside` | (−2.0, 1.55, −0.8) → 문 (−3.0, 1.0, −3.0) | 028 (리뷰 W-1) |
| 12 | `calendar` | 시작 위치 (−1.6, 1.55, 0.0) → 동쪽 벽 달력 (3.99, 1.5, 0.0), 4일째 | 029 |

- 선 샷(`SeatedCamera` 아님)은 027부터 보이지 않는 몸도 눈 아래에 둔다: `ShotTour.BodyPose`(internal)가 `Position`/`LookAt`에서 바닥 (x, z)·요(0 = 북, 90 = 동)·피치를 계산하고 `OrigamiApp.SetCharacterPose`로 놓는다.
- 투어 동안 `WorkshopView.FlickerFrozen = true`(internal, 028 리뷰 F-2): 벽난로·촛불이 기본 세기라 프레임 시간과 상관없이 같은 빛으로 찍힌다.
- `calendar` 행은 ORIGAMI-029가 더했다(달력 위치는 코드 값 3.99, C-195).
- **포즈 표가 유일한 변경 지점**이다. 뒤 작업은 `ShotPoses.All`의 행만 더하거나 고치고 `ShotTour` 동작은 바꾸지 않는다. 한 번에 한 작업만(직렬) 고친다. 지금까지: ORIGAMI-025(책상 구석, 행 그대로), ORIGAMI-027(1인칭 — `walk_start` 추가, 선 샷 몸 배치), ORIGAMI-028(방 전체 — `fireplace`·`door_inside` 추가). ORIGAMI-029(`calendar` 행, `counter`의 진열 3개). `_deferred` 행은 정리해도 된다(지우는 작업이 Render 시험을 같이 확인).
- 행 규칙: `Name`은 `[a-z0-9_]`, 겹치지 않음, 파일 이름 `<Name>.png`/`<Name>_rt.png`. 첫 행은 가장 긴 예열을 받는 `door`. 이름에 "seated"가 있으면 종이 시점(check_shots의 종이 밝기 검사). `X`와 `X_nopost`는 짝(가장자리 어둡게 비교) — `desk`/`desk_nopost`는 지우지 않는다(EditMode Render·PlayMode Render 테스트가 쓴다). `Day` 1..7, `Sheet`는 `Seated`일 때만 의미, `SeatedCamera`이면 Position/LookAt 무시.
- 상태는 내부 훅 `OrigamiApp.DebugApplyState(seated, sheet, day, displayPieces = 0)`(공개 명령만으로 상태를 만듦, `displayPieces` = `Pose.Display` 029)와 `CameraRigSuspended`로 만든다. ORIGAMI-027이 `CharacterView`를 지우면서 이 두 훅을 1인칭 몸·시선으로 옮겼다(동작 같음).
- 판정: 분위기는 **플레이어(Windows) 스크린숏** 기준(DECISIONS 2026-11-29). **엄격한 밝기 기준(check_shots)은 이름에 `_rt`가 없는 플레이어 화면 샷에만** 적용하고, `_rt`(렌더 텍스처 복사본)와 에디터 RT 샷(Gamma)은 참고용이다(DECISIONS 2026-11-29 "strict 밝기 기준" 행).
- 의존 예외: `ShotTour`는 `Systems`에 있지만 `Gameplay`(`OrigamiApp`, `CameraRig`, `FoldTable`)를 쓴다(ARCHITECTURE §2 예외, CODING_CONVENTION). Gameplay는 ShotTour를 모른다.

---

## v3 계약 (C-3xx) — ORIGAMI-042

**공통**: v2 공통 규칙(C# 9 / netstandard2.1, `UnityEngine` 없음, 시계·난수·정적 가변 상태 금지, 좌표 `double`, 돈·개수 `int`, 명령은 예외 대신 거부, 순수 함수의 잘못된 인자는 `ArgumentException` 계열, 목록은 읽기 전용 복사본, 서피스 시험으로 표면 고정)이 그대로다. 문자열 비교는 Ordinal.
**작업 표시**: 각 멤버 줄 끝의 `[T3]`·`[T4]`·`[T5]`·`[T6]`는 그 멤버를 **만드는** 작업이다. `[T5 삭제]`는 ARCHITECTURE §15.5. `[shim T5→T11]`이던 멤버는 T11(ORIGAMI-052)에서 모두 지워져 "`[T11 삭제됨]`" 주석으로만 남는다(§15.6 기록). T3·T4는 표시된 것만 더하고 기존 멤버를 바꾸지 않는다(A3-2).

---

## C-320 v3 카탈로그 (`Origami.Core.Catalog`) — R-010, R-012~R-015, CONTENT §1~§3·§5 (데이터: DATA_STRUCTURE D-310~D-314)

```csharp
public static class BookIds                                              // [T3]
{
    public const string B1 = "B1", B2 = "B2", B3 = "B3", B4 = "B4", B5 = "B5", B6 = "B6", Boss = "BOSS";
    public static IReadOnlyList<string> Shelf { get; }                   // B1..B6 (책장 왼쪽부터)
    public static bool IsShelfBook(string id);                           // B1..B6만 true (null, "", BOSS, 모르는 값 → false)
    public static bool IsKnown(string id);                               // IsShelfBook ∨ id == BOSS
}

public sealed class BookDefinition                                        // [T3] 불변
{
    public const int ContentsPage = 0, SymbolsPage = 1;
    public string Id { get; }                     // BookIds 값
    public int Order { get; }                     // B1..B6 = 1..6, BOSS = 7
    public string DisplayName { get; }            // "첫걸음" … "여름밤", BOSS "마지막 쪽" (낫표 없이)
    public int Price { get; }                     // 0 / 30 / 60 / 100 / 200 / 200, BOSS 0 (CONTENT §3.1)
    public bool InitiallyOwned { get; }           // B1만 true
    public bool Sellable { get; }                 // BOSS만 false (BuyBook 대상 아님)
    public string Teaches { get; }                // 목차 1줄 = CONTENT §3.2 "가르치는 것", BOSS ""
    public string MarginBeatId { get; }           // B3 리터럴 "S4", BOSS 리터럴 "S10", 그 밖 null. Catalog는 Story를 참조하지 않는다(§15.2 — StoryBeatIds 쓰지 말 것). 같은 값인지는 T5 교차 시험이 확인, 문구는 StoryCatalog
    public string ColorHex { get; }               // "#RRGGBB" 책등·표지 색 (A3-13, T13이 값만 조정)
    public IReadOnlyList<ModelDefinition> Models { get; }   // 책 안 순서 (CONTENT §1)
    public int PageCount { get; }                 // 2 + Σ(ActionCount + 2) — B1 27, B2 26, B3 28, B4 26, B5 29, B6 41, BOSS 12 (작품이 다 들어온 뒤)
    public bool Contains(string modelId);         // null → false
    public int CoverPage(string modelId);         // 이 책에 없는 ID·null → ArgumentException
    public BookPageKind KindOf(int page);         // 0 → Contents (BOSS는 Note), 1 → Symbols, 그 밖 Cover / Step / Complete. 범위 밖 → ArgumentOutOfRangeException
    public string ModelAt(int page);              // 0·1 → null. 범위 밖 → ArgumentOutOfRangeException
    public int StepAt(int page);                  // Step 쪽의 1-based 단계 번호, 그 밖 0. 범위 밖 → ArgumentOutOfRangeException
    public int ClampToSpread(int page);           // q = clamp(page, 0, PageCount − 1); q − q mod 2 (R-010 TurnPage, 예외 없음)
}

public static class BookCatalog                                           // [T3]
{
    public static IReadOnlyList<BookDefinition> Books { get; }           // B1..B6, BOSS (Order 순)
    public static IReadOnlyList<BookDefinition> ShelfBooks { get; }      // B1..B6
    public static BookDefinition Find(string bookId);                    // 모르는 ID·null → null
    public static string BookOf(string modelId);                         // 그 작품이 든 책 ID, 모르는 ID·null → null
    public static IReadOnlyList<string> ModelIdsOf(IEnumerable<string> bookIds);
    //   그 책들(모르는·중복·null 원소 무시)의 작품 ID를 카탈로그 순서(= 책 Order, 책 안 순서)로. bookIds null → ArgumentNullException. (R-013 후보, A3-11)
    public static IReadOnlyList<string> PopularBookByDay { get; }        // 12개, [0] = 1일: B1 B2 B1 B3 B2 B4 B3 B5 B4 B6 B5 B6
    public static string PopularBookId(int day);                         // 1..12 → 책 ID, 13 → null, 그 밖 ArgumentOutOfRangeException
}

public static class ModelIds                                              // v2 5개 + [T3] 20개
{
    public const string Plane = "plane", House = "house", Envelope = "envelope", Hat = "hat",
        Pencil = "pencil", Rocket = "rocket", Crown = "crown", Cup = "cup",
        Rabbit = "rabbit", Fox = "fox", Cat = "cat", Dog = "dog",
        Sailboat = "sailboat", Fish = "fish", Whale = "whale", Boat = "boat",
        IceCream = "icecream", Tie = "tie", Penguin = "penguin", Bird = "bird",
        Blintz = "blintz", Tulip = "tulip", Star = "star", Cicada = "cicada",
        Dragon = "dragon";
}

public sealed class ModelDefinition                                       // 불변
{
    public int Order { get; }                     // 카탈로그 위치 1..N (v3 인스턴스 = ModelCatalog.Models 안 위치 + 1)
    public string Id { get; } public string DisplayName { get; }
    public string BookId { get; }                 // [T3] 책 ID (dragon = BOSS). v2 인스턴스는 null (T5에서 v2 인스턴스가 없어짐)
    public bool Sellable { get; }                 // [T3] BookId != BOSS
    public int BasePrice { get; }                 // CONTENT §1 기본가, dragon 0
    public int Difficulty { get; }                // 책 표지 ★ 수 = CONTENT §4.4 "책 난이도"
    public string Techniques { get; }             // v3 인스턴스: CONTENT §1 "접기 개요" 문구
    public double CoverRotationDeg { get; }       // 표지·완성 그림 회전 (tulip·cicada 45, 그 밖 0 — T13이 조정 가능)
    public IReadOnlyList<FoldStep> Steps { get; } public IReadOnlyList<string> StepTexts { get; }   // CONTENT §2 (D-312)
    public int ActionCount { get; } public int FoldCount { get; }
    public PaperState ReferenceState { get; }     // [T3] ApplyAll(Steps), 인스턴스마다 한 번 계산(Lazy, 스레드 안전)
    public PaperState StateBeforeStep(int stepNumber);   // [T3] 1 → Initial, N + 1 → ReferenceState, 범위 밖 → ArgumentOutOfRangeException
    public int PagePrice { get; } public bool InitiallyOwned { get; }   // [T5 삭제] (v2 쪽 구입)
}

public static class ModelCatalog                                          // [T5 전환] 이름·멤버는 v2와 같음
{
    public static IReadOnlyList<ModelDefinition> Models { get; }         // BookCatalog.Books 순서로 각 책의 Models를 이음 (dragon 마지막) = 카탈로그 순서
    public static ModelDefinition Find(string id); public static int IndexOf(string id);
    public static PaperState ReferenceState(string id); public static PaperState StateBeforeStep(string id, int stepNumber);   // = Find(id)의 인스턴스 값, 예외는 v2와 같음
    public static RecognitionCatalog Recognition { get; }                // Models 전부(dragon 포함)의 기준 상태, 카탈로그 순서 (후보는 호출자가 거름, A3-11)
    // [T5 삭제] PopularByDay, PopularModelId  → BookCatalog.PopularBookByDay / PopularBookId
}

public enum BookPageKind { Contents = 0, Symbols = 1, Cover = 2, Step = 3, Complete = 4, Note = 5 }   // Note [T3] = BOSS 0쪽 (A3-12)

public static class InteractTargets                                       // [T5] Door 추가
{
    public const string Table = "table", Bookshelf = "bookshelf", Counter = "counter", Bed = "bed";
    public const string Door = "door";            // Runtime·ScreenFlow 대상(편지 다시 보기). All에 없고 IsValid(Door) == false → OrigamiGame.Interact(door) = UnknownTarget (R-019)
    public static IReadOnlyList<string> All { get; }   // table, bookshelf, counter, bed (v2 그대로)
    public static bool IsValid(string target);
}
```

- T3 시점의 책 내용: B1 = plane·house·envelope·hat(완성), B3 = [dog], B6 = [tulip, cicada], B2·B4·B5·BOSS = 빈 목록. 쪽 수·표지 쪽은 **늘 공식으로 계산**하므로 T6·T7~T9가 작품을 더하면 저절로 CONTENT §3.1 값이 된다. 그래서 T3 시험은 B1만 리터럴로 단언하고 다른 책은 공식(`PageCount == 2 + Σ(…)`)으로 단언한다.
- **v2와 공존(T3~T5 전)**: v2 `ModelCatalog`(5종, v2 값)는 T5 전까지 그대로이고, `BookCatalog`의 작품은 따로 만든 v3 인스턴스다(같은 순서를 두 번 계산 — 임시). T5가 `ModelCatalog`를 위 정의로 바꾸고 v2 리터럴을 지운다.

## C-321 v3 책 쪽 (`Origami.Core.Book`) — R-010, F-007, F-008, CONTENT §3

```csharp
public static class BookPages
{
    public static BookPage Get(string bookId, int page, IEnumerable<string> ownedBookIds);   // [T3]
    //   bookId 모름·null → ArgumentException, page ∉ [0, PageCount − 1] → ArgumentOutOfRangeException, ownedBookIds null → ArgumentNullException.
    //   readable = (bookId == BOSS) ∨ ownedBookIds에 bookId가 있음 (null·모르는·중복 원소 무시). 순수 함수.
    // [T11 삭제됨] v2 Get(int page, IEnumerable<string> ownedModelIds) — 대체: 위 Get(bookId, page, ownedBookIds)
}
public sealed class BookPage   // v2 멤버 그대로 + [T3] 아래 셋
{
    public string BookId { get; }             // 이 쪽의 책 (= Get의 bookId)
    public BookContents Book { get; }         // 0쪽(Contents·Note)만, 그 밖 null
    public string NoteBeatId { get; }         // Note 쪽 = "S10", 그 밖 null
    // Index, Kind, ModelId, Sealed, StepNumber, StepTotal, StepLabel, Diagram, Cover, CompleteShape, Contents — 뜻은 아래
}
public sealed class BookContents   // [T3] 0쪽 데이터 (목차 / 잠긴 책 표지 / 보스 메모 공통)
{
    public string BookId { get; } public string Name { get; } public string Teaches { get; } public int Price { get; }
    public bool Owned { get; }                // = readable
    public bool Buyable { get; }              // Sellable ∧ !Owned (돈 비교는 Runtime — 버튼을 흐리게)
    public string MarginBeatId { get; } public string ColorHex { get; }
    public IReadOnlyList<ContentsEntry> Entries { get; }   // 책 안 순서 (BOSS = [dragon])
}
public sealed class ContentsEntry   // v2 + [T3] Silhouette, RotationDeg
{
    public string ModelId { get; } public string Name { get; } public int CoverPage { get; }   // CoverPage = 그 책 안의 표지 쪽
    public PaperState Silhouette { get; } public double RotationDeg { get; }                    // [T3] 기준 상태·표지 회전 (잠긴 책 표지의 회색 실루엣)
    // [T11 삭제됨] Owned, PagePrice — 대체: BookContents.Owned / Price
}
// CoverInfo: ModelId, Name, Silhouette, RotationDeg, Difficulty, ActionCount, Techniques, BasePrice (표지는 읽을 수 있는 책에서만 보임).
//   [T11 삭제됨] PagePrice·Owned·Buyable — 대체: 0쪽 BookContents.Price / Owned / Buyable.
```

**v3 `Get(b, p, 보유 책)` 쪽 규칙** (F-007, CONTENT §3.2)

| 쪽 | readable | not readable (잠긴 책) |
|---|---|---|
| 0 | Kind = Contents(BOSS: Note), `Book` = BookContents(Owned true), `Contents` = Entries, `NoteBeatId`(BOSS) | Kind = Contents, `Book`(Owned false, Buyable = Sellable), `Contents` = Entries (실루엣은 Runtime이 회색으로) |
| 1 | Symbols, Sealed false | Symbols, **Sealed true** ("봉인됨") |
| 표지 | Cover, `Cover` = CoverInfo | Sealed true, `Cover` null (ModelId·Kind는 채움) |
| 단계 | Step, `Diagram`(v2 C-160과 같은 계산: 직전 상태·선·자석·기준점·설명), StepLabel "n / N" | Sealed true, `Diagram` null (StepNumber·StepTotal·StepLabel은 채움) |
| 완성 | Complete, `CompleteShape` = 기준 상태 | Sealed true, `CompleteShape` null |

- 기대(F-007 AC-02, T3 시험): `Get(B1, 6, {B1})` = plane 4단계(BeforeFolds 2·BeforeCreases 1, 선 ≈ (0,1)·(−0.8284,−1) 순서 무관, Grab (−1,0), Drop (0,−0.4142), Fold·골·전체, "4 / 6"). `Get(B1, 3, …)` Step.Kind = Crease. `Get(B6, cover(tulip) + 4, {B6})` Step.Layers = 2. `Get(B2, 0, {B1})` = Contents, Book.Price 30, Owned false, Buyable true. `Get(B2, 1, {B1})` Sealed. `Get(B3, 0, …)`.Book.MarginBeatId = "S4".
- 잠긴 책의 쪽 넘기기(항상 0쪽)는 게임 규칙이다(C-350 `TurnPage`). `Get`은 어느 쪽이든 위 표대로 돌려준다.

---

## C-330 v3 경제 (`Origami.Core.Economy`) — R-015, R-017, R-020, R-022, R-025, R-026

```csharp
public static class RuleConstants   // 규칙 수치는 여기 한 곳 (할당량 표만 RunCalendar)
{
    public const int StartMoney = 20, PaperCost = 2;                                   // v2 그대로
    public const int DailySheets = 6;                                                  // [T5] 5 → 6 (T4까지는 5 — A3-2)
    public const int GradePctStar3 = 150, GradePctStar2 = 100, GradePctStar1 = 60;     // v2 그대로
    public const int PopularPct = 150, NormalPct = 100, PriceDivisor = 10000;          // v2 그대로 (PopularPct = 인기 책)
    public const int WorkDays = 12, BossDay = 13, ChapterDays = 3, ChapterCount = 4;   // [T4]
    public const int SaturationPct1 = 100, SaturationPct2 = 60, SaturationPct3 = 30, SaturationDivisor = 100;   // [T4]
    public const int DebtTotal = 1000;                                                 // [T4] (= 할당량 합, RunCalendar 시험이 확인)
    public const int LampOilPrice = 100, LampOilMax = 1, LampOilBossSheets = 2;        // [T4]
    public const int BossHp = 12, BossLamps = 3, BossSheets = 9, BossDemandCount = 4;  // [T4]
    public const int EpilogueMoney = 300;                                              // [T4]
    // [T5 삭제] EmptyHandedMoney, TulipGardenCount, TycoonMoney.  [T11 삭제됨] TotalDays (T5~T11 shim = WorkDays) — 대체: WorkDays, BossDay
}
public static class Pricing
{
    public static int GradePct(Grade grade);                                           // v2 그대로
    public static int SalePrice(int basePrice, Grade grade, bool popular);             // v2 그대로 (= copyIndex 1)
    public static int SaturationPct(int copyIndex);                                    // [T4] 1 → 100, 2 → 60, ≥ 3 → 30, < 1 → ArgumentOutOfRangeException
    public static int SalePrice(int basePrice, Grade grade, bool popular, int copyIndex);
    //   [T4] floor(floor(base × GradePct × (popular ? 150 : 100) / 10000) × SaturationPct(k) / 100). 정수 연산(곱 후 내림). 최대 곱 52 × 150 × 150 = 1,170,000
    //   base < 0·grade 무효·k < 1 → ArgumentOutOfRangeException
    // [T11 삭제됨] SalePrice(string modelId, Grade grade, int day) — 대체: DisplayedPiece.Price (NightRules.Price)
}
public enum RunEndReason { None = 0, Completed = 1 /* [T5 삭제] */, Bankrupt = 2, QuotaFailed = 3 /* [T4] */, BossLost = 4 /* [T4] */, BossWon = 5 /* [T4] */ }   // A3-9
public sealed class CompletionCounts : IEquatable<CompletionCounts>   // [T5] API 그대로, 크기 = ModelCatalog.Models.Count × 3
public sealed class SalesCounts : IEquatable<SalesCounts>             // [T5] 작품별 판매 수 (R-020, R-025 입력)
{
    public static readonly SalesCounts Empty;
    public int Get(string modelId);                    // 모르는 ID·null → 0
    public SalesCounts With(string modelId, int count);   // 모르는 ID → ArgumentException, count < 0 → ArgumentOutOfRangeException
    public SalesCounts Increment(string modelId);
    public int Sum { get; }                            // 전체 판매 수
    // Equals/GetHashCode = 값 비교
}
// [T5 삭제] EndingRules (v2) → C-335
```

## C-331 진행 (`Origami.Core.Run`, 신설 [T4]) — R-005, R-015~R-017, R-022, R-023 (시점 함수)

```csharp
public sealed class QuotaInfo : IEquatable<QuotaInfo>   // 불변, 값 비교
{
    public int Number { get; }   // 1..4 (QuotaPaid(n)의 n)
    public int Night { get; }    // 3, 6, 9, 12
    public int Amount { get; }   // 30, 100, 260, 610
}
public static class RunCalendar
{
    public const int FinalChapter = 5;                        // 13일 = "마지막 밤"
    public static int ChapterOf(int day);                     // 1..12 → ceil(day / 3), 13 → 5. 그 밖 ArgumentOutOfRangeException
    public static int ChapterStartDay(int chapter);           // 1..5 → 1, 4, 7, 10, 13. 그 밖 ArgumentOutOfRangeException
    public static bool IsSnapshotMorning(int day);            // day ∈ {1, 4, 7, 10, 13}. 1..13 밖 ArgumentOutOfRangeException
    public static IReadOnlyList<QuotaInfo> Quotas { get; }    // (1, 3, 30), (2, 6, 100), (3, 9, 260), (4, 12, 610)
    public static QuotaInfo QuotaOn(int night);               // 할당량 밤이면 그 값, 아니면 null. 1..13 밖 ArgumentOutOfRangeException
    public static QuotaInfo NextQuota(int day);               // 1..12 → Night ≥ day인 첫 할당량 (R-022), 13 → null. 1..13 밖 ArgumentOutOfRangeException
    public static IReadOnlyList<QuotaInfo> PaidBefore(int day);   // Night < day인 할당량 (RunSetup 기록 채우기, D-360). 1..13 밖 ArgumentOutOfRangeException
}
public sealed class SaleItem   // 입력 (공개 생성자)
{
    public SaleItem(string modelId, string bookId, int basePrice, Grade grade);
    //   id null·"" → ArgumentException, basePrice < 0 → ArgumentOutOfRangeException, grade ∉ ★1..★3 → ArgumentOutOfRangeException
    public string ModelId { get; } public string BookId { get; } public int BasePrice { get; } public Grade Grade { get; }
}
public sealed class PricedSale { public string ModelId { get; } public string BookId { get; } public Grade Grade { get; }
                                 public int CopyIndex { get; } public bool Popular { get; } public int Price { get; } }
public enum QuotaStatus { None = 0, Paid = 1, Failed = 2 }
public sealed class QuotaOutcome
{
    public QuotaStatus Status { get; }
    public QuotaInfo Quota { get; }          // None이면 null
    public int MoneyBefore { get; }          // 그 밤 판매를 더한 뒤, 할당량 전 돈 (Failed면 = 정산 후 돈)
    public int Shortfall { get; }            // Failed: Amount − MoneyBefore (> 0), 그 밖 0
}
public sealed class NightOutcome
{
    public int SettledDay { get; }                       // 1..12
    public IReadOnlyList<PricedSale> Sales { get; }      // 진열 순서
    public int Total { get; }
    public QuotaOutcome Quota { get; }
    public int MoneyAfter { get; }                       // 판매 + 할당량 뒤 (F-011 AC-07 "정산 후 돈")
    public RunEndReason EndReason { get; }               // None, QuotaFailed, Bankrupt
    public int NextDay { get; }                          // QuotaFailed → SettledDay, 그 밖 SettledDay + 1 (12일 → 13)
    public bool ReachedBossEve { get; }                  // SettledDay == 12 ∧ EndReason == None
}
public static class NightRules
{
    public static IReadOnlyList<PricedSale> Price(IReadOnlyList<SaleItem> display, string popularBookId);
    //   R-015: i번째 k = 1..i번째 중 같은 ModelId 수(등급 무관), Popular = BookId == popularBookId (null이면 모두 false),
    //   Price = Pricing.SalePrice(BasePrice, Grade, Popular, k). display null·원소 null → ArgumentNullException. 순수, 결정적.
    public static NightOutcome Settle(int day, int money, IReadOnlyList<SaleItem> display, string popularBookId);
    //   day ∉ 1..12 → ArgumentOutOfRangeException, money < 0 → ArgumentOutOfRangeException, display null → ArgumentNullException.
    //   1 판매: m = money + Σ Price(display). 2 할당량(QuotaOn(day) ≠ null): m ≥ Q → Paid, m −= Q / m < Q → Failed, EndReason QuotaFailed, NextDay = day, 끝.
    //   3 day == 12 → NextDay 13, ReachedBossEve, 파산 검사 없음, 끝. 4 그 밖 NextDay = day + 1, m < PaperCost → Bankrupt.
    //   (이야기 발동·스냅숏·기록 갱신은 호출자 OrigamiGame — C-350)
}
```
- 기대(T4 시험, 함수 수준): `Price([house★2, house★3, house★1], B1)` = [12, 10, 2], `[house★3, house★2, house★1]` = [18, 7, 2]. `Settle(3, 20, [], B1)` → Failed(30), MoneyAfter 20, NextDay 3. `Settle(3, 30, [], B1)` → Paid, MoneyAfter 0, NextDay 4, **Bankrupt**(F-001 AC-09). `Settle(12, 610, [], B6)` → Paid, 0, NextDay 13, ReachedBossEve, EndReason None. `Settle(5, 1, [], B2)` → Bankrupt, NextDay 6. `Settle(12, 609, [], B6)` → Failed.

## C-335 엔딩 (`Origami.Core.Endings`, 신설 [T4]) — R-018 v3, CONTENT §8

```csharp
public static class EndingIds { public const string Debt = "BAD-1", FoldedNight = "BAD-2", RisingDragon = "TRUE", Dawn = "GOOD"; }
public enum RetryKind { None = 0, Chapter = 1, LastNight = 2 }      // BAD-1 → Chapter, BAD-2 → LastNight, TRUE·GOOD → None
public sealed class EndingDefinition { public string Id { get; } public int Priority { get; } public string DisplayName { get; } public string Text { get; } public RetryKind Retry { get; } }
public static class EndingCatalog
{
    public const string EpilogueText = "공방의 등불은 그 뒤로도 꺼지지 않았다.";
    public static IReadOnlyList<EndingDefinition> Endings { get; }  // 우선순위 순: BAD-1 빚, BAD-2 접힌 밤, TRUE 날아오른 용, GOOD 새벽 (문구 = GAME_RULES R-018 표 = CONTENT §8)
    public static EndingDefinition Find(string id);                 // 모르는 ID·null → null
}
public sealed class EndingResult : IEquatable<EndingResult> { public string EndingId { get; } public bool Epilogue { get; } }
public static class EndingRules
{
    public static EndingResult Evaluate(RunEndReason reason, int finalMoney, int ownedBookCount, Grade dragonGrade, int lampsLost);
    //   예외: reason None·Completed·정의 밖 → ArgumentOutOfRangeException; finalMoney < 0, ownedBookCount ∉ 1..6, lampsLost ∉ 0..3 → ArgumentOutOfRangeException;
    //         reason BossWon ∧ dragonGrade < ★2 → ArgumentException (R-018 "BossWon이면 용 ★2 이상").
    //   1 QuotaFailed ∨ Bankrupt → BAD-1 · 2 BossLost → BAD-2 · 3 BossWon ∧ dragonGrade == ★3 ∧ ownedBookCount == 6 → TRUE · 4 BossWon → GOOD.
    //   Epilogue = (TRUE ∨ GOOD) ∧ finalMoney ≥ RuleConstants.EpilogueMoney. lampsLost는 결과에 쓰지 않는다(F-012 AC-02).
}
```

## C-340 이야기 장면 (`Origami.Core.Story`, 신설 [T4]) — R-024, F-015

```csharp
public static class StoryBeatIds { public const string S1 = "S1", S2 = "S2", S3 = "S3", S4 = "S4", S5 = "S5", S6 = "S6", S7 = "S7", S8 = "S8", S9 = "S9", S10 = "S10", S11 = "S11"; }
public enum StoryTriggerKind { DayMorning = 1, QuotaPaid = 2, BookFirstOpen = 3, BossIntro = 4, BossPhase2 = 5, BossWin = 6 }
public enum StoryBeatKind { Overlay = 1, Prop = 2, Margin = 3 }   // S2·S6 Prop, S4 Margin, 나머지 Overlay
public sealed class StoryBeat
{
    public string Id { get; } public int Order { get; }              // 1..11 (표 순서)
    public StoryTriggerKind Trigger { get; }
    public int TriggerNumber { get; }                                 // DayMorning: 일차(S1·S2 = 1, S6 = 8), QuotaPaid: 1..4 (S3·S5·S7·S8), 그 밖 0
    public string TriggerBookId { get; }                              // S4 = "B3" (리터럴 — Story는 Catalog를 참조하지 않음, T5 교차 시험), 그 밖 null
    public StoryBeatKind Kind { get; }
    public string Text { get; }                                       // R-024 문구 그대로 (S2·S6 "")
    public bool Rereadable { get; }                                   // 문 편지 다시 보기 대상: S1·S3·S5·S7·S8
}
public static class StoryCatalog
{
    public const string LastPageTitle = "마지막 쪽 — 용";             // S10 덮개 제목 (9자, 글 분량 합계 536자에 포함 — 리뷰 045 W-1·046 W-3 정정, 코드 주석·시험과 같음)
    public static IReadOnlyList<StoryBeat> Beats { get; }            // S1..S11
    public static StoryBeat Find(string id);                         // 모르는 ID·null → null
    public static IReadOnlyList<string> Fire(StoryTriggerKind trigger, int number, string bookId, IEnumerable<string> alreadyFired);
    //   Trigger == trigger이고 (DayMorning·QuotaPaid: TriggerNumber == number / BookFirstOpen: TriggerBookId == bookId / 그 밖: 인자 무시)이며
    //   alreadyFired에 없는 장면 ID를 표 순서로. alreadyFired null → ArgumentNullException. 상태 없음(기록은 OrigamiGame).
}
```
- 기대: `Fire(DayMorning, 1, null, [])` = [S1, S2], `Fire(DayMorning, 8, …)` = [S6], `Fire(QuotaPaid, 3, …)` = [S7], `Fire(BookFirstOpen, 0, "B3", [S1, S2])` = [S4], 이미 발동한 장면은 빈 목록. 문구 있는 9개(S1·S3·S4·S5·S7·S8·S9·S10·S11) 글자 수 합 = 339(공백·문장부호 포함, F-015 AC-01). `LastPageTitle.Length` = 9("마지막", 공백, "쪽", 공백, "—", 공백, "용"). 글 분량 합계 = 339 + 엔딩 문구·덧붙는 줄 188 + 9 = **536**자(예산 600 안). GAME_RULES R-024의 "8자 / 535자" 표기는 옛 계산이다(기획 문서 정정은 game-designer 후속).

---

## C-350 `OrigamiGame` v3 (`Origami.Core.Game`) — R-001~R-026 [T5, 보스 명령 T6]

```csharp
public sealed class OrigamiGame
{
    public OrigamiGame();                         // = NewRun 직후 (S1·S2 기록, 1장 스냅숏)
    public OrigamiGame(RunSetup setup);           // [T5] C-360 시험 시작 상태. setup null → ArgumentNullException
    public GameSnapshot Snapshot { get; }         // 불변. 수락된 명령마다 새 객체, 거부 시 같은 참조
    public CommandResult NewRun();
    public CommandResult Interact(string target);
    public CommandResult StandUp();
    public CommandResult OpenBook(string bookId); // [T5] null = 현재 책
    public CommandResult CloseBook();
    public CommandResult TurnPage(int page);
    public CommandResult BuyBook(string bookId);  // [T5]
    public CommandResult CloseCounter();
    public CommandResult Sleep(bool yes);
    public CommandResult TakeSheet();
    public CommandResult Fold(Vec2 grab, Vec2 drop, bool mountain, int layers);
    public CommandResult Crease(Vec2 grab, Vec2 drop, int layers);
    public CommandResult Flip(); public CommandResult Undo(); public CommandResult Unfold();
    public CommandResult Finish(); public CommandResult Discard(); public CommandResult SkipGuide();
    public CommandResult RestoreChapter();        // [T5]
    public CommandResult BuyLampOil();            // [T6]
    public CommandResult StartBoss();             // [T6]
    // [T11 삭제됨] OpenBook() — 대체: OpenBook(null).  BuyPage(string modelId) — 대체: BuyBook(bookId)
}
```

### 거부 순서와 동작 (R-019: `NewRun`·`RestoreChapter` 외 모든 명령은 RunEnded → WrongMode 먼저. 거부 = 상태·스냅숏 참조 불변, `Beats` 빈 목록)

"책이 보임" = 모드 Bookshelf, 또는 (Seated ∨ Boss) ∧ 책 펼침. "읽을 수 있는 책" = 보유 책 ∨ (BOSS ∧ 보스 2단계 ∧ 보스 진행 중). "13일 걷기" = Day 13 ∧ Walking(항상 보스 전).

| 명령 | 검사 순서 (첫 사유로 거부) | 수락 시 | 규칙 |
|---|---|---|---|
| `NewRun` | 없음 | R-002 상태(D-320 시작값), 스냅숏·다시 하기 0 초기화, 이야기 `Fire(DayMorning, 1)` → 기록·`Beats` [S1, S2], 1장 스냅숏 | R-002, R-023 |
| `Interact(t)` | RunEnded → WrongMode(≠ Walking, 또는 13일 ∧ t ∈ {table, bed}) → UnknownTarget(`!IsValid(t)`: null, "", door, 모르는 값) → (bed) SheetOnTable | table → Seated(책 닫힘, HasSat), bookshelf → Bookshelf(현재 책; B3이고 S4 없음 → `Fire(BookFirstOpen, B3)`), counter → Counter, bed → SleepConfirm | R-003, R-004, R-024 |
| `StandUp` | RunEnded → WrongMode(≠ Seated; Boss 포함) | Walking, 책 닫힘, 종이 그대로 | R-003 |
| `OpenBook(b)` | RunEnded → WrongMode(Bookshelf·Seated·Boss 아님) → UnknownBook(b ≠ null ∧ `!BookIds.IsKnown(b)`, "" 포함) → NotAvailable(b == BOSS ∧ 읽을 수 없음) | b ≠ null이면 현재 책 = b(그 책의 현재 쪽 유지). Seated·Boss: 책 펼침(이미 펼침·같은 책 = 변화 없이 수락). 결과의 현재 책이 B3이고 S4 없음 → [S4] | R-010, R-024 |
| `CloseBook` | RunEnded → WrongMode(Seated·Bookshelf·Boss 아님) | Seated·Boss: 책 닫힘(멱등). Bookshelf: Walking | R-003 |
| `TurnPage(p)` | RunEnded → WrongMode(책이 안 보임) | 현재 책의 쪽 = 읽을 수 있으면 `ClampToSpread(p)`, 아니면 0 | R-010 |
| `BuyBook(b)` | RunEnded → WrongMode(책이 안 보임, 또는 Boss) → UnknownBook(`!BookIds.IsShelfBook(b)`: null, "", BOSS, 모르는 값) → AlreadyOwned(B1 포함) → NotEnoughMoney(돈 < 값) | 돈 −값, 총 책값 +값, 보유 추가(현재 책·쪽 그대로). 13일 걷기 전 Bookshelf에서도 가능 | R-014 |
| `CloseCounter` | RunEnded → WrongMode(≠ Counter) | Walking | R-003 |
| `Sleep(yes)` | RunEnded → WrongMode(≠ SleepConfirm) | no: Walking. yes: 아래 "정산" | R-016 |
| `TakeSheet` | RunEnded → WrongMode(Seated·Boss 아님) → SheetOnTable → NoSheetsLeft(Seated: 남은 종이 0 / Boss: 보스 종이 0) → NotEnoughMoney(Seated ∧ 유료 ∧ 돈 < 2) | Seated: v2와 같음(첫 종이 무료 = 튜토리얼). Boss: 무료, `BossRules.TakeSheet`, **튜토리얼 아님·무료 종이 안 씀**(A3-6) | R-006, R-008 |
| `Fold`/`Crease` | RunEnded → WrongMode(Seated·Boss 아님) → NoSheet → InvalidFold(v2 C-150과 같은 하위 순서: layers < 0 → InvalidLayers, NaN·∞ → NothingToFold, 엔진 FoldError) | 적용, 가이드 점수(튜토리얼 종이만) | R-007 |
| `Flip`/`Undo`/`Unfold` | RunEnded → WrongMode(Seated·Boss 아님) → NoSheet (→ Undo·Unfold: NothingToUndo) | v2와 같음 | R-007 |
| `Finish` | RunEnded → WrongMode(Seated·Boss 아님) → NoSheet → NoFolds | Seated: 후보 = `ModelIdsOf(보유 책)`. 작품 → 진열 끝에 추가(`NightRules.Price`로 k·가격표 고정, A3-7), 완성 수 +1 / 구겨짐 → 실패 +1. Boss: 아래 "보스". 튜토리얼 종이면 튜토리얼 끝 | R-009, R-012, R-013, R-025 |
| `Discard` | RunEnded → WrongMode(Seated·Boss 아님) → NoSheet | Seated: 실패 +1. Boss: `BossRules.Discard`(실패 수 안 셈) | R-009, R-025 |
| `SkipGuide` | RunEnded → WrongMode(≠ Seated; Boss 포함) → NoGuide | v2와 같음 | R-008 |
| `RestoreChapter` | WrongMode(종료 아님) → NoRetry(EndReason == BossWon) — **RunEnded 검사 없음** | `RunData` ← 마지막 스냅숏 복제, 장면 상태 초기화(Walking·책 닫힘·종이·진열·보스 없음·종료 아님·엔딩 없음), 다시 하기 +1, `Beats` 빈 목록 | R-023 |
| `BuyLampOil` [T6] | RunEnded → WrongMode(≠ Counter 또는 Day ≠ 13) → AlreadyOwned(기름 있음) → NotEnoughMoney(돈 < 100) | 돈 −100, 총 기름값 +100, 기름 있음 | R-026 |
| `StartBoss` [T6] | RunEnded → WrongMode(≠ Walking 또는 Day ≠ 13 또는 보스 시작함) | Boss(책 닫힘), 보스 = `BossRules.Start(판매 수, 기름)`, [S9] | R-025 |

**정산** (`Sleep(yes)`, R-016): `o = NightRules.Settle(일차, 돈, 진열 → SaleItem, BookCatalog.PopularBookId(일차))`.
1. 돈 = o.MoneyAfter, 총 판매액 += o.Total, 판매 줄마다 `Sales.Increment`, 진열 비움.
2. o.Quota Paid → 낸 할당량 수 +1·합계 +Q, `Fire(QuotaPaid, n)`.
3. o.EndReason ≠ None → 종료(아래, 일차 = o.NextDay). 아니면 일차 = o.NextDay, 남은 종이 = (13 ? 0 : 6), Walking, 13이 아니면 `Fire(DayMorning, 일차)`, `IsSnapshotMorning(일차)`이면 스냅숏(장 = `ChapterOf(일차)`).
4. `CommandResult.Settlement` = C-351 `SettlementResult`, `Beats` = 2·3에서 발동한 것(순서대로).

**보스** [T6] (모드 Boss의 `Finish`/`Discard`): 후보 = 보스 1단계 `ModelIdsOf(보유 책)`, 2단계 `ModelIdsOf(보유 책 + BOSS)`. `turn = BossRules.Finish(보스, 판정)`(또는 `Discard`), 보스 = turn.State. turn.EnteredDragonPhase → [S10], turn.Kind == Won → [S11]·종료(BossWon), turn.State.Lost → 종료(BossLost). 진열·완성 수·판매 수·실패 수는 바뀌지 않는다(R-025 "다른 점" 5).

**종료**: EndReason 설정, 모드 Ended, 책 닫힘, `EndingRules.Evaluate(사유, 돈, 보유 책 수, 보스?.DragonGrade ?? None, 보스?.LampsLost ?? 0)` → EndingId·Epilogue.

- 불변식(모든 시험 도우미가 명령마다 확인): 돈 ≥ 0; 돈 = 20 + 총 판매액 − 총 종이값 − 총 책값 − 총 기름값 − 낸 할당량 합계(R-020); 1 ≤ 일차 ≤ 13; 0 ≤ 남은 종이 ≤ 6(13일 0); 보스 종이 0..11; 모든 책의 현재 쪽 짝수; 종료 ⇔ EndingId ≠ null ⇔ 모드 Ended.
- 결정성(R-001): 같은 명령 열(그리고 같은 `RunSetup`) → 같은 스냅숏 값. `RestoreChapter` 직후 값 = 스냅숏 시점까지의 명령 열을 새 게임에 다시 적용한 값(다시 하기 횟수만 다름) — `GameSnapshot` 공개 프로퍼티 전부를 리플렉션으로 비교하는 시험 도우미로 확인(A3-4).

## C-351 v3 결과·스냅숏 타입 (`Origami.Core.Game`) — R-003, R-016, R-019, R-020, R-023, F-001, F-011 AC-07, F-012 AC-08 — 모두 불변 [T5, 보스 필드 T6]

```csharp
public enum WorkshopMode { Walking = 1, Seated = 2, Bookshelf = 3, Counter = 4, SleepConfirm = 5, Ended = 6, Boss = 7 /* [T6] */ }
public enum RejectReason { None = 0, RunEnded = 1, WrongMode = 2, UnknownTarget = 3, SheetOnTable = 4, NoSheetsLeft = 5, NotEnoughMoney = 6,
    NoSheet = 7, InvalidFold = 8, NothingToUndo = 9, NoFolds = 10, NoGuide = 11,
    UnknownBook = 12 /* [T5] v2 UnknownModel 자리 */, AlreadyOwned = 13, NotAvailable = 14 /* [T5] */, NoRetry = 15 /* [T5] */ }

public sealed class CommandResult   // v2 멤버 그대로 + [T5]
{
    public IReadOnlyList<string> Beats { get; }   // 이 명령으로 발동한 이야기 장면 ID (발동 순서, 없으면 빈 목록 — null 아님)
}
public sealed class SaleLine { public string ModelId { get; } public string BookId { get; } public Grade Grade { get; }
                               public bool Popular { get; } public int CopyIndex { get; } public int Price { get; } }   // [T5] BookId·CopyIndex 추가
public sealed class SettlementResult
{
    public int SettledDay { get; } public IReadOnlyList<SaleLine> Lines { get; } public int Total { get; }
    public QuotaOutcome Quota { get; }            // [T5] C-331
    public int MoneyAfter { get; }                // [T5 뜻 바뀜] 할당량까지 뺀 정산 후 돈
    public RunEndReason EndReason { get; }        // None, QuotaFailed, Bankrupt
    public int NextDay { get; }                   // [T5]
    public string NextPopularBookId { get; }      // [T5] 계속이고 NextDay ≤ 12이면 그날 인기 책, 그 밖 null
    // [T5 삭제] NextPopularModelId
}
public sealed class DisplayedPiece   // v2 (ModelId, Grade, Score, Percent, Shape) + [T5]
{
    public string BookId { get; } public int CopyIndex { get; } public bool Popular { get; } public int Price { get; }   // 진열 순간 고정(A3-7) = 그 밤 정산 가격
}
// SheetSnapshot: v2 그대로 (보스 종이는 IsTutorial false, Guide null)
public sealed class GameSnapshot
{
    public int Day { get; } public int Money { get; } public int SheetsLeft { get; }             // 일차 1..13, 남은 종이 0..6 (13일 0)
    public WorkshopMode Mode { get; } public bool BookOpen { get; } public bool BookVisible { get; }
    public string CurrentBookId { get; }                     // [T5] 책상 위 책 = 마지막으로 편 책 (NewRun B1)
    public int BookPage { get; }                             // 현재 책의 현재 쪽 (짝수)
    public int PageOf(string bookId);                        // [T5] 그 책의 현재 쪽, 모르는 ID → ArgumentException
    public IReadOnlyList<string> OwnedBookIds { get; }       // [T5] Order 순
    public IReadOnlyList<string> OwnedModelIds { get; }      // [T5 뜻] = BookCatalog.ModelIdsOf(OwnedBookIds) (dragon 없음)
    public bool BossPageAvailable { get; }                   // [T6] 보스 2단계 ∧ 보스 진행 중 (책등 줄에 BOSS)
    public bool FreeSheetAvailable { get; } public bool TutorialFinished { get; } public bool HasSat { get; }
    public SheetSnapshot Sheet { get; } public IReadOnlyList<DisplayedPiece> Display { get; }
    public CompletionCounts Completions { get; } public SalesCounts Sales { get; }               // Sales [T5]
    public int FailureCount { get; } public int TotalSales { get; } public int TotalPaperCost { get; } public int TotalBookCost { get; }
    public int TotalOilCost { get; } public int QuotasPaidCount { get; } public int QuotasPaidTotal { get; } public int RetryCount { get; }   // [T5]
    public int Chapter { get; }                              // [T5] RunCalendar.ChapterOf(Day)
    public string PopularBookId { get; }                     // [T5] 오늘 인기 책, 13일 null
    public QuotaInfo NextQuota { get; }                      // [T5] RunCalendar.NextQuota(Day), 13일 null
    public IReadOnlyList<string> StoryLog { get; }           // [T5] 발동한 장면 ID (발동 순서)
    public bool LampOil { get; }                             // [T5] (T6 전에는 늘 false)
    public BossState Boss { get; }                           // [T6] StartBoss 전 null, 끝난 뒤에도 마지막 값
    public int RetryChapter { get; }                         // [T5] 마지막 스냅숏의 장 1..5 (5 = 마지막 밤)
    public bool CanRestore { get; }                          // [T5] IsEnded ∧ EndReason ≠ BossWon
    public RunEndReason EndReason { get; } public string EndingId { get; }
    public bool Epilogue { get; }                            // [T5] 덧붙는 줄
    public bool IsEnded { get; }
    // [T11 삭제됨] PopularModelId (T5~T11 shim, 항상 null) — 대체: PopularBookId
}
```

## C-355 보스 (`Origami.Core.Boss`, 신설 [T6]) — R-025, R-026, F-016

```csharp
public enum BossPhase { Demands = 1, Dragon = 2 }
public sealed class BossState   // 불변
{
    public BossPhase Phase { get; }
    public int Hp { get; }                         // 12 → 0 (0 아래로 안 감)
    public int Lamps { get; }                      // 3 → 0
    public int SheetsLeft { get; } public int SheetsTotal { get; }   // 시작 9 (+2 기름 = 11)
    public IReadOnlyList<string> Demands { get; }  // 4개, 순환
    public int DemandIndex { get; }                // 0..3
    public string CurrentDemandId { get; }         // Phase Demands: Demands[DemandIndex], Dragon: null (그림자 사라짐)
    public int Hits { get; } public int SheetsUsed { get; } public int LampsLost { get; }
    public Grade DragonGrade { get; }              // 승리 때만 ★2/★3, 그 밖 None
    public bool Won { get; } public bool Lost { get; } public bool IsOver { get; }   // IsOver = Won ∨ Lost
}
public enum BossTurnKind { Hit = 1, Miss = 2, TooWeak = 3, Won = 4, Discarded = 5 }
public sealed class BossTurn { public BossState State { get; } public BossTurnKind Kind { get; } public bool EnteredDragonPhase { get; } }
public static class BossRules
{
    public static IReadOnlyList<string> DemandList(SalesCounts sales);
    //   판매 수 > 0인 작품을 (판매 수 내림차순, 같으면 카탈로그 순서)로 4개. 모자라면 plane, house, envelope, hat 중 목록에 없는 것을 그 순서로 채움. sales null → ArgumentNullException
    public static BossState Start(SalesCounts sales, bool lampOil);   // Demands, Hp 12, Lamps 3, SheetsLeft = SheetsTotal = 9 + (기름 ? 2 : 0)
    public static BossState TakeSheet(BossState s);                  // SheetsLeft − 1, SheetsUsed + 1. s null → ANE, SheetsLeft 0 또는 IsOver → InvalidOperationException
    public static BossTurn Finish(BossState s, RecognitionResult r);
    //   Demands 단계: r.ModelId == CurrentDemandId → Hit: Hp = max(0, Hp − ★), Hits + 1, DemandIndex = (i + 1) mod 4; Hp == 0 → Phase Dragon, EnteredDragonPhase.
    //                 그 밖(다른 작품·구겨짐) → Miss: Lamps − 1, LampsLost + 1 (요구 그대로).
    //   Dragon 단계: r.ModelId == dragon ∧ ★ ≥ 2 → Won(DragonGrade = ★) / dragon ★1 → TooWeak(변화 없음) / 그 밖 → Miss.
    //   Won이 아니면 패배 검사: Lamps == 0 ∨ SheetsLeft == 0 → Lost (종이는 이미 테이블에서 사라짐).  s·r null → ANE, IsOver → InvalidOperationException
    public static BossTurn Discard(BossState s);                     // Kind Discarded, 등불·Hp 그대로, 패배 검사 같음
}
```
- 기대(F-016 AC-01): 판매 {plane 10, house 3} → [plane, house, envelope, hat]. {house 3, plane 3, cat 5, dog 5, tulip 1} → [cat, dog, plane, house]. {tulip 2} → [tulip, plane, house, envelope]. 없음 → [plane, house, envelope, hat]. (cat은 T7 뒤에 카탈로그에 있으므로 이 줄은 T9의 `CatalogCompleteTests`가 단언(ARCHITECTURE §15.8 T9 AC) — T6은 cat 대신 이미 있는 작품으로 같은 성질을 시험한다.)

## C-360 `RunSetup` (`Origami.Core.Game`) [T5] — FEATURE "공통 표기" `Day(d, M, 책)`·`Eve(M, 책, 판매 수)`

```csharp
public sealed class RunSetup   // 불변
{
    public RunSetup(int day, int money, IEnumerable<string> ownedBookIds, IEnumerable<KeyValuePair<string, int>> salesCounts = null);
    //   day ∉ 1..13 → ArgumentOutOfRangeException, money < 0 → ArgumentOutOfRangeException, ownedBookIds null → ArgumentNullException,
    //   책에 B1 없음·B1~B6 아닌 ID·중복 → ArgumentException, 판매 작품이 보유 책의 판매 작품이 아님·수 < 0 → ArgumentException
    public int Day { get; } public int Money { get; } public IReadOnlyList<string> OwnedBookIds { get; } public SalesCounts Sales { get; }
}
```
- `new OrigamiGame(setup)`: d일 아침 걷기(13 = 보스 전야, 남은 종이 0), 그 밖은 `NewRun` 값 + 기록은 D-360 규칙(돈 불변식이 성립하게), 이 상태 = 마지막 스냅숏(장 = `ChapterOf(d)`), 다시 하기 0. 이야기 기록은 그 아침까지 발동했을 장면(D-360). 명령이 아니므로 `Beats` 없음.
- 쓰는 곳: Core 시험, PlayMode 시험, `ShotTour`(디버그). 게임 경로(`ScreenFlow` 생성자)는 쓰지 않는다.

## C-370 v3 문구 (`Origami.Core.Texts`) — R-004, R-012, R-018, R-019, F-010, F-011 AC-09, F-012 AC-09, F-013 AC-01·AC-02 [T5, 보스 T6]

```csharp
public sealed class HudData
{
    public int Day { get; } public int Money { get; } public int SheetsLeft { get; }
    public string PopularName { get; }            // [T5 뜻] 오늘 인기 책 이름 "「…」", 13일 ""
    public string PopularBookId { get; }          // [T5] 13일 null
    public QuotaInfo NextQuota { get; }           // [T5] 13일 null
    public bool IsBoss { get; } public int BossSheetsLeft { get; } public int BossLamps { get; } public int BossHp { get; }   // [T6] 보스 아니면 false / 0
    public IReadOnlyList<string> Lines { get; }
}
public static class GameTexts
{
    public static string ModelName(string modelId);                       // v2 그대로
    public static string BookTitle(string bookId);                        // [T5] "「첫걸음」" (BOSS "「마지막 쪽」"), 모르면 ""
    public static string ChapterName(int chapter);                        // [T5] 1 「빚」 2 「귀와 꼬리」 3 「지느러미와 날개」 4 「머리」 5 「마지막 주름」, 그 밖 AOOR
    public static string RejectMessage(RejectReason reason, FoldError foldError);                       // v2 시그니처 (= 아래 mode Seated)
    public static string RejectMessage(RejectReason reason, FoldError foldError, WorkshopMode mode);    // [T6]
    public static HudData Hud(GameSnapshot s);
    public static string InteractPrompt(string target);                   // v2 그대로 (= day 1)
    public static string InteractPrompt(string target, int day);          // [T5] door "E: 편지 보기", table ∧ 13일 "E: 마지막 밤", bed ∧ 13일 "", 그 밖 v2
    public const string WalkHint, TakeSheetHint, PostTutorialHint;        // v2 그대로
    public const string BossEveHint = "테이블에서 E: 마지막 밤";            // [T6] F-013
    public const string DragonTooWeak = "아직 모자라";                     // [T6] F-016 2단계 용 ★1
    public static string RecognitionLine(RecognitionResult r);            // v2 그대로
    public static string GuideTitle(GuideStep step);                      // v2 그대로
    public static IReadOnlyList<string> SettlementLines(SettlementResult r);
    public static IReadOnlyList<string> CounterLines(GameSnapshot s);
    public static IReadOnlyList<string> ResultLines(GameSnapshot s);
    public static IReadOnlyList<string> ResultButtons(GameSnapshot s);    // [T5] 첫 항목 = Enter (A3-17). 종료 아니면 빈 목록
}
```

**거부 문구** (F-013 AC-01, 2초 토스트): SheetOnTable "테이블 위 종이를 먼저 완성하거나 버리세요" · NoSheetsLeft "오늘은 종이를 다 썼어요. 침대에서 쉬세요"(mode Boss: "종이가 더 없어요") · NotEnoughMoney "돈이 모자라요" · NoFolds "아직 접지 않았어요" · InvalidFold → `FoldTexts.ErrorMessage` (v2 C-170 규칙) · NothingToUndo "되돌릴 것이 없어요" · **AlreadyOwned "이미 가지고 있어요"**(v2 "이미 가진 페이지예요" 대체) · **NotAvailable "아직 볼 수 없어요"** · NoSheet·NoGuide·WrongMode·UnknownTarget·UnknownBook·NoRetry·RunEnded·None → "".

**줄 형식** (`이름` = `ModelName`, `책` = `BookTitle`, 숫자는 InvariantCulture·구분 기호 없음, `[…]` = 조건부)

| 함수 | 줄 (위에서 아래) |
|---|---|
| `Hud(s).Lines` | `{d}일차 / 12`(13일 `마지막 밤`) → `돈 {M}원` → [1~12일] `오늘 남은 종이 {n} / 6` → [인기 책 있음] `오늘의 인기: {책}` → [다음 할당량 있음] `다음 빚: {N}일 밤 {Q}원` → [Seated·Boss ∧ 종이] `접은 횟수 {f} · 자국 {c}` → [T6, Boss] `보스 종이 {n} · 등불 {l} · 손님 {hp}` (화면에 무엇을 보일지는 C-194/C-394 — 걷기 화면은 돈 숫자만) |
| `SettlementLines(r)` | `{d}일차 정산` → 판매 줄마다 `{이름} ★{n} {k}번째 {P}원`(+ 인기 책이면 ` (인기)`), 없으면 `팔린 작품이 없어요` → `합계 {T}원` → [Paid] `빚 {Q}원 냄 → 남은 돈 {M}원` / [Failed] `빚 {Q}원 — 모자람 {Shortfall}원` → `정산 후 돈 {M}원` → 마지막 한 줄: 계속 ∧ NextDay ≤ 12 `내일의 인기: {책}`, NextDay 13 `마지막 밤이 밝아요`, QuotaFailed `빚을 갚지 못했어요`, Bankrupt `돈이 모자라 공방 문을 닫았어요` |
| `CounterLines(s)` | `{d}일차 판매대`(13일 `마지막 밤 판매대`) → [인기 책] `오늘의 인기: {책}` → 진열마다 `{이름} ★{n} 일치도 {xx}% · {k}번째 · 오늘 팔면 {P}원`(P = `DisplayedPiece.Price`), 비면 `진열된 작품이 없어요`(13일 `오늘 밤은 팔지 않아요`) → [1~12일] `합계 예상 {N}원` → [T6, 13일] `등불 기름 100원`(산 뒤 `등불 기름 있음`) |
| `ResultLines(s)` | [엔딩] `{엔딩 이름}` → `{엔딩 문구}` → [BAD-1] `{RetryChapter}장 {ChapterName}에서 멈췄어요` → [Epilogue] `EpilogueText` → `최종 돈 {M}원` → 카탈로그 순서로 완성 또는 판매가 있는 작품마다 `{이름}: ★3 a · ★2 b · ★1 c · 판매 s`(하나도 없으면 `완성한 작품이 없어요`) → `실패 {N}` → `총 판매액 {N}원` → `총 종이값 {N}원` → `총 책값 {N}원` → `총 기름값 {N}원` → `낸 빚 {count}번 · {total}원` → `다시 하기 {N}번` → [T6, 보스 시작함] `보스 종이 {used}장 · 꺼진 등불 {lost}개 · 명중 {hits}번 · 용 {★n 또는 없음}` |
| `ResultButtons(s)` | BAD-1 [`이 장 다시 하기 ({RetryChapter}장)`, `처음부터`], BAD-2 [`마지막 밤 다시 하기`, `처음부터`], TRUE·GOOD [`처음부터`] |

- 인자 null → `ArgumentNullException`(v2와 같음). 반환 목록은 읽기 전용 복사본.
- **할당량 줄 형식 불변식**(ORIGAMI-056, ARCHITECTURE A3-19): `SettlementLines(r)`에서 `"빚 "`(빚 + 공백 한 칸)으로 시작하는 줄은 `r.Quota.Status ≠ None`일 때의 할당량 줄(Paid `빚 {Q}원 냄 → …` / Failed `빚 {Q}원 — 모자람 …`) **하나뿐**이고, Status None이면 그런 줄이 없다. Runtime C-394가 이 머리로 강조할 줄을 찾으므로, 이 머리를 바꾸는 작업은 `OrigamiGui.QuotaLinePrefix`와 PlayMode 강조 시험을 같은 작업에서 고친다(Core 표면에 할당량 줄 플래그는 두지 않는다).

## C-371 v3 화면 흐름 (`Origami.Core.Screens`) — R-003, R-004, R-023, R-024, F-003, F-012 AC-09, F-015, F-016 [T5, 보스 T6]

```csharp
public enum Overlay { None = 0, PauseMenu = 1, ConfirmNewRun = 2, Settlement = 3, Result = 4, Story = 5 /* [T5] */, Letters = 6 /* [T5] */ }
public sealed class ScreenFlow   // v2 멤버 + 아래
{
    public string CurrentBeatId { get; }                 // [T5] Overlay Story에서 보이는 장면, 그 밖 null
    public IReadOnlyList<string> PendingBeatIds { get; } // [T5] 그다음 차례 (Overlay 종류 장면만)
    public IReadOnlyList<string> LetterIds { get; }      // [T5] StoryLog 중 Rereadable 장면 (발동 순서)
    public string SelectedLetterId { get; }              // [T5] Overlay Letters에서 고른 장면, 없으면 null
    public bool BossEveHintVisible { get; }              // [T6] 13일 걷기 ∧ 보스 전 ∧ 이 아침에 아직 테이블 E를 안 함 (1회)
    public CommandResult OpenBook(string bookId);        // [T5]
    public CommandResult BuyBook(string bookId);         // [T5]
    public CommandResult RestoreChapter();               // [T5] Overlay Result(또는 덮개 없는 종료)에서만 Core 호출, 그 밖 WrongMode. 수락 → Overlay None, 종이 변화 Reset
    public CommandResult StartBoss();                    // [T6]
    public CommandResult BuyLampOil();                   // [T6]
    public void AcknowledgeStory();                      // [T5] Story → 다음 대기 장면 / (종료면) Result / None
    public void OpenLetters();                           // [T5] Walking ∧ 덮개 없음 → Letters
    public void SelectLetter(string beatId);             // [T5] Letters에서 LetterIds의 값만 (그 밖 무시)
    public void CloseLetters();                          // [T5] Letters → None
    // [T11 삭제됨] OpenBook(), BuyPage(string modelId) — 대체: OpenBook(string), BuyBook(string)
    // ToggleBook: Seated·Boss에서 책 펼침이면 CloseBook, 아니면 OpenBook(null)
}
```

- **이야기 덮개 대기열**(A3-5·A3-16): 수락된 명령의 `Beats` 중 `StoryCatalog.Find(id).Kind == Overlay`인 것을 차례로 쌓는다. 생성자·`ConfirmNewRun` 직후 S1이 Story 덮개로 열린다. `Sleep(yes)`로 Settlement 덮개가 열리면 영수증은 `AcknowledgeSettlement` 뒤에 Story로 보인다. Story 덮개가 다 닫히면 종료면 Result, 아니면 None. S9(보스 시작)·S10(2단계)·S11(승리 → 그다음 Result)도 같은 대기열. `RestoreChapter`는 대기열을 비운다.
- 덮개(None 아님) 동안 게임 명령은 v2처럼 Core를 부르지 않고 WrongMode(A2-11). Story·Letters 포함.
- `OpenPause`: (Walking ∨ Boss) ∧ 덮개 없음(A3-18). 메시지: v2 규칙 + 보스 2단계에서 dragon ★1 `Finish` → (Info, `DragonTooWeak`) [T6]. 거부 문구는 `RejectMessage(…, Snapshot.Mode)`.

**키 표 v3** (우선순위 v2 그대로: Escape > Enter > Interact > TakeSheet > Discard > Undo > Unfold > Flip > Book > SkipGuide > StandUp > PageLeft > PageRight). v2 표에서 바뀐 줄·새 줄만:

| 상황 | Escape | Enter | Interact (E) | 그 밖 |
|---|---|---|---|---|
| Overlay Story [T5] | AcknowledgeStory | — | AcknowledgeStory | — |
| Overlay Letters [T5] | CloseLetters | — | CloseLetters | — (고르기는 Runtime 버튼 → `SelectLetter`) |
| Overlay Result (또는 Mode Ended) | — | `CanRestore` ? RestoreChapter : ConfirmNewRun (A3-17) | — | — |
| Walking | OpenPause | — | candidate == door → OpenLetters; candidate == table ∧ Day 13 → StartBoss [T6] (T5에서는 Interact(table) → WrongMode, 무음); 그 밖 Interact(candidate) | — |
| Boss [T6] | OpenPause (끌기 중이면 Runtime이 먼저 소비) | Finish | — | TakeSheet·Discard·Undo·Unfold·Flip·Book(ToggleBook)·Page(책 펼침이면) = Seated와 같음, SkipGuide·StandUp — |

## C-380 방 v3 (`Origami.Core.Room`) [T5] — R-004, CONTENT §6.1

```csharp
public static class RoomLayout   // v2 + 문
{
    public static Vec2 InteractPoint(string target);   // + door → (−3.0, −2.2). 그 밖 v2 그대로 (모르는 대상 → ArgumentException)
}
public static class Interaction
{
    public static string Nearest(Vec2 position);              // v2 그대로 (= Nearest(position, 1))
    public static string Nearest(Vec2 position, int day);     // 후보 = table, bookshelf, counter, bed (day ≠ 13), door. 거리 규칙·반올림 v2와 같음,
                                                              // 동점 table > bookshelf > counter > bed > door. day ∉ 1..13 → ArgumentOutOfRangeException
}
```
- 문은 장애물을 늘리지 않는다(벽 안, CONTENT §6.1 새 소품 규칙). 시작 위치(−1.6, 0)에서 문 2.61m — 첫 화면 안내 없음(리뷰 N-4 유지).

---

## C-392 Runtime 책 화면 v3 (`Origami.Runtime.Book`) [T10] — F-007, F-008

```csharp
public interface IBookHost   // v3로 교체 (FakeBookHost·BookHostAdapter 같이)
{
    string CurrentBookId { get; } int CurrentPage { get; } IReadOnlyList<string> OwnedBookIds { get; }
    bool BossPageAvailable { get; } int Money { get; } QuotaInfo NextQuota { get; }
    void OpenBook(string bookId); void TurnPage(int page); void BuyBook(string bookId);
}
```
- `BookPanel`: 위쪽 책등 줄(B1~B6, `BossPageAvailable`이면 BOSS) — 보유 = 밝게, 미보유 = 어둡게 + 자물쇠, 색 = `BookDefinition.ColorHex`. 누르면 `OpenBook(b)`. 쪽 = `BookPages.Get(CurrentBookId, CurrentPage, OwnedBookIds)`(캐시 키 = 책·쪽·읽을 수 있음). 잠긴 책 0쪽 = 이름·기법·회색 실루엣 4·값·"사기"(돈 < 값이면 흐리게)·`다음 빚: N일 밤 Q`(`NextQuota`), 1쪽 = "봉인됨 — 이 책을 사세요". B3 0쪽 여백 = S4 문구 + 학 표시, BOSS 0쪽 = `LastPageTitle` + S10 문구. 목차 항목 → `TurnPage(CoverPage)`.
- 시험 훅(internal 허용): `SpineBookIds`, `ClickSpine(bookId)`, `ClickBuy()`. PlayMode 시험은 `FakeBookHost`로.

## C-393 Runtime 공방 통합 v3 (`Origami.Runtime.Gameplay`) — R-004, F-002, F-003, F-012 AC-09, F-016 [T10 → T11 → T12]

- 대상 후보 = `Interaction.Nearest(위치, Snapshot.Day)`. 안내 = `GameTexts.InteractPrompt(후보, Day)`. E는 v2처럼 `ScreenFlow.ProcessKeys`로(문·13일 테이블 분기는 Core 키 표 — C-371).
- 카메라: Boss 모드 = 앉은 접기 시점(Seated와 같은 0.6초 전환, 일어서기 없음). `CursorPolicy`: 잠금 = Walking ∧ 덮개 없음(v2 그대로 — Story·Letters·Boss는 풀림).
- `FoldHostAdapter`: Seated ∨ Boss에서 접기 허용(덮개 없음일 때).
- `RestoreChapter`·`ConfirmNewRun` 뒤 몸 위치·시선 = 시작 포즈(−1.6, 0)·요 90°(F-012 AC-09). 판별: `LastSheetChange.Kind == Reset`의 새 일련번호.
- 13일 덧문 열림·보스 하늘(T12), 엔딩 새벽빛(T12).

## C-394 `OrigamiGui` v3 (`Origami.Runtime.UI`) — F-011 AC-08·AC-09, F-012 AC-09, F-013, F-015 AC-06, F-016 [T10 → T11 → T12]

- 덮개: Story(종이 질감 카드, 문구 = `StoryCatalog.Find(CurrentBeatId).Text`, "E / Esc: 닫기") — **T10은 카드 + 문구 + 닫기 안내(최소)**, T11이 모양 완성. 카드 제목(T11 구현): S1 `WorkshopTexts.LetterTitle` "편지"(+ 붉은 밀랍 점), S3·S5·S7·S8 `WorkshopTexts.ReceiptTitle(Q)` "영수증 · Q원"(Q = 그 번호의 `RunCalendar.Quotas` 금액, + 동전), S9·S11 `WorkshopTexts.GuestTitle` "밤손님", S10 `StoryCatalog.LastPageTitle`, 그 밖 "". Letters(제목 `LettersTitle` "편지", `LetterIds`마다 버튼 `LetterLabel` — S1 "첫 편지", 영수증 "영수증 n"(n = 목록 위치) → `SelectLetter`, 고른 문구 표시, "닫기"). Settlement(`SettlementLines`, 할당량 줄 강조 — 아래). Result(`ResultLines` + `ResultButtons` → 첫 버튼 `RestoreChapter`(CanRestore) / `ConfirmNewRun`).
- **할당량 줄 강조**(F-011 AC-09, 결정 A3-19): `PendingSettlement.Quota.Status ≠ None` ∧ 줄이 Ordinal `StartsWith("빚 ")`(= `OrigamiGui.QuotaLinePrefix`)인 줄을 금색 굵게. 근거는 C-370 "할당량 줄 형식 불변식". 시험 훅 `EmphasizedLines`(PlayMode가 강조 줄 문자열을 단언 — 문구가 바뀌면 이 시험이 깨진다). Core 플래그(`GameTexts.QuotaLine` 등)는 만들지 않는다.
- 판매대 보기: `CounterLines`, 할당량을 낸 아침이면 뒤에 `ReceiptTitle(Q)` + 영수증 문장(CONTENT §6.8). 13일 ∧ 기름 없음이면 버튼 **`WorkshopTexts.BuyLampOil` "기름 사기(100)"**(= `"기름 사기(" + RuleConstants.LampOilPrice + ")"`, CONTENT §6.8·§6.10 표기 — 이전 판의 "등불 기름 100" 버튼 표기를 대체, 결정 A3-20) → `ScreenFlow.BuyLampOil`(T11). Core `CounterLines`의 13일 줄 `등불 기름 100원`/`등불 기름 있음`(C-370)은 버튼과 별개인 정보 줄로 그대로.
- **Runtime 꾸밈 글**(결정 A3-20): 위 제목·버튼 이름("편지", "밤손님", "영수증 · Q원", "첫 편지", "영수증 n", "기름 사기(100)")은 Runtime `WorkshopTexts`만 가지며 Core 문구가 아니다. 규칙 문장(이야기·정산·판매대·결과 줄, 거부 문구)은 Core만 만든다. 꾸밈 글은 R-024 글 분량(536자)에 세지 않는다.
- 안내: `BossEveHintVisible`이면 `BossEveHint`(T11). 보스 HUD(T12): 돈 자리에 보스 종이 수(종이 아이콘 + 숫자), 등불·손님 체력은 방 안 물건이 보여 줌.
- 걷기 HUD = 동전 + 돈 한 줄(v2 C-194 그대로 — "일차·남은 종이·인기·할당량" 글자 금지, F-013 AC-03).

## C-395 월드 소품 v3 (`Origami.Runtime.World`) [T10 → T11] — F-010 AC-07, F-011 AC-08, F-013 AC-03, F-015 AC-07, CONTENT §6.7·§6.10

| 소품 | v3 내용 | 작업 |
|---|---|---|
| `CalendarView` | 13칸(1~12 + 13 달), 지난 날 X, 오늘 굵은 테두리, 3·6·9·12 동그라미 + 금액(`RunCalendar.Quotas`) + 동전, 낸 할당량(`QuotasPaidCount`) 금액 위 X | T10 |
| `BoardView` | 오늘 인기 책 아이콘(책등 그림 + 번호 1~6 + "×1.5"), 13일 비움 | T10 |
| `PriceTagsView` | 숫자 = `DisplayedPiece.Price`, 인기 = `Popular`(주홍 `#C0301C` + 밑줄), `CopyIndex ≥ 2` → 숫자·밑줄 불투명도 0.5, 별 = 등급 | T10 |
| `PaperStackView` | 0~6장(보스: 보스 종이 0~11) + 꼬리표 | T10 (보스 T12) |
| 책장 책등 (신설 `ShelfView` 또는 `WorkshopView` 안) | B1~B6 왼쪽부터, 보유 밝게 | T10 |
| `DeskBookView` | 현재 책의 색 | T10 |
| 이야기 소품 (신설 `StoryPropsView`) | 문 밑 편지(StoryLog에 S1), 판매대 영수증(할당량을 낸 아침, 낸 금액), 비늘(StoryLog에 S6 — 8일 아침부터 끝까지), 기름병(13일) | T11 |

## C-397 효과음 v3 (`Origami.Runtime.Audio`) — F-014 AC-04·AC-04b, CONTENT §6.9 [T10 → T11 → T12, 파일 T13]

- 관찰 규칙은 A2-27 그대로(수락된 명령의 공개 상태 변화만). 새 요청: `coin` 1번 = `TotalBookCost` 증가(T10)·`TotalOilCost` 증가(T11)·`Settlement.Quota.Status == Paid`(T11, 판매 동전과 별도 1번). `paper_unfold` 1번 = Overlay가 Story로 바뀜 또는 `SelectedLetterId` 바뀜(T11). `hit` = `Boss.Hp` 감소(T12, 1번), `lamp_out` = `Boss.Lamps` 감소(T12, 꺼지는 등불 위치 3D).
- `SoundIds`에 `Hit = "hit"`, `LampOut = "lamp_out"`(T12). 파일 `Audio/Resources/Audio/hit_*.ogg`(2), `lamp_out_*.ogg`(1)은 T13 — 없으면 v2 규칙대로 `LogWarning` 한 번.

## C-399 보스 연출 (`Origami.Runtime.Boss`, 신설 폴더 `Scripts/Boss/`) [T12] — F-016 AC-11, CONTENT §6.10

```csharp
public sealed class BossView : MonoBehaviour   // WorkshopView의 자식. Gameplay를 모른다 (World·Audio와 같은 규칙)
{
    public void Bind(ScreenFlow flow, NightLights lights);
    public void Tick(float dt);                // WorkshopView.Tick 안에서
    internal string ShadowModelId { get; }    // 창 그림자 판에 그린 작품 (Phase Demands = CurrentDemandId, Dragon = dragon, 보스 아님 = null)
    internal int ScrapCount { get; }          // 남은 종이 조각 = Hp
    internal int LampsLit { get; }            // = Boss.Lamps
    internal bool UsesFallbackBody { get; }   // 용의 몸을 큰 윤곽 판으로 줄였는지 (자르기 순서 3)
}
```
- 창 그림자 판 (−1.8, 1.5, 3.08) 1.1 × 0.9: `ModelCatalog.ReferenceState(id)`의 윤곽 다각형을 **회전 없이** 판에 맞게 키움(`Materials.Unlit`, 테두리 `#8FA8D8`, 바탕 `#090604`). HP 조각 12개(창틀 위 5·양옆 3·3·아래 1), 맞을 때 ★수만큼 0.5초 동안 떨어짐. 용의 몸 = `Demands` 작품들의 `PaperMeshBuilder` 메시를 종이 등뼈에 이은 묶음(또는 대체 판). 새벽빛 = GOOD/TRUE에서 문틈 판 `#F3E6C8`.
- `NightLights`(C-190 보완): `public void SetLampLevel(int lampIndex, float level)` — 0 벽난로, 1 판매대 등불, 2 침대 촛불(꺼지는 순서), level 0..1을 세기·불꽃 카드에 곱한다. **빛을 더하거나 지우지 않는다**(빛 6개·그림자 2 유지, A2-30). 1초 감쇠는 `BossView.Tick`이 level을 진행.
- `ShotPoses`: `boss_window`(1단계 그림자), `boss_dragon`(2단계) 두 행 추가(C-198, 한 작업만 고침).

---

## 변경 이력

| 날짜 | 작업 | 내용 |
|---|---|---|
| 2026-11-27 | ORIGAMI-002 | v1 계약 C-001~C-031 |
| 2026-11-27 | ORIGAMI-008 | v2 계약 C-101~C-194로 전면 교체. v1 계약은 폐기(코드는 ORIGAMI-014에서 삭제) |
| 2026-11-27 | ORIGAMI-016 | 구현에 맞춘 문서 보완(코드·시그니처 변경 없음): C-150 NaN·무한대 좌표 → InvalidFold(NothingToFold); C-170 NoSheet 무음, 정산·판매대·결과 줄 형식과 "★n" 표기; C-191 `PaperMeshBuilder.Build`는 `IReadOnlyList<Facet>`; C-192 의존·`BookTexts` |
| 2026-11-28 | ORIGAMI-017 | C-195 아트 에셋 파이프라인(가져온 결과의 약속: Resources 키, 머티리얼, Legacy 클립 이름). 기존 계약 변경 없음 |
| 2026-11-29 | ORIGAMI-023 | 1인칭·밤 공방 계약. C-190 템플릿 재질(`MaterialTemplate`, `FromTemplate`)·월드 UV 상자·`Quad`; C-191 `PaperToWorld`·`TryGetPaperWorldBounds`·애니메이션 끝 일련번호, `PointerFrame.ScreenPosition`(C-195); C-193 1인칭 전면 개정(`InputFrame.Look`/`Unfocused`, `CursorPolicy` 진리표, `CameraRig` 눈높이 1.55·FOV 60/50·0.6초 전환, `Bounds.IntersectRay` 대상 점, 강조, `CharacterView`·3인칭 상수·`UpdateCutaway` 삭제); C-194 HUD = 동전 + 돈; C-195 월드 소품(신설, 종이 겹침 규칙·책 클릭 잡기 우선); C-196 = 옛 C-195 아트 파이프라인(재질 종류·맵 연결·크기 등급, CasualMale 삭제 반영); C-197 효과음(소리 요청 기록); C-198 스크린숏 포즈 표. C-180·C-192 API 변경 없음(C-180에 600초·NaN 문구 보완) |
| 2026-11-29 | ORIGAMI-033 | 구현과 동기화(코드 변경 없음, Editor 가져오기 규칙만 추가): C-190에 025·028이 만든 공개 멤버(`Materials.TemplateKey`/`Textured`/`PaperSheet`/속성 이름 상수, `MeshFactory.Cylinder(…, metresPerTile)`, `RoomKit`, `Flicker`, `NightSky`, `NightLights` 표·`Spec`·반사 탐침, `PostVolume` 값) 추가; C-191 `PaperFrontMaterial`/`PaperBackMaterial`/`SheetRendererStatic`/`Flap`(028), `PaperToWorld` 등은 029·031 대기로 표시; C-193 `WorkshopView.Tick`(028), 7단계에 `Tick`, 강조 배율 (1.25, 1.145, 1.02), `WorldProps`/`Sound`는 029/031; C-195 구현 작업 029; C-196 Crafter 애니메이션 검사 삭제(028)·`ArtKeys` 목록; C-197 작업 번호 029→030(파일)·030→031(연결) 정정 + `amb_*` DecompressOnLoad 가져오기 약속(`AudioImportRules`); C-198 포즈 표 11행(`walk_start` 027, `fireplace`·`door_inside` 028), 몸 배치·흔들림 고정·`_rt` 참고용. 옛 이름 "025가 CharacterView 삭제"를 027로 정정. 기존 시그니처 변경 없음 |
| 2026-11-29 | ORIGAMI-036 | 029·031·034 실제 코드와 동기화(코드 변경 없음): C-191 `ScreenPosition`·`AnimationEndSerial`/`Kind`는 만들지 않음(대신 `PaperToWorld` 광선·`IsAnimating`), internal `LastPointer`/`TopLayer`; C-193 `WorldProps`는 `Workshop.WorldProps`(앱에 없음), `Sound`는 앱 컴포넌트, 7·8단계 실제 순서, 책 닫기 키, `DebugApplyState(…, displayPieces)`; C-194 `GuiLayout` 화면 규칙(높이 1/720), `LookHint` 위치; C-195 소유·광선·`Show`/`PropSlide`·달력 3.99·가격표 `#C0301C` + 밑줄; C-197 `Bind(…, loopParent)`·`UseListener`·`Rebaseline`·`ListenerCamera`·`ClipKey`·`FireObjectName`·`MaxRequests`/`TotalRequests`·`SoundIds.IsLoop`/`FileLevelDb`/`PlayVolume`/`ReferenceLevelDb`, 책 변형 고정, 반복 소리 길이 정정(room 12 s, fire 24 s), 포커스 소리 미검증; C-198 `Pose.Display`·`calendar` 행 |
| 2026-11-30 | ORIGAMI-042 | v3 계약 C-320~C-399 신설(책 카탈로그·책 쪽·경제 v3·진행 `Run`·엔딩 `Endings`·이야기 `Story`·`OrigamiGame` v3 명령과 거부 순서·결과/스냅숏 v3·보스 `Boss`·`RunSetup`·문구 v3·화면 흐름 v3·방 v3·Runtime 책/공방/GUI/월드/소리/보스 보완). C-120·C-130·C-150·C-151·C-160·C-170·C-171·C-180은 T5부터 C-3xx가 대체. 코드 변경 없음 |
