# Review: SPIRITDEPTHS-064: 연출 WP4 (이벤트 가시화·효과음 연결) + 073 W-4 도우미 합침 + HoldsClips 규칙

- Reviewer: code-reviewer (round 1)
- Base: 6a5eebe → HEAD bb0746d (5f812b5 DS-33/검사, 79a8760 runtime, ac782ac·534e7a5 PlayMode 시험, bb0746d task)
- **Result: CHANGES_REQUESTED**. 064가 맡은 계약 접점(`BoardView.ShowGrid`·IC-21k Grid 단계)이 빠졌고, 작업 AC 1·2·3의 핵심 시험이 비어 있거나(재생 경로 없는 P-38 열거, P-37 AC-01 후반, 코드 구슬 대체) 동어반복(P-29 slowed/hasted)이며, 출하 그림에 기대는 전제 시험 2개가 065·069 착지 시 깨진다.

## 검증

| 명령 | 결과 |
|---|---|
| `check_scope.py SpiritDepths SPIRITDEPTHS-064` | OK |
| `verify_core.sh SpiritDepths` | PASS 3556/3556 |
| `check_meta.py Games/SpiritDepths/Unity` | OK |
| `git diff 6a5eebe --stat` | 58 files, +6506 / −158. 모두 file_scope 안 |
| 이름 충돌 스캔(diff의 `Object.`·`Random.`·`CursorMode.`) | 모두 `UnityEngine.Object.Destroy`로 정규화. 충돌 없음 |
| `?.`/`??`를 Unity 객체(R/Go/Sprite/Texture/gameObject…)에 쓴 곳(Scripts diff 패턴 스캔) | 없음 |
| 시험 assert API(새/바뀐 PlayMode 시험) | AreEqual·AreNotEqual·Greater·GreaterOrEqual·Less·LessOrEqual·IsTrue·IsFalse·IsNull·IsNotNull·CollectionAssert.* — 모두 W-03 허용 목록 안 |
| 픽셀 AC | P-37은 `ComposeRegion`(AD-78) 사용 — OK |
| 073 W-4 도우미 합침 | `FxRig.ClipLessArtWith/BootWithArt` → `ShippedArt.ClipLess/BootWith/BootClipLess` 하나로. 옛 이름 참조 0, `FxRig.Start(art:, clipLessArt:)`는 ShippedArt로 위임 — OK |
| HoldsClips 규칙 | 새 장면 `tall_grass`는 붙잡은 클립 없음(HoldsClips 불필요, 주석 명시), 시험 `TerrainFxTests`가 `ShotTour.PreparePose`를 거침 — OK |
| 공개 제거 | 없음(`GhostCount`·`TakesAll`·`CuesFor`는 본문만 바뀜, `EventPlayer`는 partial). 유일한 비-덧붙임: `ClipPlanner.Timing(string, int distance, …)` → `float distance` |
| Unity | 여기서 불가. PlayMode는 개발자의 stand-in 하니스(578/0/4)뿐 — unity-* CI가 판정 |

## 필수 수정 (CHANGES_REQUESTED)

### F-1 (high) `BoardView.ShowGrid`와 IC-21k Grid 단계 누락 — contract-01
- 위치: `Scripts/Systems/AppSettings.cs:21-22`(Apply), `Scripts/Gameplay/BoardView*.cs`(멤버 없음).
- 문제: IC-21g(INTERFACE_CONTRACTS:4232 "064가 속성만 만든다"), IC-21k(:4372 "064가 속성과 이 단계를 함께 더함 — 066·067 병렬 전에 있어야 하므로"), ARCHITECTURE P-40 행 "064(속성), 066(그림)", §14.5(066·067은 접점 시그니처를 바꾸지 않는다). 코드에는 AppSettings.cs:9 주석만 있다. 개발자 메모 "P-40 left to 066/068"은 계약과 어긋난다 — 그림만 066 몫.
- 영향: 066∥067 병렬이 막히거나 둘 중 하나가 금지된 접점 변경을 해야 한다.
- 수정: `public bool ShowGrid { get; set; }`(값 보관만)를 BoardView에, `AppSettings.Apply`의 HoldToWalk 다음에 `if (s.Board != null) s.Board.ShowGrid = x.Grid;`. PlayMode 시험: `Settings.WithGrid(true)` 프로필로 부팅/attach → `Board.ShowGrid == true`, `WithGrid(false)`를 `AppSettings.Apply` → false.

### F-2 (high) P-38 AC-01/작업 AC 2가 재생 경로를 보지 않음 + 층 도착 뒤 소리 유실 — tests-unity-01, contract-04
- 위치: `Tests/PlayMode/Systems/SfxCatalogueTests.cs:181-225`; `Scripts/Gameplay/ClipPlanner.cs:264-270, 501-503`; `Scripts/Gameplay/ClipSounds.cs:77`.
- 문제: 두 "열거" 시험은 순수 `SfxTable.For`만 부른다. P-38 AC-01은 "행마다 그 이벤트를 만드는 시험 장면에서 소리 id가 요청된다", 작업 AC는 "plays its sound". 플래너 → 클립 → ClipSounds → `SoundBoard.Requests` 경로는 행별로 확인되지 않는다(사전 리뷰 변이: ClipSounds에서 Knot/Identify/Light/StatusRemoved 큐 삭제 → 578/0 그대로). 실제 경로 결함도 있다: `FloorEntered`가 `Close()` 후 Stage "floor" 클립을 만들고, 그 뒤의 IsSilent 이벤트(예: GuideTracker가 같은 StepResult 끝에 붙이는 `GuideTriggered` G11 보스층)는 `Last()` = Stage 클립에 붙는다. ClipSounds는 Stage 클립을 통째로 건너뛰므로 `sfx_ui_toast`(§9.2 행 48)가 요청되지 않는다.
- 수정: (a) ClipPlanner에서 Stage 클립 뒤의 비-무대 이벤트는 자기 0초 overlay 클립으로(또는 ClipSounds가 Stage 클립의 FloorEntered/RunEnded 이외 이벤트 큐는 재생). (b) 재생 열거 시험: §9.2 행마다 그 이벤트를 담은 StepResult를 `rig.Player.Enqueue`/`FxRig.Outside`(또는 시나리오)로 재생 → `Settle` → `RequestsOf(id) == 1`(소리 없음 행/보이지 않음 V행은 효과음 요청 0). 2/2b(TransitionDirector), 22/35(창 소리), 45(패배 무대)는 그 호스트의 요청으로 확인. (c) 보스층 하강 + 안내 켬 → `sfx_ui_toast` 1회 시험. 기존 SfxTable 시험은 단위 시험으로 남기되 P-38 AC-01 이름은 재생 시험에 붙인다.

### F-3 (high) P-37 AC-01 후반("줄 5 이상에는 앞 잎 픽셀이 없다") 미검증 — tests-unity-02
- 위치: `Tests/PlayMode/Board/TerrainFxTests.cs:386-396`.
- 문제: 가리는 줄 경계를 명세의 5가 아니라 `BoardView.FrontLeafRows`에서 읽고, 위쪽 줄은 `above > 0`만 단언한다. 변이 FrontLeafRows = 8도 통과.
- 수정: 리터럴 5. 줄 5..15는 같은 생물·같은 대기 장면을 맨바닥 칸에 그린 합성과 픽셀 단위로 같다고 단언(또는 잎 렌더러를 끈 합성과 비교).

### F-4 (high) 출하 그림에 기대는 "없음" 전제 시험 2개 — contract-03, tests-unity-04
- 위치: `Tests/PlayMode/Board/FlightTests.cs:198-200`(`P31_TheOrbFallsBackToACodeOrb`), `TerrainFxTests.cs:376-378`(`P37_AC01_FrontLeavesHideTheFeet`).
- 문제: `FxRig.Start(...)`가 출하 Resources로 부팅한 채 `fx_orb_fire`, `tile_<palette>_grass_front_0` 부재를 전제로 단언. 065(fx.json)·069(tiles.json)가 그림을 내면 이 시험들이 빨개지는데 두 작업 모두 이 파일을 고칠 수 없다. "art-presence 시험은 clip-less 그림 주입" 규칙(062/073) 위반.
- 수정: 둘 다 `FxRig.Start(..., clipLessArt: true)`; 전제 assert는 가드로 유지.

### F-5 (medium) P-29 AC-01 slowed/hasted 단언이 동어반복 — contract-05
- 위치: `Tests/PlayMode/Board/StatusFxTests.cs:112, 127`; `BoardView.Status.cs:104-108`.
- 문제: `IdleCycleNow = IdleCycle / StatusTempo`라서 실제 프레임 시계(`a.IdleTime += dt * tempo`, BoardView.cs Tick)를 보지 않는다. `* tempo`를 지워도 녹색 — 작업 AC 1("fails without it") 미충족.
- 수정: 0.05초 단위로 ~8.5초 진행하며 `IdleFrame(id)` 변화 시각을 기록, slowed 주기 4.0초(±1프레임)·1장 1.0초, hasted 주기 1.0초를 단언.

### F-6 (medium) 코드 구슬 대체가 실제로 검증되지 않음 — tests-unity-03
- 위치: `FlightTests.cs:197-205`, `BoardView.Moments.cs:52`(`OrbShown` = `_flight.R.enabled`), `:272`(OrbSprite 대체).
- 문제: 대체가 null을 돌려도 7개 P31 시험 모두 통과(사전 변이). 작업 AC 3 "missing fx sprites fall back gracefully"가 미검증.
- 수정: `SetFlightTime(0.1f)`에서 구슬 렌더러의 sprite가 non-null 4×4임을, 더 좋게는 `ComposeRegion`으로 가운데 2×2 #FFFFFF·테두리 불 밝은 색(P-31 명세 색)을 단언.

### F-7 (medium) Fleeing → Hunting에도 "!"와 `sfx_alert` — correctness-1
- 위치: `Scripts/Gameplay/EventPlayer.Moments.cs:203`, `Scripts/Systems/SfxTable.cs:355`(IsAlert).
- 문제: P-30 "알아챔: Hunting으로 바뀔 때(Sleeping·Wandering·Investigating에서)", "도망(Fleeing)은 아이콘 없음". 코드는 `From != Hunting`. Core는 `WildBrain.UpdateFlee` → `Perception.BecomeHunting`으로 AiStateChanged(Fleeing, Hunting)를 실제로 낸다 → 시야 안에서 도망 시간이 끝난 야생이 새 "!"+경보음.
- 수정: 두 곳 모두 `ai.To == Hunting && (From == Sleeping || From == Wandering || From == Investigating)`(IsAlert의 보스 깨어남 제외는 유지). AiStateChanged(Fleeing, Hunting) → emo 없음·`sfx_alert` 요청 0 시험.

### F-8 (medium) P-45 쌍 검사가 DS-31 유지 타일 9종을 빠뜨림 — contract-02
- 위치: `Core/Media/MediaValidator.cs:402-425`(CheckRegionPairs).
- 문제: P-45 AC-01 [Core] "같은 역할의 이끼·가마 타일 쌍마다" 1:1 팔레트 교체 불가. 검사는 `TileNames3D` 61조각과 물 시트만 비교한다. floor_0/1, grass_tall/short, stairs_up/down, spring, spring_dry, ash도 지역 70조각에 들어가고 P-45 표가 지역별로 다른 그림을 정한다. 지금 출하 tiles.json의 이 쌍들은 모두 팔레트 교체 — 069 뒤 두 세트가 다 차도 검사가 거짓 통과한다. ARCHITECTURE P-45 행이 검사를 064에 둔다.
- 수정: 두 세트가 완비일 때 `SpriteKeys.TileNames`에서 대체 재료(wall, door_closed, door_open, water)를 뺀 9종 쌍도 비교. 시험: 세트 조각은 다르지만 `tile_moss_floor_0`/`tile_kiln_floor_0`이 팔레트 교체 → P-45 오류 1건. (069가 이 9종을 지역별로 다시 그려야 한다는 기록은 Orchestrator가 DECISIONS에.)

### F-9 (medium) 걸음을 재생하는 P-62 시험 2개가 지문 검사로 끝나지 않음 — contract-06, tests-unity-05
- 위치: `SfxCatalogueTests.cs:307-326`(`P62_ChoiceWindowOpenSound`), `:332-365`(`P62_AC01_HudButtons`).
- 문제: CODING_CONVENTION:156. ChoiceWindowOpenSound는 `rig.Outside(GiveExp)`, HudButtons는 `Ui.Click`으로 기다림·찾기·쉬기 명령(자동 쉬기 포함)을 낸다. HudButtons의 명령은 FxRig의 Issued/_replay에 기록되지 않아 assert만 붙여서는 안 된다.
- 수정: 앞의 것은 `rig.Settle(); rig.AssertRulesUnchanged();`. HudButtons는 `FxRig.Click(name)`(Press처럼 Router.LastIssued 전후 비교 → Issued·_replay에 추가, 자동 쉬기 연속 포함)을 만들고 끝에 지문 검사.

### F-10 (low, 필수) 유클리드 거리 변경을 구별하는 시험 없음 — contract-08, tests-unity-08
- 위치: `FlightTests.cs:66-69`, `ClipPlanner.cs:154-158`.
- 문제: 변경 자체는 P-31 "유클리드 거리(칸)/12"·§1.9 "MoveUsed.TargetCell, 없으면 첫 명중 대상"과 맞다(허용). 그러나 시험 대상이 모두 주인공과 같은 줄이라 체비쇼프로 되돌려도 녹색 — AC 1.
- 수정: 대각 사례(주인공 (2,3), 야생 (4,5)) → 비행 2√2/12 = 0.236초 ±1/60 단언.

### F-11 (low, 필수) P-36 AC-01의 자기 경로(쓰러지며 떨어뜨림, Loot) 미검증 — contract-07
- 위치: `TerrainFxTests.cs:299-330`(`P36_AC01_ItemDrop`).
- 문제: AC는 쓰러지는 야생이 떨어뜨리는 아이템(0.135초 8 ap 위, 0.27초 제자리 + 그 프레임 `sfx_item_land`). 시험은 주인공 `Command.Drop`만 쓴다. Loot ItemPlaced는 faint 클립에 들어가 BeginDrop·0.27초 큐가 그 클립 시작 기준으로 돈다(EventPlayer.Moments.cs:199) — 다른 경로.
- 수정: 보이는 칸에서 전리품을 가진 야생을 쓰러뜨리는 사례 추가(또는 교체): 떨어뜨림 시작 기준 0.135초·0.27초 높이와 0.27초 프레임의 `sfx_item_land` 정확히 1회.

### F-12 (low, 필수) 넓은 sfx_ui_* 예외와 틀린 행 번호 — contract-09, tests-unity-10
- 위치: `Tests/PlayMode/Board/FloatingTextTests.cs:284-286`, `Tests/PlayMode/Systems/SoundBoardTests.cs:77-78`.
- 문제: P13_AC07 예외는 행 48(GuideTriggered → `sfx_ui_toast`)만 정당한데 `sfx_ui_*` 전체를 건너뛴다. SoundBoardTests의 `sfx_teleport` 기대는 §9.2 행 4로 옳지만 주석이 "row 16"(CreatureRevived), 메시지 "not a step"이 오해를 부른다.
- 수정: `rid == "sfx_ui_toast"`만 제외. 주석 "row 4", 메시지 "a teleport has its own sound".

## 경고 (같은 수정 회차에서 고치길 권함)

- **W-1 (low) 얼어붙은 생물의 run 클립이 끝나지 않음** — correctness-2. `BoardView.Effects.cs:320, 925`: run의 `ClipTime += dt * Tempo(a)`인데 Tempo = 0(잠·얼음)이면 `ClipTime >= RunLinger`에 영영 닿지 않는다. 주인공이 잠든 동료와 자리 바꿈(MovementRules는 얼음만 막음) → 잠 동안 run 그림에 멈춤(P-29 "0번 장에서 멈추고" 위반). 머무름은 비스케일 dt로, 또는 Tempo == 0이면 EndRun/Tick에서 run 클립을 끝내 대기 0번 장으로.
- **W-2 (low) 램프 되살림의 `sfx_revive`가 0.30초 이름** — correctness-3. `SfxTable.cs:208`: 0.90초 클립(쓰러짐 0.30 + 되살림 0.60)인데 소리는 0.00초. BeginRevive·금빛 번쩍임은 0.30초. 클립의 쓰러짐 오프셋을 지연으로(다른 클립 안 시간처럼 스케일) + MomentTests에 0.30초 단언.
- **W-3 (low) 보이는 가시 함정의 주인공 경고음이 0.05초 이름** — correctness-4. `ClipSounds.cs:54`/`SfxTable.cs:415`: `InAttackClip`이 전투 종류만이라 trap 클립의 HpChanged 경고음이 atImpact = false. HP 숫자·빨간 번쩍임은 ImpactMoment "trap" 0.05초(P-35). trap 클립(ImpactAt ≥ 0)도 impact 큐로.
- **W-4 (low) Core 시험의 직접 파일 I/O** — tests-unity-06. `Tests/EditMode/Core/MediaData/ArtDataTests.cs:39-72`가 임시 폴더에 File/Directory 입출력(CODING_CONVENTION §2: TestContent만). `LoadArt(Func<string,string>)`에 메모리 reader를 넘기면 된다.
- **W-5 (low) 기대값을 제품 상수에서 읽음** — tests-unity-07. FlightTests 79-91, MomentTests 68·100-104·137·146·212·247, TerrainFxTests 180·241·438-439, StatusFxTests 152·297 (`ClipPlanner.BoltCast/BoltEnd/…`, `EventPlayer.*FlashPeak`, `BoardView.StairsSparkles/LeafSwaySeconds/MaxZ/JitterEvery`). 지금 값은 명세와 일치하지만 §2 "기대값은 명세의 숫자를 리터럴로". 리터럴로 바꾼다.
- **W-6 (low) 진화 시험의 "버린 버퍼에서 명령 없음" 단언이 실패할 수 없음** — tests-unity-09. `MomentTests.cs:246-269`: `rig.Issued`는 Press 프레임만 기록. 누르기 전 `Router.LastIssued` 저장 → Settle 뒤 ReferenceEquals, 누른 직후 `!Router.Buffer.HasValue`. (지문 검사가 있어 실제 보호는 됨.)
- **W-7 (low, Orchestrator) 앞 잎 5줄 잘라내기 인계** — contract-10. `BoardView.Terrain.cs:48-55, 628-655`의 `FrontLeafRows = 5`는 P-49 들어올림(066) 전의 임시로 일관되나, 066이 들어올림을 넣으면 8로 바꿔야 한다(안 하면 069의 grass_front 위 3줄이 안 보임). DECISIONS 기록 + 066 task에 "P-49 들어올림 ⇒ FrontLeafRows = 8, P37_AC01 재실행" 수용 줄, 또는 들어올림 상수에서 유도. (F-3 고친 뒤 P37_AC01은 리터럴 5를 쓰므로 066에서도 계약대로 유지된다.)
- **W-8 (low) `ClipPlanner.Timing` 매개변수 형 변경** — int → float distance(int 호출자는 컴파일됨). 아래 계약 갱신 목록에 포함.

## 개발자가 짚은 항목 판정

1. ClipTests·HpBarFaintTests(79a8760): 도우미 이름 바꿈(`FxRig.ClipLessArtWith/BootWithArt` → `ShippedArt.ClipLess/BootWith`)과 doc cref뿐, 기대값 불변 — 약화 아님. OK.
2. SoundBoardTests teleport → `sfx_teleport`: §9.2 행 4와 일치, OK(주석·메시지만 F-12). FloatingTextTests P13_AC07: 예외 이유는 정당하나 범위가 넓음 → F-12.
3. 편차:
   - 볼트 비행 유클리드: P-31 문구대로 — 허용. 구별 시험만 필요(F-10).
   - P-37 앞 잎 아래 5줄: P-49(066) 전 임시로 허용 — 인계 필요(W-7), AC 후반 시험은 F-3.
   - 텔레포트 카메라 k = 6: `CameraRig`(058, P-07)가 이미 "한 프레임 ≥ 4칸 점프 → 1초 TeleportK = 6"으로 처리(CameraRig.cs:25-34, 179). 064에서 할 일 없음 — 허용.
   - 안개 의존 부분 → 066(P-42 소유 066): 허용.
   - P-64 → 068(ARCHITECTURE 행), 허용. **P-40은 그림만 066 — 속성·IC-21k 단계는 064 → F-1.**
   - `sfx_ui_ready` → P-53(067 소유), §9.2 "이벤트가 아닌 소리" — 064 밖, 허용.
4. 계약 밖 공개 멤버: 덧붙임이고 일관됨(Timing 형 변경 하나 제외). 아래 목록.
5. stub 하니스 위험: 이름 충돌·Unity 객체 `?.`/`??`·assert API 문제 없음(위 표). 지문 검사 누락 → F-9. clip-less 주입 누락 → F-4. 픽셀 AC는 ComposeRegion 사용.

## 버린 사전 리뷰 발견
없음. 모든 항목을 다시 확인했다. 중복은 합쳤다: contract-03 + tests-unity-04 → F-4, contract-04 + tests-unity-01 → F-2, contract-06 + tests-unity-05 → F-9, contract-08 + tests-unity-08 → F-10, contract-09 + tests-unity-10 → F-12. 심각도 조정: contract-02(F-8)는 오늘은 해가 없지만 064 소유 검사가 P-45 AC-01을 거짓 통과시키므로 필수로 둔다.

## 계약 갱신 필요 (Orchestrator → architect, 다음 계약 동기화)

- `ClipPlanner.Timing(string kind, float distance, int radius, bool ally, out float seconds, out float impact)` — 060의 `int distance`에서 바뀜(비-덧붙임).
- `ClipSounds.CuesFor(Clip, World, ClipVisibility, bool, StepResult)` 오버로드(기존 4인자 유지).
- `SfxTable`/`SfxContext`/`SfxCue`(IC-21f 보강: `atImpact`·`delay`·`volumeScale`·등급), `UiSounds`(P-62).
- `BoardView` partial 3개의 새 공개 표면: 상태 표시(`EmoKind`, `StatusPriority`, `ShownStatuses`, `StatusDisplays`, `StatusTint*`, `StatusGlowColour`, `IdleCycle`, `IdleCycleNow`, `IdleFrame`, `SleepZCount`, `DazeDotsShown`, `AfterimageCount`, `ShowEmo` …), 비행·빛줄기(`BeginOrb/Throw/Beam`, `SetFlightTime`, `SetBeamTime`, `EndFlight`, `FadeBeam`, `OrbShown`, `OrbPosition`, `BeamAlpha`, `BeamLengthCells`, `ThrowShown`, `ThrowHeightAp`), 변신·되살림(`MorphKind`, `BeginMorph`, `PendMorph`, `EndTeleportOut`, `Relocate`, `FadeOut`, `SetSpecies`, `ConvergeSouls`, `RecruitPulse`, `HeadShake`, `BeginRevive/EndRevive`, `PlayPose`, `InPose`, `MorphOf`, `BodyAlpha`, `BodyScale`, `MorphOffsetAp`, `RecruitOutlineAlpha`, `FxCount`), 지형(`FrontLeafRows`, `FrontLeafHeight`, `FrontLeafFrame`, 문·함정·수색·드롭 관련), `MoteCount`, 그리고 F-1 뒤의 `ShowGrid`.
- `EventPlayer` partial(`EventPlayer.Moments`)의 공개 상수(`ReviveFlashPeak`, `TeleportFlashPeak`, `MapFlashPeak` …), `ParticleSpec` 11개·`ParticlePool` 1개, `SpriteBank` 3개(`OptionalArtFiles` 포함), `SpriteKeys` 10개(`TileNames3D`, `WaterSheet`, `RegionIllust`, `EmoZ`, `OrbElements`, `FxIds`, `FxOrb`, `Busy`, `UiChromeIds`, `TitleIds`), `MediaValidator` 3개(`FxSet`, `TrySetShape`, `Isomorphic`), `InputRouter.SearchCastSeconds`·`SfxSearch`, `UiItem.Sound`·`WithSound`, `UiRoot.PressSound`, `BoardPoses.TallGrass`·`GrassHero/AllyX/Y`(internal). 시험 쪽 `MediaDataFiles.LoadArt(Func<string,string>)`·`OptionalArtFiles`는 internal(계약 대상 아님).
- 파일별 원시 목록(diff의 `+ public` 줄, 중첩 private 타입의 public 필드 포함)은 아래 부록.

## 부록: diff의 새 public 선언(파일별)

```
BoardPoses: · string TallGrass · int GrassHeroX
BoardView.Effects: · int GhostCount · GhostKind Kind · float Life · int MoteCount · float Alpha
BoardView.Moments: · enum MorphKind · partial class BoardView · float OrbFps · float PlaceSeconds · bool OrbShown · Vector2? OrbPosition · float BeamAlpha · float BeamLengthCells · bool ThrowShown · float ThrowHeightAp · MorphKind MorphOf(int creatureId) · float BodyAlpha(int creatureId) · Vector2 BodyScale(int creatureId) · Vector2Int MorphOffsetAp(int creatureId) · float RecruitOutlineAlpha(int creatureId) · int FxCount(string tag) · void BeginOrb(Vector2 from, Vector2 to, string elementId, float start, float arrive, Func< · void BeginThrow(Sprite item, Pos from, IReadOnlyList<Pos> path, float seconds, bool spins, · void SetFlightTime(float clipTime) · void EndFlight() · void BeginBeam(Vector2 from, Vector2 to, string elementId, float start, float full) · void SetBeamTime(float clipTime) · void FadeBeam() · void BeginMorph(int creatureId, MorphKind kind, float seconds) · void PendMorph(int creatureId, MorphKind kind) · void EndTeleportOut(int creatureId, Pos to, bool arrivalVisible) · void Relocate(int creatureId, Pos to) · void FadeOut(int creatureId, float seconds, bool earth) · void SetSpecies(int creatureId, string speciesId) · void ConvergeSouls(int creatureId, Color32 colour, int count, float radiusAp, float second · void RecruitPulse(int creatureId) · void HeadShake(int creatureId, float seconds) · void BeginRevive(int creatureId, float seconds) · void PlayPose(int creatureId, string clip, float seconds) · bool InPose(int creatureId) · void EndRevive(int creatureId) · FlightKind Kind; · Vector2 From, To, Now; · List<Vector2> Points; · float Start, End, TailClock, PeakAp, HeightAp; · string Element; · Color32 Colour; · Func<Pos, bool> Visible; · bool Miss, Spins, Active; · SpriteRenderer R, Shadow; · Vector2 From, To; · float Start, Full, Length, Alpha, Clock, FadeAge; · string Element; · bool Fading, FadeFresh; · SpriteRenderer Edge, Core; · string Tag; · GameObject Go; · SpriteRenderer R; · float Age, Life; · bool Fresh; · Pos Cell; · Action<FxSprite> Draw; · Action OnEnd; · Sprite OwnedSprite; · Texture2D OwnedTexture; · MorphKind Morph; · float MorphAge, MorphSeconds; · bool MorphFresh, MorphHearts; · float ShakeAge, ShakeSeconds; · bool ShakeFresh; · float RecruitAge; · bool RecruitFresh, RecruitOn; · SpriteRenderer Recruit; · float ReviveAge, ReviveSeconds; · bool ReviveFresh; · float PoseLeft; · bool PoseFresh;
BoardView.Status: · enum EmoKind · partial class BoardView · IReadOnlyList<string> StatusPriority · int MaxStatusDisplays · float EmberEvery · float ZEvery · int MaxZ · IReadOnlyList<string> ShownStatuses(int creatureId) · IReadOnlyList<string> StatusDisplays(int creatureId) · float StatusTintStrength(int creatureId) · Color32 StatusTintColour(int creatureId) · Color32? StatusGlowColour(int creatureId) · float StatusGlowAlpha(int creatureId) · float StatusTempo(int creatureId) · float IdleCycleNow(int creatureId) · int DazeDotsShown(int creatureId) · int StatusJitterAp(int creatureId) · bool IsCrouched(int creatureId) · int AfterimageCount · int SleepZCount(int creatureId) · IReadOnlyList<float> SleepZAlphas(int creatureId) · EmoKind EmoShown(int creatureId) · float EmoScale(int creatureId) · float EmoAlpha(int creatureId) · void OnStatusApplied(int creatureId, string statusId) · void OnStatusRemoved(int creatureId, string statusId) · void OnStatusTicked(int creatureId, string statusId) · void ShowEmo(int creatureId, EmoKind kind) · void SetAiSleep(int creatureId, bool sleeping) · void SetResting(bool resting) · bool HeroResting · GameObject Go; · SpriteRenderer Renderer; · Color32 Tint; · Vector2 Start; · float Age; · bool Fresh; · float FadeFrom · bool FadeFresh; · float Alpha · HashSet<string> Statuses · float StatusClock; · float[] EmitClock · float TintFrom, TintTo, TintAge, TintSeconds; · bool TintFresh; · Color32 TintColour; · bool TintRamping · float DazeFade; · SpriteRenderer Tint, Glow, Ice; · Color32 GlowColour; · SpriteRenderer[] Dots; · bool SleepAi; · float ZClock; · List<ZIcon> Zs · EmoKind Emo; · float EmoAge; · bool EmoFresh; · SpriteRenderer EmoR;
BoardView.Terrain: · enum DoorPhase · partial class BoardView · float DoorSeconds · int StairsSparkles · float TrapFlashSeconds · int ItemDropAp · float DropArcSeconds · float LeafSwaySeconds · int FrontLeafRows · DoorPhase DoorPhaseAt(Pos cell) · float CrossFadeAt(Pos cell) · float SearchRingAlpha(Pos cell) · bool SearchRingExists(Pos cell) · bool SearchRingStarted(Pos cell) · int AlarmRingCount · int SpikeHeightAp(Pos cell) · bool UsedTrapAt(Pos cell) · Vector2? ItemCenterAt(Pos cell) · bool HeapDotAt(Pos cell) · float ItemGlowAt(Pos cell) · float? DropHeightAp(Pos cell) · int FrontLeafFrame(Pos cell) · int FrontLeafCount · void BeginDoor(Pos cell, bool open) · void CrossFade(Pos cell, Tile newTile, float seconds, bool withTrap · void OnTileChanged(Pos cell, Tile newTile) · void OnSecretDoor(Pos cell) · void OnTrapRevealed(Pos cell) · void BeginSearch(Pos hero, int radius, Func<Pos, bool> cellVisible) · void BeginAlarm(Pos cell) · void OnTrapTriggered(Pos cell, string trapId, float spikeSeconds) · void BeginDrop(Pos cell, Sprite item) · Pos Cell; · bool Open, Fresh; · float Age; · DoorPhase Phase; · Sprite Closed, Half, Opened; · SpriteRenderer R; · string Tag; · Pos Cell; · Vector2 Centre; · int FromAp, ToAp, Size; · float AlphaFrom, AlphaTo, Alpha, Delay, Seconds, Age; · bool Fresh, Started; · Color32 Colour; · SpriteRenderer[] Sides;
ClipPlanner: · float TeleportSeconds · float ThrowSeconds(int cells) · void Timing(string kind, float distance, int radius, bool ally, out float seconds, out flo · float Distance(Pos a, Pos b) · string SpikeTrapId · bool TakesAll · bool TakesTimed;
ClipSounds: · IReadOnlyList<SfxCue> CuesFor(Clip c, World w, ClipVisibility vis, bool impact) · IReadOnlyList<SfxCue> CuesFor(Clip c, World w, ClipVisibility vis, bool impact, StepResult
EventPlayer.Moments: · partial class EventPlayer · float EvolveFlashPeak · float EvolveSwapAt · float DispelFadeSeconds · string NotifyRecruit · Color32 TeleportPurple · StepResult PlayingStep · Banner Banner · float[] EvolvePulseWindows()
EventPlayer: · partial class EventPlayer
InputRouter: · float SearchCastSeconds · string SfxSearch
MediaValidator: · string FxSet · bool TrySetShape(string id, out int width, out int height, out int framesMin, out int fram · bool Isomorphic(PixelSprite a, PixelSprite b)
ParticlePool: · void EmitAt(ParticleSpec spec, Vector2 worldPos, Vector2 velocity, float life
ParticleSpec: · ParticleSpec StatusEmber · ParticleSpec StatusDrop · ParticleSpec StatusSand · ParticleSpec StatusLeaf · ParticleSpec StatusSweat · ParticleSpec IceShard · ParticleSpec RiseSparkle · ParticleSpec MudBubble · ParticleSpec OrbTail · ParticleSpec Named(string kind) · ParticleSpec WithSpeed(float min, float max)
SfxTable: · bool InThrowClip; · Func<Pos, bool> CellShown; · StepResult Step; · float RestartedVolume · float DropLandDelay · string StatusSound(string statusId) · string StepSound(World w, Pos to, StepResult step)
SpriteBank: · IReadOnlyList<string> OptionalArtFiles · Sprite TintMask(Sprite source) · Sprite FromPixels(string name, int w, int h, uint[] rgbaTopFirst)
SpriteKeys: · IReadOnlyList<string> TileNames3D · string WaterSheet(string palette) · string RegionIllust(string regionId) · string EmoZ · IReadOnlyList<string> OrbElements · IReadOnlyList<string> FxIds · string FxOrb(string elementId) · string Busy · IReadOnlyList<string> UiChromeIds · IReadOnlyList<string> TitleIds
UiItem: · string Sound; · UiItem WithSound(string sfxId)
UiRoot: · Action<UiItem> PressSound
UiSounds: · class UiSounds · string Click · UiSounds() · string Of(UiItem button) · void PlayPress(SoundBoard sound, UiItem button) · void PollWindows(WindowHost windows, SoundBoard sound)
```
