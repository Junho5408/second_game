오디오 리소스. 담당: content-designer.

- `Resources/Audio/<id>_<n>.ogg`(일회성)·`<id>.ogg`(반복: `amb_room`, `amb_fire`) — CONTENT_SPECS §6.9의 17개 효과음(v3 `hit` 2·`lamp_out` 1 포함, ORIGAMI-053), 31개 파일, 모노 44.1 kHz Ogg Vorbis (ARCHITECTURE §14.10). 런타임 키 `Audio/<파일 이름>`.
- `CREDITS.md` — 파일마다 출처·작성자·CC0 라이선스·바꾼 점·바이트. 합계 ≤ 3 MB.
- `Tools~/` — 내려받기·가공 스크립트(`fetch_audio.py`, `build_audio.py`)와 README. Unity가 무시하는 폴더.
- 검사: `Tests/PlayMode/AudioSet/AudioSetTests.cs`.
