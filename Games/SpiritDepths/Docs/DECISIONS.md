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
| 2026-12-01 | AD-11: UI = UI Toolkit 코드 구성 + OS 한글 글꼴, 입력 = 레거시 Input Manager | AGENTS §5, 패키지·설정 변경 없음 | architect (SPIRITDEPTHS-002) |
| 2026-12-01 | AD-12: 픽셀아트 = JSON 문자 격자, 소리 = JSON 레시피를 실행 중 합성. 해석·합성은 Core `Media`(엔진 없음, dotnet 시험) | CONTENT §14 | architect (SPIRITDEPTHS-002) |
| 2026-12-01 | AD-13: 무거운 [Sim]은 dotnet 전용(`#if !UNITY_5_3_OR_NEWER`), 시험 코드에서만 병렬 | Unity CI 시간 제한 | architect (SPIRITDEPTHS-002) |
| 2026-12-01 | AD-14: 시야 = 대칭 섀도캐스팅(반경 d² ≤ 72). "야생이 파티원을 본다" = 그 파티원의 시야에 야생 칸이 있음 | R-004 대칭, 성능 | architect (SPIRITDEPTHS-002) |
| 2026-12-01 | AD-15: 규칙 수치는 전부 정수(성장률 1/10, 백분율, 피해 분자 `long`) | R-005·R-007 내림 일치 | architect (SPIRITDEPTHS-002) |
| 2026-12-01 | AD-16: 배우기 대기는 큐로 쌓고 행동 끝·다음 행동자 전에 처리 | 행동 도중 멈춤 없이 R-013 결과 유지 | architect (SPIRITDEPTHS-002) |
| 2026-12-01 | AD-17: 시험 `Roll`은 진행 흐름 d100·V만 대신함(균등 선택은 PRNG) | 공통 표기 "d100 또는 V" | architect (SPIRITDEPTHS-002) |
| 2026-12-01 | AD-18: 같은 단계의 배율 여럿은 곱한 뒤 한 번 내림 | R-005 "각 단계 뒤 내림" | architect (SPIRITDEPTHS-002) |
| 2026-12-01 | AD-19: 시작 시각의 시각 사건은 처리된 것으로 봄 | F-016 AC-03(시각 0 회복 없음) | architect (SPIRITDEPTHS-002) |
