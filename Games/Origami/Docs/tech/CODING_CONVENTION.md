# Origami 코딩 규칙 (v3)

> **v3 갱신: ORIGAMI-042** — 바뀐 곳은 아래 "네임스페이스와 의존" 한 줄과 맨 끝 **"v3 추가 규칙"** 절뿐이다. 언어·API(C# 9, netstandard2.1, `UnityEngine` 금지, `double`만)·결정성·수치·명령/오류·Runtime·UI·아트 규칙은 v2 그대로 유효하다.

> 담당: architect · 갱신 ORIGAMI-008 (v1: ORIGAMI-002), ORIGAMI-017(아트 에셋 규칙), ORIGAMI-023(1인칭·밤 공방: 재질·조명·소리·테스트 배치·ShotTour 예외·예산), ORIGAMI-033(구현 동기화: 작업 번호, 방 부품·조명 규칙, 소리 가져오기 규칙), ORIGAMI-036(GUI 화면 크기 규칙 = `GuiLayout`, 월드 색 `#C0301C`, 소리·애니메이션 문구를 코드에 맞춤). 계획 때의 작업 이름과 실제 ID의 대응은 ARCHITECTURE §13.1. v1 규칙 중 그대로 유효한 것은 그대로 두고 v2 모듈·수치 규칙을 더했다.

## Core (Assets/Game/Core)

### 언어·API
- `using UnityEngine` 금지(asmdef `noEngineReferences`). C# 9, netstandard2.1 범위의 API만(`Core.Build/`가 이 기준으로 컴파일). 금지 예: `record`, `init`, `Random.Shared`, `System.Text.Json`. `float`·`MathF`는 쓰지 않는다(Core는 `double`만).
- `Nullable` 비활성. null 의미는 XML 문서 주석에 적는다("없으면 null").
- 파일 하나에 public 타입 하나, 파일명 = 타입명. (작은 enum·struct도 각자 파일.)

### 네임스페이스와 의존 (ARCHITECTURE §1·§2)
- 네임스페이스 = 폴더: `Origami.Core.Geometry`, `.Folding`, `.Recognition`, `.Catalog`, `.Economy`, `.Tutorial`, `.Game`, `.Book`, `.Texts`, `.Screens`, `.Room`, (v3) `.Run`, `.Endings`, `.Story`, `.Boss`, `.Catalog.Books`(internal 작품 자료만, public 타입 금지). 루트 `Origami.Core`(GameInfo).
- 허용된 방향만 `using`한다(ARCHITECTURE §1.1 "의존" 열). 역방향·순환 금지. 리뷰가 `using` 목록으로 검사한다.
- **v2 코드는 v1 네임스페이스(`Origami.Core.Content/Rules/Run/Flow`)를 참조하지 않는다.** v1 코드도 v2를 참조하지 않는다(ORIGAMI-014에서 v1 삭제).

### 결정성 (R-001)
- `DateTime.Now`, `Stopwatch`, `System.Random`, `Environment.TickCount`, 정적 가변 필드 금지.
- 정적 데이터는 `static readonly` + 읽기 전용 컬렉션. 계산이 비싼 불변 데이터(`ModelCatalog.Recognition`, `PlaneGuide.Steps`)는 `static readonly Lazy<T>`(기본 스레드 안전 모드)로 한 번만 만든다 — 결과가 상수에서 결정적으로 나오므로 허용.
- `Dictionary`/`HashSet`의 **열거 순서에 결과를 기대지 않는다.** 출력 순서가 있는 목록은 항상 카탈로그 순서·인덱스 순서로 만든다(예: `OwnedModelIds`). 정렬은 안정 정렬(`List.Sort`는 불안정 — 동점 키가 있으면 인덱스를 보조 키로 넣거나 LINQ `OrderBy` 사용).

### 수치 규칙 (결정적 비교)
- 좌표·넓이·일치도는 `double`. Core에 `float` 금지(Unity로 넘길 때만 변환).
- 비교 허용치는 상수로 이름을 붙여 한 곳에 둔다(`FoldPlanner.SideEps` 1e-9, `MinArea` 1e-7, `ContainsEps` 1e-6, `DropSnap.*`, `Outline.RowStep`). 리터럴 허용치를 코드 곳곳에 쓰지 않는다(참조 구현과 같은 값이 한 곳에서 보이게).
- **동점 처리는 반올림 키로**: 거리·좌표의 동점 비교는 `DropSnap.Key(v)` = `Math.Round(v, 9, MidpointRounding.ToEven)`(Python `round(v, 9)`)로 만든 키를 사전식으로 비교한다(R-021). 키 없는 `<`/`==` 비교로 후보를 고르지 않는다.
  (Python `round`와 .NET `Math.Round`는 이진→십진 반올림 방식이 미세하게 달라 정확히 반올림 경계에 걸린 값에서만 다를 수 있다. 그런 값은 실제 입력에서 나오지 않으므로 허용한다.)
- 일치도 %는 `Grading.Percent(s)` = `(int)Math.Floor(s * 100 + 1e-9)`(R-011)만 쓴다. 등급·인정 판단은 이 %로만 한다(원시 s와 0.85를 직접 비교하지 않음).
- **참조 구현 동등성**: 접기·자석 코드는 `balance_check.py`와 같은 비교 연산자(`<` vs `≤`), 같은 순회 순서(조각 인덱스 순·꼭짓점 순), 같은 퇴화 처리를 쓴다(INTERFACE_CONTRACTS C-103~C-106). "더 나은" 공식으로 바꾸지 않는다 — 바꾸면 기획 수치가 달라진다. 개선이 필요하면 game-designer 작업으로 Python과 문서를 먼저 고친다.
- 정수 연산(돈·가격)은 `int`, 곱셈 후 나눗셈(내림). 부동소수 금지.

### 명령·오류
- 플레이어 명령(`OrigamiGame`, `ScreenFlow`)은 규칙 위반에 예외를 던지지 않고 `CommandResult`(거부 사유)를 반환하며 상태를 바꾸지 않는다(R-019). **모든 검사를 통과한 뒤에만** 상태를 바꾼다(검사 중 부분 변경 금지).
- 무효 접기는 `FoldPlan.Valid == false` + `FoldError`(예외 아님). 기준 순서처럼 "반드시 유효해야 하는" 적용(`FoldPlanner.Apply`)만 `InvalidOperationException`.
- 순수 함수의 잘못된 인자는 `ArgumentNullException`/`ArgumentOutOfRangeException`/`ArgumentException`(INTERFACE_CONTRACTS에 적힌 대로).
- 공개 데이터 타입은 불변(읽기 전용 프로퍼티, 생성자에서 목록 복사, `ReadOnlyCollection<T>`). 스냅샷은 수락된 명령마다 새 객체.
- 규칙 수치는 각 모듈의 상수 holder(`RuleConstants`, `FoldPlanner`, `DropSnap`, `Grading`, `RoomLayout`)에서만 읽고, 작품 값은 `ModelCatalog`에서만 읽는다(리터럴 하드코딩 금지).
- 문자열 비교는 `StringComparison.Ordinal`. 숫자 서식은 `CultureInfo.InvariantCulture`. 표시 문구는 `Core/Texts`(`GameTexts`)와 `Core/Folding/FoldTexts`, 카탈로그 문자열(작품·엔딩·책 설명)에만 둔다. 예외: 책 화면 전용 표시 라벨은 Runtime `Scripts/Book/BookTexts.cs`(C-192, DECISIONS).
- public 표면 변경 = 계약 변경 요청(Orchestrator → architect). 각 작업의 `<모듈>SurfaceTests`가 표면을 고정한다.

## Core 테스트 (Assets/Game/Tests/EditMode/Core)

- NUnit, UnityEngine 금지(dotnet과 Unity EditMode 양쪽에서 실행). 네임스페이스 `Origami.Tests.<폴더>`.
- 폴더 = 작업 소유: `Folding/`·`Recognition/`·`Catalog/`(009), `Economy/`·`Tutorial/`·`Game/`(010), `Book/`·`Texts/`·`Screens/`(011), `Room/`(014). QA는 `Qa/`에 쓴다(v1 Qa 파일 6개는 014가 삭제).
- 테스트 이름에 명세 ID: `F005_AC12_TopTwoLayersTulipPetal`, `R021_TieBreakIsOrderIndependent`, `J05_HouseVar006IsStar2`. 시나리오 헬퍼(`Sit`, `Ref(game, id)`, `Var(game, dy)`, `Waste`, `Night`)는 각 테스트 폴더 안 `internal static` 클래스(FEATURE_SPECS "공통 표기"의 줄임말과 같은 이름).
- **허용 오차는 FEATURE_SPECS 공통 표기를 따른다**: 종이 좌표 1e-6, 넓이 1e-6, CONTENT 6자리 리터럴 1e-4, 일치도 ±0.01. 정확해야 하는 값(조각 수, 겹 번호, 횟수, 돈)은 정확히 비교한다.
- **경계값 단언 금지**: 판정 경계(0.85/0.93/0.97)에서 0.01 이내인 실제 접기 결과의 등급·인정 여부를 단언하지 않는다. 특히 강아지 턱 없이(1~5단계, 0.849) 결과는 어떤 테스트도 기대값으로 쓰지 않는다(리뷰 ORIGAMI-007 W-6). 등급 함수 자체의 경계 검사(F-009 AC-04)는 `Grading.FromScore`에 s를 직접 넣어 한다.
- 지름길 결과(강아지 1단계 뺌 0.867, 매미 2·7단계 뺌 0.892)는 정책 검사로만 `< 0.91`을 단언한다.
- 참조 구현 기대값: 문서에 없는 세부 기대값(조각 꼭짓점 등)은 `balance_check.py`의 함수로 계산해 테스트에 리터럴로 넣을 수 있다. 출처(함수·입력)를 주석에 적는다.
- "거부 시 상태 불변"은 명령 전후 `Snapshot` 참조가 같음(`Assert.AreSame`)으로 검증한다.
- F-006 AC-04 주의(QA O-1): 새 종이에서 `SkipGuide` 직후의 `Unfold`는 기록이 비어 거부된다. "`Unfold` 후에도 가이드 안 보임"은 `Fold` 1회 뒤 `Unfold`로 검사한다.
- 판정 테스트는 비싸지 않다(수 ms). 그래도 `ModelCatalog.Recognition`을 재사용하고 테스트마다 카탈로그를 새로 만들지 않는다(가짜 카탈로그 테스트 제외).

## Runtime (Assets/Game/Scripts)

- 네임스페이스 = 폴더: `Origami.Runtime.Systems`, `.Folding`, `.Book`, `.Gameplay`, `.UI`, `.World`(029), `.Audio`(031), 루트 `Origami.Runtime`(Bootstrap). 새 폴더도 `Scripts/Origami.Runtime.asmdef` 하나가 컴파일한다(asmdef 추가 없음).
- 게임 규칙·화면 전이·문구는 Core에 있다. Runtime은 입력 읽기, 그리기, 애니메이션, 카메라만. 버튼 핸들러는 `ScreenFlow` 메서드(또는 `BookPanel.Click…`)만 부른다.
- **Update는 `OrigamiApp` 하나.** 다른 컴포넌트는 `ProcessFrame`/`Tick`/`Refresh`/`Observe`를 공개하고 `OrigamiApp`이 정해진 순서로 부른다(C-193; `WorldProps`는 `WorkshopView.Tick` 안에서, 029). 시간은 인자 `dt`로만 받는다(`Time.deltaTime`을 읽는 곳은 `OrigamiApp.Update` 한 곳). 불꽃·촛불 흔들림도 `dt` 누적 시간 + 고정 시드 함수.
- **예외 — `Systems/ShotTour`**(CI 스크린숏 디버그 도구, C-198, ARCHITECTURE §2·A2-29): 자체 코루틴(`StartCoroutine`)으로 돌고, 프레임 시간 측정에만 `Time.unscaledDeltaTime`을 읽고, Systems에 있으면서 Gameplay(`OrigamiApp` 내부 훅, `CameraRig`, `FoldTable`)를 참조한다. 이 세 가지는 `ShotTour`에만 허용되며 다른 코드가 따라 하지 않는다. 게임 상태는 공개 `ScreenFlow` 명령으로만 만든다(`DebugApplyState`).
- **OnGUI는 `OrigamiGui` 하나.** 다른 UI 컴포넌트는 `Draw(Rect)`만 공개한다.
- 입력: 레거시 Input Manager만(`Input.GetKey/GetKeyDown/GetMouseButton*/mousePosition/mouseScrollDelta/GetAxisRaw("Mouse X"/"Mouse Y")`, `Application.isFocused`), 읽는 곳은 `InputReader` 한 곳. 커서 잠금 결정은 `CursorPolicy.Locked` 하나, 적용(`Cursor.lockState`)은 `CursorPolicy.Apply` 하나. `com.unity.inputsystem` 쓰지 않음. 읽기(`Read`)와 처리(`ProcessFrame(InputFrame, dt)`)를 분리해 테스트는 처리만 호출한다.
- **`GameObject.CreatePrimitive`, Collider, Rigidbody, `Physics.*`, `Physics2D.*` 금지**(ARCHITECTURE §7: 물리 모듈은 의존으로 해석되어 있지만 쓰지 않는다). 메시는 `MeshFactory`/`PaperMeshBuilder`, 종이 위 선택은 광선–평면 수학, 대상 점·소품 클릭은 `Bounds.IntersectRay`(Core 상자·소품 경계), 충돌은 Core `RoomMotion`.
- 코드로 만드는 머티리얼은 `Materials.FromTemplate`(Standard 템플릿 복제)과 그 위의 `Materials.Textured`(복제 + Resources 맵, 방·소품)·`Materials.PaperSheet`(주인공 종이) / `Materials.Unlit`(발광 카드·숫자 카드·오버레이) / `Materials.Lit`(대체 경로)만. 방의 코드 부품(상자·원기둥·카드·합친 상자)은 `RoomKit`으로 만들어 그 화면이 소유하고 `Dispose`로 한꺼번에 파괴한다(C-190). 질감 키·반복 크기는 `ArtKeys` 상수만. 셰이더 이름을 다른 곳에 쓰지 않고, 런타임에서 Standard 키워드를 켜지 않는다(§14.5 — 빌드에 없는 변형). 발광은 `Unlit` + HDR 색 카드, Standard `_EMISSION` 금지. 가져온 모델은 묻힌 머티리얼을 그대로 쓴다(아래 "아트 에셋"). 만든 `Mesh`/`Material`/`Texture2D`/인스턴스는 만든 컴포넌트가 `OnDestroy`에서 `Destroy`.
- 씬·프리팹 YAML 금지. 루트는 `[RuntimeInitializeOnLoadMethod(AfterSceneLoad)]` 훅 + `OrigamiApp.EnsureInstance()`. `Bootstrap.cs`·asmdef 수정 금지.
- Unity 객체 null 검사는 `!= null`(가짜 null 주의). public 프로퍼티는 진짜 null로 정규화.
- 로그(`Debug.LogError`/`LogException`)를 정상 경로에서 내지 않는다(PlayMode 테스트가 실패함 — v1 리뷰 W-5). 대체 경로(글꼴·셰이더 없음)는 조용히 기본값으로. 템플릿 재질·소리 파일이 없을 때는 `LogWarning` 한 번만(오류 아님).
- 조명·품질: 실시간 빛은 `NightLights`(025·028)의 빛 표(`Lights`) 한 곳에서 만들고 한도를 지킨다 — 빛 6개, 그림자 있는 빛 ≤ 2(지금은 둘 다 책상, A2-30), 방향광 없음, `QualitySettings.pixelLightCount = 6`, `shadowDistance = 12`, `shadowResolution = High`, 안개 금지(ARCHITECTURE §7). 빛을 더하려면 표의 행을 바꾸고(개수 6 유지) 시험·§7 표를 같이 고친다. 세기는 `lightsUseLinearIntensity = false` 기준(Linear 플레이어에서 ≈ (색 × 세기)^2.2)이라 0.2 단위로 조정하고 CI 플레이어 스크린숏으로 확인한다. 흔들림은 `Flicker`(고정 시드)만, 시간은 `WorkshopView.Tick(dt)` 누적. 전역 렌더 설정은 값이 다를 때만 쓴다. 후처리 볼륨은 `PostVolume` 한 곳(레이어 0, `Camera.main`의 `PostProcessLayer` 재사용).
- 소리: `AudioSource`·`AudioListener`는 `SoundBoard`만 만든다. 일회성 소리는 `SoundBoard.Play`(책 펴기·닫기의 고정 변형은 내부 `PlayVariant`) 경로 하나로(요청 기록 = 테스트 근거, C-197). 크기는 `SoundIds.PlayVolume`(표 크기 × 파일 크기 보정)만. 소리는 규칙 상태를 읽기만 하고, 새 신호를 만들지 않고 공개 상태 변화(`IsAnimating` 등)를 관찰한다.
- `Vec2`(double) ↔ `Vector2/Vector3`(float) 변환은 경계 한 곳(헬퍼)에서. Core로 돌려보내는 좌표는 Runtime에서 반올림하지 않는다.

## UI (IMGUI)

- v1 결정 A-2 유지: **IMGUI(`OnGUI`)**. 문자열은 `Refresh`에서 미리 만들고 `OnGUI`는 그리기와 버튼만.
- `GUIStyle`/`Font`는 `OnGUI` 안에서 지연 생성. 한글 글꼴 `KoreanFont.Get(size)`(v1 파일 그대로, 수정 금지).
- 화면 좌표·크기·색은 private/internal 상수이며 계약이 아니다. **화면 크기 규칙은 `GuiLayout` 하나**(ORIGAMI-034, C-194): GUI 단위 = 화면 높이의 1/720(`GuiLayout.RefHeight` = 720, `Scale` = min(높이 / 720, 폭 / `MinWidth` 960) — 4:3보다 좁을 때만 폭 기준), `GUI.matrix` 균등 배율로 적용. 고정 기준 해상도 상자(옛 1280×720)는 쓰지 않는다 — GUI 공간은 화면 전체(높이 ≥ 720, 폭 ≥ 960)이고 모든 상자는 화면 가장자리에 붙인다. 글은 자르지 않고 `GuiLayout.Wrap`으로 줄을 바꾼다. 새 위치·크기는 `GuiLayout`의 순수 함수로 더한다(`OnGUI` 안에서 직접 계산하지 않음). 책은 앉음에서 화면 왼쪽 45 %(`GuiLayout.BookFraction`), 책장에서 여백 안 전체. 예외로 계약에 적힌 값: 걷기 HUD = 동전 + 돈 한 줄(금색 `#F9CA20`), 가운데 점 4/8 px × 화면 높이/1080(화면 픽셀, `GUI.matrix` 밖, C-194).
- 방 안 글자(월드 UI)는 숫자·"×"·"."·아이콘만, 코드로 그린 `Texture2D`. 한국어는 IMGUI 패널에만(C-195, CONTENT §6.7). 색은 `World/WorldPalette` 한 곳: 잉크 `#2E170A`, 달력의 빨강 `#661710`(`RedInk`; 책상 책 천은 그 쪽으로 맞춘 색 보정), **가격표 인기 숫자 = 밝은 주홍 `#C0301C`(`PopularRed`) + 2 px 밑줄**(DECISIONS 2026-11-29 가격표 색 행, ORIGAMI-034). 카드 밝기도 `WorldPalette` 상수.
- 도해·실루엣 그림은 `DiagramRaster`가 만든 `Texture2D`만(외부 이미지 없음). 쪽·보유 상태별 캐시.

## PlayMode 테스트 (Assets/Game/Tests/PlayMode)

- 폴더: `FoldTable/`(012), `Book/`(013), `Workshop/`(014·025·027·028), `AssetPipeline/`(017, 가져오기 파이프라인 회귀 검사 + `ArtKeys` 전부 로드), `ArtSet/`(024·026, 에셋별 크기·렌더러), `AudioSet/`(030, 소리 파일 이름·길이·모노·이음새), `World/`(029), `Audio/`(031) — `Origami.Tests.PlayMode` asmdef 하나(하위 폴더 자동 포함). 예외: `Render/`(022, 023에서 `Tests/EditMode/Render/PlayModeShots/`에서 옮김, GUID 유지)는 PPv2를 참조하는 자체 asmdef `Origami.Tests.PlayMode.Render`. `BootstrapTests.cs`는 유지.
- Editor 전용 테스트(Editor 어셈블리·`AssetDatabase`·가져오기 규칙)는 `Tests/EditMode/<주제>/`에 **자체 asmdef**(`includePlatforms: ["Editor"]`)로 둔다: `Render/`(022), `ArtImport/`(023). 공유 `Origami.Tests.EditMode` asmdef(dotnet Core 빌드와 같은 소스, Core만 참조)에는 넣지 않는다. 임시 에셋은 `Assets/Game/Tests/EditMode/<주제>/_Temp…/`에 만들고 TearDown에서 `AssetDatabase.DeleteAsset`.
- 1인칭 입력은 `InputFrame.Move`(시선 기준)·`Look`·`Unfocused`를 직접 넣는다. 포커스 잃음 = `Unfocused = true`인 프레임(F-002 AC-09). 소리는 `SoundBoard.Requests`/`Count`로 센다 — 실제 재생(`isPlaying`)은 배치 모드가 아닐 때만 단언(C-197).
- **프레임 시간과 무관하게**: `[Test]`에서 컴포넌트를 만들고 `ProcessFrame(frame, dt)`를 정해진 dt로 직접 부른다(예: 이동 1초 = 0.02 × 50). `yield return null` 대기 수·실제 시간에 기대는 단언 금지.
  `[UnityTest]`는 자동 생성 훅 확인 등 꼭 필요할 때만.
- 마우스·키는 `PointerFrame`/`InputFrame`을 직접 만들어 넣는다(배치 모드에는 실제 입력이 없음). 종이 위 점은 `PaperPoint`를 직접 지정한다.
- 애니메이션은 `FinishAnimationNow()` 또는 충분한 dt로 끝낸 뒤 상태를 확인한다. Core 상태는 놓는 순간 바뀐다(A2-4).
- 테스트에서 만든 GameObject·메시·텍스처는 TearDown에서 파괴. 런타임 싱글턴(`OrigamiApp.Instance`)과 독립된 인스턴스를 만들어 쓴다.
- 시각 확인이 필요한 AC(조작감, 한글 표시, 책을 보고 접기)는 사용자 플레이테스트 항목으로 보고서에 남기고 테스트로 대신하지 않는다.

## 아트 에셋 (Assets/Game/Art, ARCHITECTURE §14)

- **CC0만.** 출처 페이지에서 라이선스를 직접 확인하고, `Art/CREDITS.md`에 파일마다 저장소 파일·원본·작성자·출처 URL·라이선스·받은 URL·바이트 크기·바꾼 점을 적는다. 확인 못 한 에셋은 넣지 않는다.
- 스타일(수정 3차): 밤의 등불 공방 — 실루엣이 단순한 CC0 스캔(Poly Haven)·ambientCG 질감 + 놋쇠 띠를 두른 코드 상자. 복잡한 고딕·백과사전형 스캔 금지. **텍셀 밀도 128~256 px/m 하나**, 모든 색 맵에 같은 색 보정(어둡게·채도 −15%·약한 얼룩, ARCHITECTURE §14.8). 옛 "아늑한 로우폴리" Kenney 키트·Crafter는 키가 028에서 빠졌고 파일은 ORIGAMI-032가 지우는 옛 세트(새 코드·시험이 다시 참조하지 않는다 — `ArtKeys.RemovedSetPrefixes`).
- 형식: FBX·OBJ + 색·노멀 맵 **JPG**(알파 필요할 때만 PNG). EXR/HDR·glTF/GLB·.blend 금지(A2-15, critique D2). 효과음 OGG(§14.10).
- 위치·키: `Art/<Set>/Resources/<Set>/<Name>.<ext>` → `Resources.Load<T>("<Set>/<Name>")`. 이름은 PascalCase ASCII. 빌드에 쓰는 파일만 `Resources/` 아래에 둔다. 키 상수는 Runtime 한 곳(`ArtKeys`). 세트가 크기 등급을 정한다: `Surfaces` 1024 · `Paper` 512 · `Props` 512 · `PropsSmall` 256(§14.2).
- 맵 이름: 모델 폴더에 `<재질 이름>_Albedo.jpg`·`<재질 이름>_NormalGL.jpg`(재질이 하나면 `<모델 이름>_…`도 됨), 금속 소품만 `<이름>_MetalGloss.png`. 노멀 접미사는 `_NormalGL`/`_nor_gl`/`_Normal`/`_nrm`(OpenGL). `_nor_dx`·거칠기·AO·높이 맵은 커밋하지 않는다. 모델과 맵은 같은 커밋에.
- 예산(ORIGAMI-023 재측정, ARCHITECTURE §14.8): 작업 트리 아트 + 오디오 ≤ 50 MB, 이번 밤 공방 계획이 git 기록에 더하는 양 ≤ 30 MB, **에셋 하나(모델 + 모든 맵) ≤ 3 MB = 파일 하나 ≤ 3 MB**(옛 파일당 5 MB 대체), 효과음 합계 ≤ 3 MB. 줄이기·색 보정은 스크래치에서 끝내고 세트마다 한 번만 커밋한다. 큰 원본은 줄여서 넣고 CREDITS에 "바꾼 점"으로 적는다.
- 메타: `gen_meta.py`(모델·텍스처는 GUID만 있는 최소 메타). 가져오기 설정을 메타에 손으로 쓰지 않는다 — 정본은 `Editor/ArtImportRules.cs`(모델·재질·텍스처)와 `Editor/AudioImportRules.cs`(소리: 반복 소리 `amb_*` = DecompressOnLoad, 일회성은 기본). 규칙을 바꾸면 그 클래스의 `Version`을 올린다. 한 종류의 규칙을 더할 때는 다른 종류를 다시 가져오지 않게 그 종류만 다루는 클래스에 둔다(A2-31).
- 텍스처: 항상 Default 형식(노멀맵 이름 규칙 제외)·Texture2D·Sprite 아님 — 2D UI용 스프라이트는 Art가 아니라 코드로 만든다. 그대로 `Resources.Load<Texture2D>`. 노멀·`_MetalGloss`는 선형, 나머지 sRGB.
- 머티리얼: 모델 안에 묻힘(추출 금지), "Standard", **재질마다** 이름으로 종류(나무 0.2 · 돌 0.05 · 천 0.05 · 종이 0.1 · 금속 0.55/금속 0.8 · 유리 0.9 + Fade · 기본 0.15)를 정하고 맵 유무대로 `_NORMALMAP`/`_METALLICGLOSSMAP`(`ArtImportRules`, `OnPreprocessMaterialDescription` + `OnPostprocessModel`). 옛 세트는 metallic 0·smoothness 0.15 고정. 재질 이름이 종류를 못 맞히면 그 이름의 낱말을 고치지 말고 `ArtImportRules`의 낱말 목록을 바꾸는 architect 작업을 요청한다. 런타임은 `Shader.Find`로 모델 셰이더를 찾지 않는다. 색은 `MaterialPropertyBlock`, 새 머티리얼이 필요하면 `new Material(sharedMaterial)` 복사 후 `OnDestroy`에서 파괴. 로드한 프리팹·공유 머티리얼·메시는 수정·파괴 금지. `RenderSettings.fog` 금지(§14.5).
- 크기: 원본 배율에 기대지 않는다. `ModelFit`이 렌더러 경계로 맞춘다 — 작업 높이가 있는 가구는 축별 배율(평균에서 ±40% 넘으면 균등), 소품·문·창문은 균등, 바닥 가운데 정렬(§14.7). 충돌·상호작용은 계속 Core 상자 수학. Collider 없음.
- 애니메이션: 지금 게임 코드에는 애니메이션 모델이 없다(1인칭, ORIGAMI-027에서 `CharacterView`·`CharacterClips` 삭제, ARCHITECTURE §14.6). 다시 넣으면 Legacy `Animation`: `playAutomatically = false`, 상태 `speed = 0`, `Tick(dt)`에서 `state.time` 진행 후 `anim.Sample()`(A2-17), 클립은 짧은 이름으로 찾는다. Animator·AnimatorController·Playables 쓰지 않음.
- 저장: **Git LFS 쓰지 않음** — 일반 git 블롭(`.gitattributes`에서 `binary`). 에셋·파일당 ≤ 3 MB, 작업 트리 ≤ 50 MB를 커밋 전에 `du -b`로 확인. `git lfs ls-files`는 비어 있어야 한다(DECISIONS 2026-11-28).

## 공통

- 새 Unity 파일·폴더는 `python3 studio/scripts/gen_meta.py <경로>`, `check_meta.py`로 확인. 기존 `.meta` GUID를 고치거나 복사하지 않는다(Fold3DSpike에서 파일을 옮겨 올 때도 `.meta`는 새로 생성).
- 주석·XML 문서는 영어 또는 한국어(파일 안에서 통일). 근거로 명세 ID(R-xxx, F-xxx AC-yy, C-1xx, D-1xx, A2-x)를 적는다.
- 삭제는 작업이 명시한 파일만(ORIGAMI-014의 v1 목록).

## v3 추가 규칙 (ORIGAMI-042, ARCHITECTURE §15)

### Core
- 의존은 ARCHITECTURE §15.2만. 특히 **`Run`·`Endings`·`Story`는 `Catalog`를 `using`하지 않는다**(작품·책은 문자열 ID·정수로 받는다). `Boss`는 `Game`을 모른다.
- **추가만 작업(A3-2, T3·T4)**: 새 파일·새 타입·새 오버로드·새 상수·enum 끝의 새 값만 더한다. 기존 공개 멤버의 값·시그니처·동작, 기존 시험 파일(작업 파일의 서피스 시험 제외)을 바꾸지 않는다. 바꿔야 하면 멈추고 계약 변경을 요청한다.
- **호환 shim(A3-3) — 기간 종료**: T11(ORIGAMI-052)이 shim을 모두 지웠다(`grep -rn Obsolete G/Core` 0). 이후 Core에 `[Obsolete]`를 새로 두지 않는다(공개 멤버를 바꾸거나 지우려면 계약 변경 요청 → architect가 영향 분석). 아래는 이전 기간 규칙의 기록: `[Obsolete("v3 shim — T11에서 삭제: <대체 멤버>")]` 형식만. shim은 v3 멤버를 부르는 한두 줄 어댑터이고 자기 규칙을 갖지 않는다. 새 코드(Core·Runtime)는 shim을 부르지 않고, **`Tests/EditMode/Core/`는 shim을 부르지 않는다**(dotnet 빌드 경고 CS0618이 시험 프로젝트에서 0개). `Obsolete`는 shim 말고는 쓰지 않는다.
- 작품 자료(D-312): 책마다 `Core/Catalog/Books/BookN.cs` 하나, 도우미는 `BookAuthoring` 것만(작품 파일 안에서 기하 도우미를 새로 만들지 않는다). 놓는 점은 CONTENT §2 숫자 리터럴 또는 `T`가 든 식 그대로, cup만 Python `repr` 리터럴. 작품 파일 사이에 참조가 없게 한다(앞부분이 같은 작품은 `BookAuthoring`의 기본형 배열을 각자 이어 붙인다).
- 카탈로그 순서·쪽 번호·판매가는 **계산**한다(`Order`·`PageCount`·`CoverPage`·`NightRules.Price`). 코드에 쪽 번호·순서 번호·가격 결과를 리터럴로 쓰지 않는다(시험의 기대값은 예외).
- 장 스냅숏(A3-4): 스냅숏에 들어가는 상태는 internal `RunData` 한 곳에만 둔다. `OrigamiGame`에 새 지속 필드를 더할 때는 "스냅숏 안(RunData)인가, 장면 상태인가"를 정하고 D-320 표와 되돌리기 시험을 같이 고친다. `Clone()`은 가변 컬렉션을 깊게 복사한다.
- 정렬이 들어가는 규칙(보스 요구 목록 등)은 **카탈로그 인덱스를 마지막 키**로 넣어 동점이 없게 한다(`List.Sort` 불안정, v2 결정성 규칙).
- 이야기 문구·엔딩 문구는 `Story`·`Endings` 카탈로그 문자열, 장·책 이름 표시(「」 포함)는 `GameTexts`. 낫표 「」는 표시 함수가 붙이고 카탈로그 문자열에는 넣지 않는다.
- `RunSetup`은 시험·디버그 시작 상태다. 게임 경로(`ScreenFlow` 생성자, Runtime 게임 코드)는 쓰지 않는다(`ShotTour`·PlayMode 시험만).

### Core 시험
- 폴더 = 작업 소유(v3): `Catalog/BookCatalogTests`·`Book1CatalogTests`, `Book/BookPagesV3Tests`(T3), `Run/`·`Endings/`·`Story/`·`Economy/SaturationPricingTests`(T4), `Boss/`·`Catalog/BossBookTests`(T6), `Catalog/Book2~6CatalogTests`(T7~T9), `Catalog/CatalogCompleteTests`(T9). 기존 v2 파일의 이전 담당은 ARCHITECTURE §15.9 표.
- **이전 규칙(§15.9)**: 조용한 삭제 금지 — 지운 시험마다 "지운 시험 → 대체 시험 / 규칙 삭제: R-xxx v2"를 완료 보고에. 값 고쳐 쓰기가 원칙이며 단언을 약하게 하지 않는다.
- 7일·5장·5작품·44쪽 대신 `RuleConstants.WorkDays`/`BossDay`/`DailySheets`, `ModelCatalog.Models`·`BookCatalog` 순회, `BookDefinition.PageCount`/`CoverPage`. 작품 총수 25·전체 쪽 표는 T9 `CatalogCompleteTests`만 단언한다.
- 게임 시나리오(`Game/`·`Screens/`·`Texts/`·`Qa/`)는 B1 작품과 dog·tulip·cicada만 접는다(A3-15). 책 쪽 번호는 B1 말고는 `BookDefinition`에서 찾는다.
- 돈·일차가 필요한 시작 상태는 `RunSetup`(FEATURE `Day`/`Eve`)으로 만든다. 명령 열로만 볼 수 있는 성질(정산 순서·스냅숏 시점·이야기 발동)은 명령 열 시험으로 따로 확인한다.
- 시험 도우미 `CheckInvariants`(v3)는 명령마다 D-320 불변식을 확인한다. `RestoreChapter`·결정성 시험은 `GameSnapshot` 공개 프로퍼티 전부를 리플렉션으로 비교하는 도우미 하나를 쓴다(제외 목록은 `RetryCount`뿐, 목록·`CompletionCounts`·`SalesCounts`·`QuotaInfo`·`BossState`는 값 비교, `PaperState`·`SheetSnapshot`은 스냅숏 시점에 null).
- 보스 시험은 `Eve(...)`로 시작한다. `BossRules`는 판정을 거치지 않고 `RecognitionResult`를 직접 만들 수 없으므로(internal 생성자) 순수 함수 시험도 `Ref`/`Var`로 만든 실제 판정 결과를 쓴다.

### Runtime (v3)
- 새 폴더 `Scripts/Boss/`(`Origami.Runtime.Boss`) — `WorkshopView`의 자식, `Bind(flow, …)` + `Tick(dt)`, Gameplay를 모른다(World·Audio와 같은 규칙).
- 등불 꺼짐은 `NightLights.SetLampLevel` 하나로 세기만 바꾼다. 빛을 더하거나 지우지 않는다(빛 6개·그림자 2, A2-30).
- 책 색은 `BookDefinition.ColorHex`를 `WorldPalette`의 변환 도우미 한 곳에서 `Color`로 바꾼다(색 상수를 Runtime에 따로 두지 않는다).
- 이야기·장·엔딩 문구는 Core(`StoryCatalog`·`EndingCatalog`·`GameTexts`)에서만 읽는다. Runtime에 한국어 규칙 문구를 새로 쓰지 않는다(책 화면 라벨 `BookTexts`·`WorkshopTexts` 예외는 v2 그대로).
- PlayMode 시험 도구(`WorkshopRig` 등)는 새 런 시작 S1 덮개를 `ScreenFlow.AcknowledgeStory`로 닫는 단계를 가진다. 이야기 덮개가 열린 동안 이동·접기 입력이 무시되는 것을 시험에서 가정한다.

