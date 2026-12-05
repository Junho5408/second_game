# Review — SPIRITDEPTHS-014 (P12 Runtime 기반: 앱 루프·시험 접점·IMGUI 바탕·보드·이벤트 재생·입력·저장 파일·ShotTour·Media)

**RESULT: CHANGES_REQUESTED**

- base_commit: 93df9ca · 리뷰 범위: 93df9ca..73f9282 (18050e8 구현, 73f9282 상태)
- branch: worktree-agent-a58bf902f814bffa5

## 실행한 검증
| 명령 | 결과 |
|---|---|
| `python3 studio/scripts/check_scope.py SpiritDepths SPIRITDEPTHS-014` | OK |
| `git diff --stat 93df9ca` | 129 files, +7950/−8. 전부 file_scope 안 + 자기 task 파일. 새 파일·폴더는 모두 .meta가 있다 |
| `bash studio/scripts/verify_core.sh SpiritDepths` | PASS 1278/1278 |
| `python3 studio/scripts/check_meta.py Games/SpiritDepths/Unity` | OK |
| 스크래치 프로브 `/tmp/claude-0/rv-SPIRITDEPTHS-014/probe` (Core.Build 참조) | 마디 길이 2^30 ×4 + 4 → `accepted: tracks=1 notes=5`, `loop samples=44100` (L5 재현) |

Runtime·PlayMode 코드는 이 환경에서 Unity로 컴파일하거나 실행하지 못했다. 아래 Unity API 판단은 코드를 읽고 Origami의 검증된 코드와 비교한 결과다. 실제 확인은 CI(unity-compile/editmode/playmode/build + screenshots)뿐이다.

## Unity 6000.3 API 점검 (tests-unity 렌즈)
문제는 찾지 못했다. 확인한 항목은 다음과 같다.
- **asmdef**: Runtime은 Core만 참조한다. PlayMode는 Runtime·Core·TestRunner와 `nunit.framework.dll`을 참조하고 `UNITY_INCLUDE_TESTS` 제약이 있다. PlayMode 시험이 Runtime의 internal(`KoreanFont`, `ErrorScreenLayer`, `TemporaryEntryLayer`, `AppWiring.Install`, `AppServices` 생성자)을 쓰지 않는 것을 grep으로 확인했다. `ScenarioBuilder`와 `MemorySaveStore`는 Core의 공개 타입이다.
- **KoreanFont**: Origami와 같은 후보 목록이고 같은 `GetOSInstalledFontNames` → `CreateDynamicFontFromOSFont` 순서다. 정적 캐시는 없고(CONV §3) `UiRoot.OnDestroy`가 Destroy한다. ShotTour.Setup은 `_captureScreen &&`로 시작하므로 에디터 시험에서는 글꼴을 만들지 않는다.
- **IMGUI**: `OnGUI`는 `UiRoot` 하나다. GUIStyle은 OnGUI 안에서 `GUI.skin`을 복사해 만든다(EnsureBuiltinStyles). 버튼은 `Press`만 하고 실행은 다음 `ProcessFrame`에서 한다. `DrawTextureWithTexCoords`의 UV는 textureRect / texture 크기로 맞다.
- **Texture2D·Sprite·AudioClip 수명**: 모두 `HideAndDontSave`이고 `Object.Destroy`로 놓는다. BoardView.Destroy, SpriteBank.Destroy, SoundBoard.Destroy를 GameApp.OnDestroy가 부른다. AudioClip은 `AudioClip.Create(id, n, 1, 44100, false)`와 `SetData`로 만든다.
- **ShotTour**: `-origami-shots`, `WaitForEndOfFrame` 뒤 `ScreenCapture.CaptureScreenshotAsTexture`(Origami와 같다), `shots.json`, `Application.Quit(code)`, 감시 시간 180 s. `check_shots.py --games-with-tour`는 `Assets/**/ShotTour.cs`로 이 게임을 고른다. 플레이어 exe 이름은 `buildName: ${{ matrix.game }}`와 같다.
- **PlayMode 패턴**: `[UnityTest]` 코루틴, TearDown의 `GameApp.Shutdown()`, `UnityEngine.Object.Destroy`(CS0104 회피), 경고에는 `LogAssert.Expect`를 쓴다. 오류 로그를 내는 경로는 ShotTour 실패뿐이고 시험에서는 일어나지 않는다.
- 정적 가변 필드는 `GameApp.s_current` 하나다(CONV §3).

## 넘긴 경고 처리 (리뷰 002)
| ID | 처리 | 근거 / 남은 것 |
|---|---|---|
| W3-01 | 예 | `GameKey.Alpha5..Alpha9`, 값 49개. IC-18 갱신 필요(아래) |
| W3-02 | 예 | `UiRoot.BaseFontSize=16`, `Scale`, `FontSizeFor`, `IUiSkin.Get(fontSize)` 의미를 문서화했다. `KoreanFont.TryCreate`는 BaseFontSize로 부른다(동적 OS 글꼴이라 영향 없음) |
| W3-03 | 예 | 임시 진입 시험은 `ScreensInstalled`일 때 Ignore한다. 창 시험은 `IsRegistered`로 Ignore한다. 설치 결과 전체를 단언하지 않는다 |
| W3-04 | 부분 | ③ 실패 시 롤백(시험 있음)과 Delete*가 .bak을 지우는 것(시험 있음)은 했다. 삭제 순서 때문에 되살아남이 아직 가능하다(L1) |
| W3-05 | 예 | `ISaveFileSystem` 접점, 대상 경로에 폴더를 둔 시험(root에서도 실패) |
| W3-08 | 예 | `Press(UiItem)`과 `RunPendingPress`(참조로, 다시 만들었으면 Kind+Rect+Name+Text로 찾음), 같은 이름의 보이는 버튼 경고. 문서·계약 갱신 필요 |

## 사전 검토 결과 처리
21건을 모두 코드에서 다시 확인했다. 기각한 것은 없다. 합치거나 등급을 바꾼 것은 다음과 같다.
- contract-01 = correctness-03 = tests-unity-01 → **F1**(high). AC-06은 이 작업의 M1 수용 기준이고, 그 시험이 주장하는 것을 확인하지 않는다.
- correctness-01 → **F2**(medium). correctness-02 → **F3**(medium). contract-02 → **F4**(medium).
- contract-07(a)와 tests-unity-04(= contract-07(b))는 L7로 합쳤다.
- contract-03, 04, 05, 06, 08, 09는 계약 갱신 항목이다(아래 표). contract-03은 low로 둔다. 런 종료 뒤의 입력이 RunEnded 거부(로그 + 거부음)가 되는 것은 F-024의 거부 규칙과 맞고, P14에는 우회로가 있다.

## 필수 수정 (CHANGES_REQUESTED 근거)

### F1 (high) — F-024 AC-06 시험이 음량 0 조건을 한 번도 실행하지 않고, "소리 켬" 쪽도 소리를 내지 않는다
- 위치: `Tests/PlayMode/Systems/SoundBoardTests.cs` `F024_AC06_ResultsAreTheSameWithSoundOffOrUnavailable` / `RunSequence`. 관련 코드는 `Scripts/Systems/GameApp.cs` `AttachHost` → `ApplySettings`(l.176-187, 335-342).
- 문제: `RunSequence`는 `sound(app.Services.Sound)`(SetVolumes(0,0))를 먼저 부르고 그다음에 `Room(app)`을 부른다. `Room`은 `AppRig.Attach` → `GameHost.Attach(s, new MemorySaveStore())`를 거친다. profile이 null이라 `new Profile()`이 되고 설정은 Settings.Default 80/80이다. 이어서 `AttachHost` → `ApplySettings` → `Sound.SetVolumes(80, 80)`이 0/0을 덮어쓴다. 그래서 두 실행의 차이는 `ForceUnavailable` 하나뿐이다. 또 Resources에 `Audio/sfx`·`Audio/music`이 아직 없어서(P13 전) 두 실행 모두 `Clip()` → `Fail()`로 끝난다. `AudioClip.Create`와 `PlayOneShot`까지 가지 않는다. `PlayCount` 단언도 없다.
- 영향: M1 AC-06("음량 0 또는 장치 없음에서도 같은 결과, 오류 없음")이 검증되지 않은 채 통과한다. `_sfxVolume <= 0f` 경로를 깨거나 재생 경로가 규칙에 영향을 주게 바꿔도 시험은 초록이다.
- 수정:
  - 소리 조건은 호스트를 붙인 **뒤에** 적용한다(`Room` 다음에 `sound(...)`). 또는 `GameHost.Attach(s, store, profile)`에 설정이 (0, 0, …)인 Profile을 넘겨 실제 설정 경로를 쓴다.
  - 세 가지(기본 / 음량 0만 / 장치 없음만)로 돌리고 지문·위치·HP·시각이 같음을 단언한다. 각 실행에서 `PlayCount("sfx_move") > 0`도 단언한다.
  - "켬" 쪽이 실제로 합성·재생되게 한다. 예: `AppOptions`에 AudioLibrary 접점을 두고 시험의 인라인 레시피를 넣는다(계약 갱신에 적을 것). 이것을 하지 않으면 시험 이름을 `_Part`로 바꾸고, 빠진 부분(실제 클립 재생)과 그것을 맡을 작업을 주석에 적는다. 배치 모드 CI에 오디오 장치가 없으면 재생 경고가 날 수 있으니, 실행해서 확인할 것은 "오류 로그 없음"이다.

### F2 (medium) — F-023 AC-09 "아무 키/클릭으로 멈춤"이 매핑된 키와 지도 안 클릭에만 동작한다
- 위치: `Scripts/Systems/InputReader.cs` `Read`(키 비트는 l.18-36, 클릭은 l.44-58만), `InputFrame.AnyInput`(l.53), `GameApp.ProcessFrame`(l.131-138, 160-165).
- 문제: GameKey가 아닌 키(M, K, Shift, Backspace, Shift 없는 '.' 등), 지도 밖 클릭(작은 지도나 가운데 정렬된 지도 둘레의 검은 여백), Label이 아닌 UI(Panel) 위의 클릭은 `AnyInput == false`가 된다. 그러면 `Host.Continue()`가 불려 Travel/Rest가 계속된다.
- 영향: 스펙(F-023 AC-09, ARCHITECTURE §4.5 "아무 키/클릭")을 어긴다. 플레이어가 멈추려고 누른 입력이 무시된다. PlayMode 시험은 Space와 지도 안 클릭만 쓰므로 이것을 잡지 못한다.
- 수정: InputFrame에 "이 프레임에 아무 키·마우스 버튼이 눌림" 표시를 추가한다(`Input.anyKeyDown`은 마우스 버튼도 포함한다). `AnyInput`에 넣고, ClickCell은 보드 명령에만 쓴다. 팩토리를 하나 추가하고(예: `InputFrame.AnyKey()`) IC-18에 적는다. 시험: 그 표시만 있는 프레임과 지도 밖 클릭이 Travel을 멈추고 시각·위치가 그대로인지 확인한다.

### F3 (medium) — 기억만 된(지금 보이지 않는) 문 칸이 숨은 생물 때문에 열린 문으로 그려진다
- 위치: `Scripts/Gameplay/BoardView.cs` `PaintTerrain`(`bool open = t == Tile.Door && w.CreatureAt(p) != null;`)
- 문제: shade 1(기억)인 칸에서도 지금 생물이 있는지로 open을 정한다. open은 칸 서명(sig)에 들어 있으므로 숨은 야생이 문에 들어오거나 나갈 때마다 그 칸을 다시 칠한다.
- 영향: 보이지 않는 생물의 위치가 드러난다. GAME_RULES R-004(기억 칸은 생물 위치를 갱신하지 않음)와 BoardView 주석의 "보이지 않는 것을 드러내지 않음"을 어긴다.
- 수정: `bool open = shade == 2 && t == Tile.Door && w.CreatureAt(p) != null;`. 시험: 기억만 된 문 칸에 야생을 두면 `CellsPainted`와 픽셀이 변하지 않아야 한다.

### F4 (medium) — 바닥 변형이 장식 흐름을 쓰지 않고 고정된 체크무늬다
- 위치: `Scripts/Gameplay/BoardView.cs` `TileName`(`((p.X * 7 + p.Y * 13) & 1)`).
- 문제: DS-31("floor_0, floor_1 — 장식 흐름으로 고름")과 ARCHITECTURE §6.1(장식 흐름 `(runSeed, Cosmetic, a = N, 0)`, Runtime 전용, 타일 변형)과 다르다. 7과 13이 홀수라 결과는 `(X+Y)&1`이고, 모든 층·런에서 같은 체크무늬다. `StreamKind.Cosmetic`을 쓰는 곳이 Scripts/에 없다.
- 영향: 규칙에는 영향이 없다. 계약을 어기고, P13의 바닥 그림이 들어오면 체크무늬가 눈에 띈다. 이 파일은 P12 소유라 나중 작업이 고칠 수 없다.
- 수정: `PrepareTerrain`에서 층마다 `Seeds.Create(w.Run.Seed, StreamKind.Cosmetic, f.Number, 0)` 흐름으로 칸별 변형 배열을 (y, x) 순서로 한 번 만든다(`Below(2)`). `TileName`과 `TilePixels`는 그 배열을 읽는다. 캐시 키에 변형 번호가 들어가므로 지금 구조를 그대로 쓸 수 있다. 시험: 같은 시드와 층이면 같은 배열이 나오고, 방 하나에 두 변형이 모두 나온다.

## 같은 수정 패스에서 고칠 것 (low)
| ID | 위치 | 문제 / 영향 | 수정 |
|---|---|---|---|
| L1 (correctness-04) | `FileSaveStore.Delete` l.182-195 | 대상을 먼저 지우고 `.bak`을 나중에 지운다. 이 두 동작이 try 하나에 있다. `.bak` 삭제가 실패하면 다음 시작 때 Recover가 지운 저장을 되살린다(W3-04가 막으려던 경우) | 순서를 `.bak` → `.tmp` → 대상으로 바꾸고 각각 따로 try한다. FaultyFileSystem으로 시험한다 |
| L2 (correctness-05) | `Core/Media/AudioLibrary.cs` 마디 합(int), `Synth.RenderLoop`의 `q` | 아주 긴 음 길이로 int가 넘쳐 DS-32 "박 합 = bars × beatsPerBar" 검사를 통과한다(프로브로 재현) | 토큰을 읽을 때 길이가 전체 박보다 크면 거부하거나 long으로 더한다. SynthTests에 그 문자열을 넣는다 |
| L3 (correctness-06) | `SoundBoard.MusicFor`·`OnEvent`, `GameApp.ShowWorld` | 주석은 "null → 바꾸지 않음"인데 호출하는 쪽이 `PlayMusic(null)`을 불러 음악을 멈춘다(MusicId가 없는 지역, BossMusicId null) | null이면 PlayMusic을 부르지 않는다. 또는 문서를 "null이면 멈춤"으로 고친다. 시험으로 고정한다 |
| L4 (tests-unity-02) | `BootstrapTests.TestBootReplacesTheBootstrapApp` | 앞 시험들의 TearDown이 Bootstrap 앱을 이미 없앴으므로 `before`는 늘 null이다. 실패할 수 없는 시험이다 | 시험 안에서 바꿀 앱을 직접 Boot한 뒤 교체를 단언한다. 또는 주석을 바로잡는다 |
| L5 (tests-unity-03) | `UiRootTests.W3_08_DuplicateVisibleButtonNamesWarnOnce`, `SpriteBankTests.P12_MissingPicture…` | 두 번째 경고는 단언하지 않는다. 가드를 지워도 시험이 통과한다 | 끝에 `LogAssert.NoUnexpectedReceived()`를 넣는다 |
| L6 (tests-unity-05) | `PixelArtLibraryTests.DS30_SpriteErrorsNameTheSpriteAndRow` | row = -1인 6개 경우에 SpriteId 단언을 건너뛴다 | IdFormat 말고는 모두 `SpriteId == "a"`를 단언한다. IdFormat에는 따로 기대값을 둔다 |
| L7 (contract-07, tests-unity-04) | `GameAppTests.P12_TemporaryEntryStartsARunWhenNoScreens`, `UiRootTests.AD32_NullSkinIsTheBuiltInPath` | (a) AC "경고 한 줄"을 단언하지 않는다. (b) 필드에 null을 넣고 다시 읽기만 해서 내장 스타일 경로를 확인하지 않는다 | (a) Boot 전에 `LogAssert.Expect(LogType.Warning, GameApp.TemporaryEntryWarning)`(screens 가드는 그대로). (b) `_Part`로 바꾸고 ShotTour board.png로 확인한다고 주석에 적는다. 또는 `StyleFor(UiItem)` 순수 접점을 두고 null 스킨·null 반환·예외 세 경우를 시험한다 |
| L8 (contract-04) | `UiRoot` 클래스 주석 l.13, `RunPendingPress` 주석 | 다시 만든 항목을 찾는 조건에 Text가 들어 있는데 주석에는 없다 | 주석에 Text를 넣는다 |

## 계약 갱신 필요 (Orchestrator → architect: INTERFACE_CONTRACTS IC-17/IC-18, CODING_CONVENTION §3)
대부분 문제가 없는 추가다. **굵게** 쓴 것은 뒤 작업(P13·P14·P15)을 묶으므로 먼저 적는다.
| 영역 | 추가·변경 |
|---|---|
| IC-18 GameKey | `Alpha5..Alpha9`(W3-01). 그 뒤 값들이 밀린다(KeyBits는 메모리에서만 쓰므로 문제없음) |
| IC-18 InputFrame | F2를 고칠 때 생기는 "아무 입력" 표시와 팩토리. `InputReader`는 Label을 클릭 통과로 둔다(contract-05). **P14 HUD 글자가 클릭을 막으려면 Panel 안에 둬야 한다** |
| IC-18 UiRoot / IUiSkin | `Press`/`HasPendingPress`/`RunPendingPress`(W3-08; IC-18 `Click` 주석·CONV §3·AD-32의 "이름만 기억"을 고칠 것), `BaseFontSize`/`FontSize`/`Scale`/`FontSizeFor`/`RefWidth`/`RefHeight`/`MinScale`, `IUiSkin.Get`의 fontSize = 이미 배율을 적용한 값, `IconSource`, `Unregister`, `Layers`, `HitTest`, `OnGuiPasses`. **P14에 `UiRoot.Scale == UiLayout.Scale` 시험(AD-25 다섯 크기)을 넣을 것** |
| IC-18 GameApp / AppServices | `ObjectName`, `TemporaryEntryWarning`, `BoardPose`, `CameraRig`, `FramesProcessed`, **`StartTemporaryRun`**, `DescribeState`, **`AppServices.Store`**. **설정을 다시 적용하는 경로가 없다**(contract-06). `ApplySettings`가 private이라 P15 설정 창이 `Sound.SetVolumes`와 `Player.MoveSeconds`를 직접 맞춰야 한다. 공개 `GameApp.ApplySettings()`나 계약 문구가 필요하다 |
| IC-18 IScreenFlow | 게임 화면 입력 여부(contract-03): 결과 화면에서 키를 누르면 RunEnded 거부와 창 키가 동작한다. `AcceptsGameInput` 같은 멤버를 둘지, P14가 `CloseRun`으로 처리할지 정할 것 |
| IC-18 WindowHost | `Get`/`IsRegistered`/`Close`/`AnyOpen`/`HandleInput`. **`Register`는 같은 id가 두 번이면 InvalidOperationException** |
| IC-18 InputMapper | `DirectionOf`/`TryWindow`/`Map`/`ClickCommand`/`OnStairs`. **창 키 고정: I=Bag, P=Party, L=Log, Esc=EscMenu, X=Cursor, 오른쪽 클릭=Info(arg Pos)** — P15가 의존한다 |
| IC-18 SoundBoard | **`SfxFor`(이벤트 → 효과음 표 하나, P15 AC-07이 단언함)**, `MusicFor`, `PlayCount`, `ForceUnavailable`, `SetVolumes`, `BeginStep`, `CurrentMusic`, `Library` |
| IC-18 FileSaveStore | `FileSaveStore(string, ISaveFileSystem)`, 공개 `ISaveFileSystem`·`DiskSaveFileSystem`, `DefaultRoot()`, `PathOf`, `WarningCount`, `FailureCount`, `RunName`/`ProfileName`/`EditorFolder`. Delete*는 `.bak`·`.tmp`도 지운다(W3-04) |
| IC-18 기타 공개 타입 | `ShotPose` 생성자, `ShotTour.LogPrefix/Entry/Report/IsDone/Result/OutputDirectory`, `EventPlayer.Clear/WorldSource/StepStarted/EventStarted/StepFinished/StepsFinished`와 클립 상수, BoardView 조회 멤버(`ShadeAt`, `IsCreatureShown`, `CreatureSprite`, `CreaturePosition`, `CellCenter`, `FocusPoint`, `Map*`, `CellsPainted`, `TerrainTexture`, `BeginMove`…), `CameraRig`, `CellShade`, `SpriteBank`, `ContentBoot`, `InputReader`, `PixelFont` |
| IC-17 Media | `PixelSprite.PaletteKeys`; `PixelArtLibrary.ParseNamed/ParseColor/Shade/MaxSize/MaxFrames`; `SpriteKeys.CreaturePhase2/Trap/Ui/DewTemplate/CharmTemplate/TileNames/UiNames`. **`SpriteKeys.Tile`의 첫 인자는 지역 id가 아니라 팔레트 id다**(지금은 값이 같음). `MediaException(File, SpriteId, Row, Detail)`. SpriteId에는 소리·곡 id도 들어가므로 P13 전에 `ItemId`로 이름을 바꾸는 것을 권한다. SoundRecipe/SoundLayer/MusicTrack/MusicVoice/MusicNote/Waveform 멤버. `AudioLibrary.TryGetSound/TryGetTrack`, `Parse(null, …)`는 빈 목록. `Synth.NoteAttack/NoteRelease`. `MediaValidator.RequiredSpriteIds/RequiredMusic/RequiredSounds`, 크기 상수, `Validate(null)`은 ArgumentNullException |

## 체크리스트 요약
1. 스펙·AC: 대부분 충족한다. F-023 AC-09는 일부만 구현됐고(F2), F-024 AC-06은 검증되지 않았다(F1). DS-31 변형(F4)과 R-004 숨김(F3)에서 어긋난다.
2. 규칙: Core/Media에 UnityEngine·IO·시계·Random이 없다. Runtime은 표현만 맡는다. `Time.deltaTime`은 Update 한 곳에서만 읽는다. 정적 상태는 Current 하나다.
3. 경계: AppWiring partial이 설치 진입점이고 Systems는 UI를 참조하지 않는다. 잘 지켜졌다.
4. null·잘못된 상태: Boot(null), AttachHost(null), 콘텐츠 오류 화면, 소리·그림 없음, 장치 없음이 모두 처리된다.
5. 성능: 지형은 바뀐 칸만 다시 칠한다. 문자열은 상태 키로 캐시한다. `WindowHost.HandleInput`은 프레임마다 List를 할당하지만(창이 열렸을 때만 정렬함) 무시할 만하다.
6. 중복: `UiRoot.Scale`이 P14 `UiLayout.Scale`의 식을 복제한다(W3-02가 요청한 것이므로 시험으로 고정할 것).
7. 회귀: Bootstrap 한 줄과 README만 바꿨다. 기존 Core는 그대로다(1278 통과).
8. 시험: Media 85개, PlayMode가 넓게 덮는다. 약한 곳은 F1, L4–L7이다.

## 결론
F1(M1 AC 시험 결함)과 F2–F4(스펙·계약과 다른 동작)는 모두 P12 범위 안에서 작게 고칠 수 있다. 다만 P12 파일은 뒤 작업이 고칠 수 없으므로 지금 고쳐야 한다. L1–L8도 같은 패스에서 고치는 것을 권한다. 계약 갱신 표는 Orchestrator가 architect 작업으로 넘긴다. 고친 뒤 CI의 unity 실행(screenshots 포함)에서 `player/board.png`의 한글 HUD와 보드 그림을 다음 리뷰에서 확인한다.
