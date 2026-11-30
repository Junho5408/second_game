# Audio/Tools~: offline sound-build tools (ORIGAMI-030)

Unity ignores folders ending in `~`, so nothing here is imported, built, or needs a `.meta`. These scripts download the
OpenGameArt CC0 sources and rebuild every file in `Audio/Resources/Audio/` (CONTENT_SPECS §6.9, ARCHITECTURE §14.10).
Owner: content-designer. Requirements: Python 3.10+, numpy, `ffmpeg`/`ffprobe` with libvorbis. Network only for
`fetch_audio.py`. Per-file sources and changes: `Audio/CREDITS.md`.

**Safety.** Downloads are untrusted data: put them into a new, empty scratch folder outside the repository. Never run
anything from the download folder. Run the scripts by path with `python3 -I` (isolated mode). The saved OpenGameArt
pages (licence evidence) stay in scratch and are never committed.

## Scripts

| Script | What it does |
|---|---|
| `fetch_audio.py OUT_DIR` | Refuses an `OUT_DIR` that exists and is not empty. Downloads the source zips/wavs into `OUT_DIR/dl/`, checking each against its pinned byte size and SHA-256 (stops on any mismatch, before writing it), extracts each zip into its own `OUT_DIR/ex/<name>/` (rejects absolute or `..` member paths), saves each source page to `OUT_DIR/pages/` |
| `build_audio.py SRC_DIR OUT_DIR` | Rebuilds all 31 `.ogg` files into `OUT_DIR/` from the `fetch_audio.py` folder. The recipe table (`ONESHOTS`, `LAYERED`, `FIRE`, `ROOM`) is at the top of the file. Prints key, source, seconds, bytes |

## Rules the build applies

- Format: Ogg Vorbis, **mono**, **44,100 Hz**, metadata stripped, ffmpeg bit-exact flags (deterministic output).
- One-shots: high-pass 60 Hz → trim silence (frames 45 dB under the loudest) with 10 ms pre-roll / 20 ms tail →
  5 ms fade-in, fade-out over the last 40 ms (≤ 25 % of the clip) → loudness (review W-1): the loudest 100 ms RMS
  ("Max100") goes to −20 dBFS + the recipe offset, transients above −1.5 dBFS are held by a look-ahead peak limiter
  (3 ms look-ahead, 60 ms release). If any variant of an id would need more than 6 dB of limiting, the whole id is
  lowered in 0.5 dB steps, so all variants of an id keep the same Max100 (measured spread ≤ 0.5 dB after Vorbis)
  → Vorbis q4. Variants are files `<id>_<n>.ogg`, n = 1..variant count.
- Loops (`amb_room`, `amb_fire`, file `<id>.ogg`): a window of L + C seconds; the last C seconds are cross-faded with
  equal-power curves into the first C, so the last sample runs straight into the first (no seam) → RMS target, peak
  capped at −3 dBFS → Vorbis q3. L ≥ 10 s (fire 24 s / C 2 s, room 12 s / C 1.5 s).
- `amb_room` is a mix: a fridge drone low-passed (450 Hz) to a soft hum, a band-limited (80–1000 Hz) wind bed with the
  gusts levelled, and one quiet pitched-down wood creak, at −21 dBFS RMS.
- Layered one-shots (`LAYERED`, v3 ORIGAMI-053): `hit_1`/`hit_2` = the loud end of a paper rip + a low-passed soft
  knock; `lamp_out_1` = a low-passed fire whoosh + fireplace crackle dying away (exponential decay). The layers are summed,
  then run through the one-shot chain above.
- Budget: all sound files ≤ 3 MB (now ≈ 0.56 MB).

## Playtest notes (F-014 AC-06)

- `amb_room` was raised 3 dB and opened up to 450 Hz / 1 kHz in the fix pass (review I-2) so it is not lost on laptop
  speakers at its spec volume 0.20. If it is still inaudible, raise its volume in the SoundBoard data first, not the file.
- The creak in `amb_room` repeats every 12 s; remove it (`ROOM["creak"]`) or lengthen the loop if the playtest notices it.
- Loudness by id (Max100, dBFS): most −20 (incl. `hit`, `lamp_out`); step, crumple, chime −22; coin −23.5. Runtime volumes (CONTENT §6.9) are
  applied on top.

## Rebuilding

```
W=<new empty scratch folder>; T=Games/Origami/Unity/Assets/Game/Audio/Tools~
python3 -I $T/fetch_audio.py $W/src
python3 -I $T/build_audio.py $W/src $W/out
for f in $W/out/*.ogg; do cmp $f Games/Origami/Unity/Assets/Game/Audio/Resources/Audio/$(basename $f); done
```

Checked 2026-11-29 (and 2026-11-30, ORIGAMI-053: the 28 older files rebuild byte-identical): a fresh `fetch_audio.py` folder built twice gives byte-identical files, and those are the committed
files (same ffmpeg build; another ffmpeg/libvorbis version may encode slightly different bytes for the same PCM).

To change a sound: edit its recipe, rebuild, copy only the changed files into `Audio/Resources/Audio/`, update the row
in `Audio/CREDITS.md`, and commit each binary once (re-encoded binaries stay in git history twice). New files need
`python3 studio/scripts/gen_meta.py <file>` (minimal audio meta).
