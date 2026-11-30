# Origami 시스템 구조 (v3 「밤손님의 공방」 — v2 위에 고쳐 쌓음)

> **v3 개정: ORIGAMI-042** (기준 명세 `Docs/design/` v3: GAME_RULES R-001~R-026, FEATURE_SPECS F-001~F-016, CONTENT_SPECS §1~§9, 브리프 `Docs/research/2026-11-30-v3-brief.md`, DECISIONS 2026-11-30). v3 모듈 지도·의존·상태 소유·v2 이전·구현 계획(T3~T13)·테스트 이전은 **§15**가 정본이다. §1~§14는 v2(그리고 수정 3차)의 기록이며, §15가 바꾸지 않은 부분(접기 엔진·판정 계산·1인칭·조명·아트·소리 파이프라인)은 v3에서도 그대로 유효하다. §15와 §1~§14가 다르면 §15가 이긴다. 계약 번호: v3 신설·교체 = C-3xx(INTERFACE_CONTRACTS), 데이터 = D-3xx(DATA_STRUCTURE).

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

> v2 표다. **v3 모듈 지도와 의존 정본은 §15.1·§15.2**(T3부터 적용). 아래 표에서 v3가 바꾸는 행(Catalog, Economy, Game, Book, Texts, Screens, Room)은 §15.5 이전 표를 따른다.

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

> v2 그림이다. v3 Core 의존 방향(Run·Endings·Story·Boss 추가)은 **§15.2**.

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
- 판매대 진열: `GameSnapshot.Display[i].Shape`(플레이어가 접은 상태)를 `PaperMeshBuilder`로 칸 i에 그림. 쓰레기통 종이 공 = min(실패 수, 10)개 구. 창밖은 빛을 받지 않는 밤하늘 판(`NightSky` 질감: 위 #070B16 → 지평선 #1C2A4A, 별 40개 고정, 달 원판; 창 뒤 0.6 m, **3.2 × 2.4 m** — CONTENT §6.6의 2.0 × 1.6보다 크게 해 비스듬히 봐도 빈 곳이 안 보임, DECISIONS 2026-11-29) + 저녁 띠 카드(불투명도 = 1 − used/`RuleConstants.DailySheets`, used = clamp(`DailySheets` − `SheetsLeft`, 0, `DailySheets`) = 오늘 쓴 종이 0~6장 → 1.0~0, CONTENT §6.6 — v3 `DailySheets` 6, `WorkshopView` 구현과 같음; ORIGAMI-056 정정, 이전 판 "/5"는 v2 값). 창 유리는 없다(열린 창살 창).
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

## 10. v1 → v2 이전 계획 (완료 — v2 → v3 이전은 §15.5)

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

> v3: 디스크 저장 없음(D18). 장 다시 하기는 메모리 스냅숏(§15.3, A3-4). 아래 방침은 나중(자르기 목록의 자동 저장)에 그대로 쓴다.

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

## 13. 구현 작업 분해 (v2 기록 — v3 구현 계획은 §15.8)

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

## 15. v3 「밤손님의 공방」 구조 (ORIGAMI-042)

경로 줄임: **`G/`** = `Games/Origami/Unity/Assets/Game/`, **`GT/`** = `G/Tests/EditMode/Core/`. 규칙 ID(R-0xx)는 GAME_RULES v3, 기능 ID(F-0xx AC-yy)는 FEATURE_SPECS v3, 수치는 CONTENT_SPECS v3가 정본이다(브리프와 다른 값: B5 책값 200, 보스 종이 9 — DECISIONS 2026-11-30 "v3 대조 판정 1").

### 15.0 요약

- **책이 먼저인 카탈로그**: 책 6권 + 보스 쪽(BOSS)이 작품을 담고(`BookCatalog`), 작품 목록(`ModelCatalog`)은 책 순서를 이어 붙인 결과다(A3-1). 작품 자료는 책마다 한 파일(`Core/Catalog/Books/BookN.cs`)이라 작품 묶음 작업(T7~T9)이 서로 다른 파일만 고친다.
- **새 규칙 모듈 4개**(엔진 없음, 순수): `Run`(장·할당량·밤 정산 함수), `Endings`(엔딩 v3), `Story`(이야기 장면 표), `Boss`(보스 상태·판정 함수). 게임 상태는 여전히 `OrigamiGame` 하나가 가지고, 명령 → 결과 + 불변 스냅샷 원칙(R-001, R-019)은 그대로다.
- **병렬 안전 이전**(A3-2): T3(책·카탈로그)과 T4(진행·경제·엔딩·이야기)는 **새 파일·새 멤버만 더하고** v2 게임 동작을 바꾸지 않는다 → 파일이 겹치지 않고 기존 테스트도 그대로 통과한다. T5가 `OrigamiGame`을 v3로 한 번에 바꾸고 v2 Core 타입을 지우며 **v2 테스트를 한 번에** v3로 옮긴다.
- **장 다시 하기 = 상태 복사**(A3-4): 아침마다 내부 `RunData`를 복제해 둔다(디스크 없음, D18). "되돌린 상태 = 다시 적용한 상태" 시험으로 빠진 필드를 잡는다.
- **Runtime 호환 shim**(A3-3): T5~T6이 바꾼 Core 공개 멤버 중 Runtime(`G/Scripts/`, `G/Tests/PlayMode/`)이 쓰는 것은 `[Obsolete]` 어댑터로 남겨 Unity 컴파일을 지키고, Runtime을 v3로 옮긴 뒤 T11이 지운다. **완료: T11(ORIGAMI-052)이 §15.6의 shim을 모두 지웠다**(`grep -rn Obsolete G/Core` 0, ORIGAMI-056 문서 동기화).
- 새 접기 동작·새 패키지·ProjectSettings 변경 없음(D14). 판정 계산(§9 행 주사)·접기 엔진(C-103~C-107)은 그대로 — 기준 상태가 25개로 늘 뿐이다(`Finish` 1번 ≈ 25 × 8 윤곽, 브리프 §6 "cull 불필요", 성능은 T14 QA가 한 번 잰다).

### 15.1 Core 모듈 지도 (v3, `Origami.Core` 한 어셈블리 유지)

| 모듈 | 폴더 / 네임스페이스 | 책임 (v3) | 의존 (Core 안) | 상태 | 작업 |
|---|---|---|---|---|---|
| Geometry | `Core/Geometry/` · `.Geometry` | `Vec2` | — | 유지 | — |
| Folding | `Core/Folding/` · `.Folding` | 접기 엔진·자석·제스처 (R-007, R-021) | Geometry | 유지 | — |
| Recognition | `Core/Recognition/` · `.Recognition` | 윤곽·일치도·`RecognitionCatalog`·`Recognizer`·`Grade` (R-011~R-013) | Geometry, Folding | 유지(후보 목록은 호출자가 줌) | — |
| **Catalog** | `Core/Catalog/` · `.Catalog` (+ 내부 `Core/Catalog/Books/` · `.Catalog.Books`, public 타입 없음) | 책 정의(`BookIds`, `BookDefinition` — 책마다 쪽 배치), `BookCatalog`(책 6 + BOSS, 인기 책 표, 책 → 작품·후보), `ModelDefinition`(책 ID·기준 순서·책 설명), `ModelCatalog`(책 순서로 이은 작품 25개·기준 상태·판정 카탈로그), `ModelIds` 25개, `BookPageKind`(+ `Note`), `InteractTargets`(+ `Door` 상수) | Folding, Recognition | **바뀜** | T3(추가) → T5(전환) → T6(용) → T7~T9(작품) |
| **Economy** | `Core/Economy/` · `.Economy` | `RuleConstants`(v3 수치 한 곳), `Pricing`(+ 포화), `CompletionCounts`(작품 25), `SalesCounts`(신설), `RunEndReason`(+ QuotaFailed·BossLost·BossWon) | Catalog, Recognition | **바뀜** | T4(추가) → T5 |
| **Run** (신설) | `Core/Run/` · `.Run` | `RunCalendar`(장·할당량 밤·다음 할당량), `QuotaInfo`, `NightRules`(판매대 가격표·밤 정산 순수 함수: 판매 → 할당량 → 다음 날/13일/파산), `SaleItem`·`PricedSale`·`QuotaOutcome`·`NightOutcome` | Economy, Recognition | 신설 | T4 |
| **Endings** (신설) | `Core/Endings/` · `.Endings` | 엔딩 4개 정의·문구·덧붙는 줄, `EndingRules.Evaluate` 순수 함수 (R-018 v3) | Economy, Recognition | 신설 (v2 `Catalog.Ending*`·`Economy.EndingRules` 대체) | T4 → T5(v2 삭제) |
| **Story** (신설) | `Core/Story/` · `.Story` | 이야기 장면 표 S1~S11(발동 조건·종류·문구), 발동 조회 함수 (R-024) | — | 신설 | T4 |
| **Boss** (신설) | `Core/Boss/` · `.Boss` | `BossState`(불변), `BossRules`(요구 목록·시작·종이·완성·버리기·패배 판정, R-025·R-026) | Catalog, Economy, Recognition | 신설 | T6 |
| Tutorial | `Core/Tutorial/` | 종이비행기 가이드 (R-008) | Folding, Catalog | 유지 | — |
| **Game** | `Core/Game/` · `.Game` | `OrigamiGame`: 모든 명령·거부 순서(R-019), 내부 `RunData`(스냅숏 대상)·테이블 종이·진열·보스·종료, 장 스냅숏과 `RestoreChapter`, `RunSetup`(시험 시작 상태), 결과·스냅숏 타입 | 위 모두 | **바뀜** | T5 → T6 |
| **Book** | `Core/Book/` · `.Book` | 책 쪽 내용 `BookPages.Get(책, 쪽, 보유 책)` 순수 함수(목차·접기 기호·표지·단계 도해·완성·봉인·보스 메모) | Geometry, Folding, Catalog | **바뀜** | T3(추가) → T5 → T11(v2 shim 삭제) |
| **Texts** | `Core/Texts/` | 한국어 문구 v3(거부 문구, HUD 데이터, 정산·판매대·결과 줄, 결과 버튼, 상호작용 안내) | Game, Book, Catalog, Economy, Run, Endings, Story, Boss, Folding, Recognition, Tutorial | **바뀜** | T5 → T6 |
| **Screens** | `Core/Screens/` | `ScreenFlow` v3: 덮개(+ 이야기·편지), 키 표(+ 보스·문), 다시 하기 버튼 | Game, Texts, Story, Folding, Geometry | **바뀜** | T5 → T6 → T11(shim 삭제) |
| **Room** | `Core/Room/` | 방 수치(+ 문 지점), 이동, `Interaction.Nearest`(+ 문, 13일 침대 제외) | Geometry, Catalog | **바뀜** | T5 |
| (루트) | `Core/GameInfo.cs` | `Version` "3.0.0" | — | 값만 | T12 |

### 15.2 의존 방향 (v3, 순환 없음 — 화살표 = "참조한다")

```
Geometry ◀─ Folding ◀─ Recognition ◀─ Catalog ◀─ Economy ◀─ Run
                                         ▲          ▲  ▲
                                         │          │  └── Endings (Economy, Recognition)
                                         │          └───── Boss    (Catalog, Economy, Recognition)
Story (의존 없음)                         └── Book (Catalog, Folding, Geometry)
Game ──▶ Catalog, Economy, Run, Endings, Story, Boss, Recognition, Folding, Tutorial
Texts ─▶ Game, Book, Catalog, Economy, Run, Endings, Story, Boss, …      Screens ─▶ Game, Texts, Story
Room  ─▶ Geometry, Catalog(InteractTargets)
```

- **Run·Endings·Story는 Catalog를 참조하지 않는다**(T3∥T4가 같은 파일을 기다리지 않게). 그래서 이 모듈들은 작품·책을 **문자열 ID와 정수**(기본가·책 ID)로만 받는다. 책 ID 문자열이 `BookIds`와 같은지는 T5의 교차 시험이 확인한다(A3-2).
- Boss는 Game을 모른다(판정 결과 `RecognitionResult`와 `SalesCounts`를 인자로 받음). Book은 Game·Run을 모른다(다음 할당량은 Runtime이 스냅숏에서 읽어 표지에 그린다).
- 역방향 `using` 금지는 v2와 같다(리뷰가 `using` 목록으로 검사). Runtime 의존 방향(§2 하반부)은 그대로이고, 새 Runtime 폴더 `Scripts/Boss/`는 Gameplay가 만들어 `Bind`하는 자식(World·Audio와 같은 규칙 — Gameplay를 모름)이다.

### 15.3 상태 소유와 생명주기 (v3)

- `OrigamiGame` 하나가 규칙 상태 전체를 가진다(`ScreenFlow`가 단독 소유 — §4 그대로). 내부는 세 부분이다(이름은 internal, 계약은 C-350):
  1. **`RunData`** (internal sealed, `Clone()`): 장 스냅숏에 들어가는 모든 것 — 일차, 돈, 오늘 남은 종이, 보유 책, 현재 책, 책별 현재 쪽, 첫 종이 무료·튜토리얼 끝, 앉은 적 있음, 완성 수, 판매 수, 실패 수, 총 판매액·종이값·책값·기름값, 낸 할당량 수·합계, 이야기 기록, 등불 기름. (정확한 목록: DATA_STRUCTURE D-320.)
  2. **장면 상태**(스냅숏 밖): 모드, 책 펼침, 테이블 위 종이(`FoldSession`·튜토리얼 종이·가이드), 오늘 진열, 보스 상태(`BossState`, 보스 전 null), 종료 사유·엔딩.
  3. **다시 하기**: 마지막 스냅숏(`RunData` 복제본 하나 + 그 장 번호 1~4 또는 5 = 마지막 밤), 다시 하기 횟수(스냅숏 밖, R-020).
- 스냅숏 시점(R-023): `NewRun` 끝(S1·S2 뒤) → 1장, 4·7·10일 아침(R-016 4단계 끝, 파산 아님, 아침 이야기 뒤) → 2·3·4장, 12일 밤 정산 끝(13일 아침, 기름 사기 전) → 마지막 밤. 새 스냅숏이 이전 것을 대신한다.
- `RestoreChapter` = `RunData ← 스냅숏.Clone()`, 장면 상태 초기화(걷기, 종이·진열·보스 없음, 종료 아님), 다시 하기 +1, 이야기 발동 없음.
- **이야기 덮개는 규칙 상태가 아니다**(A3-5): Core `OrigamiGame`은 이야기 기록과 명령별 발동 목록(`CommandResult.Beats`)만, 덮개 대기열·편지 다시 보기는 `ScreenFlow`(Overlay `Story`·`Letters`)가 가진다. 스냅숏·다시 하기와 무관.
- `RunSetup`(C-360): FEATURE "공통 표기" `Day(d, M, 책)`·`Eve(M, 책, 판매 수)` 시험 시작 상태를 만드는 공개 생성자 `new OrigamiGame(RunSetup)`. 명령이 아니라 시작 상태이며(R-001 영향 없음), 그 상태가 곧 마지막 스냅숏이다. Runtime 게임 경로는 쓰지 않는다(`ShotTour`·PlayMode 시험만 허용).
- Runtime 생명주기는 §4 그대로(`[Origami]` 하나, `Update`는 `OrigamiApp` 하나, `OnGUI`는 `OrigamiGui` 하나). 새 `BossView`(T12)는 `WorkshopView`의 자식, `ProcessFrame` 순서 안에서 `Tick(dt)`.

### 15.4 Runtime 모듈 (v3에서 바뀌는 것)

| 폴더 | v3 책임 | 계약 | 작업 |
|---|---|---|---|
| `Scripts/Book/` | 책등 줄(B1~B6 + 2단계 BOSS), 책마다 쪽 넘기기, 잠긴 책 0쪽(표지·실루엣 4·값·사기·다음 할당량), B3 여백 메모(S4), BOSS 메모 쪽 | C-392 | T10 |
| `Scripts/World/` | 달력 13칸·할당량 동그라미·금액·낸 X, 칠판 = 인기 책 아이콘, 가격표 포화 흐림, 종이 더미 6(보스 11), 책장 책등 6, 책상 책 = 현재 책; (T11) 문 밑 편지·영수증·비늘(S6)·기름병 소품 | C-395 | T10 → T11 |
| `Scripts/UI/` | 이야기 덮개 카드(T10 최소, T11 완성), 편지 목록, 정산 할당량 줄, 결과 화면 + 다시 하기 버튼, 판매대 기름 버튼, 보스 HUD(T12) | C-394 | T10 → T11 → T12 |
| `Scripts/Gameplay/` | 13일 테이블 E = 마지막 밤, 문 E = 편지, 보스 모드 카메라(앉은 시점 고정)·입력, 다시 하기 뒤 시작 위치 | C-393 | T10 → T11 → T12 |
| `Scripts/Boss/` (신설) | 창 실루엣 판, HP 종이 조각 12, 용의 몸(판 작품 메시 묶음, 잘라 낼 수 있음), 새벽빛 | C-399 | T12 |
| `Scripts/Systems/` | `NightLights` 등불 3개 끄기 API, `ShotPoses` 보스 포즈 행 | C-190 보완 | T12 |
| `Scripts/Audio/` | `coin`(책·기름·할당량), 이야기 덮개 `paper_unfold`, 새 `hit`·`lamp_out` | C-397 보완 | T10 → T11 → T12 |

### 15.5 v2 → v3 이전 표 (모든 삭제에는 대체가 있다)

| v2 항목 | 처리 | v3 대체 | 시점 |
|---|---|---|---|
| `Catalog/ModelCatalog` (작품 5종 리터럴, `PopularByDay`/`PopularModelId`) | **바뀜**: 리터럴은 책 파일로, `ModelCatalog`는 `BookCatalog`의 책을 이은 작품 목록(같은 이름의 `Models`/`Find`/`IndexOf`/`ReferenceState`/`StateBeforeStep`/`Recognition` 유지). 인기 작품 표는 **삭제** | `BookCatalog.PopularBookId`, `Catalog/Books/*.cs` | T3 새 파일 → T5 전환·삭제 |
| `Catalog/ModelDefinition.PagePrice`·`InitiallyOwned` | **삭제** (책 단위 구매) | `BookDefinition.Price`·`InitiallyOwned`, `ModelDefinition.BookId` | T5 |
| `Catalog/BookLayout` (정적, 44쪽 한 권) | **교체** → 책마다 `BookDefinition` 쪽 배치. 정적 클래스는 Runtime shim(B1 보기)으로 남겼다가 **T11에서 삭제(완료)** | `BookDefinition.PageCount/CoverPage/KindOf/ModelAt/StepAt/ClampToSpread` | T3 추가 → T5 shim → T11 삭제 |
| `Catalog/EndingIds`·`EndingDefinition`·`EndingCatalog` (E-01~E-05) | **교체** (R-018 v3) | `Endings/EndingIds`·`EndingDefinition`·`EndingCatalog` (BAD-1·BAD-2·TRUE·GOOD) | T4 추가 → T5 삭제 |
| `Economy/EndingRules` (빈손·튤립·명인·재벌·동네) | **교체** | `Endings/EndingRules.Evaluate(사유, 돈, 책 수, 용 등급, 꺼진 등불)` | T4 → T5 삭제 |
| `Economy/RuleConstants` `TotalDays 7`, `DailySheets 5`, `EmptyHandedMoney`·`TulipGardenCount`·`TycoonMoney` | **바뀜**: `WorkDays 12`·`BossDay 13`·… 추가(T4), `DailySheets` 6(T5), v2 엔딩 수치 삭제(T5), `TotalDays`는 shim(= 12)로 남겼다가 **T11에서 삭제(완료)** | `RuleConstants` v3 (C-330) | T4 → T5 → T11(`TotalDays` 삭제) |
| `Economy/Pricing.SalePrice(modelId, grade, day)` (인기 작품) | **교체**: `NightRules`가 판매대 순서·포화·인기 책으로 계산. 옛 오버로드는 Runtime shim(§15.6) — **T11에서 삭제(완료)** | `Pricing.SalePrice(base, grade, popular, k)`, `NightRules.Price/Settle`, `DisplayedPiece.Price` | T4 → T5 shim → T11 삭제 |
| `Economy/RunEndReason.Completed` (7일 완주) | **삭제** (값 1은 비워 둠) | QuotaFailed 3, BossLost 4, BossWon 5 | T4 추가 → T5 삭제 |
| `Economy/CompletionCounts` (5종) | **이식**: 같은 API, 크기 = `ModelCatalog.Models.Count` | + `SalesCounts`(신설) | T5 |
| `Game/OrigamiGame.BuyPage`, `OpenBook()`, 7일 정산, `RejectReason.UnknownModel` | **교체** | `BuyBook(b)`, `OpenBook(b)`, `Sleep` v3, `RestoreChapter`, (T6) `StartBoss`·`BuyLampOil`; `UnknownBook`·`NotAvailable`·`NoRetry` | T5 (shim: `BuyPage`·`OpenBook()` → T11 삭제, 완료) |
| `Game/GameSnapshot.OwnedModelIds`·`BookPage`·`PopularModelId` | `OwnedModelIds`(= 보유 책의 작품, 카탈로그 순서)·`BookPage`(= 현재 책의 쪽)는 **뜻을 이어 유지**. `PopularModelId`는 shim(항상 null) — **T11에서 삭제(완료)** | `OwnedBookIds`, `CurrentBookId`, `PageOf(b)`, `PopularBookId`, … (C-351) | T5 → T11(`PopularModelId` 삭제) |
| `Game/SettlementResult.NextPopularModelId` | **삭제**(Runtime 미사용) | `NextPopularBookId`, `Quota`, `NextDay` | T5 |
| `Book/BookPages.Get(page, ownedModelIds)`, `CoverInfo.PagePrice/Owned/Buyable`, `ContentsEntry.PagePrice/Owned` | **교체**: 책 단위. v2 멤버는 Runtime shim — **T11에서 삭제(완료)** | `BookPages.Get(bookId, page, ownedBookIds)`, `BookContents` | T3 추가 → T5 shim → T11 삭제 |
| `Texts/GameTexts` 문구 (7일, "이미 가진 페이지예요", 인기 작품) | **바뀜** | C-370 | T5 → T6 |
| `Screens/ScreenFlow` (`BuyPage`, `OpenBook()`, 덮개 4종) | **바뀜**: + 이야기·편지 덮개, 다시 하기, (T6) 보스 키 | C-371 | T5 → T6 → T11 |
| `Room/Interaction.Nearest(pos)` | **확장**: 문 후보, 13일 침대 제외 | `Nearest(pos, day)` (+ v2 오버로드 = 1~12일과 같음, 유지) | T5 |
| Fold·Recognition·Tutorial·Geometry 코드 | **유지** (변경 0) | — | — |
| v2 Core 테스트 | §15.9 표대로 이전(대부분 고쳐 씀, 규칙이 없어진 것만 삭제 + 대체 시험 명시) | — | T5 (책 v3 시험은 T3) |
| Runtime 책 화면·월드 소품·결과 화면 | **바뀜** | C-392~C-395, C-399 | T10~T12 |

### 15.6 Runtime 호환 shim (A3-3) — T5가 만들고 T11이 지운다 (**기록 — 모두 삭제됨**)

> **현재 상태(ORIGAMI-056 동기화)**: 아래 표의 shim은 **하나도 코드에 없다.** T5(ORIGAMI-047)가 만들었고 T11(ORIGAMI-052)이 Runtime·PlayMode를 대체 멤버로 옮긴 뒤 모두 지웠다(`grep -rn Obsolete G/Core` → 0, `GT/Game/V3ShimTests.cs` 함께 삭제, 쓰이지 않는 `GT/Game/ShimAssert.cs`·`Core/Book/BookPage.cs`의 옛 주석은 ORIGAMI-054가 정리). 이 절은 이전 기록이고, 현재 공개 표면은 INTERFACE_CONTRACTS C-320~C-371의 "대체" 열 멤버뿐이다. 새 shim을 만들지 않는다(CODING_CONVENTION "호환 shim").

규칙: T5(그리고 T6)가 바꾸거나 지우는 Core 공개 멤버 중 **작업 시작 시점에 `G/Scripts/` 또는 `G/Tests/PlayMode/`가 참조하는 것**은 지우지 않고 아래 뜻의 `[Obsolete("v3 shim — T11에서 삭제: <대체>")]` 멤버로 남긴다(확인 명령: `grep -rn "<멤버>" G/Scripts G/Tests/PlayMode`). shim은 컴파일과 "예외 없이 그럴듯하게 동작"만 보장한다(PlayMode 결과는 T10 전까지 게이트가 아님, §15.10). **Core 테스트(`GT/`)는 shim을 부르지 않는다**(리뷰가 dotnet 빌드 경고 CS0618이 `GT/`에서 0개인지 본다).

| shim (**삭제됨**, ORIGAMI-052) | v3 뜻 (당시) | 소비자 (2026-11-30 조사, 당시) | 대체 (T10/T11이 옮김 — 지금 쓰는 멤버) |
|---|---|---|---|
| `BookLayout` 정적 전부(`PageCount`, `ClampToSpread`, `CoverPage`, `KindOf`, `ModelAt`, `StepAt`, `ContentsPage`, `SymbolsPage`) | B1 한 권 보기. `CoverPage(id)`: 그 작품이 B1에 없으면 0 | `Book/BookPanel`, `World/BoardView`, PlayMode `Book/DiagramRasterTests`(`PageCount`) | `BookCatalog.Find(b)` 쪽 배치 |
| `BookPages.Get(int page, IEnumerable<string> ownedModelIds)` | `Get(B1, page, 보유 책)`(보유 책 = 받은 작품들의 책) | `Book/BookPanel`, `World/BoardView`, PlayMode `Book/DiagramRasterTests` | `Get(bookId, page, ownedBookIds)` |
| `CoverInfo.PagePrice`·`Owned`·`Buyable`, `ContentsEntry.PagePrice`·`Owned` | 책 값 / 책 보유 / 책을 살 수 있음 | `Book/BookPanel`, `Book/BookTexts`, `Book/BookPageView` | `BookContents.Price/Owned/Buyable` |
| `OrigamiGame.OpenBook()`, `ScreenFlow.OpenBook()` | `OpenBook(null)` | `ScreenFlow.ToggleBook` 내부만(Runtime 호출 없음 — grep 확인. 선택 shim: T5가 내부 호출을 바로 v3로 바꾸면 만들지 않아도 됨) | `OpenBook(string)` |
| `OrigamiGame.BuyPage(m)`, `ScreenFlow.BuyPage(m)` | `BuyBook(BookCatalog.BookOf(m))` (모르는 m → UnknownBook) | `Book/IBookHost`, `Gameplay/BookHostAdapter`, PlayMode `FakeBookHost`, PlayMode `Audio/SoundBoardTests`(`Flow.BuyPage`) | `BuyBook(b)` |
| `GameSnapshot.PopularModelId` | 항상 null | `World/PriceTagsView`, `World/WorldProps` | `PopularBookId` |
| `RuleConstants.TotalDays` | = `WorkDays` (12) | `Gameplay/OrigamiApp`, `World/CalendarView` | `WorkDays`, `BossDay` |
| `Pricing.SalePrice(string modelId, Grade grade, int day)` | `SalePrice(기본가, grade, BookOf(m) == PopularBookId(day), 1)` — 포화 없음(k = 1), 13일 = 인기 없음. 모르는 ID → ArgumentException, day ∉ 1..13 → ArgumentOutOfRangeException | `World/PriceTagsView`, PlayMode `WorldPropsTests`·`WorkshopScreensTests` | `DisplayedPiece.Price` |

- (이전 기간 규칙, 종료) 위 표에 없는 멤버를 Runtime이 쓰고 있으면 같은 규칙으로 shim을 더하고 완료 보고에 적었다. T11 이후 shim 기간은 끝났다 — 계약(C-3xx)에는 shim을 현재 멤버로 적지 않고 "삭제됨(기록)"으로만 남긴다.

### 15.7 아키텍처 결정 (Orchestrator가 `Docs/DECISIONS.md`에 옮겨 적을 것)

| ID | 결정 | 이유 |
|---|---|---|
| A3-1 | 카탈로그는 책이 먼저다: `BookCatalog`(책 6 + BOSS) → `ModelCatalog.Models` = 책 순서대로 이은 작품(+ 용 마지막) = 카탈로그 순서(R-012 동점). 작품 리터럴은 책마다 `Core/Catalog/Books/BookN.cs`(internal)에 둔다 | 브리프 §6 "같은 ModelCatalog.cs라 직렬" 문제를 파일 분리로 없앰(T7∥T8 가능), 순서 번호를 손으로 매기지 않음 |
| A3-2 | T3·T4는 **추가만** 한다(새 파일·새 타입·새 오버로드·새 상수·새 enum 값). 기존 공개 멤버의 값·시그니처·동작을 바꾸지 않는다. 전환(동작 변경)과 v2 삭제와 v2 테스트 이전은 T5가 한 번에 한다 | T3∥T4의 파일 범위가 겹치지 않고, 병합 직후에도 모든 테스트가 통과. 테스트를 두 번 고치지 않음 |
| A3-3 | Runtime이 쓰는 v2 공개 멤버는 T5~T11 동안 `[Obsolete]` shim으로 남긴다(§15.6). Core 테스트는 shim을 쓰지 않는다 | Unity 컴파일·EditMode를 이전 내내 초록으로 유지, Runtime 작업(T10/T11)과 Core 작업을 분리 |
| A3-4 | 장 다시 하기 = **상태 복사**(내부 `RunData.Clone()`을 아침 5곳에서 보관), 명령 기록 다시 적용은 쓰지 않는다. 정확성은 "되돌린 상태 = 같은 명령 열을 새 런에 다시 적용한 상태"(다시 하기 횟수 제외) 값 비교 시험으로 확인 | 다시 적용은 `Finish`마다 판정을 다시 계산(12일 ≈ 70장)하고 명령 기록이라는 새 상태를 만든다. 복사는 필드 ≈ 20개, 스냅숏 시점에 종이·진열이 없어 단순 |
| A3-5 | 이야기: Core는 **발동 기록**(`StoryLog`)과 명령별 발동 목록(`CommandResult.Beats`)만. 덮개 대기열·닫기·편지 다시 보기는 `ScreenFlow`(Overlay `Story`/`Letters`)가 가진다. 문은 `OrigamiGame` 대상이 아니다(`InteractTargets.Door`는 `All`에 없음) | GAME_RULES "다른 점" 2·R-004. 표시 상태가 스냅숏에 섞이지 않음 |
| A3-6 | 보스 종이는 튜토리얼 종이가 아니며 첫 종이 무료(`FreeSheetAvailable`)를 쓰지 않는다 | `Eve(...)`는 "그 밖은 NewRun 값"이라 무료 종이가 남아 있다. 보스 중 가이드가 뜨면 R-025와 어긋남 |
| A3-7 | 가격표 값은 `Finish`로 진열될 때 `NightRules.Price`로 정해 `DisplayedPiece.CopyIndex`·`Price`에 담는다. 정산은 같은 함수로 다시 계산하고, 두 값이 같음을 시험한다 | 진열은 뒤에 붙기만 하므로 값이 바뀌지 않는다(R-015). Runtime이 공식을 다시 구현하지 않음 |
| A3-8 | `RunSetup` + `new OrigamiGame(RunSetup)`로 `Day(d, M, 책)`·`Eve(M, 책, 판매 수)`를 만든다. 기록은 돈 불변식이 서도록 채운다(D-360) | FEATURE "공통 표기"가 architect에게 맡김. 13일 보스 시험을 수백 개 명령 없이 |
| A3-9 | `RunEndReason`: None 0, Bankrupt 2, QuotaFailed 3, BossLost 4, BossWon 5 (v2 Completed 1은 T5에서 삭제, 값 비움) | 값 재사용으로 옛 시험이 우연히 통과하는 일 방지 |
| A3-10 | 엔딩은 새 네임스페이스 `Origami.Core.Endings`(T4). v2 같은 이름 타입은 T5가 지운다(그 사이 두 네임스페이스를 함께 `using`하는 파일 없음) | T3·T4 병렬 + 이름은 최종 그대로 |
| A3-11 | 판정 후보 = `BookCatalog.ModelIdsOf(보유 책)`, 보스 2단계 = `ModelIdsOf(보유 책 + BOSS)`(용은 BOSS 쪽의 유일한 작품) | R-013을 책 목록 하나로 표현 |
| A3-12 | BOSS 쪽 0쪽은 `BookPageKind.Note`(스승의 메모, S10) | CONTENT §3.2 "목차 대신 메모" |
| A3-13 | 책 색(책등·표지)은 Core 책 파일의 색 문자열(`#RRGGBB`)로 둔다(content-designer가 리터럴만 고침, T13) | content-designer는 Scripts를 고칠 수 없음. Runtime은 `WorldPalette`처럼 문자열을 색으로 바꿈 |
| A3-14 | 용(`dragon`)과 BOSS 쪽 자료는 T6(보스)이 넣는다(브리프 T9 아님) | 보스 규칙 시험(F-016 AC-02 `Ref(dragon)`)이 용 없이 불가 |
| A3-15 | Core 게임 시나리오 시험(`GT/Game`, `GT/Screens`, `GT/Texts`, `GT/Qa`)은 B1 작품과 v2부터 있던 dog(B3)·tulip·cicada(B6)만 접고, 쪽 번호는 `BookDefinition`에서 찾는다(리터럴 금지, 단 B1 쪽 번호는 CONTENT §3.1 값으로 단언 가능) | T7~T9가 책에 작품을 더해도 시나리오 시험이 깨지지 않음 |
| A3-16 | 이야기 덮개 순서: 정산 덮개 → 영수증(S3·S5·S7·S8) → (종료면) 결과. 보스 승리: S11 → 결과. `ScreenFlow` 생성·`ConfirmNewRun` 직후 S1 덮개 | F-015 기대 동작, F-012 |
| A3-17 | 결과 화면 Enter = 첫 버튼: BAD-1·BAD-2 → `RestoreChapter`, GOOD·TRUE → `ConfirmNewRun` | F-012 AC-09 |
| A3-18 | 보스 중 일시정지 덮개는 열 수 있다(걷기 ∨ 보스). 메뉴 = 계속 / 처음부터 | F-016 "끄는 중이 아닐 때 Esc = 일시정지" |
| A3-19 | (ORIGAMI-056, 리뷰 052 W-2) 정산 덮개의 할당량 줄 강조(F-011 AC-09)는 **Core 플래그를 더하지 않고** Runtime이 문구 머리 `"빚 "`로 찾는다: `settlement.Quota.Status ≠ None` ∧ 줄이 Ordinal `StartsWith("빚 ")`. 이를 위해 C-370은 "`SettlementLines`에서 `빚 `(빚 + 공백)으로 시작하는 줄은 할당량 줄 하나뿐"을 **형식 불변식**으로 고정한다. 그 머리를 바꾸는 작업은 같은 작업에서 `OrigamiGui.QuotaLinePrefix`와 PlayMode 강조 시험을 함께 고친다 | 할당량 줄은 이미 C-370 형식이 정한 고정 머리를 갖고, 다른 줄(`{d}일차 정산`, 작품 이름 줄, `빚을 갚지 못했어요` — "빚을"이라 공백 없음)과 겹치지 않는다. Core 표면(`GameTexts.QuotaLine` 등)을 늘리면 서피스 시험·계약 변경이 따르는데 얻는 것은 문구 변경 감지뿐이고, 그것은 PlayMode 강조 시험(`EmphasizedLines`)이 이미 잡는다. 표면 변경이 필요해지면(예: 문구 지역화) 그때 C-370에 줄 종류 표를 더한다 |
| A3-20 | (ORIGAMI-056, 리뷰 052 W-3) 덮개·버튼의 **화면 꾸밈 글**(제목·버튼 이름)은 Runtime `WorkshopTexts`(`Origami.Runtime.UI`)가 가진다: 이야기 카드 제목 `"편지"`(S1)·`"밤손님"`(S9·S11)·`"영수증 · Q원"`(S3·S5·S7·S8, Q = 낸 할당량), 편지 목록 버튼 `"첫 편지"`/`"영수증 n"`, 13일 판매대 버튼 `"기름 사기(100)"`(= `"기름 사기(" + LampOilPrice + ")"`, CONTENT §6.8·§6.10 표기). 규칙 문장(이야기 문구, 정산·판매대·결과 줄, 거부 문구)은 그대로 Core(`StoryCatalog`, `GameTexts`)만 가진다. 꾸밈 글은 R-024 글 분량(536자, 이야기·엔딩 문장)에 세지 않는다 | 이 글들은 규칙 상태를 담지 않는 표시용 이름이라 Core 시험 대상이 아니고(C-194 v2 `WorkshopTexts`와 같은 원칙), PlayMode 시험이 문자열을 단언한다. 버튼 표기는 기획 정본(CONTENT §6.8·§6.10 "기름 사기(100)")을 따른다 — GAME_RULES R-026의 "등불 기름 100" 문구는 버튼 이름이 아니라 버튼이 무엇인지에 대한 설명으로 읽고, 기획 문서 표기 정리는 game-designer 후속(완료 보고에 적음) |

### 15.8 구현 계획 T3~T13 (Orchestrator가 `task.py new`로 만든다)

`--scope`에는 `G/`·`GT/`를 펼쳐 쓴다(`Games/Origami/Unity/Assets/Game/…`). 폴더는 끝에 `/`. 새 파일·폴더의 `.meta`는 각 범위에 포함(gen_meta.py). **공통 금지**: `Scripts/Bootstrap.cs`, asmdef, `Editor/`, `Unity/Packages/`, `Unity/ProjectSettings/`, `Docs/`(T13의 두 파일 예외), `GT/Folding/`, `PythonParityData.cs`. 각 작업은 범위 밖 공개 표면이 바뀌어야 하면 구현하지 말고 계약 변경을 요청한다.

**순서(DAG)**

```
042 ─┬─▶ T3 ─┐
     └─▶ T4 ─┴─▶ T5 ─┬─▶ T6 ──────────────┬─▶ T9 ─▶ T13 ─┐
                     ├─▶ T7 ─┐            │              │
                     ├─▶ T8 ─┴────────────┘              │
                     └─▶ T10 ─▶ T11 (T6도 필요) ─────────┴─▶ T12 ─▶ T14(qa)
```

- **병렬 가능**: T3∥T4(범위 겹침 없음, A3-2). T5 뒤: T6∥T7∥T8∥T10(T6·T7·T8은 서로 다른 Core 파일, T10은 Runtime만). T9는 T6·T7·T8 뒤(전체 카탈로그 시험). T13∥T10/T11 가능(범위 겹침 없음).
- **직렬**: T5(OrigamiGame 전환)는 혼자. T6 → T11(Core shim 파일), T10 → T11 → T12(같은 Runtime 파일: `OrigamiApp`·`OrigamiGui`·`WorkshopView`·`SoundBoard`). T13 → T12(효과음 파일).

| ID | 담당 | 제목 | 의존 | file_scope (정확히) | verify | 수용 기준 (요약 — 작업 파일에 그대로) | 위험 |
|---|---|---|---|---|---|---|---|
| T3 | developer | v3 Core: 책 카탈로그·책 쪽 (추가만) | 042 | `G/Core/Catalog/BookIds.cs`, `G/Core/Catalog/BookDefinition.cs`, `G/Core/Catalog/BookCatalog.cs`, `G/Core/Catalog/BookPageKind.cs`, `G/Core/Catalog/ModelIds.cs`, `G/Core/Catalog/ModelDefinition.cs`, `G/Core/Catalog/Books/`, `G/Core/Book/`, `GT/Catalog/CatalogSurfaceTests.cs`, `GT/Catalog/BookCatalogTests.cs`, `GT/Catalog/Book1CatalogTests.cs`, `GT/Book/BookSurfaceTests.cs`, `GT/Book/BookPagesV3Tests.cs` | core-tests, review | C-320·C-321 표면 그대로(서피스 시험 갱신). 책 7개(B1~B6 + BOSS) 이름·값·순서·기법 줄 = CONTENT §3.1·§3.2. B1 = plane·house·envelope·hat 완성(CONTENT §2 순서·선 ±1e-4·자석 종류, 27쪽, 표지 2·10·17·22 — F-007 AC-01 B1 부분). dog는 B3, tulip·cicada는 B6에 v2 순서 그대로(한 글자도 바꾸지 않음, CONTENT C-1). B2·B4·B5는 작품 없음, BOSS는 작품 없음(T6이 용). **T3이 `G/Core/Catalog/Books/` 아래 `Book1.cs`~`Book6.cs`·`BossBook.cs`·`BookAuthoring.cs`를 모두 만든다**(작품 없는 책 = 빈 작품 목록을 돌려주는 파일, D-312). `BookCatalog`는 책 자료를 이 파일들에서 읽기만 하고 직접 담지 않는다 — 그래서 T6·T7·T8·T9는 자기 책 파일만 고치고 `BookCatalog.cs`를 건드리지 않는다. 인기 책 표 1~12일 = R-015 표, 13일 null. `ModelIdsOf`(후보) 카탈로그 순서. `BookPages.Get(b, p, 보유 책)`: F-007 AC-02 도해(B1 6쪽 plane 4단계·3쪽 Crease·B6 tulip 4단계 위 2겹), 잠긴 책 0쪽 = 목차(값·실루엣·사기 가능) + 1쪽 봉인, B3 여백 = S4, 쪽 범위·null 인자 예외. **기존 v2 동작·기존 시험 변화 없음**(두 서피스 파일 외 기존 시험 파일을 고치지 않는다) | 중 |
| T4 | developer | v3 Core: 장·할당량·포화·밤 정산·엔딩·이야기 표 (추가만, 순수) | 042 | `G/Core/Economy/RuleConstants.cs`, `G/Core/Economy/Pricing.cs`, `G/Core/Economy/RunEndReason.cs`, `G/Core/Run/`, `G/Core/Endings/`, `G/Core/Story/`, `GT/Economy/EconomySurfaceTests.cs`, `GT/Economy/SaturationPricingTests.cs`, `GT/Run/`, `GT/Endings/`, `GT/Story/` | core-tests, review | C-330·C-331·C-335·C-340 표면 그대로. `RunCalendar`: 장 번호(1~12 → 1~4, 13 → 5), 장 첫날, 할당량 밤·금액·번호, `NextQuota`(F-013 AC-02 값, 13일 null). `Pricing` 포화 오버로드 + CONTENT §5 가격 표 24행 × 18칸을 **표의 기본가 리터럴로**(카탈로그 없이) 전부 대조(F-011 AC-05의 공식 부분). `NightRules.Price`: F-010 AC-06 [12, 10, 2], F-011 AC-02·AC-03 순서 값. `NightRules.Settle`: R-016 1~4단계 전부(F-001 AC-03·AC-08·AC-09·AC-10·AC-11·AC-12 값을 함수 수준에서), 돈 = Q면 냄, 12일 → 13 + 파산 검사 없음. `EndingRules.Evaluate`: F-012 AC-01·AC-02 전부, 문구 = CONTENT §8. `StoryCatalog`: R-024 표 11행(ID·발동·종류·문구), 문구 있는 9개 글자 수 합 339(F-015 AC-01), 발동 조회(한 번만, 표 순서). **기존 v2 동작·기존 시험 변화 없음** | 중 |
| T5 | developer | v3 Core: 공방 규칙 전환 — 책 구입·12일·6장·할당량·포화·장 스냅숏·다시 하기·이야기 발동·기록 + v2 Core 삭제 + v2 시험 이전 | T3, T4 | `G/Core/Game/`, `G/Core/Economy/`, `G/Core/Catalog/ModelCatalog.cs`, `G/Core/Catalog/ModelDefinition.cs`, `G/Core/Catalog/BookLayout.cs`, `G/Core/Catalog/EndingIds.cs`, `G/Core/Catalog/EndingDefinition.cs`, `G/Core/Catalog/EndingCatalog.cs`, `G/Core/Catalog/InteractTargets.cs`, `G/Core/Book/`, `G/Core/Texts/`, `G/Core/Screens/`, `G/Core/Room/`, `G/Core/Tutorial/`, `G/Core/Run/`·`G/Core/Endings/`·`G/Core/Story/`(T4 결함 수정만 — 공개 표면 변경 금지), `G/Core/Catalog/BookIds.cs`·`G/Core/Catalog/BookDefinition.cs`·`G/Core/Catalog/BookCatalog.cs`·`G/Core/Catalog/BookPageKind.cs`·`G/Core/Catalog/ModelIds.cs`·`G/Core/Catalog/Books/`(T3이 만든 파일 전부 — `Book1.cs`~`Book6.cs`·`BossBook.cs`·`BookAuthoring.cs`. T3 결함 수정만 — 공개 표면·`BookAuthoring` API(D-312) 변경 금지, 작품 추가 금지), `GT/Game/`, `GT/Economy/`, `GT/Catalog/BookLayoutTests.cs`, `GT/Catalog/CatalogSurfaceTests.cs`, `GT/Catalog/EndingAndTargetTests.cs`, `GT/Catalog/ModelCatalogTests.cs`, `GT/Book/BookPagesTests.cs`, `GT/Book/BookSurfaceTests.cs`, `GT/Texts/`, `GT/Screens/`, `GT/Room/`, `GT/Tutorial/`, `GT/Recognition/RecognizerTests.cs`, `GT/Qa/` | core-tests, review, unity-compile, unity-editmode | C-350·C-351·C-360·C-370·C-371·C-380 표면·거부 순서 그대로. F-001 AC-01~AC-15, F-003(13일 테이블·침대 거부 포함), F-004 v3, F-007 AC-03~AC-07, F-008 AC-01~AC-03·AC-05의 보스 전 부분, F-010 AC-01~AC-06, F-011 AC-01~AC-04·AC-06·AC-07, F-012 AC-03~AC-08(보스 제외), F-013 AC-01(보스 문구 제외)·AC-02, F-015 AC-02~AC-04. 되돌린 상태 = 다시 적용한 상태(스냅숏 필드 전부를 건드리는 시나리오, A3-4). `GameSnapshot` 값 비교 도우미(리플렉션, 다시 하기 횟수만 제외)로 F-001 AC-14·F-012 AC-04 확인. v2 Core 타입 삭제 + §15.6 shim. §15.9 표대로 시험 이전(삭제 목록 + 대체 시험을 완료 보고에). `GT/`에서 CS0618 경고 0 | **높음** |
| T6 | developer | v3 Core: 보스 밤·등불 기름·용·보스 기록 | T5 | `G/Core/Boss/`, `G/Core/Catalog/Books/BossBook.cs`, `G/Core/Game/`, `G/Core/Screens/`, `G/Core/Texts/`, `GT/Boss/`, `GT/Catalog/BossBookTests.cs`, `GT/Game/`, `GT/Screens/`, `GT/Texts/`, `GT/Qa/WorkshopQaDriver.cs`, `GT/Qa/WorkshopRejectionOrderQaTests.cs` | core-tests, review, unity-compile | C-355·C-350(보스 명령)·C-371(보스 키) 그대로. 용 = CONTENT §2(8동작, 정확값 식), BOSS 쪽 12쪽(0 메모·2 표지). F-016 AC-01~AC-10, F-008 AC-05, F-012 AC-01~AC-02의 게임 수준(TRUE·GOOD·덧붙는 줄)·AC-06(NoRetry), F-013 AC-01 보스 문구, F-015 AC-05. 보스 완성·버림이 완성·판매·실패 수를 바꾸지 않음. 보스 종이는 튜토리얼 아님(A3-6) | 중 |
| T7 | developer | 작품 묶음 1: B2 「문방구」·B3 「동물 얼굴」 (pencil·rocket·crown·cup·rabbit·fox·cat) | T5 | `G/Core/Catalog/Books/Book2.cs`, `G/Core/Catalog/Books/Book3.cs`, `GT/Catalog/Book2CatalogTests.cs`, `GT/Catalog/Book3CatalogTests.cs` | core-tests, review | 각 작품 CONTENT §1(이름·기본가·난이도·동작 수)·§2(순서·선 ±1e-4·자석 종류·책 설명) 그대로, 컵 3·4단계는 Python 정밀값과 1e-9(D-312). 책 B2 26쪽·B3 28쪽, 표지 쪽 = CONTENT §3.1. 기준 순서 정확 입력 = ★3 100%·자석 뒤에도 같음, 위 N겹 작품 아님. 이 묶음의 작품과 이미 있는 모든 작품 사이 일치도 = CONTENT §4.1 값 ±0.01이고 < 0.81(F-009 AC-02 허용 오차). F-008 AC-04(pencil·cup, 게임 수준 — 이 파일들 안에서) | 높음(양) |
| T8 | developer | 작품 묶음 2: B4 「바다」·B5 「연 접기」 (sailboat·fish·whale·boat·icecream·tie·penguin·bird) | T5 | `G/Core/Catalog/Books/Book4.cs`, `G/Core/Catalog/Books/Book5.cs`, `GT/Catalog/Book4CatalogTests.cs`, `GT/Catalog/Book5CatalogTests.cs` | core-tests, review | T7과 같은 기준(B4 26쪽·B5 29쪽). 돛단배 위 1겹 → 전체 겹이면 인정 안 됨(CONTENT §4.2). 연 기본형 놓는 점 (t, t) 정확값(D-312). F-007 AC-01 B4 예(26쪽, 표지 2·7·13·19) | 높음(양) |
| T9 | developer | 작품 묶음 3: B6 「여름밤」 나머지 (blintz·star) + 전체 카탈로그 시험 | T6, T7, T8 | `G/Core/Catalog/Books/Book6.cs`, `GT/Catalog/Book6CatalogTests.cs`, `GT/Catalog/CatalogCompleteTests.cs` | core-tests, review | blintz·star는 T7 기준. B6 41쪽(표지 2·10·17·29). 전체: 작품 25 = 판매 24 + dragon, 카탈로그 순서 = CONTENT §1, 책 7권 쪽 표 = §3.1 전부, 25×25 일치도 = §4.1 ±0.01·300쌍 모두 < 0.81(F-009 AC-02), F-009 AC-01(CONTENT §4 v3 J 표 각 행의 결과·등급·일치도 ±0.01), F-009 AC-03(25종 각각 (+0.3, −0.2) 평행이동·90° 회전·좌우 반전 날것의 상태 = 1.0 ±0.01), F-009 AC-07(dragon 기준 상태: 후보 24종 → 구겨진 종이, 24종 + dragon → dragon ★3 100%), F-016 AC-01 요구 목록의 cat·dog 예({house 3, plane 3, cat 5, dog 5, tulip 1} → [cat, dog, plane, house], C-355), `ModelCatalog` 기본가 × `Pricing` = §5 표 전 칸(F-011 AC-05 카탈로그 부분), 위 N겹 필요 작품 4개(§4.2) | 중 |
| T10 | developer | v3 Runtime: 책장·책등·잠긴 책·가격표 포화·칠판 인기 책·달력 할당량·종이 6장 + 이야기 덮개 최소 표시 | T5 | `G/Scripts/Book/`, `G/Scripts/World/`, `G/Scripts/Gameplay/BookHostAdapter.cs`, `G/Scripts/Gameplay/OrigamiApp.cs`, `G/Scripts/Gameplay/WorkshopView.cs`, `G/Scripts/UI/`, `G/Scripts/Audio/SoundBoard.cs`, `G/Tests/PlayMode/Book/`, `G/Tests/PlayMode/World/`, `G/Tests/PlayMode/Workshop/`, `G/Tests/PlayMode/Audio/` | core-tests, unity-compile, unity-editmode, unity-playmode, review | C-392·C-395·C-394(이야기 카드)·C-397(책 사기 동전) 그대로. F-007 AC-08·AC-09, F-008 AC-06, F-010 AC-07, F-011 AC-08, F-013 AC-03, F-014 AC-04의 책 사기 부분, F-015 AC-06의 S1 덮개·E로 닫기 부분. §15.6 shim 소비를 모두 v3 API로 바꿈(Runtime에서 shim 참조 0 — `grep`). PlayMode 전체 초록으로 복구(§15.10) | 중 |
| T11 | developer | v3 Runtime: 문 편지·영수증·비늘·결과 화면·다시 하기·판매대 기름 + shim 삭제 | T6, T10 | `G/Scripts/UI/`, `G/Scripts/Gameplay/`, `G/Scripts/World/`, `G/Scripts/Book/`, `G/Scripts/Audio/SoundBoard.cs`, `G/Tests/PlayMode/Workshop/`, `G/Tests/PlayMode/World/`, `G/Tests/PlayMode/Audio/`, `G/Tests/PlayMode/Book/`, (shim 삭제) `G/Core/Game/OrigamiGame.cs`, `G/Core/Game/GameSnapshot.cs`, `G/Core/Screens/ScreenFlow.cs`, `G/Core/Catalog/BookLayout.cs`, `G/Core/Book/BookPages.cs`, `G/Core/Book/CoverInfo.cs`, `G/Core/Book/ContentsEntry.cs`, `G/Core/Economy/RuleConstants.cs`, `G/Core/Economy/Pricing.cs`, `GT/Game/GameSurfaceTests.cs`, `GT/Screens/ScreensSurfaceTests.cs`, `GT/Book/BookSurfaceTests.cs`, `GT/Catalog/CatalogSurfaceTests.cs`, `GT/Economy/EconomySurfaceTests.cs` | core-tests, unity-compile, unity-editmode, unity-playmode, review | C-393·C-394·C-395(이야기 소품) 그대로. F-011 AC-09, F-012 AC-09, F-014 AC-04의 할당량·기름·영수증 소리, F-015 AC-06·AC-07(13일 덧문 제외 — T12), F-016 AC-08의 판매대 화면, F-003 AC-09의 문(1.1m 안 "E: 편지 보기", E → 편지 덮개, 규칙 상태 변화 없음)과 13일 안내 표시(테이블 범위 "E: 마지막 밤", 침대 범위 안내 없음 — E → 보스 모드 연출은 T12). §15.6 shim 전부 삭제(`grep -rn Obsolete G/Core` 0) | 낮음 |
| T13 | content-designer | v3 콘텐츠: 효과음 `hit`·`lamp_out`, 책 색, 책 설명 다듬기 | T9 | `G/Audio/`, `G/Core/Catalog/Books/` (문자열·색 리터럴만), `Games/Origami/Docs/design/CONTENT_SPECS.md`(§2 "책 설명" 열만), `Games/Origami/Docs/design/balance_check.py`(`V3_TEXT`만) | review, unity-playmode | CONTENT §6.9 두 소리(변형 2 / 1, 3D 모노 `lamp_out`), 합계 ≤ 3 MB, `Audio/CREDITS.md` CC0 기록, `check_meta` OK. 책 7권 색이 서로 다르고 보유/미보유가 밝기로 구별(§3.3). 다듬은 책 설명은 CONTENT·`V3_TEXT`와 같고 `check_content_tables.py` OK, 뜻 변화 없음. Core 시험 그대로 통과 | 중 |
| T12 | developer | v3 Runtime: 보스 밤 연출 (창 그림자·등불 꺼짐·HP 조각·용의 몸·새벽빛·13일 덧문) | T11, T13 | `G/Scripts/Boss/`, `G/Scripts/Gameplay/`, `G/Scripts/UI/OrigamiGui.cs`, `G/Scripts/World/`, `G/Scripts/Systems/NightLights.cs`, `G/Scripts/Systems/ShotPoses.cs`, `G/Scripts/Audio/`, `G/Core/GameInfo.cs`, `GT/GameInfoTests.cs`, `G/Tests/PlayMode/Boss/`, `G/Tests/PlayMode/Audio/`, `G/Tests/PlayMode/AudioSet/`, `G/Tests/PlayMode/Workshop/`, `G/Tests/PlayMode/Render/EditorShotTourTests.cs` | core-tests, unity-compile, unity-editmode, unity-playmode, unity-build, review | C-399·C-393(보스 카메라·입력)·C-394(보스 HUD)·C-397(`hit`·`lamp_out`) 그대로. F-016 AC-11, F-003 AC-09의 13일 테이블 E → 보스 모드(T11이 띄운 "E: 마지막 밤" 안내에서), F-014 AC-04b, F-015 AC-07의 13일 덧문, `GameInfo.Version` "3.0.0". 빛 6개·그림자 2 유지(등불은 세기만), 잘라 낼 수 있는 용의 몸(브리프 자르기 순서 3) | **높음** |

- T14(qa-engineer, 브리프 §10)는 이 문서 범위 밖이지만 §15.9의 "T14로 넘김" 항목(12일 전체 런 스크립트·v3 그림자 모델 퍼즈·v3 명세 QA 전사)을 받는다.
- 작업 크기 조절: T5가 너무 크면 Orchestrator는 **같은 범위·직렬**로 T5a(Game·Economy·Catalog·Book 전환 + `GT/Game`·`GT/Economy`·`GT/Catalog`·`GT/Book`·`GT/Recognition` 이전)와 T5b(Texts·Screens·Room + 나머지 `GT/`)로 나눌 수 있다. 단 T5a 커밋에서 `GT/Texts`·`GT/Screens`·`GT/Qa`가 깨지므로 **T5a 단독으로는 core-tests가 통과하지 않는다** — 나누면 T5a를 REVIEW로 올리지 말고 T5b까지 한 브랜치에서 끝낸다(권장: 나누지 않음).

### 15.9 테스트 이전 계획 (7일 · 5작품 · 44쪽 하드코딩)

**규칙**
1. 시험 파일마다 이전 담당이 하나다(아래 표). 뒤 작업이 다시 고칠 수 있다(직렬일 때만).
2. **조용한 삭제 금지**: 시험(메서드)을 지우는 경우는 (a) 그 시험이 확인하던 v2 규칙이 v3에서 없어졌고(표의 "없어진 규칙") (b) 대체 v3 시험이 같은 작업 또는 이름이 적힌 작업에 있을 때뿐이다. 지운 시험마다 "지운 시험 → 대체 시험(또는 '규칙 삭제: R-xxx v2')" 한 줄을 완료 보고에 적는다. 그 밖은 **고쳐 쓴다**(값을 v3로, 흐름을 v3 명령으로). 기대값을 약하게 만들지 않는다(`>=`로 바꾸기, 단언 제거 금지).
3. 하드코딩 교체: 7 → `RuleConstants.WorkDays`(12)·`BossDay`(13), 5(종이) → `RuleConstants.DailySheets`(6), 작품 5개·쪽 44 → `ModelCatalog.Models`·`BookCatalog.Find(b).PageCount`를 순회. **총 작품 수 25·전체 쪽 표는 T9의 `CatalogCompleteTests`만** 단언한다(T5~T8 시점에는 작품이 다 들어오지 않음). B1 쪽 번호(plane 2~9, house 10~16 — v2와 같은 번호)·27쪽은 리터럴 단언 가능.
4. v2 5작품의 기준 순서·선·자석 기대값(D-111, `V2SpecBook`, `PythonParityData`)은 v3에서도 같으므로 **그대로 둔다**. 바뀌는 것은 값(tulip 36·cicada 52), 책·순서(dog가 tulip 앞), 쪽 번호(tulip·dog·cicada는 B6·B3 안 번호)뿐.
5. 게임 시나리오는 A3-15를 따른다. 돈이 필요한 v3 시나리오는 `RunSetup`(Day/Eve)로 시작한다.
6. 새 시험 이름에 명세 ID: `F001_AC08_QuotaPaidNight3`, `R023_RestoreEqualsReplay`, `F016_AC04_WrongAndGradedDamage`.

**파일별 표** (`GT/` 아래. "유지" = v3에서도 그대로 통과해야 하며 고치지 않음)

| 파일 | 담당 | 처리 |
|---|---|---|
| `Folding/*` (11개) | — | 유지 |
| `Recognition/GradingTests`, `OutlineTests`, `RecognitionSurfaceTests` | — | 유지 |
| `Recognition/RecognizerTests` | T5 | 유지가 원칙. `ModelCatalog.Recognition`이 25종(T5 시점 7종: B1 4종 + dog·tulip·cicada, dragon은 T6)이 되어 깨지는 단언(전체 후보 가정·동점 순서 tulip < dog)만 v3 카탈로그 순서로 고침 |
| `Catalog/CatalogSurfaceTests` | T3 → T5 → T11 | T3: 새 타입·`ModelIds` 25·`BookPageKind.Note` 추가. T5: v2 엔딩 타입 삭제·`ModelDefinition` v3·`InteractTargets.Door`·shim 표시. T11: `BookLayout` 삭제 |
| `Catalog/BookLayoutTests` (44쪽) | T5 | **삭제** — 정적 `BookLayout`은 shim(A3-3, Core 시험 금지). 각 시험 → T3 `BookCatalogTests`/`Book1CatalogTests`의 같은 성질(표지 쪽·종류·단계 번호·`ClampToSpread` −1 → 0, 17 → 16, 99 → 26)로 대체, 대응표를 보고 |
| `Catalog/ModelCatalogTests` (5종, 인기 작품) | T5 | 고쳐 씀: 작품 = 책 순서, 5종 순서·선·자석 그대로, 값 tulip 36·cicada 52, `Order` = 카탈로그 위치, `PagePrice`·`InitiallyOwned` 시험 삭제(규칙 삭제: R-014 v2 → `BookCatalogTests` 책 값·보유), 인기 작품 시험 삭제(규칙 삭제: R-015 v2 인기 작품 → T3 인기 책 시험). 총 수 단언 금지(규칙 3) |
| `Catalog/EndingAndTargetTests` | T5 | v2 엔딩 부분 삭제(규칙 삭제: R-018 v2 → T4 `Endings/EndingCatalogTests`), `InteractTargets` 부분 유지 + `Door`가 `All`에 없음·`IsValid` false |
| `Catalog/BookCatalogTests`, `Book1CatalogTests` (신설) | T3 | — |
| `Catalog/Book2~6CatalogTests`, `BossBookTests`, `CatalogCompleteTests` (신설) | T7·T8·T9·T6 | — |
| `Book/BookPagesTests` (44쪽, 작품별 봉인) | T5 | **삭제** — v2 `Get(page, ownedModels)`는 shim. 시험별 대체 = T3 `BookPagesV3Tests`(plane 4단계 도해·Crease 쪽·tulip 위 2겹·목차·표지·완성·범위 예외). T3 작성 시 v2 파일의 시험 목록을 보고 같은 성질을 v3 쪽 번호로 빠짐없이 옮긴다(T5 보고에 대응표) |
| `Book/BookSurfaceTests` | T3 → T5 → T11 | 표면 갱신 |
| `Book/BookPagesV3Tests` (신설) | T3 | — |
| `Economy/CompletionCountsTests` | T5 | 고쳐 씀(크기 = `ModelCatalog.Models.Count`, 순회로) |
| `Economy/EconomySurfaceTests` | T4 → T5 → T11 | 표면 갱신 |
| `Economy/EndingRulesTests` (E-01~E-05) | T5 | **삭제** (규칙 삭제: R-018 v2 → T4 `Endings/EndingRulesTests` F-012 AC-01·AC-02) |
| `Economy/PricingTests` (인기 작품, 1~7일) | T5 | 고쳐 씀: `RuleConstants_MatchGameRules` → v3 값 전부, `R015_GradePct`·`R015_Examples` 유지, 30칸 표·인기 작품 시험 삭제(규칙 삭제: R-015 v2 → T4 `SaturationPricingTests`·T9 `CatalogCompleteTests`), `SalePriceById_InvalidArguments` → 남은 공개 오버로드 인자 검사 |
| `Economy/SaturationPricingTests` (신설) | T4 | — |
| `Game/GameScenarios` (도우미) | T5 → T6 | `CheckInvariants` v3(돈 = 20 + 판매 − 종이 − 책 − 기름 − 할당량, 일차 1~13, 남은 종이 0~6·보스 종이 0~11, 현재 쪽 짝수, 종료 ⇔ 엔딩 ⇔ 모드 Ended), `Day`·`Eve`(`RunSetup`), `Night`, `Shelf`, `Ref`/`Var`/`Waste` 그대로 |
| `Game/F001RunTests` (7일 완주) | T5 | 고쳐 씀 → F-001 AC-01~AC-15. `F001_AC03_SevenNightsCompletesTheRun` → AC-03(3일 할당량 실패). 완주 시험은 규칙 삭제(R-016 v2 7일) |
| `Game/F003ModeTests` | T5 → T6 | 고쳐 씀(`OpenBook(b)`, 13일 테이블·침대 거부; T6 보스 모드 줄) |
| `Game/F004SheetTests` (5장) | T5 | 고쳐 씀(6장: `Waste`×6 등, F-004 v3) |
| `Game/F005FoldCommandTests`, `F006TutorialTests` | T5 | 유지가 원칙(종이 수·`OpenBook` 호출만 v3로) |
| `Game/F007F008BookTests` (`BuyPage`) | T5 | 고쳐 씀 → F-007 AC-03~AC-07, F-008 AC-01~AC-03 (`BuyBook(B2)`는 B2에 작품이 없어도 값·보유만 확인; AC-04는 T7) |
| `Game/F010F011Tests` (인기 작품, 7일) | T5 | 고쳐 씀 → F-010 AC-01~AC-06, F-011 AC-01~AC-04·AC-06·AC-07 (`F011_AC02_DogDay2` → v3 AC-02 섞어 팔기, `R016_Day7Sales…` → 12일 정산 시험) |
| `Game/F012EndingGameTests` (7일 휴식) | T5 → T6 | 고쳐 씀 → F-012 AC-03~AC-08(T5), AC-06 NoRetry(T6) |
| `Game/SnapshotTests`, `GameSurfaceTests` | T5 → T6 → T11 | 고쳐 씀·표면 갱신 |
| `Game/` 신설: `F001V3QuotaTests`·`R023RestoreTests`·`F015StoryGameTests`·`RunSetupTests` (T5), `F016BossTests` (T6) | T5·T6 | — |
| `Run/*`, `Endings/*`, `Story/*` (신설) | T4 | — |
| `Boss/*` (신설) | T6 | — |
| `Texts/GameTextsTests`, `TextScenarios`, `TextsSurfaceTests` | T5 → T6 | 고쳐 씀(C-370 문구 표) |
| `Screens/FlowScenarios`, `KeyTableTests`, `ScreenFlowTests`, `ScreensSurfaceTests` | T5 → T6 → T11 | 고쳐 씀(C-371 키 표·덮개, 시작 S1 덮개 확인 도우미 `AckStory`) |
| `Room/RoomLayoutTests`, `RoomMotionTests`, `RoomSurfaceTests` | T5 | 문 지점·`Nearest(pos, day)` 추가, 나머지 유지 |
| `Tutorial/*` | T5 | 유지가 원칙(카탈로그 접근만 v3) |
| `GameInfoTests` | T12 | "3.0.0" |
| `Qa/V2SpecBook`, `Qa/FoldingSpecQaTests`, `Qa/ContractDocsV2QaTests` | — | 유지(v2 순서 전사는 v3에서도 같음) |
| `Qa/RecognitionSpecQaTests`, `Qa/RoomSpecQaTests` | T5 | 유지가 원칙, 카탈로그 확장·문 추가로 깨지는 단언만 고침 |
| `Qa/BookPagesV2SpecQaTests` (44쪽 전사) | T5 | 고쳐 씀: plane·house 쪽은 B1 같은 번호, tulip·dog·cicada는 `BookCatalog.Find(B6/B3)`의 표지 쪽 기준, `Get(b, p, 책)` 호출 (이름은 그대로 두어도 됨) |
| `Qa/CatalogV2SpecQaTests` | T5 | 고쳐 씀: 순서 전사 유지, 값·책·순서·인기 표만 v3 |
| `Qa/ScreenFlowV2SpecQaTests`, `Qa/TextsV2SpecQaTests`, `Qa/WorkshopAcSpecQaTests`, `Qa/WorkshopTutorialQaTests` | T5 | 고쳐 씀(v3 값·명령·문구) |
| `Qa/WorkshopQaDriver` | T5 → T6 | `Buy` → `BuyBook`, `Night`·`Inv` v3 |
| `Qa/WorkshopRejectionOrderQaTests` | T5 → T6 | 고쳐 씀: 모든 v3 명령의 거부 순서(C-350 표), T6이 `StartBoss`·`BuyLampOil`·보스 모드 줄 추가 |
| `Qa/WorkshopEconomyRunQaTests` (7일 계획 6개·v2 엔딩) | T5 | **삭제** (규칙 삭제: R-016 v2 7일·R-018 v2). 대체: T5 F-001·F-011·F-012 v3 시험 + **T14**(12일 전체 런 스크립트: 보통 → GOOD, 서툰 → Q3 BAD-1, 서두름 → Q2 BAD-1, 브리프 §10) |
| `Qa/WorkshopFuzzQaTests` (v2 그림자 모델) | T5 | **삭제** (규칙 삭제: v2 명령·가격·엔딩 전체). 대체: T5 결정성 시험(F-001 AC-14)·거부 시 스냅숏 참조 불변 도우미(모든 시나리오), **T14** v3 그림자 모델 퍼즈 |
| PlayMode `Book/`, `World/`, `Workshop/`, `Audio/` | T10 → T11 → T12 | v3 화면으로 고쳐 씀. 시험 도구(`WorkshopRig`, `FakeBookHost`)는 시작 S1 덮개를 닫는 단계를 넣는다 |
| PlayMode `Boss/` (신설) | T12 | — |

### 15.10 이전 중 Unity CI 기대 (Orchestrator·QA 판단 기준)

| 구간 | unity-compile | unity-editmode | unity-playmode | 이유 |
|---|---|---|---|---|
| T3·T4 뒤 | 초록 | 초록 | 초록 | 추가만(A3-2) |
| T5 ~ T10 전 | **초록이어야 함** | **초록이어야 함**(Core 시험 = dotnet과 같은 소스) | 빨강일 수 있음(Runtime이 v2 화면 + shim, 6장·S1 덮개·12일) — 게이트 아님 | A3-3 |
| T10 뒤 | 초록 | 초록 | **초록 복구** | T10 수용 기준 |
| T11·T12 뒤 | 초록 | 초록 | 초록 | — |

- unity-playmode가 빨간 구간에 다른 작업(T6~T9)의 QA가 Unity 결과를 읽어야 하면, 실패한 시험이 §15.6 shim 소비 경로(Book·World·Workshop PlayMode)인지 확인해 환경·이전 실패로 분리해 기록한다.
