# Review — SPIRITDEPTHS-043 (밸런스 1차: 조정값 + §13.2 봇 문구) — 재검토

- Reviewer: code-reviewer · 대상: 수정 커밋 `c2c77db`, `e2988a6` (1차 검토 `e70dad1` 이후), 원 변경 `48cb65d` (base `612cdfb`)
- **결과: APPROVED_WITH_WARNINGS** → status COMPLETED(verification = review만), `review=pass`

## 이력
- 1차 (`e70dad1`): CHANGES_REQUESTED — R-1 F-010 AC-10 자는 비율, R-2 GAME_RULES 깨어남 30% 잔존, R-3 서리토 3층 사망 비율 누락, R-4 변경표 파일·필드/glow_fruit.description, R-5 §13.2 규칙 8 늦은 층 폴백, R-6 규칙 9 첫 걸음. 경고 W-1~W-7.
- 2차 (이 보고서): 필수 6건 모두 해결, W-1~W-5 반영. 남은 것은 아래 경고뿐.

## 실행한 검증
| 명령 | 결과 |
|---|---|
| `check_scope.py SpiritDepths SPIRITDEPTHS-043` | OK |
| `verify_core.sh SpiritDepths` | PASS (3195/3195; 데이터·코드는 아직 043 이전 값 — 문서 태스크) |
| `check_meta.py Games/SpiritDepths/Unity` | OK |
| §13.4 새 수치 대조 (`/tmp/claude-0/rv-043-balance/sim900.log`, 900시드) | 스타터별 표(승률 31.6/33.2/43.8, 5층 도달 75.6/87.6/65.6, 보스1 98.1 등)·층별 사망 비율·"서리토 3층 외 17% 이하"(최대 불씨톨 6층 15.9%) 모두 일치 |
| `ReferenceBot.cs` `ExploreDecision`/`FallbackStep`/`WalkPassable` 대조 | 규칙 8(d==0 제외, late 시 계단 실패 → frontier Travel)·규칙 9(9번 걸음 조건, `MovementRules.Approach`) 문구와 일치 |

## 1차 필수 항목 확인
| id | 위치 | 판정 | 근거 |
|---|---|---|---|
| R-1 | FEATURE_SPECS F-010 AC-10 | 해결 | 1층 67~73 / 2~4층 57~63 / 6~9층 27~33%, 층 묶음별 집계 명시 |
| R-2 | GAME_RULES R-001 흐름 표·R-009 | 해결 | 둘 다 "깨어남 굴림(`wakePct`, R-017)". 남은 "깨어남 30%"는 CONTENT §13.4 원인 1(043 이전 상태 서술)뿐 — 정당 |
| R-3 | CONTENT §13.4 결과 표·잡음과 여유, §7.1 | 해결 | 22.0%(38/172) / 24.7%(125/505) 행 추가, 가장 가까운 경계로 명시, 900시드 재확인 지시, §7.1에도 대가 기록 |
| R-4 | CONTENT §13.4 바꾼 값 | 해결 | 파일·id·필드 열 추가, `glow_fruit.description` 행 추가, 1차 후속 작업 1 목록과 행 단위로 일치 |
| R-5 | CONTENT §13.2 규칙 8 | 해결 | 탐험 경계 정의(주인공 칸 제외) + "500턴 지났어도 계단 불가 → 경계로 Travel(9번으로 안 넘어감)" — 코드와 일치 |
| R-6 | CONTENT §13.2 규칙 9 | 해결 | 첫 걸음 = 공통 약속 "한 칸 다가가기" 후보·동률(경로 −1 → d² → 방향 순서), 막힌 칸 = "9번에서 막힌 칸"(보이지 않는 생물·동료는 막지 않음) — `FallbackStep` 술어와 일치 |
| W-1 | F-025 AC-05 (f) | 반영 | 열매 있으면 쉬기 유지 사례로 조건 분기 검증 가능 |
| W-2 | §13.2 거리 두 가지 | 반영 | "9번 걸음 거리"로 개명, 공통 약속과 다름 명시 |
| W-3 | GAME_DESIGN :28, :59 | 반영 | 단, 태그 위치 nit → W-A |
| W-4 | §13.4 스타터별 표·남은 문제 2 | 반영 | "보스1 속성 비대칭" 진단으로 재작성 |
| W-5 | CONTENT §11 예상 줄 | 반영 | "043 이전 입력값" 표시 + 측정 Lv 중앙값 |
| W-6, W-7 | Docs/tech·코드 파급 | 범위 밖 | 아래 후속 작업 3에 그대로 유지 |

## 경고 (Warnings)

**W-A (low, 체커 X-1 — 확인함)** `Docs/design/GAME_DESIGN.md:59` 성장 자원 행
- 문제: "…6~9층 묶음에 2개·3개 보장, 보스1 보상 튼튼 이슬 1(SPIRITDEPTHS-043)"에서 태그가 보스1 보상 바로 뒤라, 보스1 보상을 043이 도입한 것처럼 읽힌다. 보스1 보상 튼튼 이슬 1은 043 이전부터 있었다(base `612cdfb`의 bosses.json `reward`, GAME_RULES R-026 처치 보상).
- 영향: 출처 표기만의 문제. 값은 맞고 AC·데이터 작업에 영향 없음.
- 수정: 태그를 시작 가방 절로 옮긴다 — "시작 가방에 튼튼 이슬 2·단련 부적 3(미확인, SPIRITDEPTHS-043), 6~9층 묶음에 2개·3개 보장, 보스1 보상 튼튼 이슬 1". 다음 설계 문서 수정 때 함께 해도 된다.

**W-B (info)** 1차 W-6/W-7(Docs/tech DS-8·balance 예시·INTERFACE_CONTRACTS "Dim(1~lightDim 100)"·`ContentValidator.NestAndVaultWilds`, lightDim 100 하드코딩)은 이 태스크 범위 밖이라 그대로 남아 있다 — 아래 "계약 갱신 필요 / 후속 작업"으로 Orchestrator가 태스크화할 것.

## 계약 갱신 필요 / 후속 작업 (1차 보고서에서 유지)

### 1. content-designer — 데이터 변경 목록 (`Unity/Assets/Game/Data/Resources/Content/`)
| 파일 | id / 경로 | 필드 | 이전 → 이후 |
|---|---|---|---|
| balance.json | values | `regenPct` | 5 → 6 |
| balance.json | values | `wakePct` | 30 → 10 |
| balance.json | values | `lightDim` | 100 → 150 |
| rooms.json | room_nest | `params.wilds` | 3 → 1 |
| floors.json | floor 1 | `initialWilds` / `levelMin` / `levelMax` | 4/1/2 → 2/1/1 |
| floors.json | floor 2 | `levelMin` / `levelMax` | 2/3 → 1/2 |
| floors.json | floor 3 | `levelMin` / `levelMax` | 3/4 → 2/4 |
| floors.json | floor 3 | `spawnDeck` clodpup / foxfire weight | 3/1 → 2/2 |
| floors.json | floor 4 | `spawnDeck` clodpup / foxfire weight | 2/1 → 1/2 |
| floors.json | floors 6/7/8/9 | `initialWilds` | 6/7/7/8 → 7/8/8/9 |
| floors.json | floors 6~9 | `sleepPct` | 60 → 30 (1층 70, 2~4층 60 그대로) |
| item_decks.json | categoryDeck `fruit` | `weight` | 2 → 1 |
| item_decks.json | `guarantees[0]` (floors 1~4) | `items` | dew_sturdy 2·charm_temper 3 삭제, bond_ribbon 2만 남김 |
| item_decks.json | `startBag` | 항목 추가(순서 유지) | bond_ribbon 1, small_glow_fruit 1 **뒤에** dew_sturdy 2, charm_temper 3 |
| items.json | glow_fruit | `params.light` | 300 → 200 |
| items.json | glow_fruit | `description` | "먹으면 빛을 300 채워요(최대 500)." → "먹으면 빛을 200 채워요(최대 500)." |
| species.json | sparknut | `base.hp` / `base.def` | 20/4 → 24/5 |
| species.json | frostbun | `base.def` | 6 → 5 |
| species.json | iciclehare | `base.hp` / `base.def` / `growth.hp` | 30/7/5.5 → 26/6/5.0 |
| species.json | bellcrab | `base.atk` | 22 → 36 (bosses.json 변경 없음, 2페이즈 ×1.2는 규칙) |

- guides.json G06은 문구만 있고 숫자·조건이 없어 변경 없음(조건은 `GuideConditions`가 `lightDim`을 읽음).

### 2. developer — 봇 규칙 "희미할 때 쉬지 않음" (`Core/Bot/ReferenceBot.cs`)
- `RestOrSpring`에서 샘 Travel이 불가할 때, `w.Light <= balance.lightDim`이고 가방에 small_glow_fruit·glow_fruit가 하나도 없으면 `Rest` 대신 `null`을 돌려 다음 규칙으로 넘어간다(2번·6번 공통; 샘이 우선).
- F-025 AC-05 (a)~(e) (+ 수정 후 (f)) Core 시험, AC-06 Sim(900런 15,000 내 종료 + §13.1 전부 OK) 확인. 데이터 변경과 **같은 측정**에서 확인(§13.4 남은 문제 3).
- 규칙 8 late-floor 폴백(R-5)과 규칙 9 첫 걸음(R-6)은 현재 코드가 이미 그 의미이므로 코드 변경 없음, 문서만.

### 3. developer — 표시·주석 파급 (lightDim 등)
- `Core/Bot/BalanceReport.cs:114` 지표 라벨 "빛 ≤ 100 + 열매 없음…" → "빛 ≤ 희미함 기준 + 열매 없음…"(§13.1) 또는 lightDim 값으로 생성.
- `Core/Bot/BotRunner.cs:140` 주석 "빛 ≤ 100" → 희미함 기준.
- `Core/Guides/GuideConditions.cs:21` 주석 "G06 light ≤ balance.lightDim (100)" → (150).
- `Scripts/UI/Hud/HudTexts.cs:19` `DefaultLightDim = 100` → 150 (데이터에 키가 없을 때의 기본값). `Core/Events/LightBand.cs`·`Scripts/UI/Kit/UiPalette.cs`·`Scripts/UI/Hud/HudLayer.cs`의 100 주석도 정리.
- architect: `Docs/tech/DATA_STRUCTURE.md` balance 예시(lightDim 150, regenPct 6, wakePct 10), DS-8 덱 합 규칙·room_nest 예시·sleepPct 설명, `INTERFACE_CONTRACTS.md:588` "Dim(1~lightDim 100)", `ContentValidator.NestAndVaultWilds` 근거(W-6).

### 4. 시험 파급 (developer / qa-engineer, `Tests/EditMode/Core/`)
- F-010 AC-10 Sim(`GenSimTests.F010_AC10_SleepingRatioOfInitialWilds`): 2~4층과 6~9층을 따로 집계, 6~9층 27~33% (R-1 반영 후 AC대로). `DungeonGeneratorTests.F010_AC10_Light_*` 주석의 57–63% 문구도.
- F-010 AC-01 `Roll(30)/Roll(31)` → `Roll(10)/Roll(11)`.
- F-015 AC-01/02(1~4층 보장 리본만, 6층 튼튼 이슬·1층 리본 평균), AC-05/AC-09(처음 14번 = 이슬 6·부적 5·열매 1·리본 1·매듭 1).
- 시작 스탯·가방에 기대는 AC: F-001 AC-01/AC-06, F-005 AC-09, F-007 AC-13, F-008 AC-01/AC-06, F-014 AC-03/AC-10/AC-29, F-016 AC-08/AC-10/AC-12/AC-13, F-019 AC-07, F-023 AC-08/AC-14(b)(d), F-025 AC-04/AC-05/AC-06. 기존 시험이 HP 20·DEF 4·빛 +300·lightDim 100·regen 5%를 하드코딩했으면 AC 값으로 갱신(약화 금지).
- ContentValidator·데이터 스냅샷 시험이 위 값을 고정하고 있으면 함께 갱신.
- F-025 Sim: BalanceReport 900런을 다시 돌려 §13.4 표(특히 R-3의 서리토 3층 사망 비율, 5층 도달률)를 갱신.
