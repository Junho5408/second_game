# Review — SPIRITDEPTHS-014 (P12 Runtime 기반: 앱 루프·시험 접점·IMGUI 바탕·보드·이벤트 재생·입력·저장 파일·ShotTour·Media)

**RESULT: APPROVED_WITH_WARNINGS** (재리뷰, 2회차)

- base_commit: 93df9ca · branch: worktree-agent-a58bf902f814bffa5
- 2회차 범위: 9e0afcd..fe46300 (d3f4cd2 수정 패스 1, fe46300 상태). 1회차 범위: 93df9ca..73f9282

## 이력
| 회차 | 결과 | 요지 |
|---|---|---|
| 1 | CHANGES_REQUESTED | F1(high) AC-06 시험이 음량 0·실제 재생을 실행하지 않음 · F2 AC-09 "아무 키/클릭"이 매핑된 키·지도 안 클릭에만 동작 · F3 기억된 문 칸이 숨은 생물을 드러냄 · F4 바닥 변형이 장식 흐름이 아닌 고정 체크무늬 · low L1–L8 |
| 2 | APPROVED_WITH_WARNINGS | F1–F4, L1–L6, L7b, L8 해결. L7a는 일부만(W-01), F4는 코드는 맞고 그리는 이름의 시험이 빠짐(W-02) |

## 실행한 검증 (2회차)
| 명령 | 결과 |
|---|---|
| `python3 studio/scripts/check_scope.py SpiritDepths SPIRITDEPTHS-014` | OK |
| `git diff --stat 73f9282 HEAD` | 25 files, +533/−62. 전부 file_scope 안 + 자기 task 파일 + 이 리뷰 보고서 |
| `bash studio/scripts/verify_core.sh SpiritDepths` | PASS 1279/1279 (1회차 1278 + `DS32_HugeNoteLengthsCannotWrapTheBeatSum`; DS30 IdFormat은 TestCase에서 Test로 옮김) |
| `python3 studio/scripts/check_meta.py Games/SpiritDepths/Unity` | OK |

이 환경에서는 Runtime·PlayMode 코드를 Unity로 컴파일하거나 실행하지 못했다. 개발자는 스크래치 Unity 가짜 API로 85개 통과·1개 건너뜀이라고 보고했다. 실제 확인은 CI뿐이다(unity-compile/editmode/playmode/build + screenshots). 새 시험이 쓰는 Core API(`PutSpec.Status/Hp`, `SessionTestHooks.Remove`, `ScenarioBuilder.Door`, `FloorEnteredEvent` 생성자, `GameHost.UpdateSettings`, `Settings(bgm, sfx, fast, full)`)가 있는지는 grep으로 확인했다.

## 1회차 필수 항목 확인
| ID | 상태 | 근거 |
|---|---|---|
| F1 | 해결 | `AppOptions.Audio`로 인라인 DS-32 레시피(sfx_move, sfx_reject)를 넣는다(`GameApp.Init`: `options.Audio != null ? new SoundBoard(go, options.Audio) : FromResources`). 세 조건(켬 / 음량 0 / 장치 없음)으로 실행한다. 음량 0은 `host.UpdateSettings(new Settings(0,0,…))` 뒤 `AttachHost` → `ApplySettings`의 실제 설정 경로를 쓰고, 장치 없음은 AttachHost **뒤에** `ForceUnavailable`을 부른다. 각 실행에서 `PlayCount("sfx_move") > 0`을 단언하고, 켬 쪽은 `ClipCount > 0`·`OneShots > 0`, 나머지는 `OneShots == 0`을 단언한다. 지문·위치·HP·시각이 같다. SoundBoard는 장치를 스스로 감지하지 않으므로(ForceUnavailable만) 배치 모드 CI에서도 켬 쪽 `OneShots`가 늘어난다 |
| F2 | 해결 | `InputFrame.AnyPress`(InputReader: `Input.anyKeyDown`, 마우스 버튼 포함), 6인자 생성자, `InputFrame.AnyKey()`, `With`가 표시를 유지, `AnyInput`에 포함. 시험 `F023_AC09_AnUnmappedKeyOrAClickOffTheMapAlsoStopsTravel`은 Interrupted·위치·시각이 그대로임을 확인한다. `F024_AnyPressAloneIsNotACommand`는 명령이 아님을 확인한다 |
| F3 | 해결 | `open = shade == 2 && …`. 시험 `R004_RememberedDoorDoesNotShowAHiddenCreature`는 문이 Remembered인지 먼저 확인하고, 생물을 없앤 뒤 `CellsPainted`와 픽셀이 같은지 확인한다. 고치기 전 코드에서는 서명이 바뀌어 실패한다 |
| F4 | 해결(시험 보강은 W-02) | `FloorVariants(runSeed, floor, w, h)` = `Seeds.Create(seed, Cosmetic, floor, 0)`, (y, x) 순서, 칸마다 `NextBelow(2)`. `PrepareTerrain`에서 층마다 다시 만들고 `_cellSig`를 초기화한다. `TileName(t, open, variant)`이 `FloorVariant(p)`를 읽는다 |

## 1회차 low 항목 확인
| ID | 상태 | 근거 |
|---|---|---|
| L1 | 해결 | `Delete`: `.bak` → `.tmp` → 대상 순서로 각각 따로 try한다. `.bak`을 못 지우면 대상을 남기고 끝낸다. 시험 2개: 순서 기록과 `.bak` 실패 시 다시 열어도 "current" |
| L2 | 해결 | 토큰을 int로 바꾸기 전에 `q > maxQuarters`면 거부한다. 합은 `long`, `Synth.RenderLoop`의 `q`도 `long`. 1회차 프로브 문자열로 시험한다 |
| L3 | 해결 | `ShowWorld`·`OnEvent`는 음악 id가 null이면 PlayMusic을 부르지 않는다. 주석을 고쳤다. 시험 `L3_EventWithoutMusicKeepsTheCurrentMusic` |
| L4 | 해결 | 시험 안에서 바꿀 앱을 Boot한 뒤 교체·파괴를 단언한다. 이름을 `TestBootReplacesAnExistingApp`으로 바꿨다 |
| L5 | 해결 | 두 시험 끝에 `LogAssert.NoUnexpectedReceived()`. SpriteBank는 전체에서 한 번만 경고하고(`_missingWarned`), 두 fixture 모두 SetUp에서 로그를 내지 않는다 |
| L6 | 해결 | `rd.Id`를 `rd.Obj`보다 먼저 읽어 알 수 없는 키 오류에도 SpriteId가 들어간다(AudioLibrary sounds/tracks도 같다). TestCase는 모두 `SpriteId == "a"`를 단언하고, IdFormat은 따로 `SpriteId == null`을 단언한다 |
| L7a | 일부 | W-01 참고 |
| L7b | 해결 | `AD32_NullSkinIsTheBuiltInPath_Part`. 빠진 부분과 확인 방법(ShotTour board)을 주석에 적었다. 바뀐 스킨의 Release도 단언한다 |
| L8 | 해결 | 두 주석에 text를 넣었다 |
| contract-03 | 결정됨 | `InputMapper.AcceptsGameInput(state)`: RunEnded면 Runtime이 게임 키·클릭·창 키를 Core에 보내지 않는다. Core는 그대로 RunEnded로 거부하므로 GAME_RULES R-029와 어긋나지 않는다. 진행 중 Travel 멈춤과 재생 빨리 감기는 그대로 동작한다. 계약에 적을 것(아래 표) |

## 외부 점검 결과 확인
| ID | 판단 | 근거 |
|---|---|---|
| X-01 | 맞음 → W-01 | UTF `LogScope.ProcessExpectedLogs`는 시험이 끝날 때 그 시험의 모든 로그를 처음부터 훑는다. 그래서 `LogAssert.Expect`보다 먼저 나온 로그도 기대를 채운다. probe Boot도 스크린이 없으면 같은 경고를 남기므로(`GameApp.cs` l.236), 측정하는 Boot의 경고는 확인되지 않는다. 경고는 시험을 실패시키지 않으므로 그 경고가 사라져도 시험은 초록이다 |
| X-02 | 맞음 → W-02 | DS31 시험은 배열과 `FloorVariant(p)`만 본다. `TileName`은 private static이고, P13 타일 그림 전에는 `PlaceholderTile(t, open)`이 두 변형에서 같다. 그래서 TileName이 변형을 무시해도 시험은 초록이다 |

## 경고 (다음 작업에서 처리해도 됨)
| ID | 위치 | 문제 / 영향 | 권장 수정 |
|---|---|---|---|
| W-01 (low) | `Tests/PlayMode/Systems/GameAppTests.cs` `P12_TemporaryEntryStartsARunWhenNoScreens` l.73-80 | AC "경고 한 줄"을 검증하지 못한다. 주석의 "the next Boot logs exactly this warning"과 실제 검사가 다르다. 경고를 프로세스당 한 번으로 바꾸거나 두 번째 Boot 경로에서 빼도 통과한다 | 로그를 내지 않는 방법으로 스크린 설치를 확인한다(예: probe 뒤 `GameApp.Shutdown()`, 또는 설치 여부를 정적으로 묻는 접점). 측정하는 `AppRig.Boot()` 앞뒤로만 `Application.logMessageReceived`를 구독해 `TemporaryEntryWarning` 개수 == 1을 단언한다. 또는 Boot마다 `LogAssert.Expect`를 한 번씩 부른다. 주석을 고친다. P12 파일이므로 이 작업의 다음 수정 기회(Unity CI 실패 수정 등)나 P14 임시 진입 제거 작업에서 처리한다 |
| W-02 (low) | `Scripts/Gameplay/BoardView.cs` `TileName`/`PaintCell`; `Tests/PlayMode/Board/BoardViewTests.cs` `DS31_FloorVariantsComeFromTheCosmeticStream` | 그리는 타일 이름이 변형을 쓰는지 아무 시험도 확인하지 않는다. 예전 체크무늬로 돌아가도 초록이다 | `TileName`을 순수 공개 접점으로 연다(예: `public string TileKeyAt(Pos p)`). 붙인 월드의 Floor 칸마다 `"floor_" + FloorVariant(p)`인지, floor_0과 floor_1이 둘 다 나오는지 단언한다. P13 타일 그림이 들어오면 픽셀 비교로도 잡을 수 있다 |
| W-03 (info) | `Tests/PlayMode/Board/BoardInputTests.cs` `P12_NoGameInputAfterTheRunEnded` | 런을 끝낼 규칙(화상 피해, P05)이 없으면 순수 단언 뒤 `Assert.Ignore`로 끝난다. 그래서 CI 결과에는 "건너뜀"으로 나온다. 순수 부분이 실패하면 실패로 보이므로 문제는 없다 | P05가 합쳐진 뒤 이 시험이 실제로 실행되는지(Ignore가 아닌지) CI에서 확인한다 |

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
### 2회차에 추가된 공개 표면 (위 표에 더할 것)
| 영역 | 추가 |
|---|---|
| IC-18 AppOptions | `AudioLibrary Audio`(null → Resources `Audio/sfx`·`Audio/music`) |
| IC-18 InputFrame | `AnyPress`, 6인자 생성자(…, `bool anyPress`), `InputFrame.AnyKey()`. `AnyInput`에 AnyPress가 들어간다. InputReader는 `Input.anyKeyDown`으로 채운다(F2) |
| IC-18 InputMapper | `AcceptsGameInput(SessionState)`: RunEnded → false(contract-03 결정. `IScreenFlow`에 멤버를 두지 않고 Runtime이 거른다. DECISIONS에 적을 것) |
| IC-18 SoundBoard | `ClipCount`, `OneShots`. `MusicFor`가 null이면 호출하는 쪽이 음악을 그대로 둔다. `PlayMusic(null)`은 명시적인 멈춤이다 |
| IC-18 FileSaveStore | Delete 순서 `.bak` → `.tmp` → 대상. `.bak`을 못 지우면 대상을 남긴다 |
| IC-18 BoardView | `FloorVariantCount`, `static FloorVariants(runSeed, floor, w, h)`, `FloorVariant(Pos)` (ARCHITECTURE §6.1 장식 흐름 사용처) |

## 체크리스트 요약
1. 스펙·AC: F-023 AC-09(아무 키/클릭), F-024 AC-04·06, DS-31 변형, R-004 숨김 모두 충족한다. AC "경고 한 줄"은 동작은 맞지만 시험이 약하다(W-01).
2. 규칙: Core/Media 변경은 파싱 순서와 long 합뿐이다. UnityEngine·IO·Random을 쓰지 않는다. 장식 흐름은 Runtime에서만 읽는다.
3. 경계: `AppOptions.Audio`는 시험 접점이고, null이면 기존 경로다. InputMapper의 RunEnded 거름은 Runtime 표현 층의 결정이고 Core 규칙은 그대로다.
4. null·잘못된 상태: `FloorVariants`는 음수 크기를 거부하고, `FloorVariant`는 범위 밖·층 없음에서 0이다. Delete 실패 경로는 경고로 처리된다.
5. 성능: 변형 배열은 층마다 한 번 만든다(칸당 1바이트). 프레임마다 추가 할당은 없다.
6. 중복: 없음.
7. 회귀: Core 1279 통과. 기존 `InputFrame` 5인자 생성자를 유지했다. Delete 순서를 바꿔도 기존 W3-04 시험의 기대(`.bak` 삭제)는 그대로다.
8. 시험: 1회차의 약한 곳(F1, L4–L7)은 대부분 고쳤다. 남은 것은 W-01·W-02다.

## 결론
필수 항목 F1–F4와 low 항목 L1–L6·L7b·L8이 해결됐다. 남은 W-01·W-02는 시험 강도 문제이고, 코드 동작은 스펙과 맞다. 검증 항목에 `unity-*`가 있고 `qa`가 없으므로 AWAITING_UNITY로 넘긴다. CI의 unity 실행(screenshots 포함)에서 `player/board.png`의 한글 HUD·보드 그림과, PlayMode에서 F1 시험의 켬 쪽 `OneShots > 0`(배치 모드 오디오)을 확인할 것.
