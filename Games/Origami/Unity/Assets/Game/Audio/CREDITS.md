# Origami: audio credits (master list)

Every sound file shipped with Origami, one row per file. **All sources are CC0 1.0** (public-domain dedication;
attribution not required, given anyway). Rules: ARCHITECTURE §14.8 / §14.10, sound list: CONTENT_SPECS §6.9.
Original downloads are **not** committed: only the files listed here. Owner: content-designer.
Rebuild: `Audio/Tools~/README.md` (`fetch_audio.py` + `build_audio.py`, deterministic: a second build is byte-identical).

## Sources

All pages were opened on 2026-11-29 (LP, RS, RD, PF re-opened 2026-11-30 for ORIGAMI-053, still "License(s): CC0") and show the field "License(s): CC0" (the saved page HTML is kept in scratch
as evidence, not committed). The author is the page's "Author" field. Every download is pinned by byte size and
SHA-256 in `Tools~/fetch_audio.py`.

| Id | Title (OpenGameArt) | Author | Source page | License (how verified) | Download (fetched 2026-11-29) |
|---|---|---|---|---|---|
| KR | "50 RPG sound effects" | Kenney (www.kenney.nl) | https://opengameart.org/content/50-rpg-sound-effects | CC0 1.0: page "License(s): CC0" + `license.txt` in the zip ("License (CC0)") | `https://opengameart.org/sites/default/files/RPGsounds_Kenney.zip` (690,952 B) |
| RD | "80 CC0 RPG SFX" | rubberduck | https://opengameart.org/content/80-cc0-rpg-sfx | CC0 1.0: page "License(s): CC0" | `https://opengameart.org/sites/default/files/80-CC0-RPG-SFX_0.zip` (1,845,114 B) |
| RS | "100 CC0 SFX" | rubberduck | https://opengameart.org/content/100-cc0-sfx | CC0 1.0: page "License(s): CC0" | `https://opengameart.org/sites/default/files/100-CC0-SFX_0.zip` (2,921,904 B) |
| LP | "Various Paper Sound Effects" | Luckius | https://opengameart.org/content/various-paper-sound-effects | CC0 1.0: page "License(s): CC0" | `https://opengameart.org/sites/default/files/sounds_6.zip` (974,191 B; the `WAV/` files) |
| SB | "10 Book Page Flips" | StarNinjas | https://opengameart.org/content/10-book-page-flips | CC0 1.0: page "License(s): CC0" | `https://opengameart.org/sites/default/files/book_flips_-_starninjas.zip` (136,291 B) |
| OM | "202 More Sound Effects" | OwlishMedia | https://opengameart.org/content/202-more-sound-effects | CC0 1.0: page "License(s): CC0" | `https://opengameart.org/sites/default/files/MoreSounds.zip` (14,937,403 B) |
| SM | "Opening and Closing a Map Sounds" | Spring Spring | https://opengameart.org/content/opening-and-closing-a-map-sounds | CC0 1.0: page "License(s): CC0" | `https://opengameart.org/sites/default/files/snd_use_map.wav` (584,198 B) |
| PB | "Bell dings/chimes" | PWL | https://opengameart.org/content/bell-dingschimes | CC0 1.0: page "License(s): CC0" | `https://opengameart.org/sites/default/files/bell_ding2.wav` (254,020 B) |
| PF | "Fireplace Sound loop" | PagDev | https://opengameart.org/content/fireplace-sound-loop | CC0 1.0: page "License(s): CC0" | `https://opengameart.org/sites/default/files/fire.wav` (10,324,410 B) |
| LA | "The Shop" | LEGIT Audio | https://opengameart.org/content/the-shop | CC0 1.0: page "License(s): CC0" (the page notes CC0 applies to the free files given via OpenGameArt, which is where these came from) | `https://opengameart.org/sites/default/files/legit_audio_-_the_shop_free_sfx_wav.zip` (19,385,775 B) |
| BW | "Mild Wind background noise" | Bashar3A | https://opengameart.org/content/mild-wind-background-noise | CC0 1.0: page "License(s): CC0" | `https://opengameart.org/sites/default/files/wind%20background%20noise%202.wav` (15,708,766 B) |

## Files

All files: `Audio/Resources/Audio/<key>.ogg`, Ogg Vorbis, **mono, 44,100 Hz**. Common changes for one-shots (`build_audio.py`):
mono mix-down, resample to 44.1 kHz, high-pass 60 Hz, trim silence (−45 dB), 5 ms fade-in / ≤ 40 ms fade-out,
loudness: the loudest 100 ms RMS ("Max100") is set to one value for all variants of an id (−20 dBFS; steps,
crumple and chime −22, coins −23.5, because their sharpest variant would otherwise need more than 6 dB of limiting);
transients above −1.5 dBFS are held down by a 3 ms look-ahead peak limiter (reduction shown where it acted); Vorbis q4.
Variants of one id are within 0.5 dB of each other (Max100 measured on the decoded files, review W-1).
Loops: equal-power cross-fade of the last C seconds into the start (seamless), peak cap −3 dBFS, Vorbis q3.

| File (under `Audio/Resources/Audio/`) | Src | Original file | Seconds | Bytes | Changes | Added |
|---|---|---|---|---|---|---|
| `amb_room.ogg` | LA + BW + KR | `TheShopCollection_convenience_store_drinks_fridge_drone_2.wav` (0–13.5 s); `wind background noise 2.wav` (10.0–23.5 s); `OGG/creak3.ogg` | 12.000 | 63,227 | loop 12 s, cross-fade 1.5 s. Drone: high-pass 40 Hz, low-pass 450 Hz ×2 (soft low hum), −27 dBFS; wind: band 80–1000 Hz, gusts levelled (1.5 s moving RMS, gain 0.25–4), −27 dBFS; creak: pitch ×0.75, low-pass 3 kHz, −36 dBFS at 4.0 s; mix to −21 dBFS RMS (fix pass, review I-2: was 300 Hz / 700 Hz / −24 dBFS) | 2026-11-29 (ORIGAMI-030, fix pass) |
| `amb_fire.ogg` | PF | `fire.wav` (0–26 s) | 24.000 | 232,051 | high-pass 50 Hz, loop 24 s, cross-fade 2 s, −22 dBFS RMS before the peak cap | 2026-11-29 (ORIGAMI-030) |
| `step_1.ogg` | KR | `OGG/footstep00.ogg` | 0.239 | 5,837 | common, Max100 −22 dBFS | 2026-11-29 (ORIGAMI-030, fix pass) |
| `step_2.ogg` | KR | `OGG/footstep01.ogg` | 0.250 | 5,806 | common, Max100 −22 dBFS | 2026-11-29 (ORIGAMI-030, fix pass) |
| `step_3.ogg` | KR | `OGG/footstep02.ogg` | 0.242 | 5,903 | common, Max100 −22 dBFS | 2026-11-29 (ORIGAMI-030, fix pass) |
| `step_4.ogg` | KR | `OGG/footstep03.ogg` | 0.269 | 6,378 | common, Max100 −22 dBFS | 2026-11-29 (ORIGAMI-030, fix pass) |
| `chair_1.ogg` | KR | `OGG/creak1.ogg` | 0.611 | 8,960 | common, Max100 −20 dBFS | 2026-11-29 (ORIGAMI-030, fix pass) |
| `chair_2.ogg` | KR | `OGG/creak2.ogg` | 0.760 | 10,073 | common, Max100 −20 dBFS | 2026-11-29 (ORIGAMI-030, fix pass) |
| `paper_take_1.ogg` | LP | `WAV/Paper Sound - 1.wav` | 0.488 | 8,626 | common, Max100 −20 dBFS | 2026-11-29 (ORIGAMI-030, fix pass) |
| `paper_fold_1.ogg` | RS | `paper_01.ogg` | 0.421 | 8,615 | common, Max100 −20 dBFS, limiter −3.5 dB | 2026-11-29 (ORIGAMI-030, fix pass) |
| `paper_fold_2.ogg` | RS | `paper_04.ogg` | 0.589 | 9,481 | common, Max100 −20 dBFS | 2026-11-29 (ORIGAMI-030, fix pass) |
| `paper_fold_3.ogg` | LP | `WAV/Paper Sound - 4.wav` (1.9–2.5 s) | 0.600 | 9,604 | common, Max100 −20 dBFS, limiter −2.1 dB | 2026-11-29 (ORIGAMI-030, fix pass) |
| `paper_crease_1.ogg` | LP | `WAV/Paper Sound - 2.wav` | 0.546 | 9,664 | common, Max100 −20 dBFS | 2026-11-29 (ORIGAMI-030, fix pass) |
| `paper_crease_2.ogg` | LP | `WAV/Paper Sound - 4.wav` (0.0–0.6 s) | 0.600 | 10,034 | common, Max100 −20 dBFS | 2026-11-29 (ORIGAMI-030, fix pass) |
| `paper_flip_1.ogg` | RS | `paper_03.ogg` | 0.540 | 9,038 | common, Max100 −20 dBFS | 2026-11-29 (ORIGAMI-030, fix pass) |
| `paper_unfold_1.ogg` | SM | `snd_use_map.wav` | 0.940 | 12,476 | common, Max100 −20 dBFS | 2026-11-29 (ORIGAMI-030, fix pass) |
| `paper_unfold_2.ogg` | RS | `paper_02.ogg` | 0.548 | 8,798 | common, Max100 −20 dBFS | 2026-11-29 (ORIGAMI-030, fix pass) |
| `paper_crumple_1.ogg` | LP | `WAV/Paper Crushed - 1.wav` | 1.149 | 15,963 | common, Max100 −22 dBFS, limiter −5.5 dB | 2026-11-29 (ORIGAMI-030, fix pass) |
| `paper_crumple_2.ogg` | LP | `WAV/Paper Crushed - 2.wav` | 0.697 | 12,140 | common, Max100 −22 dBFS | 2026-11-29 (ORIGAMI-030, fix pass) |
| `finish_chime_1.ogg` | PB | `bell_ding2.wav` | 1.280 | 13,821 | common, Max100 −22 dBFS | 2026-11-29 (ORIGAMI-030, fix pass) |
| `book_1.ogg` | KR | `OGG/bookOpen.ogg` | 0.151 | 5,438 | common, Max100 −20 dBFS | 2026-11-29 (ORIGAMI-030) |
| `book_2.ogg` | KR | `OGG/bookClose.ogg` | 0.231 | 5,814 | common, Max100 −20 dBFS | 2026-11-29 (ORIGAMI-030, fix pass) |
| `page_turn_1.ogg` | SB | `book_flip.4.ogg` | 0.640 | 9,948 | common, Max100 −20 dBFS | 2026-11-29 (ORIGAMI-030, fix pass) |
| `page_turn_2.ogg` | SB | `book_flip.8.ogg` | 0.604 | 9,782 | common, Max100 −20 dBFS | 2026-11-29 (ORIGAMI-030, fix pass) |
| `coin_1.ogg` | RD | `item_coins_01.ogg` | 0.360 | 7,044 | common, Max100 −23.5 dBFS, limiter −5.6 dB | 2026-11-29 (ORIGAMI-030, fix pass) |
| `coin_2.ogg` | RD | `item_coins_02.ogg` | 0.570 | 9,060 | common, Max100 −23.5 dBFS | 2026-11-29 (ORIGAMI-030, fix pass) |
| `coin_3.ogg` | RD | `item_coins_03.ogg` | 0.480 | 8,495 | common, Max100 −23.5 dBFS | 2026-11-29 (ORIGAMI-030, fix pass) |
| `sleep_1.ogg` | OM | `Cloth/Cloth_02.wav` | 1.460 | 17,388 | common, Max100 −20 dBFS | 2026-11-29 (ORIGAMI-030, fix pass) |
| `hit_1.ogg` | LP + RS | `WAV/Paper Ripped - 1.wav` (0.27–0.47 s); `hit_04.ogg` | 0.250 | 6,017 | layered (v3 light paper-tear hit): rip + knock low-passed 1.2 kHz, −10 dB, decay τ 0.12 s; then common, Max100 −20 dBFS | 2026-11-30 (ORIGAMI-053) |
| `hit_2.ogg` | LP + RS | `WAV/Paper Ripped - 1.wav` (0.27–0.47 s, pitch ×1.12); `hit_03.ogg` | 0.210 | 5,629 | layered: rip pitched up + knock low-passed 900 Hz, −10 dB, decay τ 0.10 s; then common, Max100 −20 dBFS | 2026-11-30 (ORIGAMI-053) |
| `lamp_out_1.ogg` | RD + PF | `spell_fire_07.ogg`; `fire.wav` (5.0–5.9 s) | 0.760 | 10,251 | layered (v3 flame puffing out, mono for 3D): whoosh low-passed 2.5 kHz + fire crackle at +0.05 s, −6 dB, decay τ 0.22 s (dies away); then common, Max100 −20 dBFS | 2026-11-30 (ORIGAMI-053) |

**Total: 31 files, 561,361 B ≈ 0.56 MB** (budget ≤ 3 MB, ARCHITECTURE §14.8 (5)). Measure:
`du -cb Games/Origami/Unity/Assets/Game/Audio/Resources/Audio/*.ogg | tail -1`.
