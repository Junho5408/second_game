# Review: SPIRITDEPTHS-004 — P02 규칙 데이터 JSON (CONTENT §1~§13 전사)

- 결과: **APPROVED_WITH_WARNINGS**
- 리뷰어: code-reviewer · 기준 커밋 `026395a` → `aac6022` (브랜치 worktree-agent-a00f9165ae9d00765)
- 검증 항목: core-tests, review (qa·unity 없음 → 통과 시 COMPLETED)

## 실행한 검사

| 명령 | 결과 |
|---|---|
| `python3 studio/scripts/check_scope.py SpiritDepths SPIRITDEPTHS-004` | OK |
| `bash studio/scripts/verify_core.sh SpiritDepths` | PASS (725/725) |
| `python3 studio/scripts/check_meta.py Games/SpiritDepths/Unity` | OK |
| `LANG=sv_SE.UTF-8 LC_ALL=sv_SE.UTF-8 dotnet test Core.Tests --no-build --filter FullyQualifiedName~ContentData` | 1 실패 / 221 통과 (W-01 재현) |
| 스크립트 대조: 보스 지도 2장 ↔ CONTENT §10 코드 블록 | 21행 모두 일치 |
| 스크립트 대조: 기술·종·아이템·함정·상태·방 이름, 가이드 12문구 ↔ CONTENT 표 | 차이 0 |
| 15개 파일 바이트 검사 | BOM 없음, CR 없음, 끝 줄바꿈 있음 |

## 값 대조 (CONTENT_SPECS·GAME_RULES 기준, 전부 손·스크립트로 확인)

- §1 속성 6행(색·면역), 고리, 배율 150/100/67 — 일치.
- §2 종 16행 모든 열(기본·성장·단계·진화·이동·도망 임계·영입), 스타터 순서, §2.1 배울 기술(같은 레벨 순서 foxfire 1·1 포함), 보스 페이즈(벼락종게 2페이즈 fire·120, ATK 22×1.2 → 26) — 일치.
- §3 기술 31행 모든 열(모양·사거리·위력·명중 null·재사용·보스 전용·효과·확률), burrow_call `cap 4`(§10.1 "소환물 < 4"·R-026) — 일치.
- §4/R-009 상태 11행: timing(dazed·asleep만 actions), bossImmune(dazed·asleep·scared), bossHalfDuration(icebound·slowed), wildOnly(scared), params(burn 5/2, soaked −4, dazed 5, slowed 200, empowered 130, guarded 150, hasted 50, regrowth 5) — 일치. 요소 색과 같은 이름의 아이콘 색 5개도 §1 hex와 같음.
- §5 아이템 20(params DS-5 표 그대로, `revival_lamp.hpPct` 50, balance에 램프 키 없음 — AD-29), 함정 4(15%·4턴), §6 이름 풀 8·8 — 일치.
- §7 층 10행(방·야생·Lv·함정·아이템·특수 방·비밀 방 %, sleepPct 70/60 = R-017), §7.1 출현 덱 8층(합 10·11·12·12·13·14·14·14, 표 열 순서, 0 열 생략), 모든 층에서 덱 합 > 초기 야생 + 4 — 일치.
- §7.2·§5.4 지역 덱(방 12·13, 함정 8·9), §8 방 9종·특수 방 덱 3/3/2, 배치 상수(R-020: 40×30, 4~8, 4~6, 20, 8, 2) — 일치.
- §9 분류 덱 합 15, 종류 덱 5개, 보장 묶음 2(2·3·2), 등잔 층 {2,3,4,6,7,8}, 시작 가방, 드롭 10%, 런 총계 5·6·6·9 — 일치.
- §10 보스: 지도 2장 완전 일치, 좌표 표의 모든 칸(도착·보스·계단·기둥·물 16칸·동료 도착 칸·burrow_call 첫 두 칸), phase2 50%, 보상 순서, killExp 40, 승리 플래그 — 일치.
- §11 need 5×(L+1), 누적 Lv7 135·Lv13 450·Lv20 1045, 감쇠 100/50/0 — 일치.
- DS-14 balance 38키 전부 GAME_RULES 값과 일치(키 집합은 시험이 개수로 고정).
- IP: 모든 화면 이름이 CONTENT의 한국어 원문 그대로(시험 `P02_DisplayNamesAreKoreanOriginals`가 라틴 문자 금지까지 확인).
- 아이템 설명: DS-5가 "§5 효과를 짧게" 쓰라고 정한 대로 실제 효과를 적었다. 미확인 이름 치환·정보 누출 방지는 Runtime 몫(DS-5, R-023)이라 데이터 결함 아님(아래 참고 I-01).

## 시험 평가

- 시험은 `TestContent`로 **실제 디스크 파일**을 읽고, 위 모든 표 값을 행 단위 리터럴로 단언한다 → 숫자·이름·순서 오타는 시험이 잡는다. 정해지지 않은(content-designer가 고르는) 값만 형식 검사(설명 비어 있지 않음, 아이콘·이슬 색 `#RRGGBB`·서로 다름).
- 사용 API는 CODING_CONVENTION §2 허용 목록 안(`TestCase`/`TestCaseSource`, `Assert.*`, `CollectionAssert.*`, `StringAssert.StartsWith`). `(int? maxDiff, int pct)` 튜플은 IC `ProgressionDef.Decay` 그대로이고 C# 9 문법. 네임스페이스 `SpiritDepths.Tests.ContentData`, 클래스 이름 규칙 충족.
- 새 공개 표면 없음(헬퍼 `ContentDataFormat`은 internal 시험 코드, `ContentLoader.LoadUnchecked`·`TestContent.ReadContent`·`ContentFiles.All`은 기존 API).

## 발견 사항

### W-01 (중간) 시험 헬퍼의 정수 서식이 현재 문화권에 의존 — CODING_CONVENTION §1.7 위반
- 위치: `Games/SpiritDepths/Unity/Assets/Game/Tests/EditMode/Core/ContentData/ContentDataFormat.cs` 15, 22, 36, 59–63, 74행 (단언: `ElementStatusDataTests.cs` `Content4_StatusRow("soaked", …, "agiDelta=-4")`).
- 문제: `kv.Key + "=" + kv.Value`, `e.Level + " "`, `w.Id + " " + w.Weight` 등 문자열 연결은 `Int32.ToString()`(CurrentCulture)을 부른다. sv-SE·fi-FI·nb-NO에서는 음수 부호가 U+2212라 `agiDelta=−4`가 되어 시험이 실패한다. 같은 파일의 `Ints()`(43행)만 InvariantCulture를 써서 일관성도 없다.
- 증거: `LANG=sv_SE.UTF-8 LC_ALL=sv_SE.UTF-8 dotnet test … --filter FullyQualifiedName~ContentData` → `Expected: "agiDelta=-4" But was: "agiDelta=−4"` (1 실패/221 통과). 기본 문화권에서는 222/222 통과.
- 영향: 데이터가 맞는데 그런 로캘의 개발 PC(dotnet·Unity EditMode)에서 시험이 실패한다. CI(ubuntu, 기본 문화권)는 영향 없음. 저장소는 이미 문화권 전환 시험(GameTimeTests, JsonValueTests)으로 문화권 독립을 요구하고 있다.
- 수정: `ContentDataFormat`의 모든 정수를 `v.ToString(CultureInfo.InvariantCulture)`로 서식(Learnset·Deck·Counts·Effects·Params). 선택: CurrentCulture를 sv-SE로 바꿨다가 복원하는 시험 하나로 `Params`가 `agiDelta=-4`를 주는지 확인.

### W-02 (낮음) DS-0 파일 규칙 시험이 DS-0에 없는 조건을 단언 (pre-review contract-01 + correctness-2 병합)
- 위치: `ContentDataLoadTests.cs` 129–130행 (`DS0_FileIsUtf8WithoutBomAndVersionIsFirstKey`).
- 문제: (a) `Assert.IsFalse(text.Contains("\r"))` — DS-0은 UTF-8(BOM 없음)·RFC 8259·첫 키 `"version": 1`만 요구하고 줄 끝은 정하지 않는다. `.gitattributes`는 `* text=auto`에 `*.json` eol 규칙이 없어, `core.autocrlf=true`인 Windows 체크아웃에서는 15개 사례가 모두 실패한다(데이터·로더는 정상). (b) `StringAssert.StartsWith("\"version\": 1,")`는 콜론 뒤 공백 하나까지 고정한다 — 구조가 같은 `{"version":1,…}`도 실패.
- 영향: 체크아웃 환경에 따라 결과가 달라진다. CI의 시험 작업은 ubuntu라 지금은 영향 없음.
- 수정: CR 단언을 빼거나, Orchestrator가 `.gitattributes`에 `*.json text eol=lf`를 넣은 뒤에만 유지(이 파일은 이 작업 범위 밖). 첫 키는 정규식 `^\{\s*"version"\s*:\s*1\s*,`처럼 구조로 확인.

### W-03 (낮음) BOM 검사 문자 리터럴이 보이지 않는 원시 U+FEFF
- 위치: `ContentDataLoadTests.cs` 125행 `Assert.AreNotEqual('<U+FEFF>', text[0], …)` (`od -c`: `' 357 273 277 '`).
- 문제: 화면에는 `''`처럼 보이고, BOM·제로폭 문자를 지우는 편집기·포매터가 지나가면 빈 문자 리터럴(CS1011)이 되어 EditMode 시험 어셈블리 전체가 컴파일되지 않는다. 또 빈 파일이면 `text[0]`이 IndexOutOfRangeException을 낸다(실패는 하지만 메시지가 불명확).
- 영향: 현재 동작은 정확함(`ReadIfExists`가 BOM을 남기므로 BOM 파일은 실패함). 유지보수 위험만.
- 수정: 이스케이프 `'﻿'`로 쓰고, 그 앞에 `Assert.IsNotEmpty(text, file)`.

## 계약 갱신 필요

- 없음 (새 공개 타입·멤버 없음).

## 참고 (이 작업 범위 밖, Orchestrator 판단용)

- I-01: F-020은 아이템 정보에 "설명"을 보이고 IC `ItemInfo`에 `Description`이 있으나, **미확인 아이템일 때 Description에 무엇을 넣는지**는 정해져 있지 않다. `items.json`의 설명은 DS-5대로 실제 효과를 적으므로, 그대로 보이면 R-023·CONTENT §14의 정보 누출 금지를 어긴다. InfoQuery/정보 패널 작업 전에 architect가 IC(예: 미확인이면 분류 공통 문구 또는 빈 문자열)를 정해야 한다.
- I-02: AC의 "자주 쓰는 값 9개"는 FEATURE_SPECS 공통 표기에 6개(스타터 3 + 야생 3)만 있다. 시험은 6개 모두 + R-005 예(흙강아지 Lv5)를 다루므로 결함 아님 — 문구 수만 다르다.
- I-03: FEATURE_SPECS 554행 되살림 등잔 설명 예("가방에 있으면 쓰러질 때 저절로 켜져요")와 데이터 문구("…저절로 켜져 HP 50%로 되살려요")가 다르다. 그 문구를 단언하는 AC는 없어 문제 없음.

## 판정

데이터 값은 CONTENT_SPECS·GAME_RULES와 모두 일치하고(높은 심각도 없음), 시험은 실제 파일의 모든 표 값을 고정한다. 발견 사항은 시험 견고성(문화권·체크아웃 환경)과 가독성 문제로 CI 결과에 영향이 없어 **APPROVED_WITH_WARNINGS**. W-01~W-03은 작은 후속 수정 작업(같은 범위 `GT/ContentData/`)으로 처리를 권한다.
