# Review: SPIRITDEPTHS-064: 연출 WP4 (이벤트 가시화·효과음 연결) + 073 W-4 도우미 합침 + HoldsClips 규칙

- Reviewer: code-reviewer (round 2, 재리뷰)
- Base: 6a5eebe → HEAD 8b89065 (수정 회차 1: f0bca29 코드·시험, 8b89065 task)
- **Result: APPROVED_WITH_WARNINGS**. 1회차의 필수 수정 F-1..F-12와 권고 W-1..W-6이 모두 반영되었다(아래 표). 남은 항목은 낮은 심각도 경고 2개뿐이다(R2-W1: PlayMode 시험이 리플렉션으로 internal 생성자를 부름, R2-W2: XML doc 주석이 잘못 붙음). 다음 상태는 AWAITING_UNITY(unity-compile/editmode/playmode/build). PlayMode 동작은 Unity CI가 판정한다.

## 이력

- **Round 1 (bb0746d): CHANGES_REQUESTED**. F-1 `BoardView.ShowGrid`/IC-21k 단계 누락. F-2 P-38 열거가 재생 경로를 거치지 않았고, Stage 클립 뒤의 `sfx_ui_toast`가 사라짐. F-3 P-37 AC-01 후반부 미검증. F-4 출하 그림에 기대는 전제 시험. F-5 P-29 tempo 단언이 동어반복. F-6 코드 구슬 대체 미검증. F-7 Fleeing→Hunting에도 "!"와 경보음. F-8 P-45 쌍 검사가 DS-31 유지 타일 9종을 빠뜨림. F-9 P-62 시험 2개에 지문 검사 없음. F-10 대각 볼트 시험 없음. F-11 Loot 드롭 경로 미검증. F-12 `sfx_ui_*` 예외가 너무 넓고 행 번호가 틀림. 경고 W-1..W-8.
- **Round 2 (8b89065): APPROVED_WITH_WARNINGS**: 이 보고서.

## 검증 (round 2)

| 명령 | 결과 |
|---|---|
| `check_scope.py SpiritDepths SPIRITDEPTHS-064` | OK |
| `verify_core.sh SpiritDepths` | PASS 3557/3557 |
| `check_meta.py Games/SpiritDepths/Unity` | OK |
| `git diff 05af025 HEAD --stat` (코드) | 20개 파일. 모두 file_scope 안(Scripts/, Tests/PlayMode/, Core/Media/, Tests/EditMode/Core/Media·MediaData/) |
| 새 파일·폴더 | 없음(.meta 불필요) |
| Unity | 여기서는 실행할 수 없음. 개발자 stand-in 하니스 589/0/4는 참고용이며, 판정은 unity-* CI가 한다 |

## 1회차 항목 해결 확인

| 항목 | 판정 | 근거 |
|---|---|---|
| F-1 ShowGrid / IC-21k | 해결 | `BoardView.Terrain.cs:57-61` `public bool ShowGrid { get; set; }`. `AppSettings.Apply`에서 HoldToWalk 다음, Zoom 앞에 `s.Board.ShowGrid = x.Grid`(IC-21k 순서). `FxKitTests.IC21k_GridSettingReachesTheBoard`: attach할 때 on, Apply로 off→on, 지문 불변 |
| F-2 재생 열거 + 사라지던 toast | 해결(경고 R2-W1) | `ClipPlanner.Last()`: 마지막 클립이 Stage면 새 Overlay "instant" 클립을 연다. EventPlayer는 클립을 차례로 재생하므로, 이 이벤트는 카드가 끝난 뒤 같은 순서로 적용된다. `P38_AC01_EveryRowIsPlayed(seen/unseen)`는 §9.2 행마다 StepResult를 `Player.Enqueue` → Settle → 요청 id 목록을 정확히 비교한다. 호스트 행(2/2b/22/35/45)은 호스트 시험으로 넘긴다(22·35 → P62 창 시험, 35 새 시험). `P38_BossFloorSoundsAndOneGuideToast`: 보스층 하강 + 안내 → `sfx_ui_toast` 1회. 옛 단위 시험의 이름은 `SfxTable_EveryRowOfTheTable`로 바뀜 |
| F-3 P-37 줄 5 이상 | 해결 | 리터럴 `covered = 5`. FrontLeaves 렌더러를 끈 합성과 줄 5..15를 픽셀 단위로 같다고 단언한다(FrontLeafRows = 8이면 실패). 전제(가려진 발 픽셀 > 0)도 있음 |
| F-4 clip-less 전제 | 해결 | `P31_TheOrbFallsBackToACodeOrb`, `P37_AC01_FrontLeavesHideTheFeet` 모두 `clipLessArt: true`. 전제 assert는 가드로 남김 |
| F-5 P-29 tempo | 해결 | `MeasureIdle`: 0.05초 프레임으로 실제 IdleFrame 변화를 잰다. slowed 주기 4.0초·1번 장 1.0초, hasted 1.0초·0.25초. 기본 idle을 쓰도록 clodpup 그림을 뺀 주입 아트(전제 assert 포함) |
| F-6 코드 구슬 | 해결 | `ComposeRegion`으로 2×2 #FFFFFF 가운데와 테두리 8픽셀 #F7A689(PRESENTATION_SPECS:106 "밝은 불")를 단언 |
| F-7 Fleeing→Hunting | 해결 | `ClipPlanner.IsNotice`(To = Hunting, From ∈ Sleeping/Wandering/Investigating)를 EventPlayer.Moments와 SfxTable.IsAlert가 함께 쓴다. 보스 깨어남 제외는 유지. `P30_FleeingToHuntingIsNotANotice(Fleeing,false / Wandering,true)`로 emo와 `sfx_alert` 0/1 |
| F-8 P-45 유지 타일 9종 | 해결(경고 R2-W2) | `CheckRegionPairs`가 `TileNames`에서 wall/door_closed/door_open/water를 뺀 쌍도 비교한다. `P45_AC01_ARecolouredKeptTileIsReported`: wall 교체는 비교하지 않음, floor_0 재채색은 정확한 메시지로 1건. Required()의 kiln 패턴이 1로 바뀌어 기존 시험의 전제를 유지한다 |
| F-9 P-62 지문 | 해결 | ChoiceWindowOpenSound에 `Settle + AssertRulesUnchanged`. 새 `FxRig.Click`이 Router.LastIssued 전후를 비교해 Issued/_replay에 기록한다(AutoActive는 Continue로 끝까지). HudButtons는 창을 닫고 `Issued ≥ 3` 전제를 확인한 뒤 지문을 검사한다 |
| F-10 대각 볼트 | 해결 | `P31_DiagonalBoltFliesTheEuclideanDistance`: (2,3)→(4,5), impact 0.08 + 0.236, 길이 + 0.08, ±1/60(체비쇼프라면 0.167 → 실패) |
| F-11 Loot 드롭 | 해결 | `P36_AC01_LootOfAFaintingWild`(Loot ItemPlaced 전제)가 공통 `AssertDropArc`(0.135초 8 ap, 0.27초 착지 + `sfx_item_land` 1회)를 쓴다 |
| F-12 sfx_ui 예외·행 번호 | 해결 | `rid == "sfx_ui_toast"`만 예외. SoundBoardTests 주석 "§9.2 row 4", 메시지 "a teleport has its own sound" |
| W-1 얼어붙은 run | 해결 | `EndRun`과 Tick에서 Tempo ≤ 0이면 idle로. `P29_ASleepingAllySwappedStopsRunning` |
| W-2 revive 소리 시각 | 해결 | `SfxContext.ReviveDelay` = FaintSeconds × `EventPlayer.ScaleOf(c)`(Blocking 클립이라 fast에서 0.5). MomentTests: 시작 때 0, 0.30초 ±0.011에 1회 |
| W-3 함정 경고음 | 해결 | `SfxContext.InTrapClip`(trap + ImpactAt ≥ 0) → 경고 큐가 atImpact. `P35_TheHurtWarningWaitsForTheImpact`: 0.05초 ±0.006 |
| W-4 Core 시험 파일 I/O | 해결 | 메모리 reader(`WithFx`/`WithoutOptional`). System.IO 제거 |
| W-5 기대값 리터럴 | 해결 | 지적한 위치가 모두 명세 리터럴로 바뀜(0.08, 0.15, 0.90, 1.40, 0.50, 0.30, 0.25, 0.20, #B08AF0, #8FD8FF, 12, 2, 0.06, 0.60) |
| W-6 진화 버퍼 | 해결 | 누르기 전 `Router.LastIssued` 저장, 누른 뒤 `Buffer.HasValue`, Settle 뒤 `!Buffer.HasValue`, ReferenceEquals, `AppRig.Commands` 불변 |
| W-7 FrontLeafRows 인계 | Orchestrator(066) | 변화 없음. 066 task 확인 필요 |
| W-8 Timing 형 변경 | 계약 목록 | 아래 "계약 갱신 필요"에 남김 |

## 경고 (APPROVED_WITH_WARNINGS)

### R2-W1 (low) PlayMode 시험이 리플렉션으로 Core internal 생성자 호출: 검사자 X-1, 확인함
- 위치: `Tests/PlayMode/Systems/SfxCatalogueTests.cs:201-210`의 `Step(params GameEvent[])`(`P38_AC01_EveryRowIsPlayed`가 사용).
- 문제: `StepResult(bool, RejectReason, IEnumerable<GameEvent>, SessionState, AutoStopReason?)`은 `internal`(Core/Session/StepResult.cs:16)이다. `Core/AssemblyInfo.cs`의 InternalsVisibleTo는 Core.Tests와 SpiritDepths.Tests.EditMode에만 열려 있다. CODING_CONVENTION:48(AD-21)은 "PlayMode 시험·Runtime에는 internal 접근이 없다"고 정한다. `BindingFlags.NonPublic`으로 이 규칙을 우회했다. Tests/PlayMode 전체에서 NonPublic 리플렉션은 여기 하나뿐이다. 다만 공개된 다른 길(Core/Testing의 팩토리 등)은 없고, Core/Session·Core/Testing은 064의 scope 밖이다.
- 영향: 생성자 시그니처가 바뀌어도 컴파일러는 잡지 못하고, Unity CI에서 전제 assert로만 드러난다. 규약 예외가 기록되지 않은 채 남는다. 시험 자체는 옳다(검사자 변이: ClipSounds에서 Knot/Light, StatusRemoved/Identify 큐를 지우면 실패).
- 권장: Orchestrator가 DECISIONS에 편차를 기록하고 architect 후속 작업을 연다. 그 작업에서 공개 시험 팩토리(예: `SessionTestHooks.StepOf(params GameEvent[])`)를 승인·추가하고 이 도우미를 그 팩토리로 바꾼다. 그때까지 전제 assert는 유지한다.

### R2-W2 (low) `IsReplacedTile`이 CheckRegionPairs의 doc 주석을 가로챔: 검사자 X-2, 확인함
- 위치: `Core/Media/MediaValidator.cs:397-406`.
- 문제: F-8에서 고친 IC-20b 3 `<summary>`(유지 타일 9종 목록 포함) 바로 아래에 `IsReplacedTile`의 `<summary>`와 선언이 끼어 있다. 그래서 `IsReplacedTile`에는 summary가 두 개 붙고, `CheckRegionPairs`(:406)에는 doc 주석이 없다. 문서 파일을 만들지 않아 컴파일에는 문제가 없다(verify_core 3557 통과).
- 영향: 문서상의 결함이다. IDE와 다음 작업자가 보는 F-8 규칙 설명이 잘못된 메서드에 붙어 있다.
- 권장: `IsReplacedTile` 선언과 그 한 줄 summary를 IC-20b 3 블록 위(또는 CheckRegionPairs 아래)로 옮긴다. 다음에 이 파일을 건드리는 작업(예: 069)에서 함께 고쳐도 된다.

## 검사자 발견 판정

- X-1: 사실로 확인(grep: PlayMode의 유일한 BindingFlags, StepResult 생성자 internal, InternalsVisibleTo 두 곳). 심각도 low에 동의 → R2-W1.
- X-2: 사실로 확인(:397-406). → R2-W2.
- 버린 발견: 없음.

## 그 밖의 확인

- F-2(a)의 부작용: 바뀐 것은 Stage 클립 **뒤**에 오는 silent 이벤트의 위치뿐이다. EventPlayer.NextClip은 Stage가 끝날 때까지 다음 클립을 시작하지 않는다(Overlay도 차례가 와야 시작). 따라서 카드 뒤에 같은 순서로 적용되고, 규칙 상태는 건드리지 않는다(새 시험의 지문 검사).
- W-2 `ScaleOf`: Blocking이 아닌 클립에서는 0을 돌려주지만, "revive"는 항상 Blocking이다(ClipPlanner.cs:426). 문제없음.
- 공개 표면 추가: `BoardView.ShowGrid`, `SfxContext.InTrapClip`/`ReviveDelay`(public 필드). internal: `ClipPlanner.IsNotice`, `EventPlayer.ScaleOf`, `ClipSounds.CuesFor(…, float scale)`. 시험 쪽: `FxRig.Click`. 아래 계약 목록에 덧붙였다.

## 계약 갱신 필요 (Orchestrator → architect, 다음 계약 동기화)

- `ClipPlanner.Timing(string kind, float distance, int radius, bool ally, out float seconds, out float impact)` — 060의 `int distance`에서 바뀜(비-덧붙임).
- `ClipSounds.CuesFor(Clip, World, ClipVisibility, bool, StepResult)` 오버로드(기존 4인자 유지).
- `SfxTable`/`SfxContext`/`SfxCue`(IC-21f 보강: `atImpact`·`delay`·`volumeScale`·등급), `UiSounds`(P-62).
- `BoardView` partial 3개의 새 공개 표면: 상태 표시(`EmoKind`, `StatusPriority`, `ShownStatuses`, `StatusDisplays`, `StatusTint*`, `StatusGlowColour`, `IdleCycle`, `IdleCycleNow`, `IdleFrame`, `SleepZCount`, `DazeDotsShown`, `AfterimageCount`, `ShowEmo` …), 비행·빛줄기(`BeginOrb/Throw/Beam`, `SetFlightTime`, `SetBeamTime`, `EndFlight`, `FadeBeam`, `OrbShown`, `OrbPosition`, `BeamAlpha`, `BeamLengthCells`, `ThrowShown`, `ThrowHeightAp`), 변신·되살림(`MorphKind`, `BeginMorph`, `PendMorph`, `EndTeleportOut`, `Relocate`, `FadeOut`, `SetSpecies`, `ConvergeSouls`, `RecruitPulse`, `HeadShake`, `BeginRevive/EndRevive`, `PlayPose`, `InPose`, `MorphOf`, `BodyAlpha`, `BodyScale`, `MorphOffsetAp`, `RecruitOutlineAlpha`, `FxCount`), 지형(`FrontLeafRows`, `FrontLeafHeight`, `FrontLeafFrame`, 문·함정·수색·드롭 관련), `MoteCount`, 그리고 F-1 뒤의 `ShowGrid`.
- `EventPlayer` partial(`EventPlayer.Moments`)의 공개 상수(`ReviveFlashPeak`, `TeleportFlashPeak`, `MapFlashPeak` …), `ParticleSpec` 11개·`ParticlePool` 1개, `SpriteBank` 3개(`OptionalArtFiles` 포함), `SpriteKeys` 10개(`TileNames3D`, `WaterSheet`, `RegionIllust`, `EmoZ`, `OrbElements`, `FxIds`, `FxOrb`, `Busy`, `UiChromeIds`, `TitleIds`), `MediaValidator` 3개(`FxSet`, `TrySetShape`, `Isomorphic`), `InputRouter.SearchCastSeconds`·`SfxSearch`, `UiItem.Sound`·`WithSound`, `UiRoot.PressSound`, `BoardPoses.TallGrass`·`GrassHero/AllyX/Y`(internal). 시험 쪽 `MediaDataFiles.LoadArt(Func<string,string>)`·`OptionalArtFiles`는 internal(계약 대상 아님).
- (round 2 추가) `SfxContext.InTrapClip`(bool), `SfxContext.ReviveDelay`(float), IC-21f 보강. `BoardView.ShowGrid`는 F-1로 들어갔다(IC-21g/IC-21k와 일치). internal인 `ClipPlanner.IsNotice(AiStateChangedEvent)`, `EventPlayer.ScaleOf(Clip)`, `ClipSounds.CuesFor(…, StepResult, float scale)`는 계약 대상이 아니다(참고용). `ClipPlanner`: Stage 클립 뒤의 silent 이벤트는 새 Overlay "instant" 클립으로 간다(PRESENTATION §1.5 / IC-21 클립 분할 규칙에 한 줄 추가할 것).
- (round 2 추가, R2-W1) 공개 시험 팩토리 `StepResult` 생성(예: `SessionTestHooks.StepOf(params GameEvent[])`) 승인 여부. 승인하면 SfxCatalogueTests의 리플렉션 도우미를 교체한다.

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
