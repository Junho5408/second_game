# SpiritDepths 결정 기록

| 날짜 | 결정 | 이유 | 결정자 |
|---|---|---|---|
| 2026-12-01 | 장르: SPD식 턴제 로그라이크 + 몬스터 동료(속성 상성·영입·진화). 타사 IP(포켓몬 등) 이름·캐릭터·디자인 차용 금지, 세계관·몬스터는 오리지널 | 사용자 요청("포켓몬으로 똑같이")을 저작권 문제 없는 오리지널 장르 게임으로 전환, 사용자가 "추천안으로 완성까지" 승인 | 사용자 + Orchestrator |
| 2026-12-01 | 주인공 = 정령 몬스터 자신, 동료 최대 2마리 영입 | 추천안. SPD의 영웅 구조를 그대로 쓰면서 파티 지휘 재미 추가 | Orchestrator (사용자 위임) |
| 2026-12-01 | 분위기: 귀여운 정령 테마 / 한 판 10층(보스 5·10층), 약 30분 | 추천안. 작은 인디 범위에 맞춤 | Orchestrator (사용자 위임) |
| 2026-12-01 | 저장소: second_game의 Games/SpiritDepths (third_game 아님) | 스튜디오 도구·에이전트·Unity CI 라이선스 시크릿이 second_game에만 있음 | Orchestrator |
| 2026-12-01 | 2D, 코드 생성 픽셀아트, Windows 빌드 대상 | 스튜디오 표준(에디터 없이 코드 우선) | Orchestrator |
| 2026-12-01 | SPD는 GPL-3.0 → 코드·그림·텍스트 복사 금지, 메커니즘만 참고 (`Docs/REFERENCE_SPD.md`) | 라이선스 오염 방지 | Orchestrator |
| 2026-12-01 | 세이브: 중단 저장 1슬롯(층 도착·저장 후 종료·창 닫기 시 기록, 사망/승리 시 삭제), 계단은 내려가기만 | SPIRITDEPTHS-001 기획 결정. SPD 수준의 관용 | game-designer |
| 2026-12-01 | 동료 최대 2, 기절 시 런에서 이탈, 레벨은 플레이어 이하. 영입은 소모품 '인연 리본' + 확률식 | SPIRITDEPTHS-001 | game-designer |
| 2026-12-01 | 기술은 PP 대신 쿨다운, 슬롯 3 + 기본 공격. 야생 개체는 HP×0.75·공격×0.70 보정(영입 시 해제) | SPIRITDEPTHS-001 | game-designer |
| 2026-12-01 | ~~(폐기, 아래 사용자 결정으로 대체)~~ 오리지널 5속성 순환(샘→등불→이끼→진흙→방울→샘, 150/100/67%), 타사 용어와 겹치는 이름 회피 | SPIRITDEPTHS-001, IP 원칙 | game-designer |
| 2026-12-01 | 밸런스 목표: 기준 봇 승률 20–40%, 승리 런 2,400–3,600턴, 보스1 진입 Lv6–8 / 보스2 Lv12–14 | SPIRITDEPTHS-001 CONTENT §13, QA 시뮬레이션 기준 | game-designer |
| 2026-12-01 | 속성 체계 교체: 물 > 불 > 얼음 > 땅 > 전기 > 물 (5속성 순환, 배율 150/100/67 유지). 모든 몬스터 종·기술·보스를 이 5속성에 맞춰 재구성 | 사용자 직접 지시. 일반 단어 속성이라 IP 문제 없음, 몬스터 이름·디자인은 계속 오리지널 | 사용자 |
| 2026-12-01 | 세이브 v1은 다른 버전 세이브를 거부(마이그레이션 없음). 버전 필드는 첫날부터 기록 | SPIRITDEPTHS-001 fix W-18, 출시 전이라 호환 대상 없음 | game-designer |
| 2026-12-01 | 보스는 겁먹음 면역, 경보·유인 무시 (상태: 자는 중/쫓음만) | SPIRITDEPTHS-001 fix M-05 | game-designer |
| 2026-12-01 | 난수 흐름 분리: 층 생성/플레이/런 설정/장식. 드롭은 별도 드롭 덱 → 층 N은 (시드, 시작 몬스터, N)만으로 결정 | SPIRITDEPTHS-001 fix M-03, SPD 층별 시드 원칙 | game-designer |
| 2026-12-01 | 주인공보다 높은 레벨 영입 시 주인공 레벨로 낮추고 익힌 기술은 유지 | SPIRITDEPTHS-001 fix M-01 | game-designer |
| 2026-12-01 | 새 속성 체계에 맞춘 시작 몬스터: 불씨톨(불)·퐁당이(물)·서리토(얼음), 보스 둔덕어미(땅)·벼락종게(전기→불) | 사용자 속성 결정 반영, 시작 몬스터 약점 비중복 | game-designer |
| 2026-12-01 | 보이지 않는 공격자에게 맞아 깨어난 야생은 공격자 칸을 '마지막 본 칸'으로 삼아 쫓는다 | SPIRITDEPTHS-001 fix R-01, 키 큰 풀 너머 무반응 저격 방지 | game-designer |
| 2026-12-01 | AD-01: Core = 단일 스레드 동기식 결정적 시뮬레이션. 명령 → 입력 필요까지 진행 → 이벤트 목록. Runtime은 재생만 | REFERENCE_SPD "따라 하지 않을 것", 시험 가능성 | architect (SPIRITDEPTHS-002) |
| 2026-12-01 | AD-02: 시각 = 0.25 단위 정수 `GameTime` | 최소 비용 0.25(R-002), 부동소수 오차 없음 | architect (SPIRITDEPTHS-002) |
| 2026-12-01 | AD-03: PRNG PCG32 + SplitMix64 시드 파생, R-001 흐름 4개. 층 생성은 (층, 시도 번호)로 다시 시드, 실패 시 생성 상태 복제본 버림 | R-001·R-020, 포터블 | architect (SPIRITDEPTHS-002) |
| 2026-12-01 | AD-04: 덱은 마지막 카드를 뽑는 즉시 다시 채움 | F-012 AC-01 | architect (SPIRITDEPTHS-002) |
| 2026-12-01 | AD-05: 자체 JSON 파서(패키지 추가 없음). 콘텐츠는 `Data/Resources/Content/*.json` → `TextAsset` | netstandard2.1, dotnet·Unity 같은 코드 | architect (SPIRITDEPTHS-002) |
| 2026-12-01 | AD-06: 행동은 ID 등록 C# 클래스, 앞 모듈이 뒤 모듈을 부르는 곳은 `RuleSet` 인터페이스·순서 있는 리스너, 각 모듈은 설치 파일(partial)로 끼움 | 작업 범위 비중첩, 단계마다 컴파일 | architect (SPIRITDEPTHS-002) |
| 2026-12-01 | AD-07: 세이브 = 정식 JSON, `saveVersion` 1 외 거부, 인코딩 문자열 = 상태 지문 | R-028, 결정성 시험 | architect (SPIRITDEPTHS-002) |
| 2026-12-01 | AD-08: (C-04) 살핌의 후보 없음 기다리기도 3번에 셈, 돌아다님은 후보 없으면 목표 버림 | AI 정지 방지 | architect (SPIRITDEPTHS-002) |
| 2026-12-01 | AD-09: (C-05) "보이는 생물만"은 파티원 이동에만 | R-003·F-010 AC-18과 일치 | architect (SPIRITDEPTHS-002) |
| 2026-12-01 | AD-10: (C-06) 시험 구성 `Status`·`ApplyAt` | 시작 상태·시각 t 적용 표기 | architect (SPIRITDEPTHS-002) |
| 2026-12-01 | ~~(폐기, AD-11 개정으로 대체)~~ AD-11: UI = UI Toolkit 코드 구성 + OS 한글 글꼴, 입력 = 레거시 Input Manager | AGENTS §5, 패키지·설정 변경 없음 | architect (SPIRITDEPTHS-002) |
| 2026-12-01 | AD-12: 픽셀아트 = JSON 문자 격자, 소리 = JSON 레시피를 실행 중 합성. 해석·합성은 Core `Media`(엔진 없음, dotnet 시험) | CONTENT §14 | architect (SPIRITDEPTHS-002) |
| 2026-12-01 | AD-13: 무거운 [Sim]은 dotnet 전용(`#if !UNITY_5_3_OR_NEWER`), 시험 코드에서만 병렬 | Unity CI 시간 제한 | architect (SPIRITDEPTHS-002) |
| 2026-12-01 | AD-14: 시야 = 대칭 섀도캐스팅(반경 d² ≤ 72). "야생이 파티원을 본다" = 그 파티원의 시야에 야생 칸이 있음 | R-004 대칭, 성능 | architect (SPIRITDEPTHS-002) |
| 2026-12-01 | AD-15: 규칙 수치는 전부 정수(성장률 1/10, 백분율, 피해 분자 `long`) | R-005·R-007 내림 일치 | architect (SPIRITDEPTHS-002) |
| 2026-12-01 | AD-16: 배우기 대기는 큐로 쌓고 행동 끝·다음 행동자 전에 처리 | 행동 도중 멈춤 없이 R-013 결과 유지 | architect (SPIRITDEPTHS-002) |
| 2026-12-01 | AD-17: 시험 `Roll`은 진행 흐름 d100·V만 대신함(균등 선택은 PRNG) | 공통 표기 "d100 또는 V" | architect (SPIRITDEPTHS-002) |
| 2026-12-01 | AD-18: 같은 단계의 배율 여럿은 곱한 뒤 한 번 내림 | R-005 "각 단계 뒤 내림" | architect (SPIRITDEPTHS-002) |
| 2026-12-01 | AD-19: 시작 시각의 시각 사건은 처리된 것으로 봄 | F-016 AC-03(시각 0 회복 없음) | architect (SPIRITDEPTHS-002) |
| 2026-12-01 | AD-11 (개정): (리뷰 002 M-14로 개정) UI = **IMGUI 코드 구성**(`OnGUI`는 `UiRoot` 하나, 항목 모델은 `OnGUI` 밖에서 만듦) + OS 한글 글꼴(`KoreanFont`), 입력 = 레거시 Input Manager. UI Toolkit은 쓰지 않는다 | 코드만으로는 UI Toolkit 테마·글꼴이 정해지지 않고 CI 플레이어에서 확인된 선례가 없음. IMGUI + OS 글꼴은 Origami CI 플레이어 캡처에서 한글 표시 확인(ORIGAMI-022), Sandbox도 같은 이유로 IMGUI. 패키지·설정 변경 없음 | architect (SPIRITDEPTHS-002 fix 1) |
| 2026-12-01 | AD-20: 타입 이름 ≠ 네임스페이스 마디. 상태 폴더 = `Core/State/`(`SpiritDepths.Core.State`), 규칙 정적 클래스는 `…Rules`(`MovementRules`·`GrowthRules`·`RecruitRules`). Runtime이 `UnityEngine`·`System`과 함께 쓰는 Core/Runtime 타입은 그 이름과 겹치지 않게(`Grid` → `TileGrid`, `AppContext` → `AppServices`). 클래스 멤버가 같은 이름의 타입을 가리면(`ScenarioBuilder.Bag`) 그 파일은 `using` 별칭을 쓴다 | 리뷰 002 M-01·W-05·W-06: CS0118·CS0104·CS0119 (scratch 컴파일로 재현) | architect (SPIRITDEPTHS-002 fix 1) |
| 2026-12-01 | AD-21: `Core/AssemblyInfo.cs`(P01)의 `InternalsVisibleTo("Core.Tests")`·`("SpiritDepths.Tests.EditMode")`. 두 시험 어셈블리만 internal 생성·변경 API(IC-07)를 쓴다. 규칙 시험은 P04 이후 `ScenarioBuilder`를 우선 | 리뷰 002 M-03: P03은 `ScenarioBuilder`(P04) 전에 상태를 만들어야 함. 공개 setter를 열지 않음 | architect (SPIRITDEPTHS-002 fix 1) |
| 2026-12-01 | AD-22: 무거운 [Sim]은 `[Category("Sim"), Explicit]` — `verify_core.sh`에서 빠지고 `dotnet test … --filter TestCategory=Sim`으로만 돈다. Sim이 있는 작업은 REVIEW 전에 이 명령 결과를 보고 | 리뷰 002 W-09: 평소 검증 시간. NUnit3TestAdapter 4.6에서 필터 없으면 제외·필터로 선택하면 실행됨을 scratch로 확인 | architect (SPIRITDEPTHS-002 fix 1) |
| 2026-12-01 | AD-23: 설치 partial은 첫 줄에 `MarkInstalled("<모듈>")`. 모듈 작업은 자기 이름이 `InstalledModules`에 있음을 시험하고, P11(Core 13개)·P15(Runtime 2개)가 전부를 단언 | 리뷰 002 M-11: 구현 없는 `partial void`는 조용히 사라짐 | architect (SPIRITDEPTHS-002 fix 1) |
| 2026-12-01 | AD-24: Runtime 시험 접점: `GameApp.Boot(AppOptions)`(기존 앱 교체), `AppOptions.ForTests`(MemorySaveStore·자동 Update 끔), `GameApp.AttachHost(GameHost)`, `AppWiring.Install` 명시 호출. 에디터의 기본 저장 폴더 = `temporaryCachePath/EditorSave`. PlayMode 시험은 실제 저장 폴더를 건드리지 않음 | 리뷰 002 M-11·M-12 | architect (SPIRITDEPTHS-002 fix 1) |
| 2026-12-01 | AD-25: HUD 배치 = 순수 함수 `UiLayout.Hud(w, h)`를 다섯 크기(1920×1080·1280×720·1024×720·1280×800·1024×768)에서 시험. 플레이어 그림 확인 = `Systems/ShotTour.cs`(`-origami-shots`, 장면은 설치 파일이 등록) → `unity.yml` `screenshots` 작업 | 리뷰 002 M-13·M-14: 배치 모드에서 해상도 변경 불가, CI 플레이어 경로 필요. F-024 AC-02 "스크린숏 검사"의 1920×1080 실화면은 사용자 플레이테스트로 넘김 | architect (SPIRITDEPTHS-002 fix 1) |
| 2026-12-01 | AD-26: 칸에 들어설 때 리스너 루프는 리스너 하나가 끝날 때마다 "생물이 아직 `to`에 있고 살아 있고 런이 안 끝났는가"를 보고 아니면 멈춘다. 순간이동은 도착 칸에서 들어섬 처리 전체(리스너 포함)를 새로 돈다 | 리뷰 002 M-09, R-025 "순간이동이면 도착 칸에서 수동 발견" — 굴림 한 번·도착 칸 기준 | architect (SPIRITDEPTHS-002 fix 1) |
| 2026-12-01 | AD-27: `World.LastHeroTargetId` = 주인공이 받아들여진 `UseMove`로 **노린** 칸에 있던 야생의 Id(근접·탄·줄기, 명중 여부 무관). 퍼짐·자신·아군·소환·기본 공격(`Move`)·조준 칸에 야생 없음 → 바꾸지 않음. 생물이 사라져도 지우지 않는다(Id는 재사용되지 않고 `Targeting`이 후보가 아니면 무시) | 리뷰 002 M-08, F-022 "직전에 주인공이 기술로 노린 야생" | architect (SPIRITDEPTHS-002 fix 1) |
| 2026-12-01 | AD-28: `Media → Content`(읽기 전용) 허용, `MediaValidator`가 `ContentDb`에서 필수 그림 ID를 얻음. 어떤 Core 모듈도 `Media`를 참조하지 않음 | 리뷰 002 M-10: 문서 모순 해소 | architect (SPIRITDEPTHS-002 fix 1) |
| 2026-12-01 | AD-29: 되살림 HP%의 출처는 `items.json` `revival_lamp.params.hpPct` 하나(balance의 `reviveHpPct` 삭제). 기술 모양·대상 판정(`MoveShapes`)은 `Rules/Combat`(Moves가 Combat을 참조하므로 순환 방지) | 리뷰 002 W-02, 의존 방향 정리 | architect (SPIRITDEPTHS-002 fix 1) |
| 2026-12-01 | F-024 AC-02(해상도별 화면 검사)는 순수 레이아웃 함수 5개 해상도 시험 + CI 플레이어 스크린숏으로 검증하고, 실제 1920×1080 화면 확인은 사용자 플레이테스트 항목으로 둔다 | batchmode CI에서 해상도 변경 불가(AD-25) | Orchestrator |
| 2026-12-01 | AD-30: `LoadError`·`LoadResult`는 `SpiritDepths.Core.Session`(IC-14a, P04)이 소유한다. `SaveCodec.Decode`(P10)는 그 타입을 만들어 돌려준다(`LoadResult.Success`/`Failure`). Save → Session만 있고 Session → Save는 없다 | 리뷰 002 N-01: P04 공개 시그니처(`IRunPersistence.DecodeRun`, `GameHost.ContinueRun`)가 P10 타입을 쓰면 P04가 컴파일되지 않음 | architect (SPIRITDEPTHS-002 fix 2) |
| 2026-12-01 | AD-31: 성장 슬롯 `RuleSet.Growth`(`IGrowthRules`: `GiveExp`·`ProcessLearnQueue`, State/P03). Null: `GiveExp` → `InvalidOperationException("growth not installed")`, `ProcessLearnQueue` 아무것도 안 함. P08 `GrowthSlot`이 `GrowthRules`에 위임. 턴 엔진의 큐 처리와 `SessionTestHooks.GiveExp`는 이 슬롯만 부른다. P04는 가짜로 위임만, R-012 결과는 P08이 시험. 가짜를 넣는 길 = `RuleSetFactory.CreateSessionOnly()`(동결 전) | 리뷰 002 N-03: 앞 작업(P04)이 뒤 작업(P08) 로직을 부르는 곳은 RuleSet으로만(IC-08 패턴) | architect (SPIRITDEPTHS-002 fix 2) |
| 2026-12-01 | AD-32: IMGUI 스킨 접점 `IUiSkin`(P12, `Scripts/Systems/`) + `UiRoot.Skin`(null → 내장 `GUI.skin` 스타일). `UiSkin : IUiSkin`은 P14(`UI/Kit/`)가 만들고 `ScreensInstall`이 넣는다. `GUIStyle`·텍스처는 `OnGUI` 안에서 처음 만들고 `Release()`로 놓음(`UiRoot`가 `OnDestroy`·교체 때 부름). OnGUI의 버튼 누름은 다음 `ProcessFrame`에서 `UiRoot.Click(name)`으로 실행 | 리뷰 002 N-02: 유일한 `OnGUI`(P12)와 스타일 표(P14) 사이 계약 부재 | architect (SPIRITDEPTHS-002 fix 2) |
| 2026-12-01 | AD-33: 호스트 설치 표시: `GameHost.MarkInstalled`/`InstalledModules`(IC-14a). `HostWiring` 설치 첫 줄은 `h.MarkInstalled("persistence" | "guides")`(동결된 `h.Rules`에 표시하지 않음). `GameHost` 생성자·`Attach` 순서 = HostWiring 설치 → 프로필 읽기 → 저장 상태 확인. 앞 작업의 시험은 설치 결과(Null 슬롯·전체 목록)를 단언하지 않음 | architect (SPIRITDEPTHS-002 fix 2) |
| 2026-12-01 | AD-34: `FileSaveStore`: 대체 경로는 대상을 지우지 않고 `.bak`으로 옮긴 뒤 교체, 생성자가 `.bak`에서 복구. 입출력 예외는 경고 한 번으로 흡수(쓰기 포기, 읽기 null) | 리뷰 002 W2-05: 지운 뒤 옮기는 사이에 멈추면 완전한 사본이 지워질 `.tmp`뿐 | architect (SPIRITDEPTHS-002 fix 2) |
| 2026-12-05 | MovementRules.Approach의 BFS 버퍼는 우선 호출마다 할당(P04), World 소유 PathBuffer로 바꾸는 성능 작업 SPIRITDEPTHS-024를 AI(P06) 전 수행 | 리뷰 006·022 I-2, ARCH §11 | Orchestrator |
| 2026-12-05 | World.PathBuffer 도입으로 Approach 할당 제거(SPIRITDEPTHS-024 완료). 먼 목표 BFS 비용(80×40 개방 지도 약 0.9ms)은 P06/P11 시뮬에서 재평가 | 리뷰 024 | Orchestrator |
| 2026-12-05 | 재출현 후보는 R-021 문언대로: 닿을 수 없는 칸(걸음 거리 ∞)도 ≥10으로 후보에 포함 | 리뷰 009 R1, 규칙 문서 수정 없이 최소 변경 | Orchestrator |
| 2026-12-05 | 런이 끝난 뒤 Runtime은 게임·창 입력을 Core에 보내지 않는다(InputMapper.AcceptsGameInput). Core는 여전히 RunEnded로 거부 | 리뷰 014 contract-03, 결과 화면에서 거부음·창 방지 | developer + Orchestrator |
| 2026-12-06 | P05 계약 편차 승인(구현이 정답): D-1 AttackResolved는 그 피해의 HpChanged 직전에 내고 HpAfter=피해 후 HP(CONV §1.8 예외, 자기·동료·소환 모양은 AttackResolved 없음, 위력 0 적대 기술은 Effectiveness 100·Damage 0), D-2 ValidateMove의 NotSupported(미등록 효과)·NoTarget(CanUse 거짓), D-3 IStatusBehaviour 시그니처에 World 인자, D-4 쓰러짐 세부(야생 제거 후 보상, 초점 해제, 주인공은 World에 남음), D-5 리뷰 007 보고 항목. 문서 반영은 SPIRITDEPTHS-026 | 리뷰 007 W-6: 로그·재생 순서상 더 나음, 026이 007에 의존하므로 결정 먼저 기록 | Orchestrator |
| 2026-12-06 | 입구·출구 방의 RoomInfo.RoomTypeId는 "room_empty"(null 아님) — 계약 IC-07은 026에서 갱신 | 리뷰 009 W1 | Orchestrator |
| 2026-12-06 | AD-42: ITimePhase.Run(t)은 소수 시각에도 호출되므로 정수 턴 작업은 t.IsWhole을 먼저 확인 | QA 006 OBS-2, 계약 동기화 4 | architect + Orchestrator |
| 2026-12-06 | 세이브가 있을 때 새 런 확인은 시작 몬스터를 고르는 순간에 묻고, 확인하면 GameHost.NewRun이 포기 기록·세이브 삭제(F-019 AC-06 '확인 시 저장 삭제' 충족). 그 전에 뒤로 가면 세이브 유지 | 리뷰 016 R-1, P14 범위 안 해결 | Orchestrator |
| 2026-12-06 | R-018 행동 점수: 상태만 거는 기술(위력 0)은 맞는 적 수와 무관하게 800점(배수는 피해 기술에만) | P06 C-2, 최소 규칙 유지 — 밸런스 시뮬에서 재검토 | Orchestrator |
| 2026-12-06 | 의존 열 보강: Rules/Recruit → Ai(Perception.BecomeHunting, 영입 실패 시), Rules/Inventory → Rules/Movement(ActionClock·RuleCosts). 순환 없음 | 리뷰 010 W-1, 로직 중복 방지·CONV §1.6 | Orchestrator |
| 2026-12-06 | 가방 칸 범위 밖·빈 칸을 가리키는 UseItem/Drop/Throw/Equip은 InvalidItemTarget으로 거부 | 리뷰 010 W-3, P09가 같은 규칙을 따름 | Orchestrator |
| 2026-12-06 | AD-43: World 칸별 생물 색인(CreatureAt 격자 안 O(1), 격자 밖 선형, Pos setter로만 이동, OnCreatureMoved는 같은 객체 확인). 저장·지문에 없음 | 027·031 성능, 계약 동기화 5(032) | architect + Orchestrator |
| 2026-12-06 | AD-44: PickWanderGoal 규칙(닿는 바닥 전체 중 균등) 유지 — 탐색 한도·A* 없음. §11 예산(Debug, 야생 10·동료 2, ≤0.2 ms/걸음)은 **재정의하지 않음**: 모두 깬 Debug가 지금 0.2~0.39 ms로 초과함을 기록하고, 행동 동일(바이트 단위)한 성능 후속 SPIRITDEPTHS-033을 연다(먼 목표 BFS → 재선택 비용 순). 부족하면 배회 재선택 빈도(AD-08/R-017)는 game-designer 검토 | 리뷰 032 F-1·F-2: 기준 조건을 바꿔 통과시키는 것은 목표 이동 | Orchestrator |
| 2026-12-06 | ExpGainedEvent.ExpAfter = 레벨업·동료 상한 적용 전 값(최대 레벨이면 0)을 계약으로 확정(AD-46 ③) | 리뷰 010 W-8, QA 010 관찰 | architect + Orchestrator |
| 2026-12-06 | IC-17 MediaException.SpriteId 이름 유지(그림이 아닌 소리 ID에도 쓰이나 이름 변경 비용 > 이득) | 계약 동기화 5(032) | architect |
| 2026-12-06 | AD-44 후속 ①②(SPIRITDEPTHS-033) 완료: 야생 StepToward 막힘 칸 스냅숏 + 배회 후보 걷기 성분 캐시(grid 객체·TileGrid.Version 키). 모두 깬 Debug 걸음당 ≤0.2 ms(부하 시 0.21 1회), 행동 바이트 동일(c59a1cd 기준값 20시드×2000걸음). 규칙·재선택 빈도(③)는 바꾸지 않음. 불변식: 지형 변경은 반드시 TileGrid.SetTile(Version 증가) | 리뷰 033 APPROVED_WITH_WARNINGS | Orchestrator |
| 2026-12-06 | AD-47: LightChanged는 값이 바뀐 정수 시각·열매(항상)에만, 빛 0에서는 없음(코드 유지, IC-05 갱신) | 리뷰 011 W-3, 기획 034 (g) | architect + Orchestrator |
| 2026-12-06 | AD-48: Rules/Survival은 Map(읽기·SetTile)에 의존 가능, 열매 효과는 Survival 소유 | 리뷰 011 W-5 | architect |
| 2026-12-06 | AD-49: 비밀 문 공개는 TrapRules.Reveal과 지도 부적이 각각 구현(Items→Traps 의존 금지, 맞는 RevealReason 없음). 순서 SetTile(Door)→TileChanged→SecretDoorRevealed 고정. 세 번째 사용처가 생기면 Rules/Movement 공유 도우미 | 리뷰 011 W-5, 036 | architect |
| 2026-12-06 | AD-50: 모든 지형 변경은 TileGrid.SetTile(Version 증가) — 시야·DistanceField 지형 스냅숏이 의존. 막힘 스냅숏 수명은 다음 BeginBlockedSnapshot까지 | 리뷰 033 contract-01/02 | architect |
| 2026-12-06 | AD-51: 시험에서 Assert.GreaterOrEqual/LessOrEqual 허용(Unity CI 47587431517·47594091454에서 이미 통과) | 리뷰 011 W-6 | architect |
| 2026-12-06 | AD-52: 시험 표기 Spring 추가(037), F-024 AC-08은 ScenarioBuilder.Light(1) + AppRig.Attach로 구성 | 기획 034 | architect |
| 2026-12-06 | 같은 종류 매듭 Equip은 InvalidItemTarget으로 거부(시간·가방 변화 없음; 검사 순서 칸→파티원→같은 종류→BagFull). 코드 변경 SPIRITDEPTHS-037 | 기획 035 (QA 011 (5)) — 적 옆 오클릭으로 턴 손실 방지, Unequip(매듭 없음) 거부와 일관 | game-designer + Orchestrator |
| 2026-12-06 | Travel은 쓰지 않은 샘터를 목적지가 아니면 막힌 칸으로 보고 돌아감(유일 경로면 시작 NoPath·도중 조건 7). 봇은 쉬기 대신 아는 샘으로(P11). 코드 변경 SPIRITDEPTHS-037 | 기획 035 — 샘터는 되돌릴 수 없는 1회 자원 | game-designer + Orchestrator |
| 2026-12-06 | 층 도착 배치는 걸음이 아님(풀·물·함정·샘·수동 발견·진행 굴림 없음). 함정 위에서 영입된 동료는 밟지 않으며, 주인공이 자리를 바꿔 들어서면 주인공이 밟음 | 기획 035 (QA 011 (1)(2)) — 현재 코드 유지 | game-designer |
| 2026-12-06 | AD-53: P10 보스 공개 표면 = IBossScript, BossRules(IBossRules + IBehaviourCatalog, SubCatalogs 포함), BossPhaseListener, BossPhaseStatSource, SummonMoveEffect. 두 스크립트·BossSteps·Find/ScriptOf는 internal. 쓰러짐 순서 BossDefeated → 소환 제거(+초점이면 FocusChanged(null)) → 보상 → 계단 → 경험치 → (10층) EndInVictory, RunEnded는 Session | 리뷰 012 계약 1~3, 계약 동기화 7(039) | architect + Orchestrator |
| 2026-12-06 | AD-54: 저장 불러오기는 예외 없이 Corrupt로 끝남. ① WorldDecoder 불변식 검사(크기 상한·행 검사 후 격자 할당, 층 번호, 생물 칸·시각, 주인공, 필수 참조) ② focus·lastHeroTarget·대기 학습 큐는 발급된 id(1 ≤ id < nextCreatureId)만 요구, 아이템 선택 후보·학습 대기 멤버는 존재해야 함 ③ GameHost가 코덱 예외(OOM 포함)·ContinueRun의 FromWorld/Start 예외를 Failure(Corrupt)로, Session 불변; NewRun은 디코드되는 저장만 포기 기록 ④ Probe는 JSON 파싱 + saveVersion만(디코드 안 함): 비JSON → Incompatible, 디코드 실패 v1 → Resumable 후 Continue에서 Corrupt | 리뷰 012 R-1·R-2·R-6·W-3 — 저장 파일은 신뢰할 수 없는 입력 | architect + Orchestrator |
| 2026-12-06 | AD-55: 이어하기 실패(ContinueFailed) 뒤 새 런은 포기 확인 없이 바로 시작(GameHost.NewRun이 기록 없이 삭제). 구현 P15(SPIRITDEPTHS-017, 범위에 ScreenFlow.cs 추가). 시험 입력은 JSON은 맞고 디코드가 실패하는 v1 저장 | 리뷰 012 W-1 — 모달이 '포기 기록'을 약속하지만 Core는 기록하지 않음 | architect + Orchestrator |
| 2026-12-06 | AD-56: MovePolicy.ForTravel(World, Pos destination)이 ForTravel(World)를 대체(쓰지 않은 샘터는 목적지가 아니면 막힘). ValidateEquip 순서 칸 → 파티원 → 같은 종류 → BagFull | 리뷰 037 계약, 039 | architect |
| 2026-12-06 | SPIRITDEPTHS-012: developer 재시도 한도 도달 → architect에 재배정. 원인 분석: R-2 → R-6 → QA BUG-1~3이 모두 '저장 값 범위 명세 부재'라는 한 종류. architect가 DS-20에 필드별 허용 범위 표(규칙 근거, 증명 못 하면 '검사 안 함')를 쓰고 WorldDecoder를 그 표에 맞춤. 원칙: 엔진이 합법적으로 만드는 상태는 절대 거부하지 않음(Sim 저장 퍼즈로 확인) | QA 012 FIX_REQUIRED, CLAUDE.md 실패 처리(같은 버그 반복 → 원인 재분석, 리뷰 반복 실패 → architect) | Orchestrator |
| 2026-12-06 | 040 수용 기준 W-8을 respawnsDone·investigateWaits로 좁힘. 계속 커지는 카운터(nextCreatureId·덱 draws/refills)와 perm·hp는 고정 디코더 한계로 재저장 가능성을 보장할 수 없어 엔진 포화가 필요 → SPIRITDEPTHS-041(낮은 우선순위, 편집된 저장 전용) | 리뷰 040 R-2: 범위 밖(State/Util/Rules) 변경, 정상 플레이 영향 없음 | Orchestrator |
| 2026-12-06 | 이어하기 거부 규칙(040): 이미 끝난 런이 담긴 저장(W-9)·주인공 차례가 64턴 넘게 밀림·강제 대기 64회 초과·Start 중 예외·Start 중 런 종료는 Corrupt, 기록 없음. NewRun은 ContinueRun이 재개할 수 있는 저장만 포기로 기록(TryResume 공유). 대기 아이템 후보는 중복 없음·주인공/동료만·가방 칸 수 이하·가방에 있는 종류만, 그다음 ApplyChoice 시험(복원 중 규칙 실행 금지의 유일한 예외). 계약 문서 반영은 SPIRITDEPTHS-042 | 리뷰 040 W-A, 편집된 저장이 타이틀을 멈추거나 거짓 기록을 남기지 않게 | Orchestrator |
| 2026-12-06 | 기준 봇 대체 규칙(§13.2 9번, 임시): 1~8번이 아무것도 못 하면(Travel로 닿는 탐험 경계·계단 없음) 드러난 함정도 지나갈 수 있는 걸음 경로로 가장 가까운 탐험 경계(없으면 계단) 쪽으로 Move 한 걸음, 그것도 없으면 Search. 기획 문서 반영은 다음 밸런스 작업의 game-designer | 리뷰 013 W-1: 좁은 복도의 드러난 함정 뒤에서 봇이 빛 0까지 대기(시드 37), 밸런스 지표 왜곡 | Orchestrator |
| 2026-12-06 | InfoQuery는 기억된(보이지 않는) 칸에 현재 지형을 보여 줌(기억 지형 배열 없음) — 시야 밖 지형 변화가 드물어 수용, R-004 엄밀 구현은 필요 시 별도 작업 | 리뷰 013 W-3 | Orchestrator |
| 2026-12-06 | 기준 봇 매듭 규칙: 저장 상태만으로 정함(IC-16 내부 상태 = 층 도착 시각만). 매듭이 없으면 가방에서 선호 순서(튼튼 → 날쌘 → 울림, 콘텐츠 순서) 첫째, 있으면 더 선호하는 다른 종류만 교체, 같은 종류 금지. '마지막으로 주운 매듭' 문구는 저장 필드 없이 판정 불가(교체 후 무한 반복) → §13.2 문구는 game-designer가 밸런스 작업에서 갱신. 대체 규칙 9의 걸음 경로는 드러난 함정과 쓰지 않은 샘도 지날 수 있음 | 리뷰 013 R-2·W-1 후속, 최소 변경 | Orchestrator |
| 2026-12-06 | 던지기 미리보기는 파티가 보는 칸의 생물·문만 반영 — 보이지 않는 생물이 경로에 있으면 실제 던지기가 미리보기보다 짧을 수 있음(정보 누출 방지 우선, R-004/R-023) | 리뷰 013 R-1 | Orchestrator |
| 2026-12-06 | 기술 조준(Targeting.ForMove)도 던지기 미리보기와 같은 원칙: 직선·광선 후보는 파티가 보는 생물·문만으로 계산, 실제 기술은 실제 위치로 적중. 미리보기는 한 번도 본 적 없는 칸에서 멈추지 않음(미지 지형 비노출) | QA 013 BUG-1·BUG-2, 리뷰 013 R-1과 같은 정보 누출 종류 | Orchestrator |
| 2026-12-06 | 기술 조준(ForMove)은 생물·문은 파티가 아는 것만, 지형은 실제 지형으로 직선·광선을 판정(한 번도 못 본 칸 포함) — 수용. 막힌 기술 사용은 NoTarget으로 시간 소모 없이 거부되므로 플레이어가 같은 정보를 공짜로 얻을 수 있어 실질 누출 없음. 던지기 미리보기(미지 칸 = 열림)와 다름을 IC-15에 기록(042) | 리뷰 013 W-7, 두 대안 모두 QA 시험 전제와 충돌 | Orchestrator |
| 2026-12-06 | 041 nextCreatureId 포화: `World.AddCreature`가 한도(2^30)에서 null 반환, RespawnPhase·SummonMoveEffect는 null이면 건너뜀(RespawnsDone은 그대로 셈). 한도에 도달한 편집 세이브의 보스 층은 보스 없음(승리 불가, 플레이·저장 가능)을 수용 | 합법 플레이에서는 도달 불가(필요 id ≪ 2^30); 재번호는 참조 무결성을 깨므로 거부 | Orchestrator |
| 2026-12-06 | AD-57: NewRun·ContinueRun은 GameHost.TryResume(ResumeProblem → FromWorld+Start → 런 미종료)을 공유. 끝난 런·주인공 next > now+64턴·강제 대기 > 64·Start 예외·Start 중 종료 → Corrupt, 기록 없음. NewRun은 TryResume을 통과한 저장에만 포기 기록(AD-54 ③ 좁힘) | review 040 W-2/W-A, 계약 동기화 8(042) | architect + Orchestrator |
| 2026-12-06 | AD-58: 문 칸 시야 규칙 유지 — 보이지 않는 생물이 연 문을 비스듬히 보면 칸이 어두워짐(QA 013 O-1 수용). 플레이테스트에서 악용이 보이면 디자이너 R-004 규칙 + Map 작업으로 재검토 | 신호가 작고 드묾(17/13,273), 고치면 AI 지각과 Sim 기준선이 바뀜 | architect |
| 2026-12-06 | AD-59: §11 Sim 예산을 카테고리별로 — Sim 명령 전체 ≤ 15분(이전 6분); 봇·밸런스 ≤ 3분(유지), 생성 ≤ 2, AI ≤ 1, 저장 퍼즈 ≤ 6, QA 퍼즈·정책 ≤ 6, 기타 ≤ 1. 초과는 보고 사항이지 실패가 아님; AC로 고정된 시드 범위는 줄이지 않음 | 50개 Sim 실측 10m58s–12m04s; 증가분은 버그를 잡은 커버리지(QA 013 BUG-1)와 DS-20 원칙 1의 유일한 플레이 기반 검사 | architect + Orchestrator |
| 2026-12-06 | 041 리뷰 후속: 범위에 Testing/SessionTestHooks.cs(한도에서 InvalidOperationException, W-3)·Gen/SpawnRules.cs(CreateWild null 문서)·Rules/Recruit/RecruitRules.cs·Query/Targeting.cs(hp% long 계산, W-5)를 추가해 같은 수정 회차에서 처리. 041 계약 표면(IC-01/03, DS-20, §14)은 041 완료 뒤 계약 동기화 9에서 반영 | 작은 변경이라 후속 태스크보다 한 회차로 묶는 편이 저렴; 042는 041에 의존하지 않았음 | Orchestrator |
| 2026-12-06 | 017 Unity 컴파일 실패(CS0104 CursorMode 모호, CI 47705269419) 수정을 qa-engineer에 재배정(developer 재시도 2회 소진; 테스트 전용 별칭 수정이라 QA 권한 안). task.py --agent 재배정이 QA 커밋 003fe98에 함께 들어감 — Orchestrator 의도대로임(review 017 W4-1) | 수정이 테스트 파일 한 줄이고 QA 소유 경로 | Orchestrator |
| 2026-12-06 | 밸런스 1차 적용 순서: 044(content-designer, 데이터만) → 045(developer, 같은 브랜치에서 봇 규칙·lightDim 파급·시험 갱신·900런 재측정) → 둘을 함께 병합. 데이터만 먼저 병합하면 옛 값을 고정한 Core 시험 약 270개가 깨지므로 따로 병합하지 않음 | 데이터 소유권(content-designer)은 지키되 main은 항상 초록 | Orchestrator |
| 2026-12-06 | 남은 작업 계획: 046 계약 동기화 9(017·041·043 파급 + 아이콘 훅·Label 배경·코어 직선 도우미·HUD 기술 버튼 조준·모달 게이팅 설계) → 047 P14/P15 후속 구현; 048 기획 정리(AD-57 포기 조건·알림 위치). 044·046·048은 범위가 겹치지 않아 병렬 | 리뷰 017/041/043 후속 | Orchestrator |
| 2026-12-06 | 043 이전 형식의 저장(1~4층 보장 묶음에 튼튼 이슬·단련 부적이 남은 저장)은 지원하지 않음 — 불러오면 Corrupt(guarantees[0].remaining 범위). 출시 전이라 로컬·개발 저장만 해당 | review 044 W-2; 저장 이전 변환 코드를 두지 않는 편이 단순 | Orchestrator |
| 2026-12-06 | 046 리뷰 R-1: 코어 `Targeting.KnownLine`은 파티가 아는 규칙(안 본 칸은 열림)으로 정의 — 조준 미리보기가 안 본 벽을 드러내지 않음. `KnownHit`(ForMove)은 실제 지형 그대로. 커서가 빨간데 선이 안 본 벽을 지나 그려지는 불일치는 던지기 미리보기 원칙처럼 수용 | 정보 누출 차단(QA 013 BUG-2와 같은 원칙), 047의 "동작 동일" 요구와 일치 | Orchestrator |
| 2026-12-06 | AD-60: P15 창 표면이 계약. 커서는 항상 열린 리스너(IsOpen = AwaitingCommand, IsModal = Mode≠None), 1~3 키를 InputMapper.Map 전(프레임 3단계)에 받음. 모든 선택 종료는 `CursorWindow.Cancel()`/`WindowContext.CloseAll()`. 층 순서 210/300/320/350/400/450/500. UI 틱 계약 없음(Clock·HoverSource) | 리뷰 017 계약 갱신 1~4·9 | architect (046) |
| 2026-12-06 | AD-61: 가이드 알림·커서 힌트는 왼쪽 옆 열의 Panel, Label 배경 스타일 추가 안 함(F-021은 048이 맞춤). AD-62: 런 아이템 아이콘 = `UiItem.Sprite` + `UiRoot.IconOf`(`!= null` 검사, `??` 금지), 가방은 `BoardView.ItemSprite` | 리뷰 017 R-7·R-8 | architect (046) |
| 2026-12-06 | AD-63: 코어 공개 `Targeting.KnownLine(World, MoveDef, Pos)` = 기술 조준 미리보기 선(안 본 칸은 열림, CursorWindow 동작 바이트 동일); KnownHit·ForMove는 실제 지형 유지. AD-64: HUD 기술 버튼도 키처럼 조준(BeginAim, 아니면 UseMove). AD-65: 모달이 열리면 타이틀·스타터 버튼 비활성. AD-67: SoundBoard `BgmVolume`/`SfxVolume` 읽기 전용(0..100, 초기 80) | 리뷰 017 W-6·W-7·R-5, 046 리뷰 R-1 | architect (046) |
| 2026-12-06 | AD-66: 엔진 포화 한도(041) — MaxNextCreatureId 2^30(AddCreature null), HpLimit 2^30, MaxStatBoost 2^20, 덱 계수기는 int.MaxValue에서 고정, hp%는 long(AI는 047에서 고정); 한도 도달 보스 층에 보스 없음 수용 | SPIRITDEPTHS-041 | architect (046) |
| 2026-12-06 | 046 리뷰 W2-1: 커서 `Opened`가 Cancel()로 지워지지 않아 `Close(WindowId.Cursor)` 결과가 입력 이력에 따라 달라짐 → 047에서 `CursorWindow.Cancel()`이 `Opened`도 지우게 고치고(WindowBase에 protected 재설정), 다음 계약 동기화에서 문구를 "Close(Cursor)는 현재 커서를 끝낸다"로 정리 | 이력 의존 동작 제거가 문서만 고치는 것보다 단순 | Orchestrator |
| 2026-12-06 | 045 Sim 실패(닫힌 비밀 방 Search 반복, 14/900런)는 §13.2 9번의 빈틈 → 049(game-designer)가 규칙을 정하고 045 수정 회차에서 구현·재측정. 시험 단언(maxSearch)은 049가 정한 수치로만 바꾼다 | 코드가 아니라 명세 빈틈, 단언 약화 금지 | Orchestrator |
| 2026-12-06 | AD-68: 044 이후 런이 길어져 Sim 전체 18분 25초(QA 퍼즈·정책 652초 > 360초). 예산(AD-59, 전체 ≤ 15분)은 유지하고, 045 QA 단계에서 qa-engineer가 Qa013LeakFuzz 등 표본을 런당 결정 수 상한으로 묶어 예산 안으로 맞춘다(런·스타터 범위는 줄이지 않음, 근거와 전후 표본 수를 보고) | 런이 길어져 늘어난 표본은 새 코드 경로가 아님; 예산 증액보다 표본 정규화가 작음 | Orchestrator |
