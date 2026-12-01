# 참고 분석: Shattered Pixel Dungeon (SPD) v4.0.3

> 담당: Orchestrator. SpiritDepths 기획·설계의 참고 자료. SPD는 GPL-3.0이므로 **코드·그림·텍스트를 복사하지 않는다.**
> 아이디어와 메커니즘(저작권 대상 아님)만 참고하고, 구현은 우리가 C#으로 새로 작성한다.
> 포켓몬 등 타사 IP의 이름·캐릭터·디자인·속성 이름 그대로의 차용도 금지한다.

## 가져올 설계 (검증된 재미 장치)

| 장치 | SPD 방식 | 근거 |
|---|---|---|
| 시간표 턴 | 모든 행위자(플레이어·몬스터·버프)가 "다음 행동 시각"을 갖고, 가장 이른 것이 행동하며 `spend(t)`로 시간을 씀. 동시각이면 우선순위(플레이어 > 환경 > 몬스터 > 버프). 속도 차는 소비 시간으로 표현 | `actors/Actor.java:276-282` |
| 버프 = 행위자 | 버프가 매 턴 스스로 깨어나 효과·만료 처리. 적용 규칙 3종: append(항상 추가) / affect(기존 갱신) / prolong(긴 쪽으로) | `actors/buffs/Buff.java` |
| 몬스터 AI | 작은 상태 머신: Sleeping → Wandering → Investigating → Hunting → Fleeing. 종마다 상태 하나만 바꿔 개성 | `actors/mobs/Mob.java:1216` |
| 시야·길찾기 | 재귀 섀도캐스팅(원형 보정), 1차원 셀 인덱스 + 8방향 BFS 거리 지도, 투사체 경로(Ballistica) | `mechanics/ShadowCaster.java`, `utils/PathFinder.java` |
| 덱 방식 확률 | 종류별 가중치를 뽑을 때마다 1 감소, 비면 재충전. 아이템 종류·몬스터 출현·방 종류에 적용 → 쏠림/가뭄 방지 | `items/Generator.java:221-249, 684-702` |
| 성장 자원 보장 | 5층 묶음마다 힘 물약 2, 강화 스크롤 3 보장. 확률 = 남은 개수 / 남은 층수 | `Dungeon.java:529-551` |
| 층별 시드 | 런 시드에서 층마다 시드 파생, 장식 등 부수 요소는 별도 난수 흐름 → 같은 시드 = 같은 던전 | `Dungeon.java:418-430` |
| 3단계 던전 생성 | 방 목록(입구·출구·일반·특수·비밀) → 빌더가 고리/8자 그래프로 배치 → 페인터가 타일·물·풀·함정 칠함 | `levels/RegularLevel.java:106-123` |
| 지역 개성 | 지역별 방 가중치표 + 지역 페인터. 보스 층만 수작업 맵 + 페이즈 상태 머신 | `levels/rooms/standard/StandardRoom.java:166` |
| 미확인 아이템 | 물약 색·스크롤 룬을 판마다 섞음, 사용/감정으로 식별 | `items/ItemStatusHandler.java` |
| UX | 무엇이든 눌러 정보 보기, 필요한 순간 뜨는 가이드, 자동 조준, 적 발견 시 이동 자동 중단, 키 재설정 | `scenes/GameScene.java:1726`, `actors/buffs/Hunger.java:109` |
| 연출 동기화 | 데미지가 타격 프레임에 맞춰 표시되어 손맛 | `sprites/CharSprite.java:842` |

## 따라 하지 않을 것 (우리 방식)

| SPD 약점 | 우리 방식 |
|---|---|
| 규칙 코드에 스프라이트 호출 ~565곳, 판정 시점이 화면 표시 여부에 따라 달라짐 | Core가 **즉시 판정**하고 이벤트(Moved, Attacked{hit,dmg}, BuffAdded…)만 발행. Unity는 이벤트를 재생만 함 |
| 로직 전용 스레드 + wait/notify | Core는 동기식: "플레이어 입력이 필요할 때까지 진행" |
| 전역 static(`Dungeon.hero`) | `GameState`/`World` 객체를 전달 → 테스트에서 격리된 월드 생성 |
| 특성 효과가 586곳 `if (hasTalent)` | 수정자 인터페이스(`IStatModifier` 등)·훅 등록 방식 |
| 밸런스 수치 하드코딩, 순서로 맞물린 확률표 | 수치는 JSON(ID 키), 행동은 C# 클래스(ID로 등록) + 데이터 검증 테스트 |
| 옛 세이브 거부, 테스트 0개 | 세이브 버전 + 마이그레이션, Core 단위 테스트·대량 시뮬레이션 테스트 |
