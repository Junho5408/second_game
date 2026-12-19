# SpiritDepths 데이터 구조

> 담당: architect · 기준 태스크: SPIRITDEPTHS-002. CONTENT_SPECS의 표를 옮길 JSON 형식(DS-1~DS-16), Unity 로드 경로(DS-17),
> 월드 상태·세이브(DS-20)·프로필(DS-21), 픽셀아트·소리 자료(DS-30~DS-32). C# 타입은 INTERFACE_CONTRACTS IC-03·IC-07·IC-17.
> 값은 CONTENT_SPECS가 기준이다. 여기의 예시 값은 형식 설명용이며, 표와 다르면 CONTENT_SPECS를 따른다.
> **계약 동기화 5(SPIRITDEPTHS-032)**: DS-20 "저장하지 않는 것"에 `World.PathBuffer`(AD-38)·칸별 생물 색인과 시험 훅(AD-43)을, `CREATURE`의 야생 AI 필드가 동료에서는 기본값임(영입 초기화, AD-46·IC-10e)을 적었다. 저장 형식(`saveVersion` 1)은 바뀌지 않았다.
> **계약 동기화 6(SPIRITDEPTHS-036)**: DS-20 "저장하지 않는 것"에 `World.PathBuffer`의 지형·막힌 칸 스냅숏과 그 시험 훅(SPIRITDEPTHS-033, AD-50)을 적었다. 저장 형식(`saveVersion` 1)은 바뀌지 않았다.
> **계약 동기화 7(SPIRITDEPTHS-039)**: 승인된 P10(SPIRITDEPTHS-012, 리뷰 012)에서 DS-20 `floor` null 조건(W-4)과 디코더가 거부하는 값 목록(R-1·R-2·R-6), DS-21 `winsByStarter` 뒤쪽 Id·읽기 실패 목록·`recent` 자르기를 옮겼다. 저장 형식(`saveVersion` 1)은 바뀌지 않았다.
> **SPIRITDEPTHS-012 QA 수정(BUG-1~3)**: DS-20에 숫자 필드마다 허용 범위·근거·검사 여부를 적은 "값 범위" 표를 더했다(디코더가 그대로 검사). 저장 형식(`saveVersion` 1)은 바뀌지 않았다.
> **SPIRITDEPTHS-012 리뷰 4회차 수정(R-7·R-8)**: DS-20 값 범위에서 `investigateWaits`를 하한만 검사로 바꿨고(R-7), 원칙 3을 이름 붙인 필드로 좁혔고(R-8b), perm 넘침 한계 설명을 고쳤다(R-8c). 플레이 왕복 퍼즈를 원칙 1의 확인 방법으로 적었다.
> **계약 동기화 8(SPIRITDEPTHS-042)**: 병합된 SPIRITDEPTHS-040(리뷰 040)에서 DS-20 값 범위 `perm`·`override` ≤ 2^20(`MaxStatBoost`), `investigateWaits` ≤ 자기 `next`, `respawnsDone` ≤ 검사 시각 수, 디코더가 거부하는 `pending.item` 규칙, "디코드는 되지만 이어하지 않는 저장"(AD-57), "알려진 한계" 표(041 예정 항목)를 옮겼다. 저장 형식(`saveVersion` 1)은 바뀌지 않았다.
> **계약 동기화 9(SPIRITDEPTHS-046)**: 엔진 포화 SPIRITDEPTHS-041(리뷰 041 "계약 갱신 필요" 5, AD-66)에서 DS-20 값 범위 `nextCreatureId`·`creatures[].id`·DECK `draws`·`refills`(동결 쌍)·`creatures[].hp`(≤ 2^30)·`perm` 줄, "nextCreatureId 상한" 근거, "알려진 한계" 표의 처리 열(041 완료)을 고쳤다. 밸런스 기획 SPIRITDEPTHS-043(리뷰 043 W-6)에서 예시 값(DS-2 불씨톨 HP 24·DEF 5, DS-8 1층·sleepPct, DS-10 `room_nest` wilds 1, DS-11 시작 가방·1~4층 보장·열매 가중치, DS-14 `regenPct` 6·`lightDim` 150·`wakePct` 10, glow_fruit 200)과 DS-8 덱 합 규칙의 근거(`ContentValidator.NestAndVaultWilds` = 4 유지)를 맞췄다 — 데이터 파일 자체는 SPIRITDEPTHS-044. 저장 형식(`saveVersion` 1)은 바뀌지 않았다.
> **계약 동기화 10(SPIRITDEPTHS-050)**: DS-14에 기준 봇이 읽는 `balance.json` 키(`lightDim`·`searchRadius`·`stabPct`)를 적었다(045·049). DS-14 예시의 `lightDim` 150은 계약 동기화 9에서 이미 고쳐져 있어 확인만 했다. 저장 형식(`saveVersion` 1)은 바뀌지 않았다 — 봇은 저장되는 값(`now`, 층 도착 시각)만 읽고 새 저장 필드를 만들지 않는다.
> **계약 동기화 11(SPIRITDEPTHS-052)**: 병합된 SPIRITDEPTHS-047(리뷰 047 "계약 갱신 필요" 6, 리뷰 041 W-7)에서 DS-14·DS-16에 검증 규칙 `recruitMin <= recruitMax`를, 같은 047의 AI hp% 자르기(`AiActions.HpPct`)로 DS-20 `creatures[].hp` 줄과 "알려진 한계" 표의 `hp` 줄을 닫았다. 저장 형식(`saveVersion` 1)은 바뀌지 않았다.
> **계약 동기화 12(SPIRITDEPTHS-057)**: 연출 개편(058~070)과 입력 규칙(055 → 059)에서 DS-21에 새 설정 키·`regionStoriesSeen`(`profileVersion` 1 유지, 덧붙인 키는 선택 — AD-73), DS-30에 `fps`·`seq`·크기 등급, DS-31에 idle 2~4장, DS-32에 바뀐 한도, 새 DS-33(연출 그림 세트·파일 소유·세트 규칙)·DS-34(소리 감쇠·필터·에코·곡 목록·필수 목록)를 더했다. **1회차 수정(리뷰 057)**: DS-21 구현 작업 059 → 058(AD-81)·인코딩 예외(`keys`) 명시와 예(W-5), DS-33 선택 파일 읽기(W-3)·큰 그림 쓰는 법(W-8), DS-34 감쇠 식 하나·계획 세트 7곡 + 곡 목록 2개(W-6). 리뷰 052 W-1: DS-20 hp% 문장을 코드대로(영입은 자르지 않은 long). **런 세이브 형식(DS-20)은 바뀌지 않는다.**

## DS-0 공통 규칙 (모든 콘텐츠 파일)

| 항목 | 규칙 |
|---|---|
| 인코딩 | UTF-8(BOM 없음), JSON(RFC 8259). 주석·후행 쉼표 금지(Core `JsonReader`가 거부) |
| 최상위 | 객체. 첫 키 `"version": 1`. 버전이 다르면 로드 오류 |
| ID | `^[a-z][a-z0-9_]*$`(영문 소문자·숫자·밑줄), 파일 안에서 유일. 가이드만 `^G[0-9]{2}$`. 덱의 특수 표식 `@unchosen1`·`@unchosen2` |
| 순서 | **배열 순서가 의미**다: 정의 순서 = 덱 카드 순서 = 표시 순서 = 동률 처리 순서. 순서가 중요한 표는 객체가 아닌 배열로 쓴다 |
| 숫자 | 정수. 예외: 종 성장률(`growth`)만 소수 1자리(`4.5`) — 로더가 1/10 정수로 바꾼다(AD-15). 확률·배율은 백분율 정수(`67`, `150`). (그림·소리 파일 DS-30~DS-32의 소수는 `JsonValue.AsDouble`, 불변 문화권) |
| 문자열 | 화면 이름·설명은 CONTENT_SPECS의 한국어 그대로. IP 원칙(GAME_DESIGN) |
| 색 | `"#RRGGBB"` |
| 모르는 키 | 오류(오타 방지). 선택 키는 표에 "선택"으로 적은 것만 생략 가능 |
| 참조 | 다른 파일의 ID를 가리키는 값은 그 ID가 있어야 한다(DS-16) |

오류 메시지 형식: `<파일>.json <경로>: <내용>` (예: `species.json species[3].growth.hp: 소수 2자리`).

## DS-1 `elements.json` (CONTENT §1, R-007)

```json
{
  "version": 1,
  "ring": ["water", "fire", "ice", "earth", "electric"],
  "multipliers": { "strong": 150, "normal": 100, "weak": 67 },
  "elements": [
    { "id": "water", "name": "물", "color": "#4A9BE8", "immuneStatus": "soaked" },
    { "id": "plain", "name": "무", "color": "#C8C8C8", "immuneStatus": null }
  ]
}
```

- `ring`: 5개, 서로 다름, `plain` 아님. ring[i]가 ring[(i+1)%5]에 강함(150), 반대 방향 약함(67), 나머지 100. `plain` 공격은 항상 100.
- `elements`: ring의 5개 + `plain` 정확히 6개(순서 = §1 표). `immuneStatus`는 statuses의 ID 또는 null(`plain`은 null).

## DS-2 `species.json` (CONTENT §2, §2.1)

```json
{
  "version": 1,
  "species": [
    {
      "id": "sparknut", "name": "불씨톨", "element": "fire", "stage": "first", "evolvesTo": "hearthtail",
      "base": { "hp": 24, "atk": 7, "def": 5, "agi": 6 },
      "growth": { "hp": 4.0, "atk": 1.5, "def": 0.9, "agi": 0.6 },
      "speed": "normal", "fleeThreshold": null, "recruitable": true, "starter": true,
      "learnset": [ { "level": 1, "move": "spark_flick" }, { "level": 3, "move": "cinder_nip" }, { "level": 5, "move": "hearth_glow" } ]
    },
    {
      "id": "moundmother", "name": "둔덕어미", "element": "earth", "stage": "boss", "evolvesTo": null,
      "base": { "hp": 180, "atk": 13, "def": 13, "agi": 3 },
      "speed": "normal", "fleeThreshold": null, "recruitable": false, "starter": false, "learnset": [],
      "boss": {
        "displayLevel": 8, "script": "moundmother",
        "phases": [
          { "element": "earth", "atkPct": 100, "moves": ["mud_toss", "sludge_snare", "mound_quake"] },
          { "element": "earth", "atkPct": 100, "moves": ["mud_toss", "sludge_snare", "mound_quake", "burrow_call"] }
        ]
      }
    }
  ]
}
```

| 키 | 타입 | 규칙 |
|---|---|---|
| `id`, `name` | string | §2 |
| `element` | 속성 ID | ring 안. 보스는 1페이즈 속성 |
| `stage` | `"first"`·`"second"`·`"single"`·`"boss"` | §2 "단계" 열(1·2·단일·보스) |
| `evolvesTo` | 종 ID·null | `first`만 필수, 대상은 같은 속성의 `second`. 그 밖은 null. 각 `second`는 정확히 한 `first`에서 옴 |
| `base` | {hp, atk, def, agi} | 정수, hp·atk·def ≥ 1, agi ≥ 0. 보스는 고정 능력치 |
| `growth` | {hp, atk, def, agi} | 소수 ≤ 1자리, ≥ 0. 보스는 생략 |
| `speed` | `"normal"`·`"fast"` | "빠름" = fast |
| `fleeThreshold` | 정수 1..99·null | §2 "도망 임계" |
| `recruitable` | bool | 보스 false |
| `starter` | bool | 정확히 3종, 모두 `first`. **파일 안 순서 = 스타터 순서**(sparknut, puddlit, frostbun — `@unchosen1/2` 해석 순서) |
| `learnset` | [{level, move}] | 레벨 오름차순(같은 레벨은 §2.1 순서), 1..20, 기술은 `bossOnly` 아님. `first`·`single`은 레벨 1 기술 ≥ 1. 보스는 빈 배열 |
| `boss` | 객체(보스만) | `displayLevel`(표시용), `script`(행동 ID — BossScript), `phases` 정확히 2개: `element`, `atkPct`(100 또는 120), `moves`(기술 ID, 슬롯 제한 없음) |

진화 레벨은 `progression.json`의 `evolveLevel`(모든 계통 7).

## DS-3 `moves.json` (CONTENT §3, R-008)

```json
{
  "version": 1,
  "moves": [
    { "id": "bump", "name": "기본 공격", "element": "plain", "shape": "melee", "range": 1, "power": 4, "accuracy": 90, "cooldown": 0, "bossOnly": false, "effects": [] },
    { "id": "cinder_nip", "name": "불씨 깨물기", "element": "fire", "shape": "melee", "range": 1, "power": 9, "accuracy": 95, "cooldown": 3, "bossOnly": false,
      "effects": [ { "type": "status", "status": "burn", "turns": 3, "chance": 30 } ] },
    { "id": "hearth_glow", "name": "화롯불 지피기", "element": "fire", "shape": "self", "range": 0, "power": 0, "accuracy": null, "cooldown": 12, "bossOnly": false,
      "effects": [ { "type": "selfStatus", "status": "empowered", "turns": 5 } ] },
    { "id": "burrow_call", "name": "흙강아지 부르기", "element": "earth", "shape": "summon", "range": 0, "power": 0, "accuracy": null, "cooldown": 15, "bossOnly": true,
      "effects": [ { "type": "summon", "species": "clodpup", "level": 5, "max": 2, "cap": 4 } ] }
  ]
}
```

| 키 | 규칙 |
|---|---|
| `shape` | `melee`(근접)·`bolt`(탄)·`beam`(줄기)·`burst`(퍼짐)·`self`(자신)·`ally`(아군)·`summon`(소환) |
| `range` | melee 1 / bolt·beam 1..7 / burst = 반경 1..3 / ally 1..5 / self·summon 0 |
| `power` | ≥ 0. self·ally·summon은 0 |
| `accuracy` | 1..100, self·ally·summon만 null("—" = 항상 성공) |
| `element` | ring 속성. `plain`은 `bump`만 |
| `bossOnly` | §3 "(보스 전용)" |
| `effects[]` | 아래 효과 객체 0개 이상 |

| `type` | 필드 | 쓰는 기술(§3) | 행동 등록 |
|---|---|---|---|
| `status` | `status`, `turns`(행동 수 상태는 행동 수), `chance` 1..100(필수) | cinder_nip, ash_wave, bonfire_lance, drench, ripple_ring, frost_snare, snow_lull, mud_toss, sludge_snare, static_tap, crackle_ring, bell_storm, molten_rain | P05 |
| `selfStatus` | `status`, `turns` (확률 없음) | hearth_glow, snow_quilt, clay_shell, quick_current | P05 |
| `healPct` | `pct`(최대 HP ×pct/100, 최소 1) | spring_mend(30) | P05 |
| `drain` | `pct`(대상이 실제로 잃은 HP ×pct/100) | warmth_steal(50) | P05 |
| `summon` | `species`, `level`, `max`(한 번에), `cap`(동시 최대) | burrow_call | P10 |

- `bump`는 반드시 있고 위 예와 같은 값이어야 한다. 기술 31개(= §3 표 행 수, `bump` 포함).

## DS-4 `statuses.json` (CONTENT §4, R-009)

```json
{
  "version": 1,
  "statuses": [
    { "id": "burn", "name": "그을음", "polarity": "bad", "timing": "turns", "immuneElement": "fire",
      "bossImmune": false, "bossHalfDuration": false, "wildOnly": false, "iconColor": "#F26B3A",
      "params": { "tickPct": 5, "bossTickPct": 2 } },
    { "id": "dazed", "name": "멍함", "polarity": "bad", "timing": "actions", "immuneElement": "electric",
      "bossImmune": true, "bossHalfDuration": false, "wildOnly": false, "iconColor": "#F2D74A",
      "params": { "immuneTurns": 5 } }
  ]
}
```

- 정확히 11개, ID = R-009 표(burn, icebound, soaked, dazed, slowed, asleep, empowered, guarded, hasted, regrowth, scared), 순서도 그대로.
- `timing`: dazed·asleep만 `actions`. `bossImmune`: dazed·asleep·scared. `bossHalfDuration`: icebound·slowed. `wildOnly`: scared.
- `params` 허용 키(상태별 정확히 이것만): burn {tickPct, bossTickPct} · soaked {agiDelta} · dazed {immuneTurns} · slowed {costPct} · empowered {atkPct} · guarded {defPct} · hasted {costPct} · regrowth {tickPct} · 그 밖 {}.
- `immuneElement` ↔ `elements[].immuneStatus` 양방향 일치. `iconColor`는 §4 색 이름에 맞춰 content-designer가 고른 hex.

## DS-5 `items.json` (CONTENT §5.1~§5.3, R-022)

```json
{
  "version": 1,
  "items": [
    { "id": "glow_fruit", "name": "빛열매", "category": "fruit", "unidentified": false, "stackMax": 20,
      "description": "빛을 200 채워요.", "params": { "light": 200 } },
    { "id": "dew_heal", "name": "회복 이슬", "category": "dew", "unidentified": true, "stackMax": 20,
      "description": "HP를 크게 회복하고 그을음을 씻어 내요.", "params": { "healPct": 60 } }
  ]
}
```

| `category` | 아이템(정확히 이 수) | `params` |
|---|---|---|
| `fruit` | glow_fruit {light: 200}(SPIRITDEPTHS-043, 이전 300), small_glow_fruit {light: 150} | |
| `ribbon` | bond_ribbon {} | |
| `special` | revival_lamp {hpPct: 50} — 되살림 HP%의 **유일한 출처**(`LampReviver`가 읽음, balance에는 없음, AD-29) | |
| `knot` | sturdy_knot {def: 3}, nimble_knot {agi: 3}, resonance_knot {stab: 150} | |
| `dew` (7) | dew_heal {healPct: 60}, dew_sturdy {maxHp: 6}, dew_cleanse {}, dew_haste {turns: 10}, dew_insight {}, dew_cinder {drinkTurns: 5, shatterTurns: 4}, dew_slumber {drinkTurns: 6, shatterTurns: 4} | |
| `charm` (6) | charm_temper {atk: 1, def: 1}, charm_map {}, charm_identify {}, charm_blink {minWalk: 10}, charm_dread {turns: 8}, charm_lure {} | |

- `unidentified` = (category가 dew 또는 charm). `stackMax` = 20(R-022). 합계 20종. 설명 문구는 content-designer가 §5 효과를 짧게(정보 누출 없는 이름은 Runtime이 R-023으로 바꿔 보인다).

## DS-6 `traps.json` (CONTENT §5.4, R-025)

```json
{ "version": 1, "traps": [
  { "id": "trap_spike", "name": "가시 함정", "description": "밟으면 최대 HP의 15%만큼 다쳐요.", "params": { "damagePct": 15 } },
  { "id": "trap_bog", "name": "늪 함정", "description": "…", "params": { "turns": 4 } },
  { "id": "trap_alarm", "name": "경보 함정", "description": "…", "params": {} },
  { "id": "trap_warp", "name": "순간이동 함정", "description": "…", "params": {} } ] }
```
지역별 함정 덱 가중치는 `regions.json`(DS-9).

## DS-7 `names.json` (CONTENT §6, R-023)

```json
{ "version": 1,
  "dewColors": [ { "id": "red", "name": "붉은", "color": "#D8453A" }, { "id": "orange", "name": "주황", "color": "#…" } ],
  "charmGlyphs": [ { "id": "star", "name": "별" }, { "id": "moon", "name": "달" } ] }
```
- `dewColors` 정확히 8(붉은·주황·노란·초록·푸른·보라·하얀·회색 — ID red, orange, yellow, green, blue, purple, white, gray), `charmGlyphs` 정확히 8(별·달·물고기·나뭇잎·눈송이·열쇠·고리·새 — star, moon, fish, leaf, snowflake, key, ring, bird). 배정 수(7·6)는 아이템 수에서 나온다. 화면 이름 = `"<name> 이슬"` / `"<name> 부적"`. 색은 아이콘 바꿈 색(DS-30).

## DS-8 `floors.json` (CONTENT §7, §7.1)

```json
{ "version": 1, "floors": [
  { "floor": 1, "region": "moss", "kind": "normal", "normalRooms": 5, "initialWilds": 2, "levelMin": 1, "levelMax": 1,
    "traps": 1, "randomItemsMin": 3, "randomItemsMax": 4, "specialRooms": 1, "secretRoomPct": 0, "sleepPct": 70,
    "spawnDeck": [ { "id": "frostcap", "weight": 3 }, { "id": "diverbug", "weight": 1 }, { "id": "clodpup", "weight": 3 },
                   { "id": "staticfluff", "weight": 1 }, { "id": "@unchosen1", "weight": 1 }, { "id": "@unchosen2", "weight": 1 } ] },
  { "floor": 5, "region": "moss", "kind": "boss", "boss": "moundmother" } ] }
```

- 10행, `floor` 1..10 순서. `kind` boss = 5·10층(그 행은 `floor`, `region`, `kind`, `boss`만).
- `spawnDeck`: §7.1 표의 가중치 > 0인 열만, **표의 열 순서**(frostcap, diverbug, clodpup, staticfluff, foxfire, flickfinch, cairnhound, stormjelly, @unchosen1, @unchosen2). `@unchosen1/2` = 고르지 않은 스타터 두 종을 스타터 순서로(예: 퐁당이 런 → sparknut, frostbun). 종은 보스 아님. **덱 합 > 초기 야생 + 4**(`ContentValidator.NestAndVaultWilds` = 4). 이유: 층 생성은 출현 덱에서 초기 야생 → 둥지 야생(`room_nest.wilds`) → 보물방 지킴이(`room_vault.guardians` 1) 순으로 뽑는데(F-012), 그동안 덱이 다시 채워지지 않아야 F-012 AC-07("남은 카드 = 덱 크기 − 생성 야생 수")과 "같은 층에 같은 종이 카드 수보다 많이 나오지 않음"이 성립한다. 4 = 둥지 최대 3 + 보물방 1 — SPIRITDEPTHS-043 뒤 `room_nest.wilds`는 1이라 실제 필요는 +2지만, 043이 시험한 둥지 1~3 범위 전체에서 데이터만 바꿔도 검증기를 고치지 않게 **보수적 상한 4를 유지**한다(043 값으로 모든 층 통과, 9층 여유 1). 둥지를 3보다 크게 하거나 특수 방 야생이 늘면 이 상수를 함께 바꾼다.
- `sleepPct`: 초기 야생 자는 중 비율(R-017, CONTENT §7: 1층 70, 2~4층 60, 6~9층 30 — 6~9층은 SPIRITDEPTHS-043). 둥지·보물방 야생은 비율과 무관하게 언제나 자는 중. `secretRoomPct`: §7(1층 0, 그 밖 35).

## DS-9 `regions.json` (CONTENT §7.2, §5.4)

```json
{ "version": 1, "bossMusic": "bgm_boss", "regions": [
  { "id": "moss", "name": "이끼 굴", "floors": [1, 2, 3, 4, 5], "palette": "moss", "music": "bgm_moss",
    "roomDeck": [ { "id": "room_empty", "weight": 4 }, { "id": "room_pillars", "weight": 2 }, { "id": "room_grass", "weight": 3 }, { "id": "room_pond", "weight": 3 } ],
    "trapDeck": [ { "id": "trap_spike", "weight": 3 }, { "id": "trap_bog", "weight": 3 }, { "id": "trap_alarm", "weight": 1 }, { "id": "trap_warp", "weight": 1 } ] },
  { "id": "kiln", "name": "가마 광맥", "floors": [6, 7, 8, 9, 10], "palette": "kiln", "music": "bgm_kiln", "roomDeck": [ … ], "trapDeck": [ … ] } ] }
```
- 모든 층이 정확히 한 지역에. `roomDeck` ID는 `rooms.json`의 kind `normal`, `trapDeck` ID는 traps. `palette`는 아트 타일 이름 앞부분(DS-31), `music`·`bossMusic`은 `music.json` 트랙 ID.

## DS-10 `rooms.json` (CONTENT §7.2, §8, R-020)

```json
{ "version": 1,
  "roomTypes": [
    { "id": "room_empty",   "name": "빈 방",     "kind": "normal",  "params": {} },
    { "id": "room_pillars", "name": "기둥 방",   "kind": "normal",  "params": { "minInner": 6, "pillarsMin": 2, "pillarsMax": 4 } },
    { "id": "room_grass",   "name": "풀숲 방",   "kind": "normal",  "params": { "minPct": 40, "maxPct": 60 } },
    { "id": "room_pond",    "name": "물웅덩이 방", "kind": "normal", "params": { "minPct": 30, "maxPct": 50 } },
    { "id": "room_ash",     "name": "잿더미 방", "kind": "normal",  "params": {} },
    { "id": "room_shrine",  "name": "샘터",      "kind": "special", "params": {} },
    { "id": "room_nest",    "name": "둥지",      "kind": "special", "params": { "wilds": 1, "items": 1, "levelBonus": 0 } },
    { "id": "room_vault",   "name": "보물방",    "kind": "special", "params": { "items": 2, "guardians": 1, "levelBonus": 1 } },
    { "id": "room_secret",  "name": "비밀 방",   "kind": "secret",  "params": { "items": 1, "extraKnotPct": 30 } } ],
  "specialDeck": [ { "id": "room_shrine", "weight": 3 }, { "id": "room_nest", "weight": 3 }, { "id": "room_vault", "weight": 2 } ],
  "layout": { "mapWidth": 40, "mapHeight": 30, "roomMin": 4, "roomMax": 8, "endRoomMin": 4, "endRoomMax": 6,
              "minStairsWalk": 20, "minWildWalk": 8, "trapClearance": 2, "maxAttempts": 100 } }
```
- 방 종류 ID = 방 페인터 행동 ID(9개, P07 등록). 입구·출구 방은 역할이며 `room_empty`로 칠한다. `levelBonus`: 둥지 = 층 최대 Lv + 0, 보물방 = + 1(§8). `maxAttempts`: 다시 생성 상한(AD-03).

## DS-11 `item_decks.json` (CONTENT §9, R-024)

```json
{ "version": 1,
  "categoryDeck": [ { "id": "dew", "weight": 6 }, { "id": "charm", "weight": 5 }, { "id": "fruit", "weight": 1 }, { "id": "ribbon", "weight": 1 }, { "id": "knot", "weight": 1 } ],
  "kindDecks": [
    { "category": "dew", "kinds": [ { "id": "dew_heal", "weight": 4 }, { "id": "dew_cleanse", "weight": 2 }, { "id": "dew_haste", "weight": 2 },
                                    { "id": "dew_insight", "weight": 1 }, { "id": "dew_cinder", "weight": 2 }, { "id": "dew_slumber", "weight": 2 } ] },
    { "category": "charm", "kinds": [ … ] }, { "category": "fruit", "kinds": [ … ] }, { "category": "ribbon", "kinds": [ … ] }, { "category": "knot", "kinds": [ … ] } ],
  "guarantees": [
    { "floors": [1, 2, 3, 4], "items": [ { "item": "bond_ribbon", "count": 2 } ] },
    { "floors": [6, 7, 8, 9], "items": [ { "item": "dew_sturdy", "count": 2 }, { "item": "charm_temper", "count": 3 }, { "item": "bond_ribbon", "count": 2 } ] } ],
  "floorFruit": "glow_fruit",
  "lamp": { "item": "revival_lamp", "floors": [2, 3, 4, 6, 7, 8] },
  "startBag": [ { "item": "bond_ribbon", "count": 1 }, { "item": "small_glow_fruit", "count": 1 }, { "item": "dew_sturdy", "count": 2 }, { "item": "charm_temper", "count": 3 } ],
  "dropChancePct": 10 }
```
- 생성 덱과 드롭 덱은 **이 한 구성**으로 각각 따로 만든다(R-024). `categoryDeck`의 모든 분류에 `kindDecks`가 정확히 하나, 종류는 그 분류의 아이템.
- `dew_sturdy`·`charm_temper`·`revival_lamp`는 어떤 덱에도 없다. 보장 묶음 층은 일반 층. 묶음 안 아이템 순서 = 놓는 굴림 순서.

## DS-12 `bosses.json` (CONTENT §10, R-026)

```json
{ "version": 1, "bosses": [
  { "species": "moundmother", "floor": 5,
    "map": [ "#####################", "#####################", "#####################", "###...............###",
             "###.......x.......###", "…(21행, CONTENT §10.1 그대로)…", "##########<##########", "#####################" ],
    "phase2HpPct": 50,
    "phase2": { "selfStatus": "guarded", "selfStatusTurns": 10, "forcedMove": "burrow_call", "clearStatuses": false },
    "reward": [ { "item": "dew_sturdy", "count": 1 }, { "item": "bond_ribbon", "count": 1 }, { "item": "glow_fruit", "count": 1 } ],
    "killExp": 40, "victory": false, "expectedAllyCells": [ [10, 18], [10, 17] ] },
  { "species": "bellcrab", "floor": 10, "map": [ … §10.2 … ], "phase2HpPct": 50,
    "phase2": { "selfStatus": null, "selfStatusTurns": 0, "forcedMove": null, "clearStatuses": true },
    "reward": [], "killExp": 0, "victory": true, "expectedAllyCells": [ [10, 18], [10, 17] ] } ] }
```
- `map` 기호(고정): `#` 벽, `.` 바닥, `P` 기둥(벽), `B` 보스 시작(바닥), `<` 도착 계단(입구), `x` 처치 후 내려가는 계단이 생길 칸(바닥), `w` 얕은 물. 정확히 21행 × 21열, 둘레는 벽, `B`·`<` 각 1개, `x` 0~1개.
- 속성 변화·ATK 배율·기술 교체는 `species.json`의 `boss.phases`. `reward` 순서 = 쌓는 순서(마지막이 맨 위). `expectedAllyCells`는 시험 기대값(R-019 계산 결과와 같아야 함 — P07·P10 시험).

## DS-13 `progression.json` (CONTENT §11, R-012·R-014)

```json
{ "version": 1, "maxLevel": 20, "evolveLevel": 7, "need": { "mul": 5, "add": 1 }, "killExpBase": 2,
  "decay": [ { "maxDiff": 2, "pct": 100 }, { "maxDiff": 4, "pct": 50 }, { "maxDiff": null, "pct": 0 } ] }
```
- need(L) = mul × (L + add). `decay`: (받는 쪽 Lv − 적 Lv) ≤ maxDiff인 첫 행, 마지막 행은 maxDiff null. 보스 경험치는 `bosses.json`의 `killExp`.

## DS-14 `balance.json` (CONTENT §13.3, R-006·R-010·R-011·R-015~R-017·R-021·R-022·R-025)

```json
{ "version": 1, "values": {
  "wildHpPct": 75, "wildAtkPct": 70, "respawnInterval": 60,
  "regenInterval": 10, "regenPct": 6, "restMaxTurns": 200,
  "lightMax": 500, "lightStart": 500, "lightDim": 150, "lightOutHpInterval": 5,
  "sightRadiusSq": 72, "bagSlots": 16, "throwRange": 5, "searchRadius": 3, "manualDiscoverPct": 25, "hiddenTrapPct": 60,
  "waterAgiBonus": 3, "hitMin": 20, "hitMax": 100, "hitAgiFactor": 3, "varianceMin": 90, "varianceMax": 110,
  "stabPct": 125, "wakePct": 10, "investigateWaits": 3, "traitFleeTurns": 8, "focusUnseenTurns": 5,
  "allyHealHpPct": 40, "allyFollowDistance": 2, "followTargetRange": 3, "buffRange": 3,
  "recruitBase": 20, "recruitHpFactorTenths": 6, "recruitStatusBonus": 15, "recruitLevelPenalty": 10, "recruitMin": 5, "recruitMax": 95,
  "respawnMinWalk": 10 } }
```
- **기준 봇(IC-16)도 읽는 키(045·049)** — 바꿀 때 함께 움직이는 것:
  - `searchRadius`: 9번 봉인 탐색의 덮기 반경(R-025 `Search` 범위와 같은 키) → 찾기 지점 수 k·D·P, CONTENT §13.2 9번 "수치 한계"(k·P 유도)와 F-025 AC-07 기대 명령 열.
  - `lightDim`: 3번(열매 먹기)·희미 규칙의 기준, `BotRunner`의 "희미 + 열매 없음" 기록 → F-025 AC-05의 경계 사례(150/151), `BotRunResult.LightDim`과 `dim_no_fruit_rate` 이름. 봉인 탐색·AC-07과는 무관.
  - `stabPct`: 1번 기술 배우기의 봇 점수(같은 속성 피해 기술의 S)만.
- 키 집합은 위와 **정확히 같아야** 한다(빠짐·추가 = 오류).
- **`recruitMin <= recruitMax`**(SPIRITDEPTHS-047, 리뷰 041 W-7 — R-015의 자르기 max(recruitMin, min(recruitMax, raw))가 뜻을 가지려면 필요): 두 키가 **모두 있을 때만** 검사한다(빠진 키는 위 키 집합 검사가 이미 오류로 냄). 어기면 `ContentError("balance.json", "values.recruitMin", "recruitMin must be <= recruitMax (a > b)")` — a·b는 두 값(불변 문화 정수 표기). 같은 값(min = max)은 허용.
- 되살림 HP%는 여기 두지 않는다 — `items.json`의 `revival_lamp.params.hpPct`(DS-5) 하나만(같은 값을 두 곳에 두지 않음, 리뷰 002 W-02). Core 규칙 코드는 이 값을 `db.Balance.Get("key")`로 읽고 리터럴로 쓰지 않는다(CODING_CONVENTION). 명령 기본 비용(1.0·2.0·0)은 GAME_RULES 명령 표에서 오는 규칙 상수라 코드 상수(`RuleCosts`)다.

## DS-15 `guides.json` (CONTENT §12)

```json
{ "version": 1, "guides": [ { "id": "G01", "text": "적을 보면 이동이 멈춰요. …" } ] }
```
- 정확히 12개(G01~G12, 순서대로), 문구는 §12 그대로. 조건은 코드(`Guides/GuideConditions`, P11).

## DS-16 파일 사이 검증 (`ContentValidator.ValidateData`)

| 검사 | 내용 |
|---|---|
| 참조 | 종의 속성·진화·기술, 기술의 속성·상태·소환 종, 상태의 면역 속성, 층의 지역·보스·출현 종, 지역의 방·함정, 아이템 덱의 아이템, 보장·시작 가방·보상 아이템, 보스의 종·상태·기술 — 모두 존재 |
| 수 | 종 16(보스 2, 스타터 3), 기술 31, 상태 11, 아이템 20, 함정 4, 이름 풀 8·8, 층 10, 지역 2, 방 종류 9, 보스 2, 가이드 12 |
| 진화 | `first` → `second` 1:1, 같은 속성, 진화 레벨 = `evolveLevel` |
| 속성 면역 | elements ↔ statuses 양방향 |
| 덱 | 모든 가중치 ≥ 1, 합 > 0. 출현 덱 합 > 초기 야생 + 4(둥지 최대 3 + 보물방 1의 보수적 상한 — 근거 DS-8) |
| 보스 지도 | DS-12 모양 규칙, `B` 칸 = 보스 시작, `<` = 입구 |
| 균형 상수 | DS-14 키 집합, `recruitMin <= recruitMax`(두 키가 있을 때 — 오류 경로 `values.recruitMin`) |
| 행동 ID | (`ValidateBehaviours`, 등록된 뒤) 기술 효과 `type`, 아이템 ID(효과), 상태 ID, 함정 ID, 방 종류 ID, 보스 `script` |

P02의 `GT/ContentData/` 시험은 여기에 더해 CONTENT 표의 대표값을 직접 대조한다(ARCHITECTURE §14 P02).

## DS-17 Unity에서 읽는 경로와 Core로 넘기는 방식

| 자료 | 파일 (`G/` = `Unity/Assets/Game/`) | Resources 키 | 읽는 곳 |
|---|---|---|---|
| 규칙 콘텐츠 15개 | `G/Data/Resources/Content/<이름>.json` | `Content/<이름>` | Runtime `ContentBoot` → `IContentSource` → `ContentLoader.Load` |
| 픽셀아트 | `G/Art/Resources/Art/{creatures,tiles,items,ui}.json` | `Art/<이름>` | `SpriteBank` → `PixelArtLibrary.Parse` |
| 소리 | `G/Audio/Resources/Audio/{sfx,music}.json` | `Audio/<이름>` | `SoundBoard` → `AudioLibrary.Parse` |
| 중단 저장 | `Application.persistentDataPath/run.json` | — | `FileSaveStore` |
| 기록·설정 | `Application.persistentDataPath/profile.json` | — | `FileSaveStore` |

- `FileSaveStore`의 루트: 플레이어 = `persistentDataPath`, 에디터(PlayMode 시험 포함) = `temporaryCachePath/EditorSave`(AD-24). 쓰기 = `.tmp`에 쓴 뒤 `File.Replace`/`File.Move`, 대체 경로는 대상을 `.bak`으로 옮긴 뒤 교체(ARCHITECTURE §8, AD-34). 생성 때 대상 없이 `.bak`만 있으면 복원, 둘 다 있으면 `.bak` 지움, 남은 `.tmp`는 지움. 입출력 예외는 경고 한 번(쓰기 포기·읽기 null).

- `.json`은 Unity가 `TextAsset`으로 가져온다(가져오기 설정 불필요). 새 파일마다 `gen_meta.py`.
- 시험(dotnet·EditMode)은 디스크의 같은 파일을 읽는다(아트·소리 JSON도 같은 도우미로 `Art/Resources/Art`·`Audio/Resources/Audio`를 찾는다): `GT/Support/TestContent`가 `TestContext.CurrentContext.TestDirectory`와 현재 디렉터리에서 위로 올라가며 `Unity/Assets/Game/Data/Resources/Content` 또는 `Assets/Game/Data/Resources/Content`를 찾는다(dotnet은 `Core.Tests/bin/…`, Unity는 프로젝트 루트에서 시작).

---

## DS-20 월드 상태 JSON (세이브 본문 · 상태 지문)

`WorldJson.Encode`(P03)가 만들고 `WorldDecoder`(P10)가 읽는다. 세이브 파일 = 머리 + 본문:

```json
{ "saveVersion": 1, "gameVersion": "0.1.0", "world": { … 아래 … } }
```

**정식 규칙**: 키는 아래 표 순서 그대로, 공백 없음, 숫자 정수(시각은 **0.25 단위 정수** `Quarters`), 컬렉션 순서 고정(생물 Id 오름차순, 칸 (y, x) 순, 정의 순서), 없는 값 = `null`. 같은 상태 ⇔ 같은 문자열.
**사전 계열 순서(리뷰 002 W-07)** — 메모리에서 `Dictionary`여도 쓸 때는 아래 순서로 배열을 만든다(`Dictionary` 열거 순서에 기대지 않음): `gen.roomDecks`·`gen.trapDecks` = `regions.json`의 지역 정의 순서, `gen.guarantees` = 묶음 순서 → 묶음 안 아이템 순서, `*.kinds` = `categoryDeck` 순서, `identify.assigned` = 아이템 정의 순서, `floor.diagnostics.deckDraws` = 키 서수(`StringComparer.Ordinal`) 정렬, `cooldowns` = 기술 ID 서수 정렬. 프로필 `winsByStarter` = 스타터 순서(DS-21).

### `world` 최상위 (이 순서)

| 키 | 값 | 비고 |
|---|---|---|
| `run` | `{seed, starter, result, cause: string\|null, maxFloor, finalAllies}` | result `"none"`/`"victory"`/`"defeat"`(`abandon`은 호스트 기록만 — 월드에 쓰지 않음), finalAllies = 종 ID 배열. **cause = 사인 문장 그대로**(`RunInfo.DeathCause`, 예 `"흙강아지 · 기본 공격"`, 살아 있음·승리 → null — 그래서 **진행 중 저장에서는 언제나 null**). Session이 런이 끝난 단계 끝에 `Texts.DeathCause`로 만든다(AD-35). 구조화 사인(`DeathRecord`)은 넣지 않는다 — 아래 "저장하지 않는 것" |
| `now` | int | 현재 시각(Quarters) |
| `timeEventsDoneAt` | int | |
| `nextCreatureId` | int | |
| `progress` | `{"state": "<16자리 hex>", "inc": "<16자리 hex>"}` | 진행 흐름 PCG32 (소문자 hex, 0 채움) |
| `light` | int | |
| `lastHeroTarget` | int·null | F-022 |
| `party` | `{"hero": int·null, "allies": [int], "mode", "focus": int·null, "focusUnseen": int}` | hero null = 주인공 없음(메모리 `Party.HeroId == 0`). allies = 영입 순(Id 순과 다를 수 있음 — 복원은 `RestoreParty`, IC-14b). mode `"follow"`/`"fight"`/`"hold"` |
| `bag` | 길이 16 배열: `{"item","count"}`·null | 칸 순서 |
| `identify` | `{"assigned": [[itemId, nameId], …], "identified": [itemId, …]}` | 둘 다 아이템 정의 순서. identified는 미확인 대상(이슬·부적) 중 식별된 것만 |
| `gen` | GEN | 아래 |
| `dropDecks` | ITEMDECKS | 아래 |
| `pending` | `{"learnQueue": [{"member","move"}], "learnWaiting": bool, "item": ITEMCHOICE·null}` | |
| `floor` | FLOOR·null | 층이 없는 월드(빈 월드) → `null`. **null은 `creatures`가 빈 배열일 때만**(생물은 층 위에만 있다 — 디코더가 거부, 리뷰 012 W-4) |
| `creatures` | [CREATURE] | Id 오름차순 (현재 층의 살아 있는 생물 전부, 파티 포함) |
| `log` | `[{"t": int, "c": "<category>", "text": "…"}]` | 최근 100줄, 오래된 것 먼저 |

### 부분 구조

```text
DECK        = {"cards": [[id, weight, remaining], …], "draws": int, "refills": int}      // 카드 = 정의 순서
ITEMDECKS   = {"category": DECK|null, "kinds": [{"category": "dew", "deck": DECK}, …]}        // categoryDeck 순서
GEN         = {"roomDecks": [{"region": id, "deck": DECK}], "specialDeck": DECK|null,
               "trapDecks": [{"region": id, "deck": DECK}], "genDecks": ITEMDECKS,
               "guarantees": [{"bundle": int, "item": id, "remaining": int}],             // 묶음·아이템 정의 순서. bundle = item_decks.json bundles의 0부터 인덱스
               "lampFloor": int, "lampPlaced": bool}
ITEMCHOICE  = {"item": id, "candidates": [{"creature": int} | {"item": id}], "readAt": int}
FLOOR       = {"number", "region", "kind": "normal"|"boss", "testRoom": bool, "width", "height",
               "tiles": ["<width 글자>", …height 행],
               "remembered": ["<width 글자 0/1>", …],
               "rememberedItems": [[x, y, itemId], …],                                       // (y,x) 순
               "traps": [{"x", "y", "trap", "hidden"}], "piles": [{"x", "y", "stacks": [{"item", "count"}]}],  // 더미 아래 → 위
               "arrival": [x, y], "stairsDown": [x, y]|null, "bossStairs": [x, y]|null,
               "spawnDeck": DECK|null, "initialWilds", "arrivalTime", "respawn": bool, "respawnsDone",
               "diagnostics": {"attempts", "rooms": [{"x","y","w","h","type": id|null,"role"}], "deckDraws": [[key, n], …], "secretExtraKnots",
                               "placements": [{"x","y","item","source"}]}}
CREATURE    = {"id", "species", "side": "hero"|"ally"|"wild", "boss": bool, "summon": bool, "element", "level", "exp", "hp",
               "x", "y", "next", "perm": [hp, atk, def], "knot": id|null, "moves": [id|null, …],
               "cooldowns": [[moveId, readyAt], …],                 // readyAt > now 인 것만, 기술 ID 서수 순
               "statuses": [{"id", "at", "dur", "actions"}],        // 적용 순
               "dazeImmuneFrom": int|null, "override": [hp|null, atk|null, def|null, agi|null]|null,
               "bossPhase", "forcedMove": id|null,
               "ai": "sleeping"|"wandering"|"hunting"|"investigating"|"fleeing", "aiGoal": [x,y]|null, "lastSeen": [x,y]|null,
               "investigateWaits", "fleeUntil": int|null, "traitFleeUsed": bool}
```

- **보장 키**: 메모리의 `GenState.GuaranteeRemaining` 키는 `"<묶음>:<아이템 ID>"`(묶음 = 0부터 인덱스, `internal GenState.SetGuarantee(bundle, itemId, n)`로 씀). JSON은 이 키를 `bundle`·`item`으로 나눠 쓴다.
- **야생 AI 필드**(`ai`·`aiGoal`·`lastSeen`·`investigateWaits`·`fleeUntil`·`traitFleeUsed`)는 모든 생물에 쓰지만 `WildBrain`만 쓴다. 주인공·동료는 기본값(`"wandering"`, null, null, 0, null, false)이고, 영입은 이 여섯 필드를 기본값으로 되돌린다(`RecruitRules` 영입 초기화, IC-10e — 그래서 영입한 동료와 처음부터 동료로 만든 생물의 지문이 같다, BUG-SPIRITDEPTHS-010-1). `bossPhase`·`forcedMove`는 보스 전용.
- **두뇌 ID는 저장하지 않는다**: `CREATURE`에 `"brain"` 키가 없다. `Creature.BrainId`는 `side`·`boss`에서 계산되는 속성이다(`"hero"`/`"ally"`, 야생은 boss면 `"boss"` 아니면 `"wild"` — IC-07).
- **null 가능 값(리뷰 021 W-01)** — 일반 규칙 "없는 값 = null"을 명시한 것: `run.cause`(진행 중·승리), `gen.specialDeck`·ITEMDECKS `category`(덱을 준비하지 않은 월드 — 빈 월드·`ScenarioBuilder` 월드, `GenState`/`ItemDeckState`의 "null = 아직 준비 안 됨"), `diagnostics.rooms[].type`(생성기는 null을 쓰지 않는다 — 입구·출구 `"room_empty"`, 비밀 `"room_secret"`, AD-39. null은 시험·디코더가 만든 `RoomInfo`뿐). 디코더(P10)는 이 값들의 null을 그대로 되돌린다.
- **`diagnostics.deckDraws` 키**(IC-07 `FloorDiagnostics.DeckDraws`): `"roomDeck"`·`"trapDeck"`(그 층 지역의 덱), `"specialDeck"`, `"genCategory"`, `"genKind:<category>"`(categoryDeck의 분류마다, 0 포함). 보스 층·임시 층은 빈 배열. P11 Sim 보고가 이 이름을 읽는다.
- **디코더가 거부하는 값(P10, 리뷰 012 R-1·R-2·R-6 — 전체 목록과 이유는 IC-14b "월드 불변식 검사")**: 위 형식에 맞아도 아래는 `LoadError.Corrupt`다.
  - `floor.width`·`height`가 콘텐츠의 가장 큰 층(일반 지도·보스 지도)보다 큼, `tiles`·`remembered` 행 수·길이가 다름(격자를 만들기 전에 검사), `floor.number`가 1..floors.json 층 수 밖, `run.maxFloor` < `floor.number`, `run.result` = `"abandon"`.
  - `floor`가 null인데 생물이 있음, 생물이 격자 밖·지나갈 수 없는 칸·다른 생물과 같은 칸, `next` < `now`, `aiGoal`·`lastSeen`이 격자 밖, 생물 `id`가 오름차순이 아님.
  - 층이 있고 `run.result` = `"none"`인데 `party.hero`가 null.
  - `pending.item`의 `{"creature": id}` 후보가 `creatures`에 없음, `learnWaiting` true인데 큐가 비었거나 큐 맨 앞이 `creatures`의 주인공·동료가 아님.
  - **`pending.item` 규칙(SPIRITDEPTHS-040, 리뷰 012 W-7·리뷰 040 R-1 — 순서·이유는 IC-14b "대기 아이템 규칙")**: `item`에 등록된 아이템 효과가 없음, 후보 < 2, `{"item"}` 후보가 16(가방 칸 수)보다 많음, (후보마다) 같은 후보 두 번·`{"creature"}` 후보가 주인공·동료가 아님·`{"item"}` 후보 종류가 `bag`에 없음, 후보 하나라도 효과의 `ApplyChoice`가 작업용 디코드 월드에서 예외를 냄.
  - `learnQueue[].member`·`lastHeroTarget`·`party.focus`가 1..`nextCreatureId`−1 밖. 이 셋은 **지금 없는 생물의 Id여도 된다**(나눠 준 Id면 됨 — `focus`는 다음 정수 시각에 해제되기 전 저장일 수 있음, R-6).
  - 아래 "값 범위" 표의 범위 밖 값(QA 012 BUG-1~3).
- **디코드는 되지만 이어하지 않는 저장(SPIRITDEPTHS-040, IC-14a "이어하기 거부 규칙", AD-57)**: `run.result`가 `"victory"`·`"defeat"`(엔진은 끝난 런을 저장하지 않음 — 편집된 파일), 주인공 `next` > `now` + 64턴(256 Quarters), 주인공의 행동 수 상태(현혹·잠듦) `actions` > 64. 이 값들은 **디코더는 받아들이고**(지문·시험 월드에는 합법) `GameHost.ContinueRun`이 `Corrupt`로 거부한다 — 기록 없음, `NewRun`은 포기로 기록하지 않고 지운다.
- `pending.learnWaiting` = `PendingState.LearnWaiting`(배우기 선택 대기). `CurrentLearn`은 이것이 true이고 큐가 비지 않을 때만 `learnQueue[0]`.

### 값 범위 (디코더 검사, SPIRITDEPTHS-012 QA BUG-1~3, SPIRITDEPTHS-040)

숫자 필드마다 **규칙이 만들 수 있는 범위**와 그 근거다. `WorldDecoder`는 "검사" 열의 범위 밖 값을 `FormatException`(→ `LoadError.Corrupt`)으로 거부한다.
- **원칙 1 — 엔진이 만들 수 있는 상태는 절대 거부하지 않는다.** 범위는 그 값을 쓰는 코드에서 끌어낸다. 리뷰 012 R-6(사라진 집중 대상 Id를 거부한 실수)과 같은 일을 막기 위해서다.
- **원칙 2 — 증명할 수 없는 상한은 검사하지 않는다.** "검사 안 함"에는 이유를 적는다.
- **원칙 3 — 시험 도구 값은 이름을 붙인 필드에서만 봐준다(리뷰 012 R-8b).**
  - 봐주는 필드: `override`, 재사용 대기 길이(readyAt 상한), 상태 `dur`·`actions`, `initialWilds`. 시험 도구(`ScenarioBuilder`·`PutSpec`·`SessionTestHooks`)는 이 필드에 기존 시험과 QA 기준 저장이 쓰는 임의 값을 넣는다. 그래서 이 필드에는 콘텐츠 상한을 두지 않고, 엔진 산술이 넘치지 않는 범위(엔진 한계)만 본다. 엔진 한계를 넘는 값은 엔진 자신도 계산하다 던지므로 합법 상태에 없다.
  - **`perm`은 예외다(시험 도구 필드는 아니지만 엔진 한계만 봄, SPIRITDEPTHS-040·리뷰 012 R-8c)**: 규칙 범위(한 런에 HP 30·ATK 6·DEF 6 이하)는 "어느 아이템 효과가 perm을 올리는가"에서 나오는데, 그것은 Rules의 효과 등록이 아는 일이고 디코더는 효과 등록에 기대지 않는다. 그래서 `perm`은 엔진 한계 `WorldDecoder.MaxStatBoost`(2^20)만 검사한다(아래 표).
  - 그 밖의 필드는 규칙 범위로 검사한다. 시험 도구로도 임의 값을 넣을 수는 있다(`PutSpec.Exp`·`Perm`·`DazeImmuneFrom`, `ScenarioBuilder.Light`, 레벨). **저장·불러오기를 거치는 시험 월드는 `level`·`exp`·`perm`·`dazeImmuneFrom`·`light`를 이 표의 범위 안에 두어야 한다.** 범위 밖 값으로 만든 시험 월드의 저장은 `Corrupt`가 맞다(실행 경로는 그런 월드를 저장하지 않는다). 시험 도구가 이 범위를 강제하게 하는 일은 별도 작업(P04 범위)이다.
- **원칙 1의 확인 방법 — 코드 읽기가 아니라 플레이로 본다(리뷰 012 R-7).** `Tests/EditMode/Core/Save/SaveRangeFuzzTests.cs`(가벼운 판)와 `SaveRangeFuzzSimTests.cs`([Sim], 20시드 × 1~10층 × 300걸음 × 드라이버 2종)가 실제 생성 층에서 AI 야생·동료·상태·함정·아이템을 무작위로 몰고, 걸음마다 `Decode(Encode(w))`가 Ok이고 같은 월드로 다시 인코딩되는지 본다. 범위 검사를 새로 넣거나 좁힐 때는 이 시험이 통과해야 한다.
- 시각은 모두 Quarters(0.25턴 정수)다. `now`는 저장된 `now`다.

| 필드 | 허용 범위 | 근거 (규칙·코드) | 검사 |
|---|---|---|---|
| `run.seed` | 0..4294967295 | 부호 없는 32비트 시드 | 검사 |
| `run.maxFloor` | 0..floors.json 층 수, 층이 있으면 ≥ `floor.number` | 층에 들어갈 때 도착 층으로 올린다. 층은 1..10. 빈 월드는 0 | 검사 |
| `now` | ≥ 0 | 시각은 0에서 시작하고 TurnEngine은 앞으로만 간다(R-002, `CreateBlank` Now = 0) | 하한만 검사. **상한 검사 안 함**: 시간으로 런을 끝내는 규칙이 없다(재출현 야생의 드롭으로 열매·회복을 계속 얻을 수 있어 런 길이에 증명된 상한이 없음). int 끝은 `GameTime`의 checked 덧셈이 던지는 엔진 한계다. 실제 플레이도 같은 곳에서 멈춘다 |
| `timeEventsDoneAt` | 0..`now`. 진행 중 런(층·주인공 있음, result none)이면 그 뒤 첫 시간 사건(다음 정수 턴과 `ITimePhase.NextTime` 중 이른 것) ≥ `now` | TurnEngine은 시간 사건을 같거나 늦은 시각의 행동보다 먼저 처리한다. 어기면 불러온 뒤 첫 Advance가 "time event before now"를 던진다 | 검사(`RuleSet.TimePhases`의 `NextTime`을 물어봄 — 조회만, 규칙 실행 없음) |
| `nextCreatureId` | 1..2^30(1073741824, `WorldDecoder.MaxNextCreatureId` = `World.MaxNextCreatureId`), 모든 생물 Id보다 큼 | 계수기는 1에서 시작해 늘기만 하고 **2^30에서 멈춘다**(`World.AddCreature`가 null, SPIRITDEPTHS-041·AD-66). 상한 근거는 아래 "nextCreatureId 상한" | 검사. 상한의 저장도 플레이 뒤 다시 저장된다 |
| `light` | 0..max(`lightMax`, `lightStart`) | `SurvivalRules.AddLight`가 0..lightMax로 자르고, 감소는 0에서 멈춘다. 시작값은 lightStart다(R-011) | 검사 |
| `lastHeroTarget`·`party.focus`·`learnQueue[].member` | 1..`nextCreatureId`−1 | 위 "디코더가 거부하는 값"(R-6) | 검사 |
| `party.hero`·`party.allies[]` | `creatures`의 주인공·동료 Id | `RestoreParty` | 검사 |
| `party.focusUnseen` | 0..max(0, `focusUnseenTurns`−1) | FocusPhase는 안 보이는 정수 시각마다 +1하고, `focusUnseenTurns`에 닿으면 집중을 풀고 0으로 둔다 | 검사 |
| `bag[].count` | 1..그 아이템의 `stackMax` | `Bag.Add`는 stackMax를 넘기지 않는다(R-023). 시작 가방도 `Add`를 쓴다 | 검사 |
| DECK `cards[][1]` weight | ≥ 1 | 콘텐츠 덱 가중치(덱은 저장된 카드 목록으로 다시 만든다) | 하한만 검사. **상한 검사 안 함**: 저장값을 콘텐츠 덱과 대조하지 않는다(시험 덱 `MakeDeck`은 콘텐츠와 다른 무게를 쓴다). 무게 합의 넘침은 `Deck` 생성자의 checked 덧셈이 잡는다 |
| DECK `cards[][2]` remaining | 0..weight, 합 ≥ 1 | `Deck.Draw`는 비면 바로 다시 채운다(AD-04) | 검사(`Deck.Restore`) |
| DECK `draws`·`refills` | ≥ 0, **draws = refills × 크기 + (크기 − 남은 카드 합)**, 또는 **동결 쌍** draws = int.MaxValue·refills = int.MaxValue / 크기(남은 카드 합은 아무 값) | `Deck.Draw`: 한 번에 한 장씩, 비면 채우고 refills + 1. `DrawCount`가 `Deck.MaxDrawCount`(int.MaxValue)에 닿으면 두 계수기가 함께 멈추고 뽑기는 계속된다(SPIRITDEPTHS-041·AD-66). 다른 코드는 계수를 바꾸지 않는다(`Clone`은 복사) | 검사(internal `Deck.CountersMatch` — 디코더와 엔진이 같은 규칙). 따로 상한은 없다: 재출현 덱은 시간이 흐르는 만큼 뽑고, 포화로 int를 넘지 않는다 |
| `gen.guarantees[].bundle` | 0..묶음 수−1 | item_decks.json bundles 인덱스 | 검사 |
| `gen.guarantees[].remaining` | 0..그 묶음에서 그 아이템 count의 합 | `RunSetup`이 합으로 시작하고 `FloorAttempt`는 줄이기만 한다 | 검사 |
| `gen.lampFloor` | 0 또는 `lamp.floors` 중 하나 | `RunSetup`이 lamp.floors에서 고른다. 0 = 고르지 않은 월드(빈 월드) | 검사 |
| `pending.item.readAt` | 0..`now` | `CharmEffects`가 `w.Now`로 만든다. 선택 대기 중에는 시간이 흐르지 않는다 | 검사(언제나 = now이지만 ≤ now만 본다) |
| `floor.number`·`width`·`height`, 모든 좌표 | 위 "디코더가 거부하는 값" | 리뷰 012 R-1·R-2 | 검사 |
| `floor.piles[].stacks[].count` | ≥ 1 | `PutItem` | 하한만 검사. **상한 검사 안 함**: 바닥 더미는 같은 종류를 위에 상한 없이 합친다(`ItemPile.Push`). 그래서 stackMax를 넘을 수 있다 |
| `floor.initialWilds` | ≥ 0 | 생성기는 floors.json `initialWilds`, 보스층은 0 | 하한만 검사. **상한 검사 안 함**: 재출현에서 살아 있는 야생 수와 비교만 하고, 어떤 값이든 놀 수 있다. 시험 방(`ScenarioBuilder.Respawn`)은 임의 값을 쓴다 |
| `floor.arrivalTime` | 0..`now` | 층을 만들 때 `w.Now`(FloorAttempt·BossFloors·FallbackFloorBuilder) | 검사 |
| `floor.respawnsDone` | 0..(`floor.arrivalTime`을 정수로 올린 a 뒤 `timeEventsDoneAt`까지의 재출현 검사 시각 a + k·`respawnInterval`(k ≥ 1)의 수) = max(0, ⌊(⌊timeEventsDoneAt⌋턴 − a턴) / respawnInterval⌋) | `RespawnPhase`는 검사 시각마다 많아야 1을 더하고, 검사 시각은 그 시간 사건이 돈 뒤(≤ `timeEventsDoneAt`)에만 센다(리뷰 012 W-8) | 검사(SPIRITDEPTHS-040). 상한이 플레이와 함께 자라므로 상한의 저장도 플레이 뒤 다시 저장된다(`EditedSaveHardeningTests.W8_RespawnsDoneAtItsDecoderLimit_PlaysThroughARespawnAndIsSavedAgain`). int 넘침 없음 |
| `floor.diagnostics.attempts`·`secretExtraKnots` | ≥ 0 | 생성기 진단값 | 하한만 검사 |
| `floor.diagnostics` 나머지(`rooms[]` x·y·w·h, `deckDraws[][1]`, `placements[]` x·y) | — | 생성기 진단값이다. 규칙은 읽지 않고 Sim 보고만 읽는다 | **검사 안 함**(어떤 값이든 플레이에 영향 없음) |
| `creatures[].id` | 1.., 오름차순, < `nextCreatureId` | `AddCreature` | 검사 — 생물을 만들기 **전에** 본다(리뷰 041 R-1). 그래서 디코더의 `AddCreature`가 한도에서 null을 돌려주는 일은 없다(이중 가드로 그래도 `Corrupt`) |
| `creatures[].level` | 1..**레벨 상한** = max(`maxLevel`, floors.json 가장 큰 `levelMax` + 가장 큰 방 `levelBonus`, 보스 `displayLevel`, 소환 효과 `level`). 지금 콘텐츠로 20 | 파티원: `GrowthRules`는 maxLevel에서 멈추고, 영입은 min(Lv, 주인공 Lv). 야생: `SpawnRules.CreateWild` 호출자(층 범위·둥지·보물방·보스·소환) | 검사(BUG-1) |
| `creatures[].exp` | 0..need(level)−1 (need(L) = mul × (L + add)) | `GrowthRules.GiveExp`는 need에 닿으면 레벨을 올린다. 동료 상한은 need − 1, maxLevel이면 0. 영입·야생은 0 | 검사 |
| `creatures[].hp` | 0..2^30(`WorldDecoder.MaxSavedHp` = `World.HpLimit`) | 피해는 0에서 멈춘다. HP를 올리는 엔진 경로(레벨업·진화·`dew_sturdy`·영입의 비율 HP)는 `World.HpLimit`에서 포화하고(`World.SaturatingAdd`, SPIRITDEPTHS-041·AD-66), 회복은 최대 HP에서 멈추고, `GrowthRules.SetLevel`은 long으로 계산해 1..새 최대 HP로 자른다(IC-10d). 최대 HP가 줄어도 코드는 HP를 깎지 않는다. 예: R-005 4~6단계의 매듭 해제(`ItemRules.Unequip`)·지형·상태 끝. 그래서 HP > 최대 HP가 생길 수 있다(최대 HP와는 대조하지 않음). 시험 훅 `override`도 HP를 자유롭게 둔다. hp% 계산은 모두 long으로 나눈다 — 영입 `RecruitRules.HpPercent`는 **자르지 않은 long**을 그대로 쓰고(영입 확률은 recruitMin..recruitMax로 잘리고 HP 결과는 `World.HpLimit`에서 포화하므로 넘침 없음), `Targeting.HpPct`·AI `AiActions.HpPct`는 int.MaxValue에서 자른다. 그래서 상한의 HP(예: hp 2^30, 최대 HP 20)도 넘치지 않는다(AI 자르기는 SPIRITDEPTHS-047, 시험 `Ai/AiHpPctTests`; 문장 정정은 리뷰 052 W-1) | 검사(SPIRITDEPTHS-041). 상한의 저장도 플레이 뒤 다시 저장된다 |
| `creatures[].next` | ≥ `now` | 위 R-2 | 하한만 검사. **상한 검사 안 함**: 행동 비용과 상태 배율의 곱에 상한을 증명할 수 없다. 시각 비교에만 쓴다 |
| `creatures[].perm[]` | 0..2^20(1048576, `WorldDecoder.MaxStatBoost`) | 더하기만 하고 `World.MaxStatBoost`(2^20)에서 포화한다(`dew_sturdy` maxHp, `charm_temper` atk·def — R-014, SPIRITDEPTHS-041·AD-66). 그 아이템은 무작위 덱에 없다(시작 가방 이슬 2·부적 3 + 6~9층 보장 이슬 2·부적 3 + 흙어미 보상 이슬 1 — SPIRITDEPTHS-043 뒤 item_decks, 런 합계는 그대로 이슬 5·부적 6) — 한 런의 합법 값은 HP 30·ATK 6·DEF 6 이하. 상한은 **엔진 한계**다: 1단계 ≤ ~10^3, 4~6단계 더하기, 7단계 곱 ≤ 156%(강화 130 × 보스 페이즈 120)로 능력치 < 1.7·10^6 — `StatPipeline`의 `checked((int)…)`, `HitRules`의 `checked(power + atk)`·long 분자, `GrowthRules.SetLevel`의 `newMax × pct`가 10배 이상 여유로 int/long 안 | 검사(SPIRITDEPTHS-040, 리뷰 012 R-8c). 상한의 perm으로 싸워도 넘치지 않는다(`R8c_FightingAtThePermAndOverrideLimitNeverOverflows`). 상한의 perm에 단련·튼튼을 더해도 2^20에서 멈춰 다시 저장된다(SPIRITDEPTHS-041) |
| `creatures[].cooldowns[][1]` readyAt | > `now` | `WorldJson`은 아직 돌고 있는(> now) 재사용 대기만 쓴다 | 하한 검사. **상한 검사 안 함**: 시험 훅(`ScenarioBuilder.Cooldown`)은 기술의 cooldown보다 긴 값을 쓴다(QA 012 기준 저장의 mound_quake 20턴 > 5턴). 시각 비교에만 쓴다 |
| `creatures[].statuses[].at` | 0..`now` | `StatusRules.Apply`가 `w.Now`로 적용·재시작한다 | 검사 |
| `creatures[].statuses[].dur` | 0..(int.MaxValue − at) / 4 | 엔진은 시간 단계마다 `EndsAt = at + dur턴`을 checked로 계산한다. 넘치면 엔진이 던진다(엔진 한계) | 검사. 콘텐츠의 가장 긴 지속은 상한으로 쓰지 않는다(시험 훅이 임의 턴을 씀) |
| `creatures[].statuses[].actions` | ≥ 0 | 줄기만 한다 | 하한만 검사. **상한 검사 안 함**: 시험 훅이 임의 값을 쓰고, 빼기만 하므로 넘치지 않는다 |
| `creatures[].dazeImmuneFrom` | null 또는 0..`now` | 현혹이 사라지는 순간 `w.Now`(`StatusRules.Remove`) | 검사 |
| `creatures[].override[]` | null 또는 각 값 null·≤ 2^20(`MaxStatBoost`), 하한 없음 | 시험 훅(`ScenarioBuilder`·`SessionTestHooks`)이다. 실제 플레이에서는 언제나 null이다. 6단계가 음수를 0으로 자른다 | 상한만 검사(SPIRITDEPTHS-040, 원칙 3 — 엔진 한계만, 콘텐츠 범위 없음. 시험의 가장 큰 값 100000) |
| `creatures[].bossPhase` | 보스: 1..max(1, 종의 `boss.phases` 수). 그 밖: 0 | 보스는 생성 시 1이고, `BossPhaseListener`가 2로 바꾼다(R-026). 보스가 아니면 `CreatureInit` 기본 0 | 검사(BUG-3) |
| `creatures[].investigateWaits` | 0..그 생물 `next`의 Quarters 값 | `WildBrain`은 살핌 중 기다림을 세고, 살핌 차례를 시작할 때만 `>= balance.investigateWaits`를 본다. **`balance.investigateWaits`는 상한이 아니다(리뷰 012 R-7)**: 목표 칸에 선 살핌 야생이 출처 없는 피해(그을음 틱·함정)를 받으면 `Perception.BecomeHunting`이 목표와 수를 그대로 둔 채 쫓음으로 바꾸고(F-010 AC-16), 다음 차례에 같은 목표로 살핌을 시작한 `InvestigateTurn`이 상한을 보지 않고 1을 더한다 — 그을음이 이어지는 동안 4, 5, 6…(Qa008 AI 퍼즈 시드 8·8층·30걸음). **자기 `next`가 상한이다(리뷰 012 W-10)**: 수는 0에서 시작하고(생성·영입·모든 초기화) `InvestigateTurn`에서만, 그 야생 자신의 Wait가 `next`를 1 Quarter 이상 옮긴 바로 뒤에 1 는다 — 그래서 플레이에서 언제나 수 ≤ next | 검사(SPIRITDEPTHS-040). 상한의 저장도 플레이 뒤 다시 저장된다(`W10_InvestigateWaitsAtItsDecoderLimit_CountsOnAndIsSavedAgain`). `++`는 넘치지 않음 |
| `creatures[].fleeUntil` | null 또는 0..`now` + `traitFleeTurns` × 4 | `AiOnDamageListener`가 `w.Now + traitFleeTurns`로 정한다. 시간이 지난 뒤에도 두뇌가 지울 때까지 남는다 | 검사 |
| `log[].t` | 0..`now` | 줄은 그 사건의 시각이다. 사건은 언제나 `w.Now`나 그 시각의 시간 사건에서 나온다 | 검사 |

- **`nextCreatureId` 상한 2^30(QA 012 BUG-2)**:
  - 생물 생성은 게임 시각으로 제한된다. 재출현은 respawnInterval(60턴)마다 하나, 소환은 cooldown이 있는 기술 사용마다 effect.max(burrow_call: 15턴마다 2)이고, 생성되는 층은 최대 10개다.
  - 게임 시각은 int.MaxValue Quarters(약 5.4억 턴)에서 끝난다.
  - 그래서 지금 콘텐츠의 런이 나눠 주는 Id는 1억 개에 못 미친다.
  - int 범위의 나머지 절반은 여유다. 엔진도 같은 값에서 멈춘다(SPIRITDEPTHS-041·AD-66): internal `World.MaxNextCreatureId` = 2^30에서 `World.AddCreature`는 **null**을 돌려주고 아무것도 더하지 않는다(예외 없음, 주인공 둘째 생성의 `InvalidOperationException`은 그대로). 호출자(IC-07 `AddCreature`): 층 생성(`SpawnRules.CreateWild` null → 그 야생 없음, 보스 층은 보스 없음 — 수용), 재출현(덱·굴림은 하고 생물만 건너뜀, `respawnsDone`은 셈), 소환(남은 소환을 멈춤), 시험 훅 `SessionTestHooks.Spawn`(`InvalidOperationException`), 디코더(`Corrupt`). 그래서 상한 2^30의 편집된 저장도 플레이 뒤 다시 저장된다.
  - 콘텐츠의 생성 속도가 크게 바뀌면(cooldown 0인 소환 등) 이 근거를 다시 봐야 한다.
- **알려진 한계(편집된 저장만 — 정상 플레이에는 영향 없음)**: 원칙 1 때문에 디코더 상한은 엔진이 만들 수 있는 값보다 넓다. 상한에 있는(또는 상한 근처의) 편집된 저장이 플레이 뒤 다시 저장되도록 **SPIRITDEPTHS-041**이 엔진 포화(상한에서 멈춤, AD-66)를 넣었다 — DECISIONS 2026-12-06 "040 수용 기준 W-8을 좁힘". 아래 표의 `nextCreatureId`·DECK·`perm` 줄은 닫혔고, `hp` 줄은 SPIRITDEPTHS-047의 AI hp% 자르기로 닫혔고, 마지막 줄은 수용된 남은 위험이다.

| 값 | 지금 | 남은 위험 | 처리 |
|---|---|---|---|
| `nextCreatureId` | 디코더 1..2^30, 엔진 `World.MaxNextCreatureId` = 2^30에서 `AddCreature` null | (닫힘) 한도의 저장에서는 새 생물이 생기지 않는다. 보스 층에 처음 내려가면 보스 없음 — 수용(편집된 저장만) | **완료(SPIRITDEPTHS-041, AD-66)** |
| DECK `draws`·`refills` | 디코더 계수 불변식 또는 동결 쌍(`Deck.CountersMatch`) | (닫힘) `DrawCount`가 int.MaxValue에서 두 계수기가 함께 멈추고 뽑기는 계속 | **완료(SPIRITDEPTHS-041, AD-66)** |
| `perm[]` | 디코더 ≤ 2^20, `charm_temper`·`dew_sturdy`가 `World.MaxStatBoost`에서 포화 | (닫힘) | **완료(SPIRITDEPTHS-041, AD-66)** |
| `hp` | 디코더 0..2^30(`MaxSavedHp`), 레벨업·진화·`dew_sturdy`·영입이 `World.HpLimit`에서 포화, `SetLevel`은 1..새 최대 HP(IC-10d), hp%는 long — 영입 `RecruitRules`는 자르지 않음, `Targeting`·AI(`AiActions.HpPct`)는 int.MaxValue 자르기(리뷰 052 W-1) | (닫힘) 상한의 HP에서도 hp%가 넘치지 않는다 | 포화·디코더 상한 **완료(SPIRITDEPTHS-041, AD-66)**. AI hp% 자르기 **완료(SPIRITDEPTHS-047)** |
| `TurnEngine` 걸음 한도 | 없음. `ContinueRun`이 주인공 차례 ≤ now + 64턴·강제 대기 ≤ 64로 `Start`의 따라잡기를 묶는다(AD-57) | 따라잡기 자체가 새 강제 대기를 걸거나, 이어한 뒤의 한 단계가 아주 길 수 있음(예: 거의 죽지 않는 생물끼리의 긴 싸움) — 편집된 값 조합에서만 | 작업 없음(수용). 엔진 쪽 한도가 필요해지면 Orchestrator가 새 작업을 연다 |

- 디코더 상한을 넓히거나 좁힐 때는 이 표와 위 "값 범위" 표를 함께 고치고, Sim 저장 퍼즈(`SaveRangeFuzzSimTests`, `Qa012SaveFuzzSimTests`)가 통과해야 한다.
- 새 엔진 한계를 더할 때는 `World`의 internal 상수(AD-66)에 두고 디코더 상한이 그것을 가리키게 한다(원칙 1: 디코더 상한 ≥ 엔진이 만드는 값, 같으면 상한의 저장도 다시 저장된다).

타일 글자: `#` Wall · `.` Floor · `+` Door · `"` TallGrass · `,` ShortGrass · `~` Water · `<` StairsUp · `>` StairsDown · `S` SecretDoor(숨김) · `*` Spring · `o` SpringDry · `:` Ash.

### 저장하지 않는 것

`ContentDb`, `RuleSet`, 시야 캐시(불러온 뒤 다시 계산), 작업 공간 — BFS 버퍼 `World.PathBuffer`(AD-38 — 그 안의 지형 스냅숏·막힌 칸 스냅숏(AD-50) 포함: 지형 스냅숏은 격자 객체·`TileGrid.Version`이 다르면 다시 만들어지므로 복원된 새 격자에서 저절로 맞고, `Version` 값 자체도 저장하지 않는다)와 칸별 생물 색인(AD-43, `SetFloor`·`AddCreature`가 생물 목록에서 다시 만듦 — 디코더는 따로 할 일 없음), 시험 훅(강제 굴림·`ApplyAt`, 시험 전용 internal 훅 `CreatureIndexActiveForTests`·`CreatureIndexHitsForTests`·`DistanceField.GenerationForTests`·`JumpGenerationKeepingMarksForTests`·`TerrainSnapshotCurrentForTests`·`BlockedSnapshotGenerationForTests`), 자동 행동(저장 전 멈춤), 층 생성·런 준비·장식 흐름(다시 만들 수 있음 — AD-03), 미룬 쓰러짐 목록 `World.PendingFaints`(AD-35 — 공격 행동 하나 안에서만 살고 `ResolvePendingFaints`·`EndIn…`이 비우므로 단계 사이에는 언제나 비어 있음), 런 종료 인계 `RunInfo.EndPending`·`PendingDeath`(AD-35 — 규칙이 런을 끝낸 그 단계 안에서 Session이 문장(`run.cause`)과 `RunEnded`로 바꾸고 지우므로 단계 사이에는 언제나 없다. 형식을 바꾸지 않는 이유: 끝난 런은 저장되지 않고(R-028 삭제) 지문은 결과로 보이는 값(문장)을 비교하면 충분하다).

### 버전

- (`LoadError`·`LoadResult`는 `SpiritDepths.Core.Session` 소유, IC-14a·AD-30.) `saveVersion` ≠ 1 → `LoadError.Version`(월드 만들지 않음, F-019 AC-04). 머리를 못 읽거나 `world` 모양·ID 오류 → `LoadError.Corrupt`. 둘 다 UI에서 "이어할 수 없는 저장"(삭제만, 기록 없음).
- 형식이 바뀌면 `saveVersion`을 올린다. v1은 다른 버전을 거부(DECISIONS 2026-12-01, 마이그레이션 없음).

## DS-21 프로필 `profile.json` (R-027·R-028, F-001, F-021, 설정)

```json
{ "profileVersion": 1, "totalRuns": 3, "wins": 1,
  "winsByStarter": [ ["sparknut", 1], ["puddlit", 0], ["frostbun", 0] ],
  "bestFloor": 10,
  "recent": [ { "result": "victory", "floor": 10, "starter": "sparknut", "hero": "hearthtail", "level": 14,
                "time": "2981.5", "allies": ["wellfawn"], "cause": null, "seed": 1234 } ],
  "guidesSeen": ["G01", "G02"], "guidesEnabled": true,
  "settings": { "bgmVolume": 80, "sfxVolume": 80, "fastMoves": false, "fullscreen": false } }
```
- `recent` 최대 10, 새 것 먼저. result에 `"abandon"`(포기) 포함. `guidesSeen`은 G 번호 순. `winsByStarter`는 스타터 순서(sparknut, puddlit, frostbun)로 세 종 항상(0 포함), 그 뒤에 `Profile.WinsByStarter`의 그 밖의 Id 전부(0 포함 — 디코드가 남긴 0도 다시 씀)를 서수 순(P10 `ProfileCodec`). `seed`는 0..4294967295.
- **계약 동기화 12(SPIRITDEPTHS-058이 구현 — IC-19d, AD-73·AD-81)**: `profileVersion`은 **1 그대로**이고 아래 키를 덧붙인다(모두 선택 — 읽을 때). **인코딩 규칙(리뷰 057 W-5)**: 인코더는 새 키를 **`keys` 하나만 빼고 언제나** 쓴다 — `regionStoriesSeen`(빈 목록이어도 `[]`)과 `holdToWalk`·`zoomOffset`·`screenFx`·`grid`(기본값이어도). `keys`는 `Settings.Keys`가 null이 아닐 때만 쓰고, null이면 키 자체를 쓰지 않는다("기본 키 표" = 키 없음). 키 순서: 위 예시의 키들 → `regionStoriesSeen`은 `guidesEnabled` 바로 뒤, 설정의 새 키는 `fullscreen` 뒤 이 순서.
  ```json
  "guidesSeen": ["G01"], "guidesEnabled": true, "regionStoriesSeen": ["moss"],
  "settings": { "bgmVolume": 80, "sfxVolume": 80, "fastMoves": false, "fullscreen": false,
                "holdToWalk": true, "zoomOffset": 0, "screenFx": "normal", "grid": false,
                "keys": { "move_n": ["W", "Up"], "rest": ["Z", null], "…": ["…", null] } }
  ```
  - 새 키가 **없으면 기본값**(`holdToWalk` true, `zoomOffset` 0, `screenFx` "normal", `grid` false, `keys` 없음 = 기본 키 표, `regionStoriesSeen` 빈 목록) — 옛 프로필은 기록·설정을 그대로 읽는다.
  - 새 키의 값이 잘못되면 **그 값만 기본값**이고 프로필의 나머지(기록 포함)는 그대로 읽는다(옛 키의 "읽기 실패 → 새 프로필" 규칙은 옛 키에만): `holdToWalk`·`grid` 불리언 아님, `zoomOffset` 정수 −1..1 밖, `screenFx`가 `"normal"`·`"weak"`·`"off"` 아님, `regionStoriesSeen` 문자열 배열 아님(중복은 처음 것만), `keys`가 객체가 아니거나 어떤 값이 "길이 2, 원소는 문자열 또는 null"이 아님 → `keys` 없음.
  - `keys`의 뜻 검사(모르는 동작·키, 고정 키, 한 키가 두 칸)는 Core가 하지 않는다 — Runtime `KeyMap.FromSettings`가 표 전체를 기본으로 읽는다(F-027 5, IC-21e). 인코딩은 `Settings.Keys`가 null이 아닐 때만 쓰고 동작 Id를 서수 순으로.
  - 예 1 — 기본 키 표(`Settings.Keys == null`), 지역 이야기 본 적 없음:
    `"guidesEnabled": true, "regionStoriesSeen": [], "settings": { "bgmVolume": 80, "sfxVolume": 80, "fastMoves": false, "fullscreen": false, "holdToWalk": true, "zoomOffset": 0, "screenFx": "normal", "grid": false } }` (`keys` 없음)
  - 예 2 — 키를 다시 정함(`Settings.Keys` 29동작): `…, "grid": false, "keys": { "approach": ["Q", null], "bag": ["I", null], …, "rest": ["V", null], … } }` (29동작 전부, 동작 Id 서수 순, 빈 칸 null)
  - 다운그레이드(새 프로필을 옛 빌드가 읽음)는 지원하지 않는다.
- `profileVersion` ≠ 1이거나 읽기 실패 → 새 프로필로 시작(기록 파일은 덮어씀 — v1 범위). 읽기 실패 = JSON 아님·키 없음·종류가 다름·같은 스타터 두 번·음수(횟수·승리·층)·음량 0..100 밖·`result`가 없거나 `"none"`·`level` < 1·`seed` 범위 밖. `recent`가 10보다 길면 오류가 아니라 앞(새 것) 10개만 읽는다(IC-14b "ProfileCodec 규칙").

---

## DS-30 픽셀아트 파일 형식 (`Art/Resources/Art/*.json`, CONTENT §14)

```json
{ "version": 1,
  "palette": { ".": null, "k": "#1B1426", "w": "#F4F1E8", "o": "#F26B3A", "y": "#F2D74A", "1": "#D8453A", "2": "#8E2A24" },
  "recolor": ["1", "2"],
  "sprites": [
    { "id": "creature_sparknut", "w": 16, "h": 16, "frames": [
      [ "................", "......kkkk......", "…16행…" ],
      [ "…두 번째 프레임 16행…" ] ] } ] }
```

- 파일마다 팔레트 하나(글자 1개 → 색, `.`은 투명 필수). 행 길이 = `w`, 행 수 = `h`, 모든 글자는 팔레트에 있음, 프레임 1~4개(같은 크기).
- `recolor`(선택): 실행 중 바꿀 글자. 미확인 이슬은 `1` = 배정 색, `2` = 그 색을 어둡게(×0.6), 부적 종이는 `1` = 배정 색 없이 종이색 + 무늬 덮어 그림. 바꿈 색은 `names.json`의 색에서만(진짜 종류 정보 누출 금지).
- ID 규칙: `creature_<종>`, `creature_<종>_p2`(보스 2페이즈), `tile_<지역>_<이름>`, `tile_trap_<함정 끝 이름>`, `item_<아이템>`, `item_dew_template`, `item_charm_template`, `glyph_<무늬>`, `icon_element_<속성>`, `icon_status_<상태>`, `ui_<이름>`. 파일 사이에서도 유일.
- **계약 동기화 12**: 선택 필드 `fps`(1..30)·`seq`(1..8개, 각 0..장 수−1)와 id 앞머리별 크기 등급(`illust_*`·`title_layer_*`·`title_logo`) — DS-33, IC-20a. 새 id 앞머리 `emo_`, `fx_`, `water_`, `illust_`, `title_`, `cursor_`, `ui_frame_`, `ui_tool_`, `ui_icon_`, `icon_knot_`.
- 그림 원칙(§14·§2.2): 외곽선 1 px 어두운 색, 둥글고 큰 눈, 몸 주색 = 속성 색. 다른 작품 생물과 닮지 않게(GAME_DESIGN IP 원칙).

## DS-31 필수 그림 목록 (`MediaValidator`)

| 파일 | 스프라이트 |
|---|---|
| `creatures.json` | 종 16개 `creature_<id>` 각 2프레임. 일반 16×16, 보스 32×32. `creature_bellcrab_p2` 32×32 2프레임 |
| `tiles.json` | 지역 `moss`·`kiln` 각각: `floor_0`, `floor_1`(바닥 변형 0·1 — 066부터 칸 해시 `Autotile.FloorVariant`로 고름, DS-33 "바닥 변형"), `wall`, `door_closed`, `door_open`, `grass_tall`, `grass_short`, `water`, `stairs_up`, `stairs_down`, `spring`, `spring_dry`, `ash` (16×16). 공용: `tile_trap_spike`, `tile_trap_bog`, `tile_trap_alarm`, `tile_trap_warp` |
| `items.json` | 처음부터 식별된 아이템 7개 `item_<id>`, `item_dew_template`, `item_charm_template`(16×16), `glyph_<무늬>` 8개(8×8, 부적 위에 덮음) |
| `ui.json` | `icon_element_<id>` 6개, `icon_status_<id>` 11개(8×8), `ui_cursor`, `ui_target`, `ui_target_bad`, `ui_alert`(!), `ui_focus`, `ui_stairs_hint` (16×16) |

- **계약 동기화 12**: 생물 그림(= idle 클립)은 정확히 2장 → **2~4장**(060). 연출 그림 세트(클립·효과·지역 조각·UI·타이틀)는 DS-33의 세트 규칙(모두 있거나 모두 없음) — 이 표의 필수 목록은 그대로다.

## DS-32 소리 레시피 (`Audio/Resources/Audio/sfx.json`, `music.json`)

```json
{ "version": 1, "sounds": [
  { "id": "sfx_hit", "volume": 0.6, "layers": [
    { "wave": "noise", "start": 0.0, "length": 0.06, "attack": 0.002, "release": 0.05, "gain": 0.5 },
    { "wave": "square", "duty": 0.25, "freq": [220, 110], "start": 0.0, "length": 0.10, "attack": 0.002, "release": 0.08, "gain": 0.6 } ] } ] }
```

| 필드 | 규칙 |
|---|---|
| `wave` | `square`·`triangle`·`saw`·`sine`·`noise` |
| `freq` | [시작 Hz, 끝 Hz] 선형 미끄럼(noise는 생략). 20..8000 |
| `duty` | square만, 0.1..0.9(선택, 기본 0.5) |
| `start`, `length` | 초. 소리 전체 길이 ≤ 1.5 |
| `attack`, `release` | 초, 선형 엔벨로프(나머지는 유지) |
| `gain`, `volume` | 0..1. 합성 결과는 [−1, 1]로 자름 |

소수 값(`start`·`length`·`gain` 등)은 `JsonValue.AsDouble`(불변 문화권, NaN·Infinity 거부)로 읽는다.

```json
{ "version": 1, "tracks": [
  { "id": "bgm_moss", "bpm": 92, "beatsPerBar": 4, "bars": 8, "volume": 0.35, "voices": [
    { "wave": "triangle", "gain": 0.5, "notes": "C4/1 E4/1 G4/2 R/1 A3/1 C4/2 …" },
    { "wave": "square", "duty": 0.25, "gain": 0.25, "notes": "C3/2 G2/2 …" } ] } ] }
```

- `notes`: 공백으로 나눈 토큰 `<음이름><옥타브>/<박>`(음이름 A~G, `#`·`b` 가능, 옥타브 1~7) 또는 쉼표 `R/<박>`. 박은 0.25의 배수. 목소리마다 박 합 = `bars × beatsPerBar`. 한 바퀴 ≤ 32초.
- 필수 ID: 효과음 11 — `sfx_move`, `sfx_hit`, `sfx_hit_strong`, `sfx_miss`, `sfx_reject`, `sfx_level_up`, `sfx_evolve`, `sfx_recruit_ok`, `sfx_recruit_fail`, `sfx_item`, `sfx_stairs`. 배경음 3 — `bgm_moss`, `bgm_kiln`, `bgm_boss`. 미확인 아이템 종류에 따라 다른 소리를 쓰지 않는다(§14).
- **계약 동기화 13**: 효과음의 꼬리 규칙·`sfx_alarm` 읽기·"계산" 음량·보스 기절 피치·`decay: 0` 거부는 DS-34 "효과음 데이터 규칙".
- **계약 동기화 12**: 소리 길이 ≤ 1.5 → **3.5초**, 한 바퀴 ≤ 32 → **120초**, 새 필드 `decay`·`lowpass`·`echo`·`pitch`·`vibrato`·`playlists`, 필수 목록(레거시 11 또는 카탈로그 78, 곡 또는 곡 목록) — DS-34가 위 표·목록보다 우선한다.
- 합성 방식(AD-12): 실행 중 `Synth`(Core `Media`, 22,050 Hz 모노, 잡음은 고정 시드 PCG32) → Runtime `AudioClip`. 외부 음원·바이너리 소리 파일 없음.

---

## DS-33 연출 그림 세트와 파일 (계약 동기화 12 — 060·064가 검증기, 063·065·069·070이 채움)

**파일과 주인**(id는 파일 사이에서 유일 — DS-30. 검증기는 id가 어느 파일에 있는지 보지 않지만, **아래 파일 밖에 쓰지 않는다** — 병렬 콘텐츠 작업의 파일 소유):

| 파일(`Art/Resources/Art/`) | 담는 것 | 주인(작업) |
|---|---|---|
| `creatures.json` (있음) | `creature_*` 기본 그림(= idle)과 클립 | 063 |
| `fx.json` (**새**, 선택 파일) | 효과 세트(아래) | 065 |
| `tiles.json` (있음) | 기존 지역 타일 13 × 지역 + 함정 4, 지역 조각 세트, `water_<palette>`, `illust_<region>` | 069 |
| `items.json` (있음) | 그대로(색 다듬기만) | 070 |
| `ui.json` (있음) | 기존 UI·아이콘 + UI 세트(아래) | 070 |
| `title.json` (**새**, 선택 파일) | 타이틀 세트 | 070 |

- **선택 파일**: `SpriteBank`·데이터 시험은 `creatures`·`tiles`·`items`·`ui`를 반드시 읽고, `fx`·`title`은 **있으면** 읽는다(없으면 그 세트는 "모두 없음"). 새 파일과 `.meta`는 그 파일을 처음 만드는 콘텐츠 작업이 `gen_meta.py`로 만든다(064가 빈 파일을 만들지 않는다).
- **선택 파일을 읽는 곳**(리뷰 057 W-3, 064): `SpriteBank.OptionalArtFiles` = {`fx`, `title`}와 데이터 시험 도우미 `MediaDataFiles`가 같은 목록을 쓴다 — 있으면 `ArtFiles`와 같은 해석·검증, 없으면 건너뜀(IC-20a).
- 파일 형식은 DS-30 그대로 + 선택 필드 `fps`(1..30)·`seq`(1..8개, 각 0..장 수−1). 장 수 1~4(그대로). 크기 한도는 id의 크기 등급(IC-20a): 기본 ≤ 64×64, `illust_*` ≤ 192×108, `title_layer_*` 너비 480·높이 60..360이며 360의 약수, `title_logo` ≤ 240×64.
- **큰 그림 쓰는 법(리뷰 057 W-8)**: 타이틀 층은 **높이 60~90(권장 — 60·72·90 중 하나)**로 그리고 Runtime이 세로로 이어 붙인다(360 ÷ 높이 번). 지역 그림(192×108)·타이틀 층은 DS-30 행 문자열 그대로 손으로 쓴다(형식 변경 없음). 콘텐츠 작업이 결정적 생성 스크립트를 쓰고 싶으면 **커밋하지 않는 임시 도구**로 쓰고 결과 JSON만 커밋한다(그 작업 범위 밖에 파일을 만들지 않음) — 데이터 형식은 하나뿐이다.

**세트 규칙**(`MediaValidator.Sets`, AD-76): 세트마다 **id가 모두 있거나 모두 없어야** 한다. 콘텐츠 작업은 자기 세트를 한 커밋에 다 채운다. 세트가 일부만 있으면 데이터 시험(`ArtDataTests`)이 실패한다.

| 세트 이름 | id (n) | 크기(ap) · 장 · fps | 파일 |
|---|---|---|---|
| `creature_clips` | 종마다(보스 2페이즈 그림 포함, 지금 17개) `<기본 id>_run`, `_attack`, `_cast`, `_faint` (68) | 기본 그림과 같은 크기. 일반: run 2~4장 fps 10~16, attack 3장 fps 15, cast 2장 fps 10, faint 3장 fps 10 · 보스(32×32): run 2장 fps 8, attack 3장 fps 15, cast 2장 fps 8, faint 4장 fps 8 | creatures |
| (세트 아님) idle | `creature_<종>`, `creature_bellcrab_p2` — 지금 필수 그림(DS-31) | 2~4장(지금 정확히 2 → 범위), `seq` 4~8단계 선택, fps 1~4(보스 1~2), 없으면 Runtime 기본 2 | creatures |
| `fx` | `emo_z`(5×5, 1), `emo_alert`·`emo_lost`(8×8, 1), `fx_orb_water`·`fx_orb_fire`·`fx_orb_ice`·`fx_orb_earth`·`fx_orb_electric`(4×4, 2), `fx_status_icebound`(16×16, 1), `fx_status_icebound_boss`(32×32, 1), `fx_sparkle`(3×3, 3), `fx_heart`(3×3, 1), `fx_spike`(3×5, 2), `illust_spring_restored`(64×64, 1) (14) | 괄호 = 크기·장 | fx |
| `region_<palette>` (지역마다 하나: `region_moss`, `region_kiln`) | `tile_<palette>_<이름>` 61개(아래 조각 표) + `water_<palette>`(32×32, 1) + `illust_<지역 Id>`(192×108, 1) (63) | 조각 표 | tiles |
| `ui_chrome` | 조각 `ui_frame_window`(16×16), `ui_frame_button`·`ui_frame_button_down`·`ui_frame_button_off`(8×8), `ui_frame_slot`(10×10), `ui_frame_tag`(12×12), `ui_frame_toast`(8×8), `ui_frame_bar`(6×6) · 도구 `ui_tool_wait`·`ui_tool_rest`·`ui_tool_search`·`ui_tool_bag`·`ui_tool_menu`(16×16) · 8×8 아이콘 19개 `ui_icon_light`, `ui_icon_mode_follow`, `ui_icon_mode_fight`, `ui_icon_mode_hold`, `ui_icon_focus`, `ui_icon_region_moss`, `ui_icon_region_kiln`, `ui_icon_boss`, `ui_icon_danger`, `ui_icon_resume`, `ui_mouse_left`, `icon_knot_sturdy`, `icon_knot_nimble`, `icon_knot_resonance`, `ui_icon_title_new`, `ui_icon_title_continue`, `ui_icon_title_delete`, `ui_icon_title_records`, `ui_icon_title_settings` · `ui_busy`(8×8, 4장) · 커서 `cursor_point`(12×12), `cursor_aim`(11×11), `cursor_attack`(12×12), `cursor_grab`(12×12) (37) | 1장(따로 적은 것 빼고). 9-slice 테두리 폭은 코드 상수(IC-21h `UiChrome`). **`ui_frame_slot`·`ui_frame_toast`의 채움 규칙(계약 동기화 15 — 리뷰 087 W-1, 092)**: 채움은 **평평한 불투명 한 색**으로 링 2 이상(가장자리에서 2 px 이상 안쪽)을 모두 채우고, 그 색을 **링 0~1(테두리·안쪽 선)에 쓰지 않는다**(가운데 픽셀이 그 색). Runtime이 가운데 색과 RGBA가 같은 모든 픽셀을 P-51 반투명 채움(칸 #000000 a 89, 알림 a 242)으로 바꾸기 때문이다(IC-21h `UiChrome.DrawnPixels`) — 테두리를 채움 색으로 그리면 테두리도 반투명해지고, 채움을 디더링하거나 가운데에 다른 색을 찍으면 나머지 채움이 불투명하게 남는다. 지키는 시험 `ArtDataTests.P51_TheSlotAndToastFillIsOneFlatColourOffTheBorder`(0번 장, `Tests/EditMode/Core/MediaData/ArtDataTests.cs:219`) | ui |
| `title` | `title_layer_0`(먼 지층)·`title_layer_1`(빛 수정)·`title_layer_2`(뿌리·이끼)·`title_layer_3`(가까운 실루엣)(너비 480, 높이 360의 약수 ≥ 60 — 세로로 이어 붙임), `title_logo`(≤ 240×64, 약 220×56), `title_seed`(16×16, 4장, fps 8) (6) | | title |

- 8×8 아이콘은 **19개**다(PRESENTATION §11.2 표의 이름을 세면 19 — "개수 20"은 그 표의 셈 오류, 리뷰 056 M-13. 071이 바로잡는다). 071이 아이콘을 하나 더 정하면 이 표와 `SpriteKeys.UiChromeIds`를 함께 고친다(064 이후면 별도 작은 작업).
- **지역 조각 표**(`tile_<palette>_<이름>`, P-43~P-46, 16×16·1장 — 따로 적은 것 빼고). 지금 필수인 13개(DS-31) 중 9개(`floor_0`, `floor_1`, `grass_tall`, `grass_short`, `stairs_up`, `stairs_down`, `spring`, `spring_dry`, `ash`)는 PRESENTATION §11.2의 70조각에 그대로 들어가고, 아래 61개가 새 세트다. 옛 `wall`·`door_closed`·`door_open`·`water`는 대체 표현(P-43·P-44)의 재료로 **계속 필수**다.

| 묶음 | 이름 | 수 |
|---|---|---|
| 바닥 변형 | `floor_2` (변형 0·1 = 기존 `floor_0`·`floor_1`) | 1 |
| 바닥 장식 | `floor_deco_0` … `floor_deco_3` | 4 |
| 샘돌 | `spring_stone` | 1 |
| 면 | `face_single`, `face_left`, `face_right`, `face_mid`, `face_mid_alt` | 5 |
| 윗면 | `top_0` … `top_15`(4비트 N=1·E=2·S=4·W=8), `top_0_alt` | 17 |
| 처마 | `eave_single`, `eave_left`, `eave_right`, `eave_mid` (**16×6**) | 4 |
| 문 | `door_front_closed`, `door_front_half`, `door_front_open`, `door_side_closed`, `door_side_half`, `door_side_open`, `door_lintel` (**상인방 16×4** — P-43 "위 4 ap", AD-75) | 7 |
| 벽 장식 | `wall_deco_0`, `wall_deco_1` — **뜻(리뷰 066 W-3, 066 본선)**: 이끼 0 = 빛나는 버섯 무리, 1 = 물 떨어지는 뿌리(P-47 물방울 원천 — `Autotile.MossDripDecoration` = 1); 가마 0 = 빛나는 통풍구(P-47 연기 원천 — `Autotile.KilnVentDecoration` = 0), 1 = 쇠고리 | 2 |
| 풀 변형 | `grass_tall_1`, `grass_short_1` (변형 0 = 기존 `grass_tall`·`grass_short`) | 2 |
| 앞 잎 | `grass_front_0`, `grass_front_1` (**16×8, 2장** 살랑임) | 2 |
| 물가 | `shore_0` … `shore_15`(4비트, 물 아닌 이웃) | 16 |
| | **합** | **61** |

- **고르는 규칙(066 본선 — `Core/Media/Autotile.cs`, IC-20a 덧붙임)**: 칸 해시 h = `Autotile.CellHash(runSeed, 층, x, y)`. 바닥 칸은 **이 차례로** 고른다(계약 동기화 14 — 리뷰 086 R-1): ① **샘돌 먼저** — 둘레 8칸(체비셰프 거리 1) 가운데 **아는** 칸이 빛샘(`Tile.Spring`)이나 마른 샘(`Tile.SpringDry`)이면 그 바닥 칸은 `spring_stone`을 그린다(그림이 없으면 `floor_0`). 이 칸에는 변형·장식이 없고 `FloorVariant(h)`를 보지 않는다(`BoardView.Layers.cs` `case Tile.Floor` :589, 샘돌 분기 :591-596, `SpringNear` `:704-715` — 계약 동기화 15에서 줄 범위 맞춤; PRESENTATION P-46 "샘 둘레 … 샘돌 바닥", AC-03). ② 그 밖의 바닥 칸만 변형 = `FloorVariant(h)`(`:597-601`): 0 (40 %) → `floor_0`, 1 (40 %) → `floor_1`, 2 (15 %) → `floor_2`(없으면 `floor_0`), 3 (5 %, `DecorationPercent`) → `floor_0` 위에 `floor_deco_<FloorDecoration(h)>`(0..3). 벽 면 장식 = `WallDecoration(h)`: −1 (92 %) 없음, 0·1 (함께 8 %, `WallDecorationPercent`) → `wall_deco_<i>`. 면·윗면의 `_alt`와 풀 변형 1 = `Alt(h)`/`GrassVariant(h)`(50 %). 장식 흐름(Cosmetic 난수)은 쓰지 않는다(해시 `BoardView.Layers.cs:559`, 조각 고르기 `:562-602`). 이 규칙은 결과 재현성과 무관(표시만)이지만 같은 시드·층이면 늘 같은 그림이다.
- **구운 테두리 금지(P-40, 079 — IC-20b 6)**: `MediaValidator.BakedEdgeTileNames`의 26개 이름(`MediaValidator.cs:451-458` — 지금 필수 13개 중 `wall`을 뺀 12개와 `floor_2`·`floor_deco_0..3`·`spring_stone`·`grass_tall_1`·`grass_short_1`·`door_front_*` 3·`door_side_*` 3; 벽 면·윗면·처마·물가·상인방·앞 잎·벽 장식은 대상 아님)은 그 지역 조각이 있을 때 어떤 장의 오른쪽 열 또는 아래 행이 그 그림에서 가장 어두운 한 색의 불투명 선이면 오류다 — 격자선은 `BoardView.ShowGrid`(설정 "격자")가 그린다.
- 좌우 이름: `face_left` = 오른쪽 이웃만 면인 왼쪽 끝, `face_right` = 왼쪽 이웃만 면인 오른쪽 끝, `face_mid` = 양쪽 다 면, `face_single` = 둘 다 아님(처마도 같은 뜻).
- **지역 쌍 동형 금지**(P-45 AC-01, P-44 AC-04): 두 지역 세트가 모두 있으면 같은 이름의 조각 쌍과 물 그림 쌍이 팔레트 글자 1:1 바꿈으로 같아지면 오류(IC-20b 3).
- 회수 시험(064 작성, `Tests/EditMode/Core/MediaData/ArtDataTests`): 모든 세트가 "모두 있음 또는 모두 없음", 있는 그림의 크기·장·fps 규칙, 쌍 동형 금지 — **각 콘텐츠 작업이 끝난 뒤 자기 세트가 "모두 있음"인지는 그 작업의 리뷰가 `MediaValidator.MissingInSet`로 확인**(시험은 둘 다 통과하므로).

## DS-34 소리·음악 확장 (계약 동기화 12 — 060이 해석기·검증기, 061이 채움)

**`sfx.json` 소리 하나**(DS-32에 더함 — 모두 선택, 없으면 지금 동작):
```json
{ "id": "sfx_hit", "volume": 0.6, "pitch": [0.92, 1.08],
  "echo": { "delay": 0.08, "taps": 2, "feedback": 0.3 },
  "layers": [
    { "wave": "noise", "start": 0.0, "length": 0.30, "attack": 0.002, "release": 0.05, "decay": 0.06, "lowpass": 2400, "gain": 0.5 },
    { "wave": "sine", "freq": [180, 90], "start": 0.0, "length": 0.25, "attack": 0.002, "release": 0.05, "decay": 0.08, "gain": 0.6 } ] }
```
| 필드 | 규칙 |
|---|---|
| `decay` (층) | 지수 감쇠 시간 상수 τ초 0.01..3.0 — t = 층 시작부터 초, t ≥ attack에서 진폭 × e^(−(t − attack)/τ) (IC-20c와 같은 식). **감쇠 없음 = 키를 빼기** — `"decay": 0`은 범위 밖이라 읽기 오류(`AudioLibrary.MinDecay` 0.01, 리뷰 072 계약 메모). 목소리 `decay`는 0..3이라 0이 "끔" |
| `lowpass` (층) | 한 극 저역 통과 차단 Hz 50..8000(없음 = 키를 빼기 — 0은 읽기 오류) |
| `echo` (소리) | `delay` 0.04..0.20초, `taps` 1..3, `feedback` 0..0.6 |
| `pitch` (소리) | [최소, 최대] 0.5..2.0, 최소 ≤ 최대 — 재생마다 흔들림(PRESENTATION §9.3 "피치" 열, "—" = 쓰지 않음) |
| 길이 | 층 끝(start + length)의 최대 + delay × taps ≤ **3.5초**(`MaxSoundSeconds`, 1.5 → 3.5) |

**`music.json`**(DS-32에 더함):
```json
{ "version": 1,
  "tracks": [ { "id": "bgm_moss_a", "bpm": 90, "beatsPerBar": 4, "bars": 32, "volume": 0.4,
                "echo": { "delay": 0.12, "taps": 2, "feedback": 0.3 },
                "voices": [ { "wave": "triangle", "gain": 0.5, "vibrato": [0.15, 5.0], "decay": 0.4, "lowpass": 3000, "notes": "A3/1 C4/1 …" } ] } ],
  "playlists": [ { "id": "bgm_moss", "tracks": ["bgm_moss_a", "bgm_moss_b"] },
                 { "id": "bgm_kiln", "tracks": ["bgm_kiln_a", "bgm_kiln_b"] } ] }
```
- 목소리 `vibrato` [깊이 반음 0..1, 빠르기 Hz 0.5..10], `decay`(음표마다 τ, 0..3), `lowpass`(Hz 50..8000). 곡 `echo`(소리와 같은 모양, 루프 이음매를 넘어 감아 붙임).
- 한 바퀴 ≤ **120초**(`MaxLoopSeconds`, 32 → 120).
- `playlists`(선택): id는 곡 id와 겹치지 않고(그래서 계획 세트를 채울 때 옛 곡 `bgm_moss`·`bgm_kiln`은 지운다), `tracks`는 1..4개의 있는 곡 id. **지역 곡 목록(P-66 AC-02)은 여기에 둔다** — `regions.json`의 `music`(DS-9)은 지금처럼 `bgm_moss`·`bgm_kiln`이고, 그 id가 곡이면 곡을, 곡 목록이면 목록을 튼다(AD-77, 콘텐츠 데이터 형식 변경 없음).

**필수 목록**(`MediaValidator`, IC-20b):
- 효과음: `LegacySounds` 11개(DS-32 지금 목록)가 모두 있거나, `SfxCatalogue` = PRESENTATION §9.3 표의 **78개**(표 순서: `sfx_step` … `sfx_ui_toast`)가 모두 있어야 한다. 카탈로그를 다 채우면 옛 `sfx_move`·`sfx_item`은 지워도 된다(이름 바꿈 → `sfx_step`·`sfx_pickup`). 061 전에는 Runtime이 없는 카탈로그 id를 레거시 소리로 대체한다(`SoundBoard.Resolve`).
- 음악: `RequiredMusic(content)`(지역 `music`·`bossMusic` — 곡 또는 곡 목록). 계획 세트 = `MusicPlan` 7곡(`bgm_title`, `bgm_moss_a`, `bgm_moss_b`, `bgm_kiln_a`, `bgm_kiln_b`, `bgm_boss_finale`, `bgm_victory`) + `MusicPlaylists` 2개(`bgm_moss`·`bgm_kiln`) — 모두 있거나 모두 없음(지금 있는 `bgm_boss`는 세트 판정에서 뺌). 계획이 완전하면 길이 검사(마디 × 박 × 60 / bpm)를 그 7곡과 `bgm_boss`에: `bgm_title`·지역 4곡 60~90초, `bgm_boss`·`bgm_boss_finale` 40~60초, `bgm_victory` 20~30초(P-66 AC-01). 계획 전에는 지금 `bgm_moss`·`bgm_kiln`(곡)이 그대로 쓰인다.
- 미확인 아이템 종류에 따라 다른 소리를 쓰지 않는다(그대로, CONTENT §14).

**효과음 데이터 규칙(계약 동기화 13 — PRESENTATION §9.3·§14.1 35, 리뷰 061 계약 메모·072, 061 데이터·072 시험 [본선])**:
- **꼬리 규칙**(P-38 AC-05, Core 데이터 시험 `AudioDataTests.P38_EverySoundHasADecayingTail` — 072): 카탈로그의 모든 효과음마다 (1) **렌더 전체**(`Synth` 결과, 에코 꼬리 포함, N 샘플)의 마지막 floor(N/10) 샘플(인덱스 N − floor(N/10) … N − 1)의 절댓값 최댓값 ≤ 렌더 전체 절댓값 최댓값 × 0.5. (2) 에코가 없는 소리: 층의 끝 = `start + length`(데이터 값, 초), 가장 늦은 끝과 1e-9초 안으로 같은 층들 가운데 **데이터 `gain`이 가장 큰 층**(같으면 그 층 모두)이 `decay` > 0이거나 로우패스 잡음(`wave: "noise"`이고 `lowpass` 있음)이다 — 렌더 최댓값이 아니라 데이터 gain으로 비교한다(잡음이 잦아드는 꼬리 허용: 땅 시전·그을음·보스 포효). 에코가 있는 소리는 (1)만. 새 소리·고친 소리는 두 조건을 지킨다(데이터 시험이 잡음). 알려진 한계(리뷰 072 W-1, 선택 보강): 꼬리 앞에서 끝나는 감쇠 없는 삑과 아주 작은 감쇠 층을 붙인 억지 레시피는 두 조건을 통과한다 — 리뷰가 소리 표의 묘사로 본다.
- **`sfx_alarm`**(§9.3 "4 Hz, 2번" — 읽기 (a), 061 판정): 0.25초 음 4개 = 높은 음 → 낮은 음 한 쌍을 2번(B5 → F#5 × 2). 음마다 아래로 살짝 미끄러지며 감쇠하고 마지막 음은 사라진다. 길이 1.00초, 음량 0.50, `pitch` 없음.
- **"계산" 음량 소리**(`sfx_hurt_warn`, `sfx_hurt_critical` — §9.3 음량 열 "계산"): 레시피 `volume` = **1.0**. 재생 음량 = `SfxCue.VolumeScale`(P-12 식: `sfx_hurt_warn` = 0.4 + 2s, `sfx_hurt_critical` = min(1, 0.6 + s) — `SfxTable`이 계산) × (SfxVolume/100)²(IC-21f `SoundBoard` 곡선). 곧 P-12 식의 값이 이 소리의 음량 자리다. 다른 소리는 레시피 `volume` × 큐 배율(보통 1) × 곡선.
- **보스 기절 피치 0.70은 데이터가 아니다**: `sfx_faint` 레시피의 `pitch`는 16 ap 종의 흔들림 [0.95, 1.10]이고, 보스 기절은 Runtime이 재생 요청에 고정 피치를 넣는다(`SfxCue.Pitch` = `SfxTable.BossFaintPitch` 0.70 — 고정 피치가 있으면 레시피 흔들림을 쓰지 않음, IC-21f). 데이터에 보스용 소리 id를 따로 두지 않는다.
- 이 규칙은 데이터 형식을 바꾸지 않는다(필드·범위·필수 목록은 위 그대로). 소리 데이터 작업의 리뷰는 위 넷을 확인한다.
