오디오 리소스. 담당: content-designer.

- `Resources/Audio/sfx.json`: 효과음 레시피(DS-32/DS-34). PRESENTATION_SPECS §9.3 카탈로그 78개를 표 순서대로 담는다(SPIRITDEPTHS-061). 길이·피치 범위·음량은 표 값 그대로이고, "계산" 음량(`sfx_hurt_warn`, `sfx_hurt_critical`)은 1.0이다(신호의 음량 배수가 실제 음량). 옛 `sfx_move`·`sfx_item`은 `sfx_step`·`sfx_pickup`으로 바뀌어 없다.
- `Resources/Audio/music.json`: 곡 8개(P-66 계획 7곡 + `bgm_boss`)와 지역 곡 목록 `bgm_moss` = [`bgm_moss_a`, `bgm_moss_b`], `bgm_kiln` = [`bgm_kiln_a`, `bgm_kiln_b`]. 빛샘 모티프(E5 G5 A5 G5 · E5 D5 C5 D5)는 `bgm_title`에 온전히, `bgm_victory`·`sfx_boss_slain`에서 C5로 닫히고, `sfx_run_lost`에서 C 단조로 느리게 나온다. `bgm_boss_finale`는 `bgm_boss` 재료를 2반음 올린 것.
- 모든 소리는 실행 중 Core `Synth`로 합성하는 오리지널 레시피다(외부 음원·바이너리 파일 없음, 다른 게임의 소리를 옮기지 않음). 레시피는 결정적(잡음은 고정 시드)이다.
