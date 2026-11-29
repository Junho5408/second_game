# Origami 시스템 구조 (v2)

> 담당: architect · 기준 태스크: ORIGAMI-008 (v2 기술 설계) · 이전 판: ORIGAMI-002 (v1, 방향키 접기 — **대체됨**)
> 기준 명세: `Docs/design/` v2 (GAME_RULES R-001~R-021, FEATURE_SPECS F-001~F-013, CONTENT_SPECS, `balance_check.py`).
> 시그니처·동작의 정본은 `INTERFACE_CONTRACTS.md`(C-1xx), 데이터 정의는 `DATA_STRUCTURE.md`(D-1xx), 규칙은 `CODING_CONVENTION.md`.
> 외부 3D 에셋 파이프라인: §14 (ORIGAMI-017). **수정 3차(1인칭·밤의 등불 공방) 개정: ORIGAMI-023** — §1.2, §2, §4, §6, §7, §8, §12(A2-20~A2-29), §13.1, §14. 근거 `Docs/research/2026-11-29-artdir-plan.md` + `-critique.md`(Corrected decision list 우선), ORIGAMI-022 결과(DECISIONS 2026-11-29).
> **구현 동기화: ORIGAMI-033** — 025(책상 구석)·027(1인칭)·028(방 전체)이 실제로 만든 값·공개 API로 §1.2, §2, §4, §5, §7, §13.1(작업 번호 대응표), §14를 맞췄다. 계획 때의 작업 이름(024a·026a·025·026b·027·029·030·028)과 실제 작업 ID의 대응은 §13.1.
> **최종 동기화: ORIGAMI-036** — 029(월드 UI)·031(소리)·034(GUI 크기·가격표 색)의 실제 구조로 §1.2, §2, §4, §6, A2-27, §13.1, §14.10을 맞췄다(코드 변경 없음).
> 기준 구현: 승인된 시험판 `Games/Fold3DSpike/` (Core `Folding/`, Scripts `FoldSpikeController`·`PaperMeshBuilder`·`SpikeMaterials`).

## 0. 요약

- **Core(엔진 없음)** 에 게임의 모든 규칙과 계산을 둔다: 접기 엔진(전체 겹·위 N겹·접었다 펴기·뒤집기·되돌리기), 놓기 자석,
  윤곽 판정, 작품 카탈로그·책 쪽 배치, 경제·7일·엔딩, 튜토리얼 가이드, 책 도해 데이터, 한국어 문구, 화면 흐름, 방 이동·충돌 수학.
  전부 `dotnet test`로 검증한다.
- **Runtime(Unity)** 은 입력 읽기, 3D 그리기(닫힌 방·소품·종이 메시·애니메이션·밤 조명·화면 효과), 1인칭 카메라, 방 안 정보 물건, 효과음, IMGUI 화면만 한다.
  모든 시간 의존 동작은 `ProcessFrame(frame, dt)` 하나로 들어오므로 PlayMode 테스트가 프레임 시간과 무관하게 동기 호출로 검증한다.
- `balance_check.py`는 **접기·자석의 참조 구현**이다. C# 엔진은 그 알고리즘과 상수를 그대로 옮긴다(C-103, C-106).
  판정 IoU는 격자 대신 **행 주사(scanline) 적분**으로 계산한다(C-110, 정확값과의 오차 ≤ 0.002, `CONTENT_SPECS.md` §4와 ±0.01 이내 — §9 근거).
- v1 코드(Core `Content/Rules/Run/Flow`, Scripts `OrigamiController/OrigamiView/ModelIcons/OrigamiButton(s)`, v1 테스트)는 v2가 대체한다.
  **삭제는 마지막 통합 작업(ORIGAMI-014)** 에서 한다 — v1 Unity 화면이 v1 Core를 쓰므로, 그 화면을 대체하는 작업 전에는 지울 수 없다(§10).

## 1. 모듈과 책임

### 1.1 Core (`Unity/Assets/Game/Core/`, 어셈블리 `Origami.Core`, `noEngineReferences: true`)

| 모듈 | 폴더 / 네임스페이스 | 책임 | 의존 (Core 안) | 구현 작업 |
|---|---|---|---|---|
| Geometry | `Core/Geometry/` · `Origami.Core.Geometry` | `Vec2`(double, 시험판 복사) | 없음 | 009 |
| Folding | `Core/Folding/` · `Origami.Core.Folding` | 종이 상태(조각·겹·앞뒤·자국), `FoldPlanner`(R-007 전체/위 N겹/접었다 펴기/뒤집기), `FoldSession`(되돌리기·처음으로·횟수), `DropSnap`(R-021 기준점·자국 선·자석), `FoldGesture`(잡기 자석·겹 수 고르기·미리보기), 도해 선(`LineOnPaper`), 기준 순서 단계(`FoldStep`) | Geometry | 009 |
| Recognition | `Core/Recognition/` · `Origami.Core.Recognition` | 윤곽 행 주사(`Outline`), D4 대칭, 일치도(IoU), `RecognitionCatalog`(기준 윤곽 미리 계산), `Recognizer.Recognize` 순수 함수(R-011~R-013), `Grade`·`Grading`(97/93/85) | Geometry, Folding | 009 |
| Catalog | `Core/Catalog/` · `Origami.Core.Catalog` | 작품 5종 정의(값·기준 접기 순서·책 설명), 인기 작품 표, 엔딩 정의(이름·문구), 책 쪽 배치(`BookLayout` 44쪽), 상호작용 대상 ID | Folding, Recognition | 009 |
| Economy | `Core/Economy/` · `Origami.Core.Economy` | 규칙 수치(`RuleConstants`), 판매가(R-015), 완성 수 표, 종료 사유, 엔딩 판정(R-018) | Catalog, Recognition | 010 |
| Tutorial | `Core/Tutorial/` · `Origami.Core.Tutorial` | 종이비행기 6단계 가이드 목표(카탈로그에서 생성), 단계 점수(시험판 `FoldScoring` 공식) | Folding, Catalog | 010 |
| Game | `Core/Game/` · `Origami.Core.Game` | `OrigamiGame`: 공방 모드(R-003), 모든 명령(GAME_RULES "명령" 표)·거부 순서(R-019), 종이·튜토리얼·책 상태·판매·정산·파산·엔딩, 불변 스냅샷 | 위 모두 | 010 |
| Book | `Core/Book/` · `Origami.Core.Book` | 책 쪽 내용 데이터(목차·접기 기호·표지·단계 도해·완성·봉인) — `BookPages.Get(page, owned)` 순수 함수 | Geometry, Folding, Catalog | 011 |
| Texts | `Core/Texts/` · `Origami.Core.Texts` | 모든 한국어 표시 문구(HUD, 안내, 거부 사유, 판정 결과, 정산·판매대·결과 화면, 겹 표시) | Game, Book, Catalog, Economy, Folding, Recognition, Tutorial | 011 |
| Screens | `Core/Screens/` · `Origami.Core.Screens` | `ScreenFlow`: `OrigamiGame` 단독 소유, 화면 덮개(일시정지·새로 시작 확인·정산·결과), 키→명령 매핑(모드별, 한 프레임 한 키), 1회성 안내, 최근 메시지, 종이 변화 알림 | Game, Texts, Folding, Geometry | 011 |
| Room | `Core/Room/` · `Origami.Core.Room` | 방 배치 수치(CONTENT §6), 원(반지름 0.3)–상자 충돌 이동 `RoomMotion.Step`, 상호작용 후보 `Interaction.Nearest`(R-004) | Geometry, Catalog | 014 |
| (루트) | `Core/GameInfo.cs` · `Origami.Core` | 게임 이름·버전 | 없음 | 014(버전 2.0.0) |

### 1.2 Runtime (`Unity/Assets/Game/Scripts/`, 어셈블리 `Origami.Runtime`)

| 모듈 | 폴더 / 네임스페이스 | 책임 | 구현 작업 |
|---|---|---|---|
| Systems | `Scripts/Systems/` · `Origami.Runtime.Systems` | `Materials`("Legacy Shaders/Diffuse"·"Sprites/Default" + 템플릿 재질 복제 `FromTemplate`·맵을 단 복제 `Textured`·주인공 종이 `PaperSheet`, C-190), `MeshFactory`(상자·월드 UV 상자·판·원기둥(월드 UV 포함)·구 코드 메시), `RoomKit`(코드 방 부품 소유·파괴), `Flicker`(고정 시드 흔들림), `NightSky`(창밖 하늘 질감), `ArtKeys`·`ModelFit`(019, §14.7), `ShotTour`·`ShotPoses`(022, C-198, §2 예외), `NightLights`·`PostVolume`(025·028, §7) | 012 / 019 / 022 / 025 / 028 |
| Folding (view) | `Scripts/Folding/` · `Origami.Runtime.Folding` | `FoldTable`: 테이블 위 종이 메시·끌기 입력·겹 수 고르기·미리보기(유령/들어 올림)·접힘/접었다 펴기/뒤집기 애니메이션·자국 선·자석 강조·가이드 표시·앉은 시점 카메라 궤도·**주인공 종이 재질**(`Materials.PaperSheet`, 028). `PaperMeshBuilder`/`OverlayBuilder`/`SphereMesh`(시험판 이식). `IFoldTableHost`(명령 연결 인터페이스), `PointerFrame` | 012 → 028(재질) |
| Book (view) | `Scripts/Book/` · `Origami.Runtime.Book` | `BookPanel`: IMGUI 두 쪽 펼침 그리기(목차 클릭·사기 버튼), `DiagramRaster`: Core 도해 데이터 → `Texture2D`(코드 래스터화, 캐시) | 013 |
| Gameplay | `Scripts/Gameplay/` · `Origami.Runtime.Gameplay` | `OrigamiApp`(루트, `ScreenFlow` 단독 소유, 프레임 분배, 1인칭 몸·시선), `InputFrame`/`InputReader`(레거시 Input: 이동·시선·포커스), `CursorPolicy`(잠금 진리표), `WorkshopView`(닫힌 방·벽난로·창밖 밤하늘·가구·판매대 진열·쓰레기통·조명·반사 탐침·강조·대상 상자·흔들림 시계 `Tick`), `CameraRig`(눈 시점·0.6초 앉기/일어서기 전환), `FoldHostAdapter`(`IFoldTableHost` 구현). `CharacterView`·`CharacterClips`는 027에서 삭제(C-193) | 014 → 027 → 028 |
| World | `Scripts/World/` · `Origami.Runtime.World` | 방 안 정보 물건: 달력·종이 더미·책상 책·가격표·칠판(C-195), 종이 겹침 피하기, 책 클릭. `WorkshopView`의 자식(C-193·C-195) | 029 (가격표 색 034) |
| Audio | `Scripts/Audio/` · `Origami.Runtime.Audio` | `SoundBoard`(상태 변화 → 효과음 요청·기록, 반복 소리, 앱 GameObject의 컴포넌트), `SoundIds`(파일 크기 보정 `PlayVolume`), `SoundRequest`(C-197) | 031 (파일 030) |
| UI | `Scripts/UI/` · `Origami.Runtime.UI` | `OrigamiGui`(유일한 `OnGUI`: HUD = 동전 + 돈, 가운데 점, 버튼·안내·토스트·덮개 화면·책 패널·커서 겹 표시), `WorkshopSkin`(코드 GUISkin), `GuiLayout`(화면 크기 규칙·줄바꿈, 034), `WorkshopTexts`, `KoreanFont`(**v1 유지**) | 014 → 027·029 → 034 (`KoreanFont`는 변경 없음) |
| Bootstrap | `Scripts/Bootstrap.cs` · `Origami.Runtime` | 카메라·`[Bootstrap]` 루트 생성 (**v1 유지, 수정 없음**) | — |
| Editor | `Editor/` · `Origami.EditorTools` (+ 전역 `StudioBuild`) | `StudioBuild`(색 공간·빌드 씬 카메라 + PPv2 레이어·템플릿 재질 생성·Windows 빌드), `ArtImportRules`(모델·텍스처·재질 가져오기 규칙, §14.4), `AudioImportRules`(반복 소리 `amb_*` = DecompressOnLoad, §14.10), `TemplateMaterials`(Standard 템플릿 생성, §14.5), `PostProcessShaderStripping`(PPv2 스테레오 변형 제거) | 017 / 022 / 023 / 033 |

## 2. 의존 방향 (순환 없음)

정본은 §1.1 표의 "의존" 열이다. 아래 그림은 요약이다.

```
Core:   Geometry ◀─ Folding ◀─ Recognition ◀─ Catalog ◀─ Economy ◀─┐
                      ▲  ▲          ▲            ▲  ▲               │
                      │  └──────────┼── Tutorial ┘  │               │
                      │             └──── Book ─────┘               │
                      └──────────────────────────────────── Game ───┘ (Folding·Recognition·Catalog·Economy·Tutorial 모두 참조)
                                                    Texts ──▶ Game, Book, …
                                                    Screens ─▶ Game, Texts
          Geometry ◀─ Room ─▶ Catalog (InteractTargets만)

Runtime: UI(OrigamiGui) ─▶ Gameplay(OrigamiApp) ─▶ World, Audio, Folding view, Book view, Systems ─▶ Core
         World        ─▶ Folding view(FoldTable 읽기), Book view(DiagramRaster), Systems, Core(Screens 명령 ToggleBook + 읽기 API)   (Gameplay를 모름)
         Audio        ─▶ Folding view(애니메이션 끝 읽기), Core 읽기 API                                         (Gameplay를 모름)
         Folding view ─▶ Core.Folding/Geometry, Systems(Materials) (Game/Screens 모름 — IFoldTableHost로 연결)
         Book view    ─▶ Core.Book/Catalog/Folding/Geometry (+ Core.Texts 허용), Runtime.UI.KoreanFont (Game/Screens 모름 — IBookHost로 연결)
         Systems      ─▶ Core 만. 예외: ShotTour(디버그 도구) ─▶ Gameplay(OrigamiApp·CameraRig·FoldTable)
```

- Book view → `Runtime.UI.KoreanFont`는 공유 글꼴 도우미 하나만 쓰는 예외다(CODING_CONVENTION의 `KoreanFont.Get` 규칙). `KoreanFont`는 Book view를 모르므로 순환이 없다
  (UI의 `OrigamiGui` → Book view 호출과는 다른 클래스, 같은 `Origami.Runtime` 어셈블리). Core.Folding은 `DiagramRaster`(도해 `StepDiagram`·`PaperState`)와 `BookTexts`(접기 종류 표기 `FoldStepKind`)가, Core.Geometry는 `DiagramRaster`가 쓴다(ORIGAMI-013 W-2, ORIGAMI-016 W-1).
  책 화면 전용 표시 라벨은 Runtime `Scripts/Book/BookTexts.cs`(internal)에 둔다 — 게임 규칙 문구는 Core/Texts(C-170, C-192, DECISIONS).
- 화살표 = "참조한다". 역방향 `using` 금지. Book은 Game을 모른다(보유 목록을 인자로 받음). Room은 Game을 모른다.
- Runtime `Folding`은 `ScreenFlow`·`OrigamiGame`을 직접 부르지 않는다. 명령은 `IFoldTableHost`(C-191)를 통해서만 낸다.
  그래서 012(접기 테이블)는 009만 끝나면 010/011과 **병렬로** 만들 수 있고, 테스트는 `FoldSession`을 감싼 가짜 host로 한다.
- **World·Audio와 Gameplay**(ORIGAMI-023, 구현 029·031): `WorldProps`는 `WorkshopView`가 자식으로 만들어 `Bind(flow, table)`하고(029), `SoundBoard`는 `OrigamiApp`이 자기 GameObject에 붙여 `Bind(flow, table, camera, loopParent)`한다(031) — Core `ScreenFlow`·`FoldTable`·카메라·Transform만 넘긴다 — 두 모듈은 `OrigamiApp`(Gameplay)을 모르므로 Gameplay ↔ World/Audio 순환이 없다. World가 내는 명령은 `ScreenFlow`의 공개 명령(책 클릭 = `ToggleBook`)뿐이고, Audio는 읽기만 한다. 프레임 진행은 Gameplay가 부른다(`Refresh`, `Observe`, `Tick`). 상태 소유는 여전히 `ScreenFlow` 하나다.
- **`ShotTour` 예외**(리뷰 ORIGAMI-022 W-3, 결정 A2-29): `Scripts/Systems/ShotTour.cs`는 CI 스크린숏 디버그 도구라 `Gameplay`(`OrigamiApp` 내부 훅 `DebugApplyState`/`CameraRigSuspended`, `CameraRig`, `FoldTable`)를 쓴다. Gameplay·다른 모듈은 `ShotTour`를 참조하지 않으므로 사용 순환은 없다. 옮기지 않고 예외로 기록한다(파일 이동은 `ShotPoses` 표를 고치는 뒤 작업 범위를 흔들고 이득이 없음). 이 예외를 다른 Systems 코드가 따라 하면 안 된다 — Systems의 새 코드는 Core만 참조한다.
- Core 전체는 한 어셈블리(`Origami.Core`)다. 폴더별 asmdef는 만들지 않는다(작은 게임, v1과 같음). 방향 규칙은 리뷰가 `using`으로 검사한다.

## 3. 구성도

```
 Unity 프레임 (OrigamiApp.Update)                                   Core (결정적, dotnet 테스트)
 ┌──────────────────────────────────┐ InputFrame     ┌──────────────────────────────────────────────┐
 │ InputReader.Read() (레거시 Input) │──────────────▶ │ OrigamiApp.ProcessFrame(frame, dt)            │
 └──────────────────────────────────┘                │  1. 덮개/모드별 키 → ScreenFlow.ProcessKeys    │
                                                     │  2. 걷기: 시선 기준 이동 → RoomMotion.Step     │
 ┌─────────────────────┐  IFoldTableHost(Fold/Crease)│  3. 앉음: FoldTable.ProcessFrame(pointer, dt)  │
 │ FoldTable (앉음)     │◀──────────── FoldHostAdapter│  4. CameraRig.Tick(dt) 눈 시점, 방·소품·소리    │
 │  FoldGesture·DropSnap│──────────────────────────▶ └──────────────┬───────────────────────────────┘
 │  PaperMeshBuilder    │                                            │ 명령 메서드
 └─────────────────────┘                             ┌──────────────▼───────────────┐   ┌────────────────┐
 ┌─────────────────────┐ GameSnapshot·Texts           │ ScreenFlow (Core.Screens)     │──▶│ OrigamiGame     │
 │ OrigamiGui (OnGUI)   │◀────────────────────────────│  덮개·키 매핑·안내·메시지      │   │ (Core.Game)     │
 │  HUD·버튼·덮개·책    │  버튼 → 같은 ScreenFlow 메서드│  LastSheetChange              │◀──│  Snapshot (불변) │
 │  BookPanel·Diagram   │                              └───────────────────────────────┘   └──┬─────────────┘
 └─────────────────────┘                                                                     │ 순수 함수
                                       FoldPlanner·FoldSession·DropSnap·Recognizer·Pricing·EndingRules·BookPages·GameTexts
```

## 4. 소유와 생명주기

- `OrigamiGame` 인스턴스는 런타임에 하나, `ScreenFlow`가 생성자에서 만들어 단독 소유한다(외부에는 `Snapshot`만). 런 재시작은 객체 재생성이 아니라 `NewRun()`.
- `ScreenFlow`는 `OrigamiApp`이 `Awake`에서 만들어 앱 종료까지 소유한다. 다른 Runtime 코드는 `app.Flow`로만 접근한다.
- 런타임 오브젝트: `"[Origami]"` GameObject(DontDestroyOnLoad) 하나에 `OrigamiApp`, `OrigamiGui`, `SoundBoard`(031, 컴포넌트). 자식으로 `WorkshopView`(방 — 그 아래 `WorldProps`(029)와 불 소리 `FireSound`(031)), `FoldTable`(테이블 위 종이 루트), `BookPanel`, `CameraRig`. `CharacterView`는 ORIGAMI-027에서 없어졌다(1인칭, 몸 없음).
  `OrigamiApp`의 `[RuntimeInitializeOnLoadMethod(AfterSceneLoad)]` 훅이 `EnsureInstance()`를 부른다(v1·시험판과 같은 패턴). `Bootstrap.cs`는 수정하지 않는다.
- **Update는 `OrigamiApp` 하나만** 가진다. 자식 컴포넌트는 자체 `Update`가 없고 `OrigamiApp.ProcessFrame`이 정해진 순서로 부른다(순서 결정적, 테스트가 같은 경로를 탄다).
  예외: `FoldTable`은 012 단독 테스트를 위해 `ProcessFrame(PointerFrame, dt)`를 공개하지만, 게임에서는 `OrigamiApp`만 그것을 부른다.
- 예외 2: `ShotTour`(디버그 도구, `-origami-shots` 인자나 PlayMode 테스트에서만 생김)는 자체 코루틴과 `Time.unscaledDeltaTime`을 쓴다(CODING_CONVENTION 예외, C-198).
- `OnGUI`는 `OrigamiGui` 하나만. 책·커서 표시·덮개는 그 안에서 정해진 순서로 `Draw…`를 호출한다.
- 씬 전환 없음(단일 빈 씬). 메시·머티리얼·텍스처는 코드로 만들고 `OnDestroy`에서 파괴한다.

## 5. 통신 방식 (이벤트 없음)

- **명령-결과 + 폴링.** Core 타입은 C# event/콜백을 노출하지 않는다(v1 원칙 유지).
  - Runtime → Core: `ScreenFlow` 메서드(키·버튼·끌기 놓기). 키와 버튼은 같은 메서드로 수렴한다.
  - Core → Runtime: 명령은 `CommandResult`를 반환하고, Runtime은 매 프레임 `ScreenFlow.Snapshot`(불변, 명령이 수락될 때만 새 객체)을 읽는다.
    변화 감지는 **참조 비교**(스냅샷·`PaperState`는 불변) 또는 일련번호(`ScreenFlow.Message.Serial`, `LastSheetChange.Serial`, `SettlementSerial`)로 한다.
- 접기 명령은 **놓는 순간 Core에 적용**하고, 화면은 `FoldPlan`(접기 전 움직이는 조각·접은 뒤 조각)으로 0.4초 애니메이션만 한다(시험판의 "애니메이션 뒤 확정"과 다름 — 상태가 늘 Core와 같다).
  애니메이션 중에는 새 끌기를 시작하지 않는다. `F` 뒤집기·`Undo` 등은 `LastSheetChange.Kind`를 보고 연출한다(뒤집기 0.6초, 나머지 즉시).
- 시간: Core 규칙은 시간 인자를 받지 않는다(R-001). 유일한 예외는 표현용 순수 함수 `RoomMotion.Step(pos, move, dt)`(규칙 상태를 바꾸지 않음).
  토스트 2초·카메라 전환 0.6초(`CameraRig.BlendDuration`)·애니메이션·불꽃 흔들림(`WorkshopView.Tick`)은 Runtime이 `dt`로 진행한다.

## 6. 모드별 화면과 입력 (F-002, F-003, F-005, F-007, F-013)

| Core 모드 (`WorkshopMode`) | 카메라 (`CameraRig`) | 입력 처리 | 화면 (`OrigamiGui`) |
|---|---|---|---|
| `Walking` | 1인칭 눈 (x, 1.55, z), 세로 FOV 60, 마우스 시선(피치 ±80), 흔들림·지연 없음, 커서 잠금 | WASD/방향키 **시선 기준** 이동(`RoomMotion`), 마우스 = 시선, E = `Interact(Interaction.Nearest)`(시선과 무관, R-004), Esc = 일시정지 | 동전 + 돈, 가운데 점(대상 상자를 가리키면 금색), "E: …" 안내, 걷기 안내(첫 앉기 전) |
| `Seated` | 0.6초 smoothstep으로 접기 시점(FOV 50) 전환, 이후 오른쪽 끌기 궤도·휠 확대(끌지 않을 때). 일어서면 0.6초로 (2.5, 1.55, 0.2)·요 180 | 마우스 = `FoldTable`(끌기 중 Shift·Ctrl·휠·[ ]·Esc), 키 Space/Enter/X/Z·Backspace/R/F/B/G/Q, 책 펼침이면 ←/→ | 동전 + 돈 + 접은 횟수·자국 줄 + 앉음 버튼, 책 펼침이면 왼쪽 45%에 `BookPanel`, 커서 옆 "겹: …". 책 펴기·닫기 = B·오른쪽 "책" 버튼·책상 위 책 클릭(책 화면이 가리지 않을 때). 앉음의 Esc는 끌기 취소만(책·일시정지와 무관, DECISIONS 2026-11-29 책 닫기 정정) |
| `Bookshelf` | 눈 시점 유지(시선 고정, 커서 풀림) | ←/→ 쪽, Esc/E/B 또는 오른쪽 위 "닫기" 버튼 = `CloseBook`, 목차 클릭·사기 버튼 | 전체 화면 `BookPanel` |
| `Counter` | 눈 시점 유지(시선 고정) | Esc/E 닫기 | 판매대 보기 패널(오늘 인기·예상가·합계) |
| `SleepConfirm` | 눈 시점 유지(시선 고정) | Enter = 예, Esc = 아니오 | 확인 창 |
| `Ended` | 눈 시점 유지(시선 고정) | Enter = 새로 시작 | 결과 화면 |
| (덮개) 정산 | — | Enter/버튼 = 확인 | 정산 화면 (`Sleep(yes)` 직후, 종료 시 정산 → 결과) |
| (덮개) 일시정지·새로 시작 확인 | — | Esc = 닫기, Enter = 확인 | 메뉴 |

- 키 → 명령 매핑과 우선순위의 정본은 `ScreenFlow.ProcessKeys`(C-171). 한 프레임에 한 키만 처리한다(v1 A-4와 같은 이유).
- 끄는 중(`FoldTable.IsDragging`)에는 `ScreenFlow` 키를 넘기지 않는다(Esc는 끌기 취소로 소비). 애니메이션 중에도 키 명령은 받는다(상태는 Core가 정함, 애니메이션은 즉시 끝냄).
- 커서 잠금은 `CursorPolicy.Locked(mode, overlay)`(걷기 ∧ 덮개 없음만 참, C-193 진리표). 잠금이 풀리면 시선 입력을 무시한다. 앉기·일어서기 0.6초 전환 중에는 이동·시선 입력을 무시한다.
- 창 포커스를 잃으면(`InputFrame.Unfocused`, 실제로는 `!Application.isFocused`) 같은 프레임에 커서가 풀리고 이동·시선이 0(F-002 AC-09). 다시 얻으면 표대로. 소리는 코드가 멈추지 않지만, 포커스 없는 플레이어에서 계속 들리는지는 `runInBackground` 기본값에 달려 있어 미검증(F-014 AC-06 플레이테스트, 리뷰 031 W-4, C-197).

## 7. 3D 표현 (Runtime) — 1인칭 밤 공방 (ORIGAMI-023 개정, 구현 값 ORIGAMI-033)

- 좌표: 방은 월드 (x, z) 미터(CONTENT §6), y 위. 종이 좌표 1 = 10cm → `FoldTable` 루트를 테이블 위 (2.5, 0.75, 1.6)에 두고 **균일 배율 0.1**, 종이 (x, y) → 로컬 (x, 겹 높이, y)(종이 +y = 앉은 사람에게서 먼 쪽 = 월드 +z).
  시험판 메시 상수(겹 간격 0.0035 등)는 종이 단위 그대로 쓰고 배율이 줄인다. 종이 → 월드 변환은 `FoldTable.PaperToWorld`(C-191) 하나로만 한다.
- **시점**: 1인칭, 몸 없음(F-002). 걷기 카메라 = 눈 (x, 1.55, z), 세로 FOV 60, 피치 ±80, 흔들림·지연 없음. 앉기·일어서기는 0.6초 smoothstep 전환으로 기존 접기 시점(FOV 50)과 오간다(C-193).
  카메라 근평면: 걷기 0.1, 앉음과 전환 중 0.01(겹 간격 0.35mm z-fighting 방지). 벽 소품은 0.15m 이하만 튀어나오고 몸 반지름이 0.3이라 눈은 늘 0.15m 넘게 떨어져 있다(CONTENT §6.1).
- **닫힌 방**: 네 벽 2.5m(두께 0.1 이상 상자), 천장 판과 들보, 북쪽 벽의 진짜 창 구멍(CONTENT §6.2). 빛이 새지 않게 벽·천장·바닥 사이 틈이 없고 모든 둘레 부품이 그림자를 드리운다(그림자 빛이 생기면). 걷기 중 문 가림(cut-away)은 없앤다.
- **렌더 파이프라인**: 내장(Built-in) + Post Processing Stack v2 3.5.4(DECISIONS 2026-11-29, ORIGAMI-022). 플레이어는 Linear 색 공간(`StudioBuild`가 빌드 때만 바꿈, 에디터·테스트는 Gamma), HDR 카메라, Forward 경로, MSAA 없이 SMAA. 빌드 씬의 Main Camera가 `PostProcessLayer`와 리소스를 가진다(`StudioBuild.CreateMainCamera`); Runtime은 `Camera.main`을 재사용하고 자기 카메라를 만들지 않는다.
  - 후처리 볼륨: `Systems/PostVolume`(025)이 런타임에 레이어 0(`StudioBuild.PostVolumeLayer`)의 전역 볼륨(우선순위 10)을 만든다. 주인은 `WorkshopView`(자식 오브젝트). 022의 `ShotTour` 임시 볼륨·블룸 탐침은 025가 지웠다.
    **구현 값**(정본은 `PostVolume` 상수, 출처 `Scripts/Systems/README.md` 표; plan D2 값과 다른 이유는 오른쪽):

    | 효과 | 구현 값 | plan D2 | 이유 |
    |---|---|---|---|
    | 색 보정 | HDR 등급(`HighDefinitionRange`), ACES, 노출 **+0.75 EV**, 온도 **+5**, 채도 −10 | 노출 +0.3, 온도 +10 | 025: +0.5(책상 구석 시험 장면 스크린숏으로 맞춤, 리뷰 025 W-3), 028 수정 2차: 문 샷을 위해 +0.25 EV 더 — 책상 두 빛(램프 1.4 → 1.3, 불빛 2.0 → 1.85)으로 상쇄해 승인된 책상·앉은 화면은 그대로 |
    | Bloom | 세기 **1.5** / 문턱 **1.5** / 무릎 0.5 | 2 / 1 | 025: HDR 발광 카드(선형 ≈ 5–11)는 번지고 램프 빛을 받은 종이(raw ≈ 1.5–2)는 조금만 |
    | Vignette | Classic, 0.4 / 부드러움 0.4, `#090604` | 같음 | |
    | AO | Scalable, 세기 **0.3**, 반지름 0.25, 품질 Medium | ≤ 0.5 | Forward의 AO는 직사광도 어둡게 함(critique A6) |

  - **안개 없음**(§14.5, critique A4). 깊이는 어둠·가장자리 어둡게·빛 감쇠로.
- **재질**: 코드로 만드는 방·소품·종이는 빌드 시 생성한 Standard **템플릿 재질의 복제본**(C-190 `Materials.FromTemplate`, §14.5). `Materials.Lit`(Legacy Diffuse)은 오버레이·대체 경로에만 남는다. 코드 상자는 월드 크기 UV(`MeshFactory.Box(size, metresPerTile)`)로 질감이 늘어나지 않게 하고, 놋쇠 띠(`#EFDDA1`, `Plain` 템플릿 + 금속 0.8·매끄러움 0.55)와 모서리 깎기를 둔다(critique C1).
  외부 모델은 모델 안에 묻힌 Standard 머티리얼(§14.4 재질 종류 규칙). **발광 = 빛을 받지 않는 HDR 카드**(`MeshFactory.Quad` + `Materials.Unlit(색 × 2~6)`, `RoomKit.Card`): 램프 불꽃·유리 갓·벽난로 불꽃 3장(뾰족한 물방울 질감, 바깥 → 안 색)·숯불·촛불 불꽃 + 후광·등불 유리·달 원판. Standard `_EMISSION`은 쓰지 않는다. 불꽃·먼지·연기는 코드로 움직이는 카드(파티클 모듈 없음, DECISIONS 2026-11-29). 카드 색 값은 `Scripts/Systems/README.md` "발광 카드" 행.
  코드 방 부품(벽·천장·들보·창틀·문·벽난로·러그·칠판·책·휴지통·초)은 `Systems/RoomKit`이 만들고 소유한다(세계 UV 상자·원기둥, 템플릿 복제 + Resources 맵, `Dispose`에서 파괴, C-190). 색은 재질 `_Color`(코드 부품)와 `MaterialPropertyBlock` `_Color`(가져온 가구: 책상·침대·책장)로 낮춘다 — 값은 `WorkshopView` 상수, 목록은 `Scripts/Systems/README.md`.
- **주인공 종이**(critique C2): `Paper` 템플릿(섬유 질감 + 노멀, 매끄러움 0.1), 앞·뒤 submesh마다 지금의 앞/뒤 색을 `_Color`로. 재질은 **`FoldTable`이 직접 만들고 소유**한다(`Materials.PaperSheet`, ORIGAMI-028 — 025의 `WorkshopView` 렌더러 이름 결합은 삭제, DECISIONS 2026-11-29). 판매대 진열 칸도 `PaperSheet`. 접힌 선 음영은 자국 선 오버레이로(Standard는 정점 색을 쓰지 않음). 책상에 닿는 부드러운 그림자는 책상 램프 그림자 + 종이 밑 흐린 그림자 카드. 앉은 시점에서 종이가 화면에서 가장 밝은 큰 면이다.
- **조명**(CONTENT §6.4, `Systems/NightLights` — 025 책상 구석, 028 방 전체가 런타임에 설정). 정본은 `NightLights` 상수(빛 표 `NightLights.Lights`), 조정 메모는 상수 주석과 `Scripts/Systems/README.md`.

  **그림자 배분 결정(ORIGAMI-028, DECISIONS 2026-11-29 "방 전체(028)")**: 그림자 빛 2개는 **둘 다 책상**에 둔다 — 책상 램프 스포트 + 램프 불빛 점광. 사용자가 승인한 책상 구석 화면(025)을 바꾸지 않고, 램프 불빛의 그림자가 책상 밑 바닥을 어둡게 지키기 때문이다(그림자가 없으면 책상 윗면을 뚫고 비춤). **벽난로는 그림자 없는 점광**: 불구멍 앞에 있어 범위 안 가구가 침대·문뿐이고, 세 번째 그림자 점광(큐브맵 6패스 더)을 피한다. 실시간 빛 6개를 지키려고 **달빛 방향광은 없다** — 이 RP(`GraphicsSettings.lightsUseLinearIntensity = false`)에서 세기 0.2는 선형 ≈ 0.3 %로 환경광 수준이었다. 달은 창밖 하늘 질감 원판 + HDR 달 카드 + 빛 안 받는 빛줄기 카드(불투명도 0.035)·바닥 달빛 웅덩이(0.05)로 보인다. (023 계획은 "책상 램프 + 벽난로 그림자, 달빛 방향광"이었다.)

  **세기 주의**: `lightsUseLinearIntensity = false`(ProjectSettings 변경 없음)라 Linear 플레이어에서 빛의 양 ≈ (색 × 세기)^2.2 — 세기 2는 세기 1의 ≈ 4.6배, ±15 % 흔들림은 빛 ≈ ±35 %. 그래서 CONTENT §6.4의 세기(책상 램프 2.8, 벽난로 2.5 …)를 그대로 쓰지 않고 스크린숏으로 맞춘 값을 쓴다.

  | 빛 (`NightLights` 이름) | 종류·위치 → 목표 | 색 | 세기 / 범위 | 그림자 | 흔들림 |
  |---|---|---|---|---|---|
  | 책상 램프 `DeskLamp` | 스포트 (1.95, 1.22, 1.95) → 종이 중심 (2.5, 0.75, 1.6), 70° | `#FFB36B` | **1.3** / 3.0 m | 부드러움 0.9, 픽셀 강제 | — |
  | 램프 불빛 `LampGlow` | 점광, 등잔 불꽃 (1.95, 1.05, 1.95) | `#FFB36B` | **1.85** / 3.5 m | 부드러움 0.9, 픽셀 강제 | — |
  | 벽난로 `Fireplace` | 점광, 불구멍 앞 (−3.85, 0.45, −1.4) | `#FF8A3D` | **3.0** / **7.5 m** | **없음** | ±15 % 0.5–2 Hz, 시드 6 |
  | 판매대 등불 `CounterLantern` | 점광, 매단 `Props/Lantern` 유리 안 (3.3, 2.0, −2.3) | `#FFC27A` | **2.3** / 3.5 m | 없음 | — |
  | 침대 촛불 `BedCandle` | 점광, 서쪽 벽 선반 (−3.85, **1.25**, 2.7) | `#FFA552` | **2.0** / 3.5 m | 없음 | ±8 % 1–3 Hz, 시드 4 |
  | 청록 강조 `TealAccent` | 스포트 (2.5, 2.45, −1.9) → (2.5, 1.0, −2.3), 30° | `#6FB7C8` | 0.8 / 3.0 m | 없음 | — |
  | (달빛) | **Light 없음** — 하늘·달 카드·빛줄기 카드 | | | | |

  - 촛불 높이: CONTENT (−3.85, 0.95, 2.7)에서 +0.30 m(§6.1 허용) — 침대 등받이(윗면 1.13)가 0.95의 초를 가림. 벽난로 범위 7.5 m는 문·걷기 시작 샷 때문(종이 중심 7.03 m·책상 앞 끝 6.85 m는 감쇠 끝 근처라 책상에는 거의 닿지 않음). 등불은 종이 중심에서 4.2 m라 책상에 닿지 않는다.
  - 그림자 빛 공통: bias 0.02, normal bias 0.2, near 0.05. 그림자 빛은 `LightRenderMode.ForcePixel`, 나머지는 `Auto`.

  | 전역 설정 (`NightLights.ApplyGlobalSettings`, 값이 다를 때만 씀) | 값 | 이유 |
  |---|---|---|
  | 실시간 빛 | 6개(위 표), `QualitySettings.pixelLightCount` = 6 (런타임, ProjectSettings 변경 없음) | Forward에서 6개 모두 픽셀 빛 |
  | 그림자 있는 빛 | `MaxShadowedLights` = **2, 둘 다 책상**(스포트 + 점광 — 점광은 큐브맵 6패스) | 위 결정 |
  | 그림자 설정 | `shadows = All`, `shadowResolution = High`, `shadowDistance = 12`(방 대각선 10 m), `shadowCascades = 1`(방향광 없음), 빛 그림자 세기 0.9 | 기본값은 넓은 야외용 |
  | 환경광 | 단색 `#0A0806`(약 0.04), Trilight 폐지 | 어두운 방 |
  | 반사 | 환경 반사 세기 0.1(방 밖 하늘 반사가 밤 방을 밝히지 않게) + 방 반사 탐침 1개: 상자 (0, 1.25, 0) 8 × 2.5 × 6, 상자 투영, HDR, 128 px, 스크립트 갱신·시분할 없음, 검은 배경, 세기 **0.8**, 방을 만든 뒤 **한 번만** `RenderProbe`(`ReflectionRenderCount` = 1). `realtimeReflectionProbes` 켬 | 놋쇠가 검게 보임(리뷰 025 W-1), 1.0은 앉은 샷을 0.201 → 0.231로 올림(리뷰 028 W-3) |
  | 안개 | 끔 | §14.5 |
  | 흔들림 | `Flicker`(사인 3개, 시드로 정한 주파수·위상, [−1, 1]) × 진폭. `WorkshopView.Tick(dt)`의 누적 시간으로 벽난로·촛불 세기와 불꽃 카드 크기(높이 ±15 %·폭 ±6 %)를 바꾼다. `ShotTour`는 투어 동안 `FlickerFrozen`(기본 세기)으로 촬영 | R-001 결정성, 리뷰 028 F-2 |

  - 강조(C-193): 대상 렌더러 `_Color` = 기본 색 × (1.25, 1.145, 1.02)(= +25 %, `#FFC27A` 쪽 35 %), `MaterialPropertyBlock`.
  - 조정 순서(CI 스크린숏 반복): 문·걷기 시작 샷 → `FireIntensity` +0.2 또는 `FireRange`; 침대 → `CandleIntensity` 또는 `BedTint`; 판매대 → `LanternIntensity`; 전체 → `PostVolume.PostExposure` +0.25 EV(책상·앉은 화면도 바뀜). 책상 두 빛은 승인 값이라 마지막 수단. 엄격한 밝기 기준은 `_rt`가 없는 플레이어 샷에만(DECISIONS 2026-11-29).
- **충돌·선택에 물리 없음**: `GameObject.CreatePrimitive`·Collider·Rigidbody·`Physics.*`·`Physics2D.*`를 쓰지 않는다. 충돌은 Core `RoomMotion`(상자 수학), 종이 위 마우스는 광선–평면(`FoldTable.ScreenToPaper`), 상호작용 강조 점·책상 책 클릭은 `Bounds.IntersectRay`(C-193, C-195, critique A10).
  사실 정정(ORIGAMI-022 조사, DECISIONS 2026-11-29): `com.unity.modules.physics`는 매니페스트에 직접 적혀 있지 않지만 의존으로 **해석되어 있다**(CI 로그). 그래도 규칙은 그대로다 — Core/Bounds 계산은 dotnet·EditMode로 검증되고 물리 단계·충돌체 설정이 필요 없다.
- 판매대 진열: `GameSnapshot.Display[i].Shape`(플레이어가 접은 상태)를 `PaperMeshBuilder`로 칸 i에 그림. 쓰레기통 종이 공 = min(실패 수, 10)개 구. 창밖은 빛을 받지 않는 밤하늘 판(`NightSky` 질감: 위 #070B16 → 지평선 #1C2A4A, 별 40개 고정, 달 원판; 창 뒤 0.6 m, **3.2 × 2.4 m** — CONTENT §6.6의 2.0 × 1.6보다 크게 해 비스듬히 봐도 빈 곳이 안 보임, DECISIONS 2026-11-29) + 저녁 띠 카드(불투명도 = 1 − 오늘 쓴 종이/5, CONTENT §6.6). 창 유리는 없다(열린 창살 창).
- 방 안 정보 물건(달력·종이 더미·책상 책·가격표·칠판)은 C-195(구현 029), 효과음은 C-197(구현 031). 방 부품 배치 전체는 `Scripts/Gameplay/README.md` "밤 공방 방 전체 (ORIGAMI-028)".

## 8. 외부 의존 / 엔진 기능

| 의존 | 용도 | 상태 |
|---|---|---|
| 레거시 Input Manager (`Input.GetKey/GetKeyDown/GetMouseButton*/mousePosition/mouseScrollDelta/GetAxisRaw("Mouse X"/"Mouse Y")`) | 모든 입력 (`InputReader`), 1인칭 시선은 마우스 축 | v1·시험판 CI PlayMode·Windows 빌드에서 동작 확인. `com.unity.inputsystem` 쓰지 않음. ProjectSettings의 InputManager가 커밋되어 있지 않으므로 Unity 기본 축("Mouse X/Y")을 쓴다 |
| `Cursor.lockState`/`Cursor.visible` | 걷기 중 커서 잠금 (`CursorPolicy`, C-193) | 배치 모드에서도 예외 없음. 실제 잠금은 사용자 플레이테스트(F-002 AC-10) |
| IMGUI (`com.unity.modules.imgui`) | HUD·책·덮개 | v1 결정 A-2 유지. PPv2 뒤에 그려짐(색 보정·빛 번짐 없음) |
| `com.unity.postprocessing` 3.5.4 | 화면 효과(ACES·Bloom·Vignette·AO·SMAA) | ORIGAMI-022에서 추가·CI 확인. 스테레오 변형은 `Editor/PostProcessShaderStripping`이 뺀다. 리소스는 빌드 씬 카메라가 직렬화로 끌어온다 |
| 내장 셰이더 "Legacy Shaders/Diffuse", "Sprites/Default" | 오버레이·발광 카드·대체 재질 | 기본 Always Included 목록 |
| 내장 셰이더 "Standard" | 가져온 모델의 머티리얼 + 템플릿 재질 | 모델 머티리얼과 생성한 템플릿(Resources)이 참조하는 **변형만** 빌드에 들어감. Always Included에 넣지 않음(§14.5) |
| `Font.CreateDynamicFontFromOSFont` | 한글 (`KoreanFont`, v1 유지) | CI로는 글리프 검증 불가 → 사용자 플레이테스트 |
| `Texture2D`(런타임 생성) | 책 도해 (`DiagramRaster`), 월드 소품 숫자·아이콘·달력(C-195) | 외부 이미지 없음 |
| Unity 기본 모델·텍스처 가져오기(FBX/OBJ, PNG/JPG) + `AssetPostprocessor` | 외부 CC0 방·가구·소품 (§14) | 패키지 없음. CI PlayMode/EditMode 검증 |
| `com.unity.modules.audio`(매니페스트에 있음) + `AudioSource`/`AudioListener` + `AssetPostprocessor.OnPreprocessAudio` | 효과음 (C-197) | 오디오 장치 없는 CI에서도 요청 기록으로 검증. 파일은 OGG(§14.10), 반복 소리 가져오기 규칙 `AudioImportRules` |
| 레거시 `Animation` 컴포넌트 (`com.unity.modules.animation`) | (1인칭 전환 뒤 게임에서 미사용, Crafter 시험은 028에서 삭제) 가져오기 규칙만 남음 (§14.6) | AnimatorController 에셋 없음 |
| 일반 git (Git LFS 쓰지 않음, `.gitattributes`의 `*.fbx *.png … binary`) | 바이너리 에셋 저장 | 줄 끝 변환 없음. CI 체크아웃 `lfs: false`. 크기 예산으로 저장소 크기 관리(§14.8) |

**패키지·ProjectSettings 변경 없음(ORIGAMI-023).** 품질 값(`pixelLightCount`, 그림자)은 런타임 코드로 정한다 — ProjectSettings에 QualitySettings.asset이 없어 CI마다 기본값에서 시작하므로, 코드가 유일한 정본이다.
물리 모듈은 의존으로 이미 해석되어 있지만(§7) 쓰지 않는다. 파티클 모듈은 넣지 않는다(DECISIONS 2026-11-29).

## 9. 판정 계산 방법 결정 (R-011 "계산 방법은 architect 결정")

- **행 주사 적분**(C-110): 윤곽(볼록 조각들의 합집합)을 높이 h = 0.001마다 가로선 y = (k + 0.5)·h로 자르고, 각 선에서 조각 구간의 합집합 길이를 정확히 구해 h를 곱해 더한다.
  교집합도 같은 행에서 두 구간 목록을 합쳐 구한다. 무게중심도 같은 적분. D4 대칭은 **꼭짓점 좌표를 정확히 변환**한 뒤 다시 주사한다.
- 이유: x 방향은 정확, y 방향만 중점 적분이라 격자(0.004)보다 훨씬 정확하고 빠르다. 외부 다각형 연산 라이브러리 없이 50줄 안팎. 결정적(같은 입력 → 같은 비트).
- 검증(architect 프로토타입, `balance_check.py`의 접기 엔진 위에서 이 방법을 Python으로 구현해 실행): h = 0.002 / 0.001 / 0.0005 결과가 서로 0.002 이내, `CONTENT_SPECS.md` §4 값과 모두 0.005 이내.

| 경우 | §4 (격자 0.004) | 행 주사 h = 0.001 |
|---|---|---|
| J-04 / J-05 / J-06 | 0.992 / 0.951 / 0.892 | 0.992 / 0.950 / 0.892 |
| J-07 / J-08 / J-09 / J-10 | 0.804 / 0.783 / 0.728 / 0.693 | 0.799 / 0.784 / 0.729 / 0.694 |
| J-11 / J-12 / J-14 / J-15 / J-18 | 0.677 / 0.477 / 0.714 / 0.648 / 0.782 | 0.677 / 0.477 / 0.717 / 0.647 / 0.783 |
| J-01·J-02·J-03·J-13·J-16·J-17 | 1.000 (J-13 0.994~1.000) | 1.000 |
| 작품끼리 최대 (tulip–dog) | 0.611 | 0.612 |
| 강아지 턱 없이 (리뷰 W-6) | 0.849 | 0.848 — **경계값: 테스트 기대값으로 쓰지 않는다** |

- 비용: 기준 5종 × 대칭 8개의 행 목록은 한 번만 계산해 `RecognitionCatalog`에 둔다. `Finish` 1회 = 플레이어 윤곽 1회 주사 + 40회 구간 병합(수 ms).

## 10. v1 → v2 이전 계획

원칙: v2 코드는 **v1과 다른 폴더·네임스페이스**에 새로 만든다(공존 중 이름 충돌·컴파일 깨짐 없음). v2 코드는 v1 네임스페이스를 `using`하지 않는다.
v1은 v1 Unity 화면이 살아 있는 동안 컴파일되어야 하므로, **v1 화면을 대체하는 ORIGAMI-014에서 v1 Core·화면·테스트를 한꺼번에 지운다**.

| v1 항목 | 처리 | v2 대체 | 삭제 시점 |
|---|---|---|---|
| `Core/Content/` (`ModelDefinition`, `OrigamiCatalog`, `FoldAction(s)`, `Grade`, `ModelIds`, `EndingIds`, `EndingDefinition`) | **교체** — 작품·순서·엔딩이 모두 바뀜. 패턴(코드 카탈로그, 읽기 전용 목록, 계약 테스트 대조)은 유지 | `Core/Catalog/`(009), `Grade` → `Core/Recognition/Grade`(009) | 014 |
| `Core/Rules/Pricing` | **이식** — 공식 동일(R-015). 코드를 v2 카탈로그 기준으로 옮김 | `Core/Economy/Pricing`(010) | 014 |
| `Core/Rules/CompletionCounts` | **이식** — 구조 동일(작품 × 3등급, 값 동등), v2 카탈로그 기준 | `Core/Economy/CompletionCounts`(010) | 014 |
| `Core/Rules/EndingRules`, `RunEndReason` | **교체** — 엔딩 조건·순서 변경(R-018). enum은 같은 값으로 재정의 | `Core/Economy/`(010) | 014 |
| `Core/Rules/RuleConstants` | **교체** — 수치 다수 변경 | `Core/Economy/RuleConstants`(010) + 모듈별 상수(C-103, C-106, C-110, C-180) | 014 |
| `Core/Rules/Grading`, `Unlocking` | **삭제** — 벌점 등급·해금 사슬 없음 | `Recognition/Grading`(009), 책 구입(010) | 014 |
| `Core/Run/` (`OrigamiRun`, 스냅샷·결과·거부 사유) | **교체** — 명령 체계가 다름. 거부 시 상태 불변·첫 사유 반환·불변 스냅샷 원칙 유지 | `Core/Game/`(010) | 014 |
| `Core/Flow/` (`OrigamiFlow`, `FlowTexts`, `FlowKeys`, `FlowScreen`) | **교체** — 화면 흐름·문구가 다름. "화면 흐름·문구를 Core에" 원칙(v1 A-3) 유지 | `Core/Screens/`, `Core/Texts/`(011) | 014 |
| `Core/GameInfo.cs` | **유지**, `Version` = "2.0.0" | — | 014에서 값만 변경 |
| `Scripts/Bootstrap.cs`, `Editor/StudioBuild.cs`, asmdef 4개 | **유지**(수정 없음) | — | — |
| `Scripts/UI/KoreanFont.cs` | **유지**(수정 없음, v2 GUI가 그대로 사용) | — | — |
| `Scripts/Gameplay/OrigamiController.cs` | **교체** | `Scripts/Gameplay/OrigamiApp`(014) | 014 |
| `Scripts/UI/OrigamiView.cs`, `ModelIcons.cs`, `OrigamiButton.cs`, `OrigamiButtons.cs` | **교체** | `Scripts/UI/OrigamiGui`(014), `Scripts/Book/`(013) | 014 |
| `Tests/EditMode/Core/Contracts/`, `Flow/`, `Rules/`, `Run/` | **삭제**(v1 계약·동작 테스트) | v2 테스트 폴더(§12) | 014 |
| `Tests/EditMode/Core/Qa/` v1 파일 6개(`FlowEndingPlaythroughQaTests`, `FlowFuzzQaTests`, `RunDifferentialQaTests`, `RunReferenceModel`, `ExtremeRunQaTests`, `CatalogSpecQaTests`) | **삭제** — 파일 이름으로만 지운다(같은 폴더의 v2 QA 테스트는 남김) | v2 QA 테스트 | 014 |
| `Tests/EditMode/Core/GameInfoTests.cs`, `Tests/PlayMode/BootstrapTests.cs` | **유지** | — | — |
| `Tests/PlayMode/Flow/` | **삭제** | `Tests/PlayMode/Workshop/`(014) | 014 |
| Fold3DSpike Core `Folding/` (`Vec2`, `Paper`, `FoldPlanner`, `Guide`, `FoldSession`) | **복사·확장**해 Origami로 가져온다(게임은 자기 완결 — Origami는 Fold3DSpike를 참조하지 않는다). 시험판 폴더는 건드리지 않는다 | `Core/Geometry/Vec2`, `Core/Folding/*`(위 N겹·자국·Python 동등 분할 규칙으로 변경), `Core/Tutorial/StepScoring`(= `FoldScoring.Evaluate`) | 시험판은 그대로 둠 |
| Fold3DSpike Scripts `PaperMeshBuilder`/`OverlayBuilder`/`SphereMesh`, `SpikeMaterials`, `FoldSpikeController` | **이식** — 네임스페이스만 바꾸고 기능 확장(자국 선, 겹 표시, 배율 0.1). `SpikeMaterials`의 CreatePrimitive 대체 경로는 빼고 "Standard" → unlit 순서만 남김 | `Scripts/Folding/`, `Scripts/Systems/Materials`(012) | 시험판은 그대로 둠 |

- v1 DECISIONS의 A-1(코드 카탈로그), A-2(IMGUI), A-3(흐름·문구를 Core에), A-4(한 프레임 한 키), A-5(OS 한글 글꼴)는 **v2에서도 유효**하다. A-6·A-7(v1 화면 단축키·잠긴 작품)은 v1 화면과 함께 폐기.
- 014 전까지 게임을 실행하면 v1 화면이 보인다(v2 Unity 부품은 자동 생성 훅이 없음). 014가 v1 훅을 지우고 v2 `OrigamiApp` 훅을 넣는다.

## 11. 저장 데이터 전략

- 페이즈 1은 저장/불러오기가 없다(GAME_DESIGN 범위 밖). 런은 항상 R-002 상태에서 시작.
- 나중(페이즈 3)에 넣을 때의 방침은 `DATA_STRUCTURE.md` D-170: **JSON**, Core가 엔진 없는 DTO(`[Serializable]` 공개 필드)를 만들고 Runtime이 `JsonUtility`로 쓰고 읽는다.
  테이블 위 종이는 조각 좌표가 아니라 **적용한 동작 목록(`FoldStep`)** 으로 저장하고 불러올 때 다시 적용한다(결정성 R-001, 작고 버전에 강함). 진열 작품의 모양도 동작 목록으로.

## 12. 아키텍처 결정 (Orchestrator가 `Docs/DECISIONS.md`에 옮겨 적을 것)

| ID | 결정 | 이유 |
|---|---|---|
| A2-1 | Core를 Geometry/Folding/Recognition/Catalog/Economy/Tutorial/Game/Book/Texts/Screens/Room 폴더로 나누고 한 어셈블리로 둔다. v2 폴더 이름은 v1(Content/Rules/Run/Flow)과 겹치지 않는다 | v1과 공존하는 동안 충돌 없이 단계적으로 대체 |
| A2-2 | 접기 엔진은 `balance_check.py`의 알고리즘·상수·순서를 그대로 옮긴다(분할 퇴화 규칙, 겹 재배치, 이어짐·얹힘, 자국, 뒤집기, 자석 동점 규칙) | 기획 수치(J 값, 자석 결과, AC 넓이)를 그대로 재현 |
| A2-3 | 판정 IoU = 행 주사 적분(h = 0.001), D4는 꼭짓점 변환, 기준 윤곽은 `RecognitionCatalog`가 한 번 계산 | 정확·빠름·결정적, 패키지 없음(§9) |
| A2-4 | 접기는 놓는 순간 Core에 적용하고 화면은 그 결과를 애니메이션만 한다 | 표현과 규칙 상태가 어긋나지 않음, 테스트가 애니메이션을 기다리지 않음 |
| A2-5 | 모든 시간 진행은 `OrigamiApp.ProcessFrame(InputFrame, dt)` 하나로. 자식 컴포넌트에 `Update` 없음. PlayMode 테스트는 `[Test]`에서 dt를 직접 넘김 | 프레임 시간과 무관한 결정적 PlayMode 테스트 |
| A2-6 | 방 충돌·이동·상호작용 후보는 Core 순수 함수(`RoomMotion`, `Interaction`), Physics·Collider·CreatePrimitive 금지 | dotnet으로 F-002 수치 검증, Physics API 없이 동작(패키지 변경 없음). 정정(023): 물리 모듈은 의존으로 해석되어 있지만 금지는 유지(§7) |
| A2-7 | `FoldTable`은 `IFoldTableHost`로만 명령을 낸다 | Unity 접기 테이블(012)을 Core 규칙(010/011)과 병렬 개발 |
| A2-8 | 겹 수 고르기: 휠 위로(`mouseScrollDelta.y > 0`) 또는 `]` = +1(전체 → 위 1 → … → 위 M−1 → 전체), 휠 아래·`[` = −1. M ≤ 1이면 항상 전체 | F-005 "휠(또는 [ / ])" 방향 미정 → 결정 |
| A2-9 | 튜토리얼 단계 점수의 "반대쪽 접기 허용"(시험판 `EitherSide`)은 종이비행기 1단계(가운데 세로 자국)와 6단계(반 접기)에만 둔다 | 두 단계는 좌우 어느 쪽을 접어도 같은 선 |
| A2-10 | `SkipGuide` 거부 순서: RunEnded → WrongMode(앉음 아님) → NoGuide(종이 없음 포함) | R-008/R-019 미정 부분 |
| A2-11 | 덮개(정산·일시정지·새로 시작 확인·결과)가 열려 있으면 `ScreenFlow`는 게임 명령을 Core에 보내지 않고 `WrongMode`로 거부한다 | 정산 화면 뒤에서 걷거나 접는 일 방지 |
| A2-12 | 책 도해는 Runtime에서 `Texture2D`로 코드 래스터화(쪽·보유 상태별 캐시), 내용 데이터는 Core `BookPages` | IMGUI에서 다각형을 그릴 수단이 텍스처뿐, 도해 내용은 dotnet 검증 |
| A2-13 | v1 Core·화면·테스트는 ORIGAMI-014(v2 화면 통합)에서 한꺼번에 지운다. `KoreanFont`, `Bootstrap`, `StudioBuild`, asmdef, `GameInfo`는 유지 | v1 화면이 v1 Core에 의존 — 대체하는 작업에서만 삭제 |
| A2-14 | 카메라 근평면 걷기 0.1 / 앉음 0.01 | 0.35mm 겹 간격의 z-fighting 방지 |
| A2-15 | 외부 3D 에셋은 FBX(애니메이션 포함)·OBJ(정적) + PNG/JPG만. glTF/GLB(glTFast 패키지 필요)·.blend(Blender 필요)는 쓰지 않는다. 내장 렌더 파이프라인 유지 | Unity 기본 가져오기만으로 CI에서 검증 가능, 패키지 추가 없음 (§14.1) |
| A2-16 | `.meta`는 GUID만 가진 최소 메타(gen_meta.py), 가져오기 설정은 `Editor/ArtImportRules.cs`(`AssetPostprocessor`)가 매 가져오기마다 강제 | 에디터 없이 설정을 코드 리뷰로 관리, Unity 버전별 메타 형식에 의존하지 않음 (§14.3·14.4) |
| A2-17 | 애니메이션은 Legacy(`Animation` 컴포넌트). 재생은 `AnimationState.speed = 0` + `time`을 `dt`로 진행 + `Animation.Sample()` | AnimatorController 에셋 불필요, A2-5(프레임 시간과 무관한 결정적 진행) 유지. Playables는 그래프 생명주기 코드가 더 많아 기각 (§14.6) |
| A2-18 | 머티리얼은 모델 안에 묻어 두고(추출 금지) "Standard"·metallic 0·smoothness 0.15(고정)로 통일. 런타임은 모델 셰이더를 `Shader.Find`하지 않는다 | 추출된 .mat은 CI에서 새 GUID로 생겨 커밋되지 않음. 한 가지 무광 스타일 (§14.4·14.5) |
| A2-19 | 로드 경로 = `Art/<Set>/Resources/<Set>/<Name>.<ext>` → `Resources.Load("<Set>/<Name>")`. 크기는 런타임이 렌더러 경계로 Core 상자에 맞춘다 | 세트 단위로 출처·크기·삭제 관리, 키 충돌 없음. 원본 배율이 키트마다 달라도 게임 규칙 수치(Core) 불변 (§14.2·14.7) |
| A2-20 | 코드로 만드는 표면은 빌드 시 생성한 Standard 템플릿 재질(`Plain`·`Normal`·`MetalGloss`·`Fade`·`Paper`, Resources)을 복제한다. 생성은 `StudioBuild.Build`와 Editor 테스트 어셈블리의 어셈블리 수준 `[PrebuildSetup]` | shader_feature 변형이 빌드에서 빠지는 문제(critique A1)를 ProjectSettings 없이 해결, 테스트·플레이어가 같은 에셋을 봄 (§14.5) |
| A2-21 | 가져오기 재질 규칙은 재질마다: 이름 → 종류 → 매끄러움/금속, 유리 = Fade, 이름 기반 맵 연결 + 키워드 동기화. 옛 세트(`_PipelineSample`·`Workshop`·`Characters`)는 017 규칙 고정 | Poly Haven 다중 재질·깨진 텍스처 경로(plan R9), 기존 테스트 유지 (§14.4) |
| A2-22 | 텍스처 크기 등급을 세트 폴더로 정함(Surfaces 1024 · Paper 512 · Props 512 · PropsSmall 256 · 그 밖 1024), 텍셀 밀도 128~256 px/m, JPG만(EXR 금지) | 스캔 소품과 코드 상자의 해상도 차이 = 스타일 불일치(critique C1), 크기 예산 (§14.2·14.8) |
| A2-23 | 1인칭: 눈 1.55, FOV 60(걷기)/50(앉음), 피치 ±80, 0.6초 smoothstep 전환, 시선 기준 이동은 Runtime 변환 + Core `RoomMotion.Step` 그대로 | 설계 F-002/F-003, Core 변경 0 (C-193) |
| A2-24 | 커서 잠금 = 순수 함수 `CursorPolicy.Locked(mode, overlay)`(걷기 ∧ 덮개 없음), 포커스 잃음은 `InputFrame.Unfocused`로 덮어씀 | 표 하나로 30칸 테스트, 헤드리스에서 포커스 흉내 (C-193) |
| A2-25 | 대상 점·책 클릭은 Core 상자(`RoomLayout.Furniture`)·소품 경계로 `Bounds.IntersectRay`. Physics API 금지 유지(모듈은 해석되어 있음) | critique A10, 결정적·테스트 가능 (§7) |
| A2-26 | 예산: 작업 트리 아트+오디오 ≤ 50 MB, 이번 계획이 기록에 더하는 양 ≤ 30 MB, 에셋(모델+맵)·파일 ≤ 3 MB, 효과음 ≤ 3 MB. 재측정 2.2 MB, 재추정 13~14 MB | critique D3/D4, 실측 (§14.8) |
| A2-27 | 효과음은 Core 상태 변화(스냅샷·`LastSheetChange`·`PendingSettlement`·애니메이션 끝 — 구현 031은 `FoldTable.IsAnimating`으로 판단, C-197)를 관찰해 요청하고 모든 요청을 기록한다. 검증 = 기록 + AudioSource 설정 | Core 변경 없이 "수락된 명령에만 소리"(R-019), 오디오 장치 없는 CI (C-197) |
| A2-28 | 책상 소품과 종이가 겹치면 바깥으로 밀기 → 끝까지 가도 겹치면 숨김(반투명 아님), 종이 잡기가 책 클릭보다 우선 | DECISIONS 2026-11-29, 결정적·Fade 변형 불필요 (C-195) |
| A2-29 | `ShotTour`의 Systems → Gameplay 참조, 자체 코루틴, `unscaledDeltaTime`은 디버그 도구 예외로 기록하고 옮기지 않는다. 포즈는 `ShotPoses` 표만 고친다(직렬) | 리뷰 ORIGAMI-022 W-3, critique E3 (§2, C-198) |
| A2-30 | (ORIGAMI-028 구현, 033 기록) 그림자 빛 2개는 책상(스포트 + 램프 불빛 점광), 벽난로는 그림자 없음, 달빛 Light 없음(하늘·달·빛줄기 카드) — 실시간 빛 6개 유지 | 승인된 책상 화면 보존, 점광 그림자 비용, 이 RP에서 약한 방향광은 환경광 수준 (§7, DECISIONS 2026-11-29) |
| A2-31 | (ORIGAMI-033) 반복 소리 `Audio/Resources/Audio/amb_*`는 별도 postprocessor `AudioImportRules`가 DecompressOnLoad로 가져온다. 일회성 소리는 Unity 기본 | `AudioClip.GetData`가 Unity 안 이음새 시험에 필요(QA ORIGAMI-030 O-1). 별도 클래스라 `ArtImportRules.Version`을 올리지 않아 모델·텍스처는 다시 가져오지 않음 (§14.10) |

## 13. 구현 작업 분해 (제안, Orchestrator 확정)

경로는 `Games/Origami/Unity/Assets/Game/` 기준. 모든 작업의 `.meta`는 해당 폴더 범위에 포함. 공통 금지: `Scripts/Bootstrap.cs`, asmdef, `Editor/`, `Unity/Packages/`, `Unity/ProjectSettings/`, `Docs/`, 다른 작업의 폴더.

| ID (제안) | 제목 | 담당 | file_scope | 의존 | FEATURE_SPECS AC | verify |
|---|---|---|---|---|---|---|
| ORIGAMI-009 | v2 Core 접기 엔진·자석·판정·카탈로그 | developer | `Core/Geometry/`, `Core/Folding/`, `Core/Recognition/`, `Core/Catalog/`, `Tests/EditMode/Core/Folding/`, `Tests/EditMode/Core/Recognition/`, `Tests/EditMode/Core/Catalog/` | ORIGAMI-008 | F-005 AC-01~06·AC-10~16(엔진 수준: `FoldSession`/`FoldPlanner`/`DropSnap`), F-005 AC-18의 Core 부분(`FoldGesture` 겹 수·"겹: 위 2 / 6" 값), F-009 AC-01~06, F-007 AC-01(`BookLayout`), CONTENT §1 표·§2 순서(선 끝점 ±1e-4, 자석 종류)·§4 작품끼리 표·§5 인기 표 | core-tests, review |
| ORIGAMI-010 | v2 Core 공방 규칙·경제·튜토리얼 | developer | `Core/Economy/`, `Core/Tutorial/`, `Core/Game/`, `Tests/EditMode/Core/Economy/`, `Tests/EditMode/Core/Tutorial/`, `Tests/EditMode/Core/Game/` | ORIGAMI-009 | F-001 AC-01~09, F-003 AC-01~04, F-004 AC-01~06, F-005 AC-01~05·07~10(명령 수준), F-006 AC-01~08, F-007 AC-04~05, F-008 AC-01~02·04~05, F-010 AC-01~05, F-011 AC-01~06, F-012 AC-01~08 | core-tests, review |
| ORIGAMI-011 | v2 Core 책 도해·문구·화면 흐름 | developer | `Core/Book/`, `Core/Texts/`, `Core/Screens/`, `Tests/EditMode/Core/Book/`, `Tests/EditMode/Core/Texts/`, `Tests/EditMode/Core/Screens/` | ORIGAMI-010 | F-007 AC-02~03, F-008 AC-03, F-013 AC-01~02, F-003 키 표(모드×키, Core), F-010 결과 문구(R-012), F-011 AC-07·F-012 AC-09의 문구 데이터, F-006 안내 문구·F-013 1회성 안내 상태 | core-tests, review |
| ORIGAMI-012 | v2 Unity 접기 테이블 (종이 메시·끌기·겹 고르기·자석·애니메이션) | developer | `Scripts/Systems/`, `Scripts/Folding/`, `Tests/PlayMode/FoldTable/` | ORIGAMI-009 (010·011과 병렬 가능) | F-005 AC-17·AC-18, F-006 AC-09(가이드 표시: host가 가이드를 줄 때만), F-005 AC-19는 사용자 플레이테스트 기록 | unity-compile, unity-editmode, unity-playmode, review |
| ORIGAMI-013 | v2 Unity 책 화면 (두 쪽 펼침·도해 텍스처·목차·사기) | developer | `Scripts/Book/`, `Tests/PlayMode/Book/` | ORIGAMI-011 (012와 병렬 가능) | F-007 AC-06의 책 그리기 부분, F-008 사기 버튼 연결(콜백), F-007 AC-07은 사용자 플레이테스트 기록 | unity-compile, unity-editmode, unity-playmode, review |
| ORIGAMI-014 | v2 Unity 공방 통합 (방·캐릭터·카메라·HUD·덮개·판매대) + v1 삭제 | developer | `Core/Room/`, `Tests/EditMode/Core/Room/`, `Core/GameInfo.cs`, `Scripts/Gameplay/`, `Scripts/UI/`(`KoreanFont.cs`는 수정 금지), `Tests/PlayMode/Workshop/`; **삭제 전용**: `Core/Content/`, `Core/Rules/`, `Core/Run/`, `Core/Flow/`, `Tests/EditMode/Core/Contracts/`, `Tests/EditMode/Core/Flow/`, `Tests/EditMode/Core/Rules/`, `Tests/EditMode/Core/Run/`, `Tests/PlayMode/Flow/`, §10의 v1 Qa 파일 6개 | ORIGAMI-011, ORIGAMI-012, ORIGAMI-013 | F-002 AC-01~06(수치는 Core `RoomMotion` dotnet + PlayMode 연결), F-003 AC-05~07, F-007 AC-06, F-010 AC-06, F-011 AC-07, F-012 AC-09, F-013 AC-03(옛 번호 — 수정 3차 뒤에는 F-013 AC-04 "걷기 안내는 첫 `Sit` 전까지"; 지금의 F-013 AC-03 "걷기 화면 = 동전 + 돈"은 027·029), 전체 연결 스모크(1일 플레이: 앉기 → 튜토리얼 6단계 → 완성 → 잠 → 정산) | core-tests, unity-compile, unity-editmode, unity-playmode, unity-build, review |

순서와 병렬:

```
008 ─▶ 009 ─┬─▶ 010 ─▶ 011 ─┬─▶ 013 ─┐
            └─▶ 012 ────────┼────────┼─▶ 014
                            └────────┘
```

- 009가 끝나면 010과 012를 병렬(worktree)로, 011이 끝나면 013을 012와 병렬로 돌릴 수 있다(file_scope가 겹치지 않고 012는 Core 규칙을 참조하지 않음 — A2-7).
- 각 작업은 자기 폴더에만 쓴다. 다른 작업의 public 표면이 바뀌어야 하면 구현하지 말고 Orchestrator에 계약 변경을 요청한다(architect가 INTERFACE_CONTRACTS 갱신).
- 테스트 작성 주의(리뷰 W-6, QA O-1): 강아지 턱 없이(0.849/0.848) 결과는 어떤 테스트도 단언하지 않는다. F-006 AC-04의 `Unfold`는 먼저 `Fold` 1회를 한 뒤 검사한다(빈 기록의 `Unfold`는 R-007대로 거부).
- 콘텐츠 문구 다듬기(책 설명·엔딩 문구)가 필요하면 나중에 content-designer 작업으로 `Core/Catalog/` 문자열만 배정한다(이번 분해에는 넣지 않음).

### 13.1 밤 공방 작업 지도 (ORIGAMI-023 제안, 순서는 DECISIONS 2026-11-29, Orchestrator 확정)

경로는 `Unity/Assets/Game/` 기준. 모든 작업 공통: Core 변경 0(`git diff --stat Core/` 비어 있음), 새 파일·폴더는 `.meta`, 패키지·ProjectSettings 변경 없음.

**작업 번호 대응 (ORIGAMI-033, DECISIONS 2026-11-29 "다음 단계 진행" 행)**: 아래 표와 §12·§14의 옛 기록, 코드 주석은 계획 때의 이름을 쓴다. 실제 작업 ID는 다음과 같다.

| 계획 이름 | 실제 작업 | 상태 (2026-11-29) |
|---|---|---|
| 024a 책상 구석 에셋 | ORIGAMI-024 | 완료 |
| 026a 책상 구석 시험 장면 | ORIGAMI-025 | 완료(사용자 승인) |
| 025 1인칭 | ORIGAMI-027 | 완료 |
| 024b 나머지 에셋 | ORIGAMI-026 | 완료 |
| 026b 방 전체 | ORIGAMI-028 | 완료 |
| 027 월드 UI·HUD·스킨 | ORIGAMI-029 | 완료 |
| 029 효과음 파일 | ORIGAMI-030 | 완료 |
| 030 효과음 연결 | ORIGAMI-031 | 완료 |
| 028 Kenney·Crafter 삭제 | ORIGAMI-032 (키·테스트는 028에서 이미 뺌, 파일 삭제만) | 대기 |
| (문서 동기화 + 소리 가져오기 규칙) | ORIGAMI-033 | 완료 |
| (IMGUI 화면 크기 맞춤·가격표 색) | ORIGAMI-034 | 완료 |
| (기술 문서 최종 동기화) | ORIGAMI-036 | 이 문서 |


| 작업 (제안) | 담당 | 계약 | 범위 힌트 | 핵심 검증 |
|---|---|---|---|---|
| 024a 책상 구석 에셋 | content-designer | C-196, §14.2·14.8 | `Art/`(Surfaces·Paper·Props 일부, CREDITS·ASSETS) | 에셋당 ≤ 3 MB 실측, 크기 등급, `check_meta` |
| 026a 책상 구석 시험 장면 | developer | C-190 템플릿·월드 UV·`Quad`, §7 조명·볼륨 | `Scripts/Systems/`(Materials·MeshFactory·NightLights·PostVolume·ShotTour 임시 볼륨 제거·ShotPoses), `Scripts/Gameplay/WorkshopView.cs`, `Scripts/Folding/FoldTable.cs`(종이 템플릿만), `Tests/PlayMode/Workshop/`, `Tests/EditMode/Render/`(템플릿 이름 일치 테스트) | 플레이어 스크린숏(노멀맵 요철·종이 밝기), 템플릿 로드 PlayMode 테스트 → **사용자 확인** |
| 025 1인칭 | developer | C-193, C-194(가운데 점·걷기 안내 둘째 줄), C-198(훅 이전) | `Scripts/Gameplay/`(CharacterView·CharacterClips 삭제 포함), `Scripts/UI/OrigamiGui.cs`·`WorkshopTexts.cs`, `Scripts/Systems/ShotPoses.cs`(행만), `Tests/PlayMode/Workshop/` | CursorPolicy 30칸, F-002 AC-01~09, F-003 AC-05~07 |
| 024b 나머지 에셋 | content-designer | C-196 | `Art/` | 025와 병렬(범위 겹침 없음) |
| 026b 방 전체 | developer | §7, C-190, C-193 강조 모양 | `Scripts/Gameplay/WorkshopView.cs`, `Scripts/Systems/`, `Tests/PlayMode/Workshop/`, `Tests/PlayMode/AssetPipeline/`(Kenney·Crafter 키를 지우기 전 재대상, critique E1) | Kenney 키 0개 로드, 빛 6·그림자 2, 엄격한 스크린숏 기준 |
| 027 월드 UI·HUD·스킨 | developer | C-195, C-194, C-191(`PaperToWorld`·종이 경계·`ScreenPosition`) | 새 `Scripts/World/`, `Scripts/Folding/FoldTable.cs`·`PointerFrame.cs`(추가만), `Scripts/UI/`, `Scripts/Book/BookPanel.cs`(스킨만), `Scripts/Gameplay/OrigamiApp.cs`·`InputReader.cs`(연결만), `Scripts/Systems/ShotPoses.cs`(`calendar` 행), `Tests/PlayMode/World/` | F-007 AC-06, F-010 AC-06, F-011 AC-07, F-013 AC-03, 겹침 3단계 |
| 029 효과음 파일 | content-designer | §14.10 | `Audio/` | 합계 ≤ 3 MB, CREDITS, 모노 3D |
| 030 효과음 연결 | developer | C-197, C-191(애니메이션 끝) | 새 `Scripts/Audio/`, `Scripts/Folding/FoldTable.cs`(추가만), `Scripts/Gameplay/OrigamiApp.cs`(연결만), `Tests/PlayMode/Audio/` | F-014 AC-01~04 (요청 기록) |
| 028 Kenney·Crafter 삭제 | content-designer | §14.2 | `Art/`(삭제 전용) | 스크린숏 027과 같음, `check_meta` |

- 직렬: 025·026b·027·030(실제 027·028·029·031)은 모두 `OrigamiApp`/`WorkshopView`/`FoldTable`을 건드리므로 한 번에 하나. 병렬 가능: 024a∥(없음), 024b∥025, 027∥029(실제 026∥027, 029∥030).
- `ShotPoses`는 한 번에 한 작업만 고친다(C-198).
- 위 표는 계획 기록이다. 실제로 029는 `PointerFrame.ScreenPosition`을, 031은 `FoldTable`의 애니메이션 끝 일련번호를 만들지 않았고 `PointerFrame.cs`·`FoldTable.cs`의 그 추가도 없다(C-191 "만들지 않은 멤버 대신", ORIGAMI-036).

## 14. 외부 3D 에셋 파이프라인 (ORIGAMI-017, 밤 공방 개정 ORIGAMI-023)

목표: 아무도 Unity 에디터를 열지 않는 상태에서 CC0 모델·텍스처·효과음을 저장소에 넣고, CI(GameCI, Unity 6000.3.29f1)의 가져오기 결과가
항상 같게 한다. 규칙은 `CODING_CONVENTION.md` "아트 에셋"에 요약한다. 결정 A2-15~A2-19, A2-20~A2-29(§12). 가져온 결과의 약속은 C-196.
근거: `Docs/research/2026-11-29-artdir-plan.md` D4/D5/D7과 `-critique.md`(Corrected decision list 우선: A1, A9, C1, D2~D4).

### 14.1 형식

| 종류 | 허용 형식 | 비고 |
|---|---|---|
| 모델(정적) | `.fbx`(바이너리·ASCII), `.obj`(+`.mtl`) | Poly Haven은 FBX, OpenGameArt 일부는 OBJ |
| 모델(애니메이션) | `.fbx` 한 파일에 메시+뼈대+클립(take) | 1인칭 전환 뒤 게임에는 없음. 파이프라인 회귀 검사(`Characters/Crafter`)만 028까지 |
| 텍스처 | 색·노멀 맵은 **`.jpg`**(q85 안팎), 알파가 필요한 맵(`_MetalGloss`, 잘라내기 잎)은 `.png` | **EXR·HDR 금지**(critique D2: Poly Haven FBX의 `include` 맵은 EXR — 쓰지 말고 최상위 `files[map]["1k"]["jpg"]`를 받는다). 4K/2K 원본 커밋 금지 |
| 효과음 | `.ogg`(Vorbis), 반복 소리는 10초 이상 이음매 없이, 3D 소리는 모노 | §14.10 |
| 금지 | `.glb/.gltf`(glTFast 패키지 필요), `.blend`(CI에 Blender 없음), `.max/.ma/.mb`, `.exr/.hdr` | 원본이 glTF뿐이면 다른 에셋을 고른다 |

렌더 파이프라인은 내장(Built-in) + PPv2(§7). 이번 판에서 새 패키지·ProjectSettings 변경 없음.

### 14.2 폴더와 Resources 키

```
Assets/Game/Art/<Set>/                       세트 = 같은 규칙을 받는 묶음(크기 등급, §14.4). content-designer 소유
  Resources/<Set>/<Name>.fbx|.jpg|.png       런타임이 읽는 파일 + 그 모델의 맵(같은 폴더). 빌드에 전부 들어감
Assets/Game/Audio/Resources/Audio/<id>[_<n>].ogg   효과음 (§14.10)
Assets/Game/Scenes/Generated/Resources/MatTemplates/<Name>.mat   빌드·테스트 전에 생성(커밋 안 함, §14.5)
```

| 세트 (`Art/` 바로 아래) | 내용 | 텍스처 크기 등급 |
|---|---|---|
| `Surfaces` (또는 `Surfaces*`) | 벽돌·회벽·바닥 널·들보·러그 같은 반복 질감 | Surface: 최대 1024, **커밋은 512 권장**(2m 반복 = 256 px/m) |
| `Paper` | 주인공 종이 섬유 질감(`Paper003`) | Hero: 512 |
| `Props` (또는 `Props*`) | 30cm 이상 소품·가구 모델 + 맵 | Prop: 512 |
| `PropsSmall` (또는 `PropsSmall*`) | 30cm 미만 소품(돋보기·가위·등잔) | SmallProp: 256 |
| `_PipelineSample`, `Workshop`, `Characters` | 옛 세트(Kenney·Quaternius, 파이프라인 샘플). **옛 재질 규칙 유지**. Kenney·Crafter 키는 ORIGAMI-028에서 `ArtKeys`·테스트에서 빠졌고(`ArtKeys.RemovedSetPrefixes`로 시험), 파일은 ORIGAMI-032가 지운다 | Default: 1024 |

- 런타임 로드 키 = `"<Set>/<Name>"`(확장자 없음). 세트 이름을 키 앞에 붙이므로 Resources 폴더가 여러 개여도 키가 겹치지 않는다. `<Set>`·`<Name>`은 PascalCase ASCII(공백·`|` 없음). 맵 파일 이름은 §14.4의 연결 규칙.
- 키 문자열은 Runtime 한 곳(`Scripts/Systems/ArtKeys.cs`)에 상수로 둔다. 다른 코드에 리터럴 키를 쓰지 않는다.
- 샘플: `Art/_PipelineSample/Resources/_PipelineSample/{Chair.fbx, PaperSwatch.png}`(017). `CasualMale.fbx`는 Crafter와 같은 파일이라 019에서 지웠다. `Tests/PlayMode/AssetPipeline/`가 회귀 검사(`_PipelineSample/Chair`·`PaperSwatch` + 밤 세트 모델 `Props/Desk`, 모든 `ArtKeys` 키 로드).
  ORIGAMI-028이 Crafter 애니메이션 시험 4개(스키닝·Legacy 클립·클립 이름·뼈 샘플)를 지웠다 — 027 이후 게임에 애니메이션 모델이 없다(critique E1 정리, 리뷰 028). Legacy 클립 규칙은 Editor 규칙 표 시험(`ShortClipName`)만 남는다.

### 14.3 .meta

- `gen_meta.py`는 모델(`.fbx .obj .dae .3ds .dxf`)·텍스처(`.png .jpg .jpeg .tga .psd .tif .tiff .bmp .gif .exr .hdr`)·오디오(`.wav .ogg .mp3 .aif .aiff`)·글꼴(`.ttf .otf`)에
  **GUID만 있는 최소 메타**(`fileFormatVersion: 2` + `guid:`)를 쓴다. Unity는 확장자로 가져오기 도구를 고르고 기본값을 채운다.
- CI의 Unity가 메타를 기본값으로 다시 쓰는 것은 정상이다(작업 공간 안에서만, GUID 유지, 커밋되지 않음). 설정의 정본은 메타가 아니라 `ArtImportRules`다.
- 기존 메타는 절대 고치지 않는다. 같은 에셋을 다시 넣을 때도 기존 `.meta`를 그대로 둔다(GUID 유지). 생성 폴더(`Scenes/Generated/`)는 git이 무시하므로 메타도 커밋하지 않는다.

### 14.4 가져오기 설정 — `Editor/ArtImportRules.cs` (`AssetPostprocessor`, `Assets/Game/` 아래 전부, Version 3)

오디오 가져오기 규칙은 별도 클래스 `Editor/AudioImportRules.cs`(§14.10). 아래 표는 모델·재질·텍스처만.

| 대상 | 설정 | 이유 |
|---|---|---|
| 모델 | `useFileScale = true`, `globalScale = 1` | 파일 단위 → 미터. 최종 크기는 런타임 맞춤(§14.7) |
| 모델 | 카메라·조명·가시성 가져오지 않음, `addCollider = false`, `isReadable = false`, 메시 압축 끔 | 물리 API 안 씀(§7), 메모리 |
| 모델 | `materialImportMode = ImportViaMaterialDescription`, `materialLocation = InPrefab` | 머티리얼을 모델의 하위 에셋으로 묻음(추출하면 CI에서 새 GUID `.mat`이 생기고 커밋되지 않음) |
| 모델 | `animationType = Legacy`, `importAnimation = true`; 클립 이름의 `"…|"` 접두사 제거(겹치면 원래 이름, `clipAnimations`를 정한 모델은 그대로) | AnimatorController 불필요 |
| 머티리얼 — **재질마다** | 다중 재질 FBX의 각 재질에 따로: 셰이더 "Standard"(색·맵 유지). 재질 이름을 단어로 나눠(밑줄·숫자·camelCase) **종류**를 정한다: 유리(`glass`, `lens`) > 금속(`brass`, `metal`, `iron`, `steel`, `gold`, `copper`, `bronze`, `chrome`) > 천(`fabric`, `cloth`, `carpet`, `rug`, `cushion`, `linen`, `felt`, `wool`, `leather`, `blanket`, `pillow`, `curtain`) > 종이(`paper`, `card`, `notepad`, `postcard`, `page`) > 돌(`stone`, `brick`, `plaster`, `concrete`, `rock`, `marble`, `clay`, `soot`) > 나무(`wood`, `oak`, `pine`, `walnut`, `plank`, `timber`, `birch`, `maple`) > 기본. 단어가 그 낱말로 **시작하면** 맞음(`wooden` → 나무, `environment` ≠ `iron`) | Poly Haven은 거칠기 맵을 주지만 Standard는 매끄러움을 알파에 원함(plan D4) — 종류별 고정값 |
| 머티리얼 — 종류별 값 | 나무 0.2/0 · 돌 0.05/0 · 천 0.05/0 · 종이 0.1/0 · 금속 0.55/**0.8** · 유리 0.9/0 · 기본 0.15/0 (`_Glossiness`=`_GlossMapScale` / `_Metallic`, CONTENT §6.5). 유리는 **Standard Fade**(`_Mode` 2, SrcAlpha/OneMinusSrcAlpha, ZWrite 0, `_ALPHABLEND_ON`, 큐 3000, `RenderType=Transparent`; 원본 알파가 1이면 0.3) — `Fade` 템플릿과 같은 함수(`TemplateMaterials.ApplyFade`). 새 세트의 발광은 끔(`_EMISSION` off, 검정, `EmissiveIsBlack`) | critique A9, 발광은 카드(§7) |
| 머티리얼 — 맵 연결 | 모델 폴더에서 `<재질 이름>_<접미사>.<png/jpg/jpeg/tga>`(대소문자 무시, 이름의 [A-Za-z0-9_-] 밖 글자는 '_'), 없으면(유리 제외) `<모델 파일 이름>_<접미사>`를 찾는다: 색 `_Albedo`/`_BaseColor`/`_Diffuse`/`_diff`/`_Color` → `_MainTex`, 노멀 `_NormalGL`/`_nor_gl`/`_Normal`/`_nrm` → `_BumpMap`, `_MetalGloss` → `_MetallicGlossMap`. 찾은 파일은 가져오기 의존(`context.DependsOnArtifact`). **키워드는 맵 유무대로**: `_BumpMap` 있음 ⇔ `EnableKeyword("_NORMALMAP")`, `_MetallicGlossMap` 있음 ⇔ `_METALLICGLOSSMAP` (`_BumpMap`만 넣으면 아무 일도 없다, critique A1) | Poly Haven FBX의 텍스처 경로가 깨져 있음(plan R9) |
| 머티리얼 — 옛 세트 | `_PipelineSample`·`Workshop`·`Characters`: 종류 = 기본(금속 0, 매끄러움 0.15), Fade·발광 변경 없음, 키워드는 맵 유무대로 | 017 동작 고정(AssetPipeline 테스트). `Workshop`·`Characters` 파일은 ORIGAMI-032에서 사라짐(`_PipelineSample`은 남음) |
| 머티리얼 — 실행 시점 | `OnPreprocessMaterialDescription`(`GetPostprocessOrder() = 100`, Unity 내장 설명 전처리기 뒤)과 `OnPostprocessModel`(묻힌 머티리얼)에서 같은 규칙을 두 번(멱등). `OnPostprocessMaterial`은 ImportViaMaterialDescription에 효과가 없어 쓰지 않는다(017 리뷰 F-1) | |
| 텍스처 | 항상 Default 형식(노멀 접미사면 NormalMap), `textureShape = Texture2D`, `spriteImportMode = None`, sRGB(노멀·`_MetalGloss`는 선형), 밉맵, **`maxTextureSize` = 크기 등급**(§14.2: 1024 / 512 / 512 / 256 / 옛 세트 1024), 압축, Bilinear(점 필터 아님 — TAA 없이 움직이면 반짝임), Repeat, `anisoLevel = 2`. `_nor_dx`·`_Rough`·`_Roughness`·`_arm`·`_AO`·`_disp`·`_Height`·`_spec`·`_Metallic`은 인식만 하고 연결하지 않는다(커밋하지 않는 것이 원칙) | 텍셀 밀도·빌드 크기(§14.8) |

- 규칙을 바꾸면 `ArtImportRules.Version`을 올린다(Unity가 해당 에셋을 다시 가져옴). 맵을 모델보다 **나중 커밋**에 넣으면 CI 캐시의 모델이 다시 가져와지지 않을 수 있다 — 모델과 맵은 같은 커밋에 넣는다.
- 가져오기 설정을 메타에 손으로 쓰지 않는다. 특정 에셋만 다른 설정이 필요하면 `ArtImportRules`에 규칙을 추가하는 architect 작업으로 한다.
- 검증: `Tests/EditMode/ArtImport/`(Editor 전용 asmdef `Origami.Tests.EditMode.ArtImport`) — 순수 규칙 표 테스트 + 작은 생성 PNG·두 재질 OBJ를 임시 폴더(`…/_TempArtImport/Art/<Set>/`)에 써서 실제 가져오기 결과를 본다.

### 14.5 셰이더, 템플릿 재질, 빌드

- **Standard 변형**: `_NORMALMAP`·`_METALLICGLOSSMAP`·`_ALPHABLEND_ON`·`_EMISSION`은 `shader_feature`라 **빌드에 들어간 머티리얼이 쓰는 변형만** 플레이어에 남는다. Always Included Shaders에 Standard를 넣지 않는다(모든 변형 컴파일 → CI 시간·크기). ProjectSettings 변경 없음.
- **템플릿 재질(A2-20, critique A1)**: `Editor/TemplateMaterials`가 `Plain`(키워드 없음)·`Normal`(`_NORMALMAP`)·`MetalGloss`(`_NORMALMAP` + `_METALLICGLOSSMAP`)·`Fade`(`_ALPHABLEND_ON`)·`Paper`(`_NORMALMAP`, 매끄러움 0.1)를
  `Assets/Game/Scenes/Generated/Resources/MatTemplates/<Name>.mat`에 만든다. Resources 안이라 빌드에 들어가고 그 변형이 남는다. 코드로 만드는 표면은 `Materials.FromTemplate`로 **복제**만 한다(C-190) — 런타임 `Shader.Find("Standard")` 금지는 그대로.
  - **누가 언제 만드나** — 테스트 실행과 빌드는 서로 다른 Unity 프로세스(GameCI test-runner 컨테이너 / builder 컨테이너)이고 둘 다 `Library`만 캐시하므로 생성물은 매번 새로 만든다:

    | 경로 | 생성 시점 | 근거 |
    |---|---|---|
    | 플레이어 빌드 | `StudioBuild.Build()` → `PrepareGeneratedAssets()`(빌드 씬 저장·`BuildPlayer` 전) | 로그 `[StudioBuild] template materials: 5 …` |
    | EditMode·PlayMode 테스트 실행 | Editor 전용 테스트 어셈블리 `Origami.Tests.EditMode.ArtImport`의 **어셈블리 수준 `[PrebuildSetup]`**(`TemplateMaterialsPrebuild`). Unity Test Framework 1.4.6은 `UnityEditor.TestRunner`를 참조하는 모든 어셈블리의 어셈블리 속성을 모아 **필터와 상관없이** 실행 전에(PlayMode는 플레이 모드 진입 전에) 부른다 | 로그 `[TemplateMaterials] 5 templates …`; PlayMode `Tests/PlayMode/Render`는 같은 설정을 이름(`[PrebuildSetup("Origami.Tests.ArtImport.TemplateMaterialsPrebuild")]`)으로도 단다 |
    | 에디터에서 손으로 | 없음(아무도 에디터를 열지 않음). 생성물이 없으면 `FromTemplate`이 `Lit`으로 대체하고 경고 1번 | |
  - `[InitializeOnLoad]`로 만들지 않는다(도메인 다시 읽기마다 에셋 쓰기·테스트 실행과 경쟁, critique A3와 같은 이유).
  - 테스트 실행이 처음 만든 파일 때문에 UTF가 "Files generated by test without cleanup" **경고**를 한 번 낼 수 있다(오류 아님, 생성물은 git 무시).
  - 새 키워드 조합이 필요하면 템플릿을 추가하는 architect 작업이다(런타임에서 키워드를 켜지 않는다).
- 모델 머티리얼은 그 모델(Resources)이 빌드에 들어가므로 자기 변형을 스스로 가져간다(§14.4의 유리 Fade 포함).
- 색을 바꿀 때는 `MaterialPropertyBlock`(`_Color`)을 쓰고, 새 머티리얼이 꼭 필요하면 `new Material(renderer.sharedMaterial)`(복사, 만든 쪽이 `OnDestroy`에서 파괴).
- 셰이더 변형 자동 제거(Automatic)는 빌드 씬을 기준으로 한다. **`RenderSettings.fog`를 켜지 않는다**(ORIGAMI-022 결과로 확정: 안개 없음 — 계획의 안개 재정의는 기각, critique A4). 실시간 빛·그림자 변형은 남는다.
- PPv2 셰이더는 빌드 씬 카메라의 `PostProcessLayer` 직렬화 참조로 들어간다(`StudioBuild`). 스테레오 변형은 `PostProcessShaderStripping`이 뺀다.

### 14.6 애니메이션 (Legacy)

- 1인칭 전환(ORIGAMI-027)으로 게임은 애니메이션 모델을 쓰지 않는다. 가져오기 규칙은 나중의 손 모델(페이즈 3 후보)을 위해 남긴다. Crafter로 하던 PlayMode 회귀 검사는 ORIGAMI-028에서 지웠다(§14.2) — 애니메이션 모델을 다시 넣는 작업이 그 시험을 새 모델로 다시 만든다.
- 모델 루트의 `Animation` 컴포넌트, 클립 이름은 짧은 이름. **재생은 `OrigamiApp.ProcessFrame` 경로에서 결정적으로**(A2-5): `anim.playAutomatically = false; anim.Stop();`, 재생 상태는 `enabled = true; weight = 1; speed = 0;`, `Tick(dt)`마다 `time += dt` → `anim.Sample()`. 테스트는 `state.time`을 정해 `Sample()` 한 뒤 뼈 Transform을 읽는다.
- Humanoid/Generic + Animator, Playables는 쓰지 않는다.

### 14.7 런타임 로드·크기 맞춤·소유 (`Systems/ModelFit`, ORIGAMI-019 구현 반영)

- `var prefab = Resources.Load<GameObject>(key); var go = Object.Instantiate(prefab, parent);` — 로드한 프리팹·공유 머티리얼·메시는 절대 수정·파괴하지 않는다. 인스턴스는 만든 컴포넌트가 `OnDestroy`에서 `Destroy`.
- 키트마다 원본 배율·원점이 다르다. `ModelFit`이 배율 1로 원점에 놓고 렌더러 경계(`MeshFilter.sharedMesh.bounds` × 변환 행렬)를 합쳐 맞춘다:
  - `FitMode.Box` — **축별 배율**로 Core 상자를 정확히 채움(작업 높이가 중요한 가구: 테이블 윗면 0.75, 판매대 1.0). 한 축 배율이 세 축 평균에서 **±40%**(`ModelFit.MaxAxisDeviation`)를 넘으면 균등(`Inside`)으로 바꾸고 바닥 가운데 맞춤(DECISIONS 2026-11-28).
  - `Inside`(균등, 상자 안 최대) · `Height`(균등, 높이) · `Scale`(키트 배율 그대로) — 소품·문·창문은 균등.
  - 스키닝 메시는 `SkinnedMeshRenderer.sharedMesh.bounds`(바인드 포즈) × 렌더러 변환으로 재고, 캐릭터 키는 `Head_end` 뼈 높이와 교차 확인했다(019 `CharacterView`, ORIGAMI-027에서 삭제 — 다시 캐릭터를 넣으면 같은 방법).
  - 두 번 다시 재어 자식 회전이 있어도 상자를 float 정밀도로 채운다. 결과는 감싼 GameObject(위치 = 상자 바닥 가운데, 회전 = 요, 배율 = 맞춤 배율).
- 모양 그대로의 충돌·상호작용은 계속 Core 상자 수학(A2-6) — 모델은 보이는 것만 바꾼다. 새 소품은 §6.1 새 소품 규칙(Core 장애물 불변).

### 14.8 라이선스·출처·크기·텍셀 밀도·색 보정·저장 방식(일반 git) — ORIGAMI-023 재측정

- **CC0만.** 출처 페이지에서 라이선스를 확인한다(Poly Haven `api.polyhaven.com/info/<id>`의 작성자, polyhaven.com/license; ambientCG docs.ambientcg.com/license; OpenGameArt는 항목마다). CC-BY·CC-BY-SA·"무료"·불명은 쓰지 않는다. `/info` JSON은 스크래치에 증거로 남긴다(리뷰용, 커밋하지 않음).
- `Art/CREDITS.md`(content-designer)에 파일마다 한 줄, 효과음은 `Audio/CREDITS.md`(§14.10).
- **스타일 하나(critique C1)**: 실루엣이 단순한 소품만(고딕 침대 `GothicBed_01`, 백과사전 세트 `book_encyclopedia_set_01` 같은 복잡한 스캔 기각), 삼각형 ≈ 10k 이하 권장.
  - **텍셀 밀도 ≈ 128~256 px/m 하나**: 반복 표면 512 px를 2~4m에, 소품 256~512 px(크기 등급 §14.2가 상한을 강제). 맵은 색 + GL 노멀만(금속 소품 2~3개만 `_MetalGloss`).
  - **공통 색 보정 단계**(커밋 전, 스크래치에서 Pillow 한 스크립트): 조금 어둡게(값 ×0.85 안팎), 채도 −15%, 약한 값 얼룩(진폭 ≤ 3%), 같은 순서로 모든 색 맵(스캔·코드 질감·종이)에. 노멀 맵은 보정하지 않는다. 바꾼 값은 CREDITS "바꾼 점"에.
- **예산 (재측정 2026-11-29, ORIGAMI-023)**:

  | 측정 | 값 | 명령 |
  |---|---|---|
  | 지금 아트 (작업 트리, `.meta`/`.md` 제외) | **2,191,540 B ≈ 2.2 MB** (메타 포함 2,216,741 B) | `git ls-files -z 'Games/Origami/Unity/Assets/Game/Art/*' \| grep -zv '\.meta$\|\.md$' \| xargs -0 du -cb \| tail -1` |
  | 지금 오디오 | 0 B (README만) | 같은 명령, `Audio/*` |
  | 아트의 git 기록(지금까지의 모든 블롭) | 원본 2,218,928 B, 압축 682,322 B (FBX가 잘 압축됨) | `git rev-list --objects --all \| grep ' …/Art/' \| … cat-file --batch-check` |
  | 저장소 전체 객체 | 압축 4,427,401 B (원본 10.8 MB) | 같은 방법, 전체 |
  | 계획 추정(plan D7, 1K 맵) | 새 아트 22~24 MB | plan D5 |
  | **재추정(이번 규칙: 512 px 소품·표면, JPG만)** | 소품 ≈ 16개 × 0.3~0.8 MB ≈ 8 MB + 표면 6세트 × ≈ 0.3 MB ≈ 2 MB + 종이 ≈ 0.2 MB + 효과음 ≤ 3 MB ≈ **13~14 MB**. JPG는 git이 더 압축하지 못하므로 기록에도 거의 같은 양 | critique D4: 512 px 소품은 대부분 0.5 MB 미만 |

  **결정(A2-26)**: 한도를 30 MB에서 늘리지 않아도 되지만, 024·026(계획 이름 024a/024b)이 두 세트를 함께 들고 있는 동안의 여유를 위해 이렇게 정한다 —
  (1) **작업 트리 아트 + 오디오 ≤ 50 MB**(하드 한도), (2) **이번 밤 공방 계획(계획 이름 024~030 = 실제 ORIGAMI-024~032)이 git 기록에 더하는 양 ≤ 30 MB**, (3) **에셋 하나(모델 + 모든 맵, 또는 질감 한 세트) ≤ 3 MB = 파일 하나도 ≤ 3 MB**(DECISIONS 2026-11-28의 파일당 5 MB와 plan의 3 MB를 3 MB로 통일), (4) 텍스처는 크기 등급 상한, (5) 효과음 합계 ≤ 3 MB.
  재추정이 13~14 MB이므로 024의 실측(첫 5개 에셋)이 에셋당 평균 1 MB를 넘으면 026 전에 다시 잰다.
- **기록은 한 번만**: 줄이기·색 보정은 스크래치에서 끝내고 세트마다 **한 번** 커밋한다(다시 인코딩한 커밋은 파일을 기록에 두 번 남김, critique D3). 지운 Kenney·Crafter(≈ 2.2 MB 원본)는 기록에 남는다.
- 확인: 위 표의 명령(아트 합계), 파일별 `du -b`, 에셋별 합(모델 + `<모델>_*`/`<재질>_*` 맵).
- **Git LFS를 쓰지 않는다**(DECISIONS 2026-11-28): 아트·오디오 바이너리는 일반 git 블롭. `.gitattributes`는 `*.png *.jpg *.jpeg *.tga *.psd *.fbx *.obj *.wav *.mp3 *.ogg`를 `binary`로 둔다. CI 체크아웃은 `lfs: false`.
  확인: `git lfs ls-files`가 비어 있고 `git cat-file -p HEAD:<path> | head -c 100`이 LFS 포인터가 아니어야 한다.
- 받는 경로(2026-11 확인): kenney.nl·github.com 직접 접근은 막힘. opengameart.org, ambientcg.com(`/get?file=<Id>_1K-JPG.zip`), Poly Haven(`api.polyhaven.com/files/<id>` → `dl.polyhaven.org`, 일반 User-Agent 필요), cdn.jsdelivr.net은 됨. 받은 파일은 빈 스크래치 폴더에 두고 검사한 뒤 옮긴다.

### 14.9 검증 범위

| 무엇 | 어떻게 |
|---|---|
| gen_meta 최소 메타, 기존 메타 불변 | `python3 -m pytest studio/tests -q`, `check_meta.py` |
| 가져오기 규칙(접미사, 크기 등급, 재질 종류·값, 유리 Fade, 키워드, 이름 연결, 옛 세트) | CI EditMode `Tests/EditMode/ArtImport/` |
| 템플릿 재질(키워드, 생성 멱등, Resources 로드, 복제 키워드 유지) | CI EditMode `Tests/EditMode/ArtImport/TemplateMaterialsTests` + 빌드 로그 `[StudioBuild] template materials` |
| 반복 소리 DecompressOnLoad(`AudioImportRules`, §14.10) | CI PlayMode `Tests/PlayMode/AudioSet` `LoopsAreSeamless`가 Inconclusive가 아니라 Pass(또는 이음새 회귀면 Fail) — 로그에 `loadType CompressedInMemory`가 없어야 함. 규칙 표 단위 시험은 아직 없음(`Tests/EditMode/ArtImport/`에 `IsLoopPath` 시험을 더하는 QA/developer 작업 후보) |
| 모델·텍스처가 Resources에서 로드되고 메시·머티리얼이 있음, Legacy 클립 | CI PlayMode `Tests/PlayMode/AssetPipeline/` |
| 플레이어에 노멀맵 변형이 남음 | 플레이어 스크린숏(025: "노멀맵 벽에 요철이 보임" 육안 + check_shots), 빌드 로그 |
| 보기 좋음·스타일 일관성 | 사용자 스크린숏 확인(025 뒤, 승인됨), 플레이테스트 |

### 14.10 효과음 폴더·형식 (F-014, C-197)

- 파일: `Assets/Game/Audio/Resources/Audio/<id>_<n>.ogg`(일회성, n = 1..변형 수), 반복 소리는 `<id>.ogg`(`amb_room` 12 s, `amb_fire` 24 s — `Audio/CREDITS.md`). id는 CONTENT §6.9 표(`SoundIds`). ORIGAMI-030(content-designer, 계획 이름 029)이 넣었고 `gen_meta.py`로 최소 메타. 연결은 ORIGAMI-031(계획 이름 030).
- 가져오기: **일회성 소리는 Unity 기본**(AudioImporter 기본값). **반복 소리**(`Audio/Resources/Audio/amb_*`)는 `Editor/AudioImportRules.cs`(`OnPreprocessAudio`, Version 1, ORIGAMI-033)가 `defaultSampleSettings.loadType = DecompressOnLoad`만 바꾼다(형식 Vorbis·품질·샘플 레이트는 기본).
  이유: Unity 기본이 긴 클립에 `CompressedInMemory`를 골라 `AudioClip.GetData`가 표본을 주지 않았고, 그래서 PlayMode 이음새 시험(`Tests/PlayMode/AudioSet` `LoopsAreSeamless`)이 어디서나 Inconclusive였다(QA ORIGAMI-030 O-1). 메모리는 두 반복 소리 PCM16 ≈ 3.2 MB(허용). `ArtImportRules`가 아니라 별도 클래스라 모델·텍스처는 다시 가져오지 않는다(A2-31). 규칙을 바꾸면 `AudioImportRules.Version`을 올린다.
  3D 소리(`amb_fire`)는 **모노** 파일(지금 28개 모두 모노 44.1 kHz). 반복 소리는 10초 이상, 이음매 없이.
- 합계 ≤ 3 MB(실측 539,464 B, QA ORIGAMI-030), 파일마다 출처·작성자·CC0는 `Audio/CREDITS.md`(content-designer 소유, ORIGAMI-030, `Art/CREDITS.md`와 같은 형식).
- 음악 없음. 런타임은 `Resources.Load<AudioClip>("Audio/<id>_<n>")`만 쓰고, 없으면 요청 기록만 남긴다(C-197).
