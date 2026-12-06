# Review — SPIRITDEPTHS-033 (AI 걸음 성능 예산 회복 + 정리)

- 결과: **APPROVED_WITH_WARNINGS**
- 브랜치: worktree-agent-a23dda5d2f4d03f81, base c59a1cd, HEAD bdc05ca
- 검증 항목: core-tests, review → 다음 상태 COMPLETED

## 실행한 검증
| 명령 | 결과 |
|---|---|
| `check_scope.py SpiritDepths SPIRITDEPTHS-033` | OK |
| `verify_core.sh SpiritDepths` | PASS 2245/2245 |
| `dotnet test --filter TestCategory=Sim` (HEAD) | 26/26 통과 |
| `check_meta.py Games/SpiritDepths/Unity` | OK |
| 골든 출처: c59a1cd 사본(git archive) + AiStepEquivalenceTests 추가 → Quick+Fixture 2/2, Sim(20시드×2000걸음×2구성) 1/1 통과 | 골든은 변경 전 코드에서 나온 값이 맞음 |
| 변이 시험(HEAD 사본): ① 스냅숏 BFS가 표시 무시 → 4 실패 ② EnsureTerrain이 Version 무시 → 4 실패 ③ 불통 칸 대체 경로 `return null` → **전부 통과(미검출, W-2)** | 가드는 ①②를 잡고 ③을 못 잡음 |
| AiPerfSimTests Debug, 모두 깬 구성(시드1/2/3) — 단독 3회(load 4.0~4.3) | 0.170/0.211/0.161 · 0.133/0.157/0.145 · 0.180/0.183/0.154 → 최대 0.180/0.211/0.161 |
| 같은 부하에서 짝 측정 2회(load ~3): base c59a1cd vs HEAD | base 0.250/0.496/0.228, 0.183/0.372/0.217 → HEAD 0.191/0.166/0.143, 0.132/0.159/0.145 |

성능: 짝 측정에서 HEAD는 시드 2 기준 약 2.3~3배 빨라졌고 모든 시드가 ≤ 0.2 ms/걸음. 부하 4.3에서 한 번 0.211이 나온 것은 다른 에이전트가 함께 돌던 4 vCPU 측정 잡음으로 본다(같은 시각 base는 0.37~0.50). 개발자 수치(0.138/0.167/0.156, load ~3)와 부합. AC1은 충족으로 판단, 여유가 얇은 점은 W-4.

## 설계 판단 (요청된 질문)
**① ApproachWild + ComputeForStep 신원 검사**
- 정합성: ForWild(p) = 격자 밖 ∨ ¬Passable ∨ (CreatureAt(p) ≠ null ∧ ≠ mover). CreatureAt(색인이든 선형이든)은 `w.Creatures` 목록에서 파생되므로, mover 칸이 아닌 칸에서 "다른 생물이 있음"과 "mover 아닌 목록 생물의 칸에 표시"는 같다. mover 칸은 BFS에서 moverIndex로 항상 통과, StepPlanner는 이웃만 묻는다. 같은 칸에 mover와 다른 생물이 겹친 경우도 goalBlocked(onGoal ≠ c)와 policy(goal)가 같은 답을 낸다. Floor 없음 → 같은 예외.
- 신원 검사(`ReferenceEquals(blocked, _snapshotBlocked) && grid == _snapshotGrid`): 빠른 길은 **그 대리자를 호출했을 때와 정확히 같은 답**을 낸다(같은 표시 배열·세대, 지형은 EnsureTerrain으로 현재 Version에 맞춤 = 대리자가 읽는 실시간 지형). 따라서 스냅숏이 낡았든(다음 Begin 전 생물 이동) 아니든 빠른 길/느린 길의 결과는 동일하다 — 낡음은 대리자 자체의 성질이고 빠른 길이 새로 만드는 위험이 아니다. 다른 격자로 넘기면 느린 길로 가서 대리자 의미 그대로 동작(시험 `SnapshotFunctionOnAnotherBufferOrGrid_UsesThePlainPath_SameAnswers`).
- 호출 중 생물 이동: StepPlanner.Next 안에는 콜백·이벤트가 없어 표시와 결정 사이에 아무것도 움직이지 않는다. 대리자는 internal이고 유일한 사용처가 표시 직후 바로 쓴다.
- 결합도: 스텝 정책 스냅숏 지식이 DistanceField 안에 들어간 것은 같은 클래스 내부의 최적화로 수용 가능. 다만 IC-06이 내부 멤버를 하나하나 열거하는 계약이므로 문서 동기화 필요(W-1).
**② WalkCandidateCount/At**
- 8-이웃, 모서리 규칙 없는 Walk BFS의 도달 집합 = Passable 8-연결 성분. 성분별 바닥류 칸을 index 순(= (y,x))으로 담고, from이 바닥류면 이진 탐색으로 건너뜀 → 같은 count, 같은 Below(count), 같은 k번째. 격자 밖 → 0(이전에도 0 → null, 굴림 없음). 불통 칸 출발 → −1 → 이전 BFS+훑기 그대로.
- 무효화: TileGrid의 `_tiles`는 private, 쓰는 곳은 생성자와 SetTile(Version++)뿐. Clone은 새 객체라 참조 비교에서 무효화. P09 브랜치(agent-a76dae4b…) TileGrid.cs는 동일하고, 비밀문 공개 `TrapRules.cs:59`, 지도 부적 `CharmEffects.cs:135`, 샘 마름 `ShrineListener.cs:28`, 풀 밟기 `MovementRules.cs:231` 모두 SetTile 경유. 새 층·WorldJson 복원은 새 TileGrid 객체(+크기 다르면 PathBuffer 재생성). 문은 Passable이고 생물은 지형 캐시에 들어가지 않음(생물은 표시로만) — 캐시는 지형 전용 확인. Version 랩(2^32 SetTile 후 정확히 같은 값)은 문서에 명시된 비고려 사항으로 수용.
- 할당: 배열·대리자는 버퍼당 최초 1회, 걸음당 할당 없음(dotnet 할당 시험 존재). 정적 가변 배열 없음(골든은 프로퍼티). 버퍼가 마지막 TileGrid 참조(_terrainGrid/_snapshotGrid)를 다음 사용까지 붙잡지만 층 하나 분량이라 무시 가능.

## 정리 (a)~(d)
(a) README가 IMGUI 구성과 실제 파일(Systems/UiRoot·KoreanFont·InputReader, Kit/Screens/Hud)과 일치. (b) `InventoryTests.F006_AC03_IceboundBlocksMoveButNotUseMoveOrUseItem` 실재. (c) 거부 조건(현재 세대 미만) 코드와 일치. (d) ModalNewRun 상수를 시작 몬스터 화면 절로 이동, cref(StarterScreen, UiLayout)는 같은 네임스페이스라 해석됨. 상수 값 불변.

## 사전 리뷰 발견 재확인
| id | 판단 |
|---|---|
| contract-01 | 동의(low) → W-1. 단 '현재 상태의 순수 함수' 전제가 깨졌다는 부분은 과장 — 위 ① 분석대로 빠른 길은 대리자 호출과 같은 답. |
| contract-02 | 동의(low) → W-1에 합침. |
| tests-unity-1 | 동의(low), 직접 재현(변이 ③) → W-2. |
| tests-unity-2 | 동의(low, 관례 위반; Qa 퍼즈 시험 선례 있음) → W-3. |

## 경고 (모두 low — 차단 아님)
**W-1 계약·문서 동기화 누락** — `Docs/tech/INTERFACE_CONTRACTS.md` IC-06(:635 Version, :668-672 DistanceField 내부 목록), `ARCHITECTURE.md:299`(§11 '지금 이 목표를 넘는다'), AD-44(:390 ①② 미완으로 기술), §14 성능 후속 메모, `CODING_CONVENTION.md:38`(정리 (c)로 해소된 '알려진 위반'). 모두 이 작업 file_scope 밖이라 개발자가 고칠 수 없음. 영향: 다음 작업이 Version 불변식·스냅숏 수명을 모른 채 TileGrid에 SetTile 우회 변경자를 넣으면 배회 후보·야생 BFS 지형이 낡아 지문이 갈라짐. 조치: architect 계약 동기화 작업(아래 "계약 갱신 필요").

**W-2 불통 칸 대체 경로 무시험** — `Core/Ai/WildBrain.cs:243-248`. `return PickWanderGoalByScan(...)`을 `return null`로 바꿔도 2245 + Sim 전부 통과. 영향: 이전 코드 그대로 옮긴 경로이고 실제 게임에서 야생이 벽/숨은 비밀문 위에 설 일은 거의 없으나(손상 저장 정도), 회귀를 잡지 못함. 조치: 후속 시험 — 배회 야생을 Build 후 `SetTile`로 Wall/SecretDoor 위에 두고 진척 굴림 고정, 목표가 BFS+훑기의 k번째와 같음을 단언.

**W-3 [Sim] 시험 파일 관례** — `Tests/EditMode/Core/Ai/AiStepEquivalenceTests.cs:57,117-126`. CODING_CONVENTION §2(AD-22): [Sim]은 파일 전체가 `#if !UNITY_5_3_OR_NEWER`인 `*SimTests.cs`에. 컴파일·동작 영향 없음. 조치: Sim 시험과 SimAwake/SimMixed를 `AiStepEquivalenceSimTests.cs`(+ .meta)로 분리, Play/Check를 internal static으로.

**W-4 성능 여유 얇음** — 짝 측정 HEAD 최대 0.191(시드 1), 부하 4.3 단독 측정 한 번 0.211(시드 2). 예산은 충족으로 판단하나 CI 4 vCPU에서 여유가 5~10%. 개방 방 78×38은 0.27~0.36 ms(기준 아님). 조치: 없음(기록). 더 줄여야 하면 AD-44 ③(헛돎 빈도, 규칙 변경 = game-designer) 몫.

## 계약 갱신 필요 (Orchestrator → architect)
- IC-06 `TileGrid.Version`: "모든 지형 변경은 SetTile을 거치고 Version을 올린다. 시야 캐시와 DistanceField 지형 스냅숏(배회 후보, 야생 걸음 BFS)이 이에 의존 — 새 변경자는 반드시 Version을 올린다."
- IC-06 `DistanceField` internal 추가: `BeginBlockedSnapshot(TileGrid)`(반환 대리자는 버퍼당 하나, 다음 호출까지 유효, 그 사이 아무것도 움직이면 안 됨), `MarkBlocked(Pos)`(Begin 전 → InvalidOperationException, 격자 밖 무시), `WalkCandidateCount(TileGrid, Pos)`(격자 밖 0, 불통 칸 −1), `WalkCandidateAt(TileGrid, Pos, int)`(범위 밖 k → ArgumentOutOfRangeException); 시험 훅 `TerrainSnapshotCurrentForTests`, `BlockedSnapshotGenerationForTests`(1 미만 거부, 표시 지움); `ComputeForStep`이 자기 스냅숏 대리자+같은 격자를 받으면 대리자를 부르지 않고 같은 답을 배열에서 읽는다는 예외.
- `AiActions.ApproachWild`(internal) — IC-07 성격상 구현 재량이나 AD-44 ① 완료로 기록.
- ARCHITECTURE §11 측정표·문구, AD-44 ①② 완료 및 측정값, §14 033 행, CODING_CONVENTION §1.4 '알려진 위반' 문장 삭제.
