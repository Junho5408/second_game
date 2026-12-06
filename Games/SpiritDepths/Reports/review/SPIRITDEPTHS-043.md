# Review — SPIRITDEPTHS-043 (밸런스 1차: 조정값 + §13.2 봇 문구)

- Reviewer: code-reviewer · 대상: design commit `48cb65d` (base `612cdfb`), `Docs/design/` 변경만 검토(main 병합분 제외)
- **결과: CHANGES_REQUESTED** → status FIX_REQUIRED, `review=fail`

## 실행한 검증
| 명령 | 결과 |
|---|---|
| `check_scope.py SpiritDepths SPIRITDEPTHS-043` | OK |
| `verify_core.sh SpiritDepths` | PASS (3195/3195; 데이터·코드는 아직 043 이전 값) |
| `check_meta.py Games/SpiritDepths/Unity` | OK |
| 사전 검토의 스크래치 측정 로그 확인 (`/tmp/claude-0/rv-043-balance/sim900.log`) | §13.4 표 재현, frostbun 3층 사망 비율 24.7% (900시드) 확인 |

## 총평
수치 변경의 근거·측정·기각한 대안이 §13.4에 잘 정리되어 있고, 시작 스탯이 바뀐 AC(F-001 AC-01/06, F-005 AC-09, F-007 AC-13, F-008 AC-01/06, F-014 AC-03/10/29, F-015, F-016 AC-08/10/12/13, F-019 AC-07, F-023 AC-08/14, F-025 AC-04)의 산술을 R-005/R-007/R-010으로 다시 계산해 모두 맞음을 확인했다
(예: F-008 AC-06 30/44 → Lv7 34/48 → 진화 37/51, F-016 AC-10 floor(49×6/100)=2 ×20 = HP 41, F-019 AC-07 floor(36×1.2)=43, F-005 AC-09 (4+4)×10/15 → 5).
§13.2 규칙 1·4b·5·9와 "쉬기 대신 샘"은 `ReferenceBot.cs`와 대조해 일치한다(매듭 순서 = items.json 순서 sturdy → nimble → resonance).
그러나 **같은 Docs/design 안에 043 값과 모순되는 AC·규칙 문구가 남아** 다음 태스크(content-designer·developer·QA)가 어느 쪽이 맞는지 추측해야 한다. 문서 태스크 기준(체크리스트 9)으로 CHANGES_REQUESTED.

## 필수 수정 (Required)

**R-1 (high, consist-01)** `FEATURE_SPECS.md:243` F-010 AC-10
- 문제: "2~4·6~9층 초기 야생 중 자는 중 비율 57~63%"가 그대로다. R-017(`GAME_RULES.md:332`)·CONTENT §7 "자는 비율"·§13.3은 6~9층 30%.
- 영향: 실행 가능한 시험 `GenSimTests.F010_AC10_SleepingRatioOfInitialWilds`가 2~4·6~9층을 합쳐 57~63%를 단언한다. 새 데이터에서 합산 기대값 ≈ (16×60 + 32×30)/48 ≈ 40% → 데이터 반영 즉시 실패, QA는 AC와 데이터 중 무엇이 틀렸는지 알 수 없다.
- 수정: AC를 나눈다 — 1층 67~73%, 2~4층 57~63%, 6~9층 27~33%(SPIRITDEPTHS-043). (1층은 초기 야생 2 × 1000시드 = 2000표본이라 67~73% 그대로 충분.)

**R-2 (low, consist-02 + testab-05 통합)** `GAME_RULES.md:69`(R-001 진행 흐름 행 "깨어남 30%")·`GAME_RULES.md:214`(R-009 "R-017 깨어남 30% 굴림")
- 문제: R-017(`:319`)은 d100 ≤ 10(`wakePct`). 043이 수정한 파일 안의 모순.
- 영향: 구현값은 데이터에서 오므로 동작 영향은 없으나 규칙 문서 내부 모순.
- 수정: 둘 다 "깨어남 굴림(`wakePct`, R-017)"으로 숫자 없이 쓰거나 10%로.

**R-3 (medium, balance-01)** `CONTENT_SPECS.md` §13.4 "잡음과 여유"·추정 결과 표
- 문제: §13.1이 판정하는 "스타터별 층 사망 비율 ≤ 25%" 중 **서리토 3층 = 22.0% (300시드, 38/172) / 24.7% (900시드, 125/505)**로 여유 0.3%p, 보고서 전체에서 경계에 가장 가까운 판정 지표인데 목록에 없다. 043의 3~4층 흙강아지 → 도깨비불 교체가 바로 이 지표를 올린다.
- 영향: content-designer/QA의 공식 재측정(F-025 AC-06)에서 이 줄이 FAIL로 나올 수 있는데, §13.4는 "모두 OK"라고만 말해 원인 추적이 늦어진다. 2차 조정 1순위가 "서리토 너프"라 같은 방향으로 더 가면 거의 확실히 FAIL.
- 수정: 결과 표와 "경계에 가까운 지표"에 추가(22.0% / 24.7%, 상한 25%), "900시드로 재확인" 명시. 3층 교체를 되돌릴 필요는 없다(4층만 교체는 이미 시험·기각됨, §13.4 "시험했지만 채택하지 않은 값").

**R-4 (low, consist-04 일부)** `CONTENT_SPECS.md` §13.4 "바꾼 값"
- 문제: 빛열매 300 → 200 행이 데이터 필드를 말하지 않고, 플레이어에게 보이는 `items.json` `glow_fruit.description` "먹으면 빛을 300 채워요(최대 500)."의 갱신이 빠져 있다. 태스크 설명은 (file, id, field, old→new) 목록을 요구했고, 설계자는 이를 완료 보고(대화)에만 두었다 — AGENTS §10에 따라 영속 문서에 있어야 한다.
- 수정: §13.4에 파일·필드 열을 붙이거나(아래 "후속 작업 1"과 같은 형태) 최소한 `glow_fruit.description` 행을 추가.
- 기각한 부분: "벼락종게 ATK 22(26) → 36(43)이 phases[1].atkPct 변경으로 읽힘" — bosses.json에는 페이즈 ATK 배율 필드가 없고(×1.2는 규칙 R-026), CONTENT §2·§10.2가 base ATK 36을 명시하므로 모호하지 않다. 제외.

**R-5 (low, testab-01)** `CONTENT_SPECS.md` §13.2 규칙 8
- 문제: "500턴이 지났지만 계단이 기억되지 않았거나 계단 Travel이 거부됨 + 탐험 경계가 Travel로 닿음"의 결과가 문장상 9번(Move 한 걸음)으로도 읽힌다. 코드(`ReferenceBot.ExploreDecision`)는 `Travel(frontier)`.
- 영향: 태스크 AC "§13.2가 구현된 봇과 일치"의 문구 공백, QA가 이 경우를 단언할 수 없음.
- 수정: 규칙 8에 "500턴이 지났어도 계단으로 갈 수 없으면(기억 안 됨·Travel 거부) 탐험 경계가 있으면 그곳으로 Travel한다(9번으로 넘어가지 않음)." 추가. (주인공 칸 자체를 경계 후보에서 빼는 점(d==0)도 한 마디 덧붙이면 좋다.)

**R-6 (low, testab-06)** `CONTENT_SPECS.md` §13.2 규칙 9 "걸음 경로를 따라 `Move` 한 걸음"
- 문제: 최단 경로가 여럿일 때 첫 걸음 선택이 없다. 코드는 `MovementRules.Approach` → 공통 약속 "한 칸 다가가기"(경로 −1 후보, d² 최소, 방향 고정 순서)를 쓰되 막힘 판정은 9번 걸음 조건(드러난 함정·샘 통과 가능, 보이지 않는 생물·동료는 막지 않음).
- 영향: 이번 태스크가 새로 문서화한 규칙에서 정확한 `Move(dir)` 기대값을 유도할 수 없음(체크리스트 9).
- 수정: "첫 걸음은 공통 약속 '한 칸 다가가기'의 후보·동률 규칙을 따르되, 막힌 칸 판정은 9번 걸음 조건을 쓴다." 추가.

## 경고 (Warnings — 이번 수정에 함께 반영 권장)

- **W-1 (low, testab-02)** F-025 AC-05: "가방에 열매가 하나도 없으면" 조건을 가르는 사례가 없다((c)는 3번이 먼저 먹고, (a)(b)(d)는 가방이 비어 있음). "희미하면 무조건 쉬지 않음"으로 잘못 구현해도 5사례 모두 통과. 수정: (f) AC-04 구성, 샘 없음, `HP=7`(hp% 29), 회복 이슬 없음, 빛 150, 가방에 작은 빛열매 1 → `Rest`(2번이 3번보다 먼저, 열매가 있으므로 쉬기 유지).
- **W-2 (low, testab-03)** §13.2 "걸음 거리"(9번)가 GAME_RULES 공통 약속의 전역 용어 "걸음 거리"(벽·숨은 비밀 문만 막음, 기억 무관)와 이름이 같다. "9번 걸음 거리"처럼 이름을 바꾸거나 "(공통 약속의 걸음 거리와 다름)"을 붙인다.
- **W-3 (low, consist-03)** `GAME_DESIGN.md:28, :59`: 성장 자원이 "1~4층·6~9층 묶음마다 2개·3개 보장"으로 남음. "시작 가방 튼튼 이슬 2·단련 부적 3, 6~9층 묶음 2·3"으로.
- **W-4 (low, balance-02)** §13.4에 스타터별 5층 도달률·보스1 승리율이 없다. 900시드: 도달 75.6/87.6/65.6%, 보스1 승리(도달 대비) 72.5/63.4/98.1%. 퐁당이 보스1 61~63%는 전체 목표 70% 아래이고, 서리토는 1~4층에서 가장 약하며 강점은 보스1(얼음→땅)에 몰려 있다. "남은 문제 2"의 진단을 "서리토 초반 너프"가 아니라 "보스1 속성 비대칭"으로 다시 쓰고 스타터별 표를 추가할 것.
- **W-5 (low, balance-04)** CONTENT §11 "예상" 줄(처치 수·평균 경험치)이 043 이전 입력값. "043 이전 추정, 측정값은 §13.4"로 표시하거나 다시 계산.
- **W-6 (low, consist-05, architect 몫)** `Docs/tech/DATA_STRUCTURE.md` DS-8 "덱 합 > 초기 야생 + 둥지 3 + 보물방 1"·room_nest 예시 wilds 3·sleepPct 설명, `ContentValidator.cs:144` `NestAndVaultWilds = 4`. 새 값으로도 모든 층 통과(9층 여유 1)라 실패는 없음 → 후속 작업으로만 기록.
- **W-7 (low, testab-04)** lightDim 100 하드코딩 파급(설계 범위 밖) — 후속 작업 3에 목록화.

## 후속 작업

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

## 사전 검토 결과 대조
| id | 판정 | 비고 |
|---|---|---|
| consist-01 | 동의, high → R-1 | |
| consist-02 / testab-05 | 동의(중복), low → R-2 | |
| consist-03 | 동의, low → W-3 | |
| consist-04 | 일부 동의 → R-4 | bellcrab phases[1].atkPct 부분은 해당 필드가 없어 제외 |
| consist-05 | 동의, low → W-6 (architect 후속) | |
| testab-01 | 동의, low → R-5 | 새로 문서화한 규칙의 공백이라 필수로 올림 |
| testab-02 | 동의, low → W-1 | |
| testab-03 | 동의, low → W-2 | |
| testab-04 | 동의, low → W-7·후속 3 | |
| testab-06 | 동의, low → R-6 | 체크리스트 9(유도 불가) |
| balance-01 | 동의, medium → R-3 | 로그로 24.7% 확인 |
| balance-02 | 동의, low → W-4 | |
| balance-04 | 동의, low → W-5 | |
