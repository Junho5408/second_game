# Review — SPIRITDEPTHS-015 (P13 픽셀아트·소리 데이터)

- Reviewer: code-reviewer
- Base commit: dfd0485 → HEAD db5d65a (구현 커밋 e881772)
- **RESULT: CHANGES_REQUESTED**

## 실행한 검증

| 명령 | 결과 |
|---|---|
| `python3 studio/scripts/check_scope.py SpiritDepths SPIRITDEPTHS-015` | OK |
| `bash studio/scripts/verify_core.sh SpiritDepths` | PASS — 1359 passed, 0 failed |
| `python3 studio/scripts/check_meta.py Games/SpiritDepths/Unity` | OK |
| 10x 렌더(직접 작성한 스크립트, scratchpad `rv/c1.png`·`c2.png`·`c3.png`·`ui.png`·`it.png`) + 작업자 미리보기 `p13_preview.png` 육안 확인 | 아래 소견 |
| 사전 리뷰 오디오 probe(Core.Build 링크, 실제 sfx/music.json) 재실행 | `sfx_hit_strong peak=1.000 clipped=29`, 나머지 모든 소리·곡 clipped=0 |

## 계약 대조 (DS-30~32 / MediaValidator / SpriteBank / SoundBoard)

- 파일 이름: `SpriteBank.ArtFiles` = creatures/tiles/items/ui, `SoundBoard` = `Audio/sfx`·`Audio/music` — 일치.
- DS-31 목록: `MediaValidator.Validate` 오류 0(시험 `DS31_MediaValidatorReportsNoErrors`), 목록 밖 스프라이트 0(`DS31_NoSpriteOutsideTheRequiredList`). 종 16 + `creature_bellcrab_p2`, 지형 13×2 + 함정 4, 식별 아이템 7 + 템플릿 2 + 무늬 8, 속성 6 + 상태 11 + ui 6 — 모두 있음.
- 효과음 11·배경음 3: `SoundBoard`가 부르는 ID와 일치. 한 바퀴 길이 20.9 / 19.2 / 13.7 초(≤ 32), 소리 ≤ 1.35 초.
- 지형 26장 완전 불투명, 함정 4장은 투명 배경 오버레이 — `BoardView`(361-369행)가 알파 기준으로 바닥 위에 합성하므로 올바름.
- 이슬 템플릿 recolor `1`(45px)·`2`(11px)만, 다른 아이템은 이 키를 쓰지 않음. 부적 템플릿은 배정 색 없이 종이 + 무늬 — 정보 누출 없음(§14).
- 몸 주색 = 속성 색 시험 통과(보스 2페이즈 `fire` 포함). 외곽선 시험은 creatures 전체 프레임을 검사.
- 공개 API 추가 없음(시험 도우미는 `internal`). → "계약 갱신 필요" 없음.

## 소견

### [HIGH] R-01 (contract-01 확인) — 퐁당이가 드래곤 퀘스트 슬라임 실루엣
- 위치: `Games/SpiritDepths/Unity/Assets/Game/Art/Resources/Art/creatures.json:81-118` (`creature_puddlit`, 두 프레임)
- 문제: 위가 뾰족한 좌우 대칭 파란 물방울 + 넓고 평평한 밑면 + 왼쪽 위 사선 하이라이트(`c`) + 몸 아래쪽의 큰 두 눈·작은 웃는 입 + 팔다리 없음. 10x 렌더와 미리보기 모두 즉시 "슬라임"으로 읽힌다. GAME_DESIGN "IP 원칙(반드시 지킴)", CONTENT 머리말, DS-30 "다른 작품 생물과 닮지 않게", AC "IP 원칙·§2.2 생김새" 위반. §2.2가 요구하는 "짧은 지느러미 발"은 14행의 2px `B` 돌기뿐이라 지느러미로 읽히지 않는다. 색을 바꿔도 해결되지 않는다(실루엣이 정체성).
- 영향: 오리지널 IP 원칙 위반 — 프로젝트 최우선 금지 사항. 시험으로는 잡을 수 없다.
- 수정(모양 변경): (1) 대칭 직립 원뿔을 버린다 — 물방울을 옆으로 눕혀 뾰족한 끝이 뒤로 흐르는 꼬리(올챙이/물고기형)가 되게 하거나, 끝을 앞으로 말린 작은 물결 볏으로 꺾는다. (2) 몸 양옆 아래에 외곽선이 따로 있는 3-4px 진파랑(`B`) 지느러미 발을 확실히 내밀고(선택: 등지느러미 하나), 밑면을 평평한 돔이 아니게 한다. (3) 얼굴을 넓은 쪽의 위-가운데로 올리고, 넓은 웃는 입 대신 작은 `o` 입 또는 옆을 보는 물고기 눈 하나. (4) 왼쪽 위 사선 하이라이트 대신 둥근 물방울 거품 1-2 px. (5) 두 번째 프레임은 몸 찌그러뜨림 대신 지느러미 파닥임/꼬리 흔들림. 수정 후 `ArtDataTests`(외곽선·몸 주색 `b`) 재실행.

### [MEDIUM] R-02 (contract-04 확인) — 서리토가 토끼가 아니라 고양이로 읽힘, 입김 구름 없음
- 위치: `creatures.json:157-194` (`creature_frostbun`)
- 문제: 귀가 1-4행의 3-4px 뾰족한 삼각형이라 16×16에서 고양이 얼굴이 된다(같은 화면의 고드름토끼는 긴 귀로 토끼로 읽힘). §2.2 "숨 쉴 때 작은 입김 구름"이 두 프레임 모두 없고, 프레임 1은 1px 아래로 민 것뿐. 등의 서리(6행 `j`)는 있음.
- 영향: 스타터 종이 다른 동물로 읽힘 — §2.2·AC 이탈.
- 수정: 귀를 5-6 px로 길게, 끝을 둥글게(또는 한쪽 귀를 접어 내린 롭이어로 고드름토끼와도 구별). 등 위쪽에 `j` 서리 안장을 넓게. 프레임 1에 입 옆으로 외곽선 있는 2×2~3×2 `j`/`w` 입김 구름 추가.

### [MEDIUM] R-03 (contract-02 확인) — 번쩍깃새 머리 깃에 번개 꺾임 없음
- 위치: `creatures.json:499-536` (`creature_flickfinch`)
- 문제: 0-3행 머리 깃이 곧은 1-2px 가시 하나. 몸은 둥근 노란 병아리라 §2.2 "머리 깃이 번개 모양으로 꺾인 작은 참새"의 핵심 표지가 빠졌다. (사전 리뷰의 '부리 3px'·'번쩍 1px'은 틀림: 부리 2px, 프레임 1 흰 깃끝 2px.) 피카츄/피츄 등과 닮지 않음 — IP 문제는 없음.
- 수정: 깃을 3-4px Z자 번개(위→옆으로 꺾임→위)로, 노랑 + 옅은 `l` 심. 참새 비율(약간 가로로 긴 몸, 짧은 원뿔 부리, 홈 파인 꼬리, 진노랑 `Y` 날개판에 줄 1-2). 노랑 주색 유지(`CONTENT14_BodyColourIsTheElementColour`). 프레임 1에 날개를 들고 깃끝 2-3px 밝게.

### [LOW] R-04 (contract-03, 일부 수정해 유지) — 벼락종게가 게보다 문어/해파리로 읽힘
- 위치: `creatures.json:607-746`
- 문제: 23-31행의 다리 8개가 아래로 늘어진 가닥이라 종을 쓴 문어/큰 우레해파리처럼 보인다. p2는 단순 팔레트 교체가 아니다 — 17-19행에 `R` 2px 녹물 줄이 추가돼 있음(사전 리뷰 "녹물 없음"은 틀림). 다만 주황 위에서 거의 안 보인다.
- 수정: 다리를 옆으로 뻗고 무릎에서 꺾인 관절 다리 3쌍(뾰족한 끝)으로, 집게를 키워 벌어진 홈을 보이게. p2 녹물을 테두리에서 껍질 위로 흐르는 2-4px `o`/`y` 줄 3-5개로 키우고 프레임마다 흐르게.

### [LOW] R-05 (contract-06 확인) — 물방개 등딱지 무늬가 물결이 아니라 사선
- 위치: `creatures.json:423-460`
- 수정: 날개마다 가로 물결선 1-2줄(`c`/`w`), 프레임 1에서 위상을 1px 밀어 반짝임.

### [LOW] R-06 (correctness-1 확인) — `sfx_hit_strong`이 잘림(clipping)
- 위치: `Audio/Resources/Audio/sfx.json:12-16`, `Tests/EditMode/Core/MediaData/AudioDataTests.cs:54`
- 문제: 세 층이 동시에 시작, (0.6+0.6+0.3)×0.75 ≈ 1.125 → 29 샘플이 ±1로 잘림(probe). DS-32가 자르기를 정의하므로 계약 위반은 아니고 음질 문제. `Peak(pcm) <= 1.0` 단언은 `Synth`가 항상 [-1,1]로 자르므로 실패할 수 없다.
- 수정: `volume` 0.62(여전히 `sfx_hit` 0.6보다 큼 → `DS32_SoundSpotChecks` 유지) 또는 noise gain 0.4. 단언을 `Assert.Less(Peak(pcm), 0.99, r.Id + " must not clip")`로 바꾸고 곡에도 적용.

### [LOW] R-07 (tests-unity-1·2 확인) — 실패할 수 없는 단언
- 위치: `AudioDataTests.cs:50, 54, 62` 및 `:93, 95-100, 102, 104-105`
- 문제: 길이 ≤ 1.5, 20..8000 Hz, 박 합, 한 바퀴 ≤ 32초는 `AudioLibrary.Parse`가 이미 던지고, 이음매 무음(loop[0]·loop[last] = 0)은 `Synth` 엔벨로프가 모든 데이터에 대해 보장한다. 102행은 `Synth` 공식을 다시 계산(CODING_CONVENTION §2 "기대값은 리터럴로" 위반). 실제 파일 오타는 파서가 여전히 잡으므로 구멍은 아니고 약한 시험.
- 수정: 무의미한 단언을 지우거나 데이터가 좌우하는 것으로 교체(클리핑 없음 `< 0.99`, 효과음끼리 PCM이 서로 다름, 곡별 리터럴 샘플 수 — 예 `bgm_moss` 32×60/92×22050 = 460174, 계산은 주석).

### [LOW] R-08 (tests-unity-3 확인) — 팔레트 검사가 주장보다 약함
- 위치: `ArtDataTests.cs:304-309` (`DS30_PaletteSpotChecks`)
- 문제: 주석은 "모든 파일이 외곽선을 그린다"지만 팔레트에 `#1B1426`이 있는지만 본다. 외곽선 의무는 정령(creatures)만이고 그건 `DS30_CreaturesAreOutlinedAndAnimated`가 검사한다.
- 수정: items/ui 스프라이트마다 렌더 픽셀에 외곽선 색이 있는지 세거나, 주석·메시지를 실제 검사 내용으로 고친다.

### [INFO] IP 추가 확인 (변경 요구 없음)
- 화롯다람쥐: 주황 몸 + 뾰족 귀 + 큰 말린 꼬리라 16×16에서 여우(불 여우 계열 — 포켓몬 스타터/불 여우 원형)로도 읽힐 여지. 꼬리 끝 화로(`A`/`y`/`r`)와 볼 불씨(9행 `y`)가 있어 현재는 허용. 다음 수정 때 귀를 둥글고 작게, 앞발을 모은 앉은 자세로 다람쥐 표지를 강화하면 좋다.
- 불씨톨(도토리 얼굴): 도토리 몸은 §2.2가 정한 모양이고 색(주황 몸·갈색 깍정이)·비율이 특정 생물과 다름 — 허용.
- 고드름토끼·찌릿솜·우레해파리·서리갓(갓 모자)·도깨비불·흙강아지·돌무지견·둔덕어미: 특정 작품 생물과의 뚜렷한 유사성 없음.
- 아이콘: 속성 아이콘은 §14 지시대로 오리지널(물방울·불씨·육각 눈꽃·돌 둘·꺾인 번개·회색 점).

## 계약 갱신 필요
- 없음 (공개 API 추가 없음).

## 필수 수정 (CHANGES_REQUESTED 사유)
1. R-01 퐁당이 재설계(모양 변경) — IP 원칙.
2. R-02 서리토 토끼 귀 + 입김 구름.
3. R-03 번쩍깃새 번개 깃.
권장(같은 수정에서 처리 권장): R-06 볼륨 0.62 + 클리핑 단언, R-04·R-05 아트, R-07·R-08 시험 정리.
