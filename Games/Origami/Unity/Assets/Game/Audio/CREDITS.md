# Origami: audio credits (master list)

Every sound file shipped with Origami, one row per file. **All sources are CC0 1.0** (public-domain dedication;
attribution not required, given anyway). Rules: ARCHITECTURE §14.8 / §14.10, sound list: CONTENT_SPECS §6.9.
Original downloads are **not** committed: only the files listed here. Owner: content-designer.
Rebuild: `Audio/Tools~/README.md` (`fetch_audio.py` + `build_audio.py`, deterministic: a second build is byte-identical).

## Sources

All pages were opened on 2026-11-29 and show the field "License(s): CC0" (the saved page HTML is kept in scratch
as evidence, not committed). The author is the page's "Author" field.

| Id | Title (OpenGameArt) | Author | Source page | License (how verified) | Download (fetched 2026-11-29) |
|---|---|---|---|---|---|
| KR | "50 RPG sound effects" | Kenney (www.kenney.nl) | https://opengameart.org/content/50-rpg-sound-effects | CC0 1.0: page "License(s): CC0" + `license.txt` in the zip ("License (CC0)") | `https://opengameart.org/sites/default/files/RPGsounds_Kenney.zip` (690,952 B) |
| RD | "80 CC0 RPG SFX" | rubberduck | https://opengameart.org/content/80-cc0-rpg-sfx | CC0 1.0: page "License(s): CC0" | `https://opengameart.org/sites/default/files/80-CC0-RPG-SFX_0.zip` (1,845,114 B) |
| RS | "100 CC0 SFX" | rubberduck | https://opengameart.org/content/100-cc0-sfx | CC0 1.0: page "License(s): CC0" | `https://opengameart.org/sites/default/files/100-CC0-SFX_0.zip` (2,921,904 B) |
| LP | "Various Paper Sound Effects" | Luckius | https://opengameart.org/content/various-paper-sound-effects | CC0 1.0: page "License(s): CC0" | `https://opengameart.org/sites/default/files/sounds_6.zip` (974,191 B; the `WAV/` files) |
| SB | "10 Book Page Flips" | StarNinjas | https://opengameart.org/content/10-book-page-flips | CC0 1.0: page "License(s): CC0" | `https://opengameart.org/sites/default/files/book_flips_-_starninjas.zip` (136,291 B) |
| OM | "202 More Sound Effects" | OwlishMedia | https://opengameart.org/content/202-more-sound-effects | CC0 1.0: page "License(s): CC0" | `https://opengameart.org/sites/default/files/MoreSounds.zip` (14,937,403 B) |
| SM | "Opening and Closing a Map Sounds" | Spring Spring | https://opengameart.org/content/opening-and-closing-a-map-sounds | CC0 1.0: page "License(s): CC0" | `https://opengameart.org/sites/default/files/snd_use_map.wav` (584,198 B), `…/snd_close_map.wav` (623,978 B) |
| PB | "Bell dings/chimes" | PWL | https://opengameart.org/content/bell-dingschimes | CC0 1.0: page "License(s): CC0" | `https://opengameart.org/sites/default/files/bell_ding2.wav` (254,020 B) |
| PF | "Fireplace Sound loop" | PagDev | https://opengameart.org/content/fireplace-sound-loop | CC0 1.0: page "License(s): CC0" | `https://opengameart.org/sites/default/files/fire.wav` (10,324,410 B) |
| LA | "The Shop" | LEGIT Audio | https://opengameart.org/content/the-shop | CC0 1.0: page "License(s): CC0" (the page notes CC0 applies to the free files given via OpenGameArt, which is where these came from) | `https://opengameart.org/sites/default/files/legit_audio_-_the_shop_free_sfx_wav.zip` (19,385,775 B) |
| BW | "Mild Wind background noise" | Bashar3A | https://opengameart.org/content/mild-wind-background-noise | CC0 1.0: page "License(s): CC0" | `https://opengameart.org/sites/default/files/wind%20background%20noise%202.wav` (15,708,766 B) |

## Files

All files: `Audio/Resources/Audio/<key>.ogg`, Ogg Vorbis, **mono, 44,100 Hz**. Common changes for one-shots (`build_audio.py`):
mono mix-down, resample to 44.1 kHz, high-pass 60 Hz, trim silence (−45 dB), 5 ms fade-in / ≤ 40 ms fade-out,
loudness to −20 dBFS active-frame RMS (plus the offset shown) with the peak capped at −1 dBFS, Vorbis q4.
Loops: equal-power cross-fade of the last C seconds into the start (seamless), peak cap −3 dBFS, Vorbis q3.

| File (under `Audio/Resources/Audio/`) | Src | Original file | Seconds | Bytes | Changes | Added |
|---|---|---|---|---|---|---|
| `amb_room.ogg` | LA + BW + KR | `TheShopCollection_convenience_store_drinks_fridge_drone_2.wav` (0–13.5 s); `wind background noise 2.wav` (10.0–23.5 s); `OGG/creak3.ogg` | 12.000 | 58,352 | loop 12 s, cross-fade 1.5 s. Drone: high-pass 40 Hz, low-pass 300 Hz ×2 (soft low hum), −27 dBFS; wind: band 80–700 Hz, gusts levelled (1.5 s moving RMS, gain 0.25–4), −27 dBFS; creak: pitch ×0.75, low-pass 3 kHz, −36 dBFS at 4.0 s; mix to −24 dBFS RMS | 2026-11-29 (ORIGAMI-030) |
| `amb_fire.ogg` | PF | `fire.wav` (0–26 s) | 24.000 | 232,051 | high-pass 50 Hz, loop 24 s, cross-fade 2 s, −22 dBFS RMS before the peak cap | 2026-11-29 (ORIGAMI-030) |
| `step_1.ogg` | KR | `OGG/footstep00.ogg` | 0.239 | 5,854 | common, −2 dB | 2026-11-29 (ORIGAMI-030) |
| `step_2.ogg` | KR | `OGG/footstep01.ogg` | 0.250 | 5,838 | common, −2 dB | 2026-11-29 (ORIGAMI-030) |
| `step_3.ogg` | KR | `OGG/footstep02.ogg` | 0.242 | 5,915 | common, −2 dB | 2026-11-29 (ORIGAMI-030) |
| `step_4.ogg` | KR | `OGG/footstep03.ogg` | 0.269 | 6,420 | common, −2 dB | 2026-11-29 (ORIGAMI-030) |
| `chair_1.ogg` | KR | `OGG/creak1.ogg` | 0.611 | 9,102 | common | 2026-11-29 (ORIGAMI-030) |
| `chair_2.ogg` | KR | `OGG/creak2.ogg` | 0.760 | 10,237 | common | 2026-11-29 (ORIGAMI-030) |
| `paper_take_1.ogg` | LP | `WAV/Paper Sound - 1.wav` | 0.488 | 8,649 | common | 2026-11-29 (ORIGAMI-030) |
| `paper_fold_1.ogg` | RS | `paper_01.ogg` | 0.421 | 8,610 | common | 2026-11-29 (ORIGAMI-030) |
| `paper_fold_2.ogg` | RS | `paper_04.ogg` | 0.589 | 9,532 | common | 2026-11-29 (ORIGAMI-030) |
| `paper_fold_3.ogg` | LP | `WAV/Paper Sound - 3.wav` | 0.697 | 10,717 | common | 2026-11-29 (ORIGAMI-030) |
| `paper_crease_1.ogg` | LP | `WAV/Paper Sound - 2.wav` | 0.546 | 9,680 | common | 2026-11-29 (ORIGAMI-030) |
| `paper_crease_2.ogg` | SM | `snd_close_map.wav` | 1.440 | 17,370 | common (96 kHz stereo source) | 2026-11-29 (ORIGAMI-030) |
| `paper_flip_1.ogg` | RS | `paper_03.ogg` | 0.540 | 9,074 | common | 2026-11-29 (ORIGAMI-030) |
| `paper_unfold_1.ogg` | SM | `snd_use_map.wav` | 0.940 | 12,599 | common (96 kHz stereo source) | 2026-11-29 (ORIGAMI-030) |
| `paper_unfold_2.ogg` | RS | `paper_02.ogg` | 0.548 | 8,848 | common | 2026-11-29 (ORIGAMI-030) |
| `paper_crumple_1.ogg` | LP | `WAV/Paper Crushed - 1.wav` | 1.149 | 15,742 | common | 2026-11-29 (ORIGAMI-030) |
| `paper_crumple_2.ogg` | LP | `WAV/Paper Crushed - 2.wav` | 0.697 | 12,287 | common | 2026-11-29 (ORIGAMI-030) |
| `finish_chime_1.ogg` | PB | `bell_ding2.wav` | 1.280 | 14,380 | common, −4 dB | 2026-11-29 (ORIGAMI-030) |
| `book_1.ogg` | KR | `OGG/bookOpen.ogg` | 0.151 | 5,438 | common | 2026-11-29 (ORIGAMI-030) |
| `book_2.ogg` | KR | `OGG/bookClose.ogg` | 0.231 | 5,861 | common | 2026-11-29 (ORIGAMI-030) |
| `page_turn_1.ogg` | SB | `book_flip.4.ogg` | 0.640 | 10,157 | common | 2026-11-29 (ORIGAMI-030) |
| `page_turn_2.ogg` | SB | `book_flip.8.ogg` | 0.604 | 9,806 | common | 2026-11-29 (ORIGAMI-030) |
| `coin_1.ogg` | RD | `item_coins_01.ogg` | 0.360 | 6,968 | common, −2 dB | 2026-11-29 (ORIGAMI-030) |
| `coin_2.ogg` | RD | `item_coins_02.ogg` | 0.570 | 9,126 | common, −2 dB | 2026-11-29 (ORIGAMI-030) |
| `coin_3.ogg` | RD | `item_coins_03.ogg` | 0.480 | 8,526 | common, −2 dB | 2026-11-29 (ORIGAMI-030) |
| `sleep_1.ogg` | OM | `Cloth/Cloth_02.wav` | 1.460 | 17,467 | common | 2026-11-29 (ORIGAMI-030) |

**Total: 28 files, 544,606 B ≈ 0.54 MB** (budget ≤ 3 MB, ARCHITECTURE §14.8 (5)). Measure:
`du -cb Games/Origami/Unity/Assets/Game/Audio/Resources/Audio/*.ogg | tail -1`.
