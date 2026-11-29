"""build_audio.py SRC_DIR OUT_DIR

Rebuilds every Origami sound file (ORIGAMI-030, CONTENT_SPECS §6.9, ARCHITECTURE §14.10) from the fetch_audio.py
output SRC_DIR into OUT_DIR/<key>.ogg (same names as Audio/Resources/Audio/). Needs Python 3.10+, numpy and ffmpeg
(with libvorbis) on PATH. Prints one line per file: key, source, seconds, bytes.

Pipeline (one-shots): ffmpeg decode → mono 44.1 kHz float, high-pass 60 Hz (+ optional recipe filter) → optional
source window → auto-trim (frames 45 dB under the loudest 10 ms frame are silence; 10 ms pre-roll, 20 ms tail) →
5 ms fade-in, fade-out over the last 40 ms (at most 25 % of the clip) → loudness: active-frame RMS to TARGET_RMS
(-20 dBFS), then lowered if the peak would pass PEAK_CAP (-1 dBFS) → 16-bit PCM → Vorbis q4 (bit-exact flags).

Loops: a window of L + C seconds, last C seconds cross-faded (equal power) into the first C, so sample L-1 runs into
sample 0 without a seam; RMS to the recipe target, peak cap -3 dBFS, Vorbis q3. amb_room is mixed from three CC0
sources (see ROOM below).
"""
import os
import subprocess
import sys
import wave

import numpy as np

SR = 44100
TARGET_RMS = -20.0
PEAK_CAP = -1.0
LOOP_PEAK_CAP = -3.0

K = "ex/RPGsounds_Kenney/OGG/"
RD = "ex/80-CC0-RPG-SFX_0/"
RD2 = "ex/100-CC0-SFX_0/"
LU = "ex/sounds_6/WAV/"
SN = "ex/book_flips_-_starninjas/"
OW = "ex/MoreSounds/Cloth/"

# key: (source path under SRC_DIR, window (start, end) seconds or None, extra ffmpeg filter or "", rms offset dB)
ONESHOTS = {
    "step_1": (K + "footstep00.ogg", None, "", -2.0),
    "step_2": (K + "footstep01.ogg", None, "", -2.0),
    "step_3": (K + "footstep02.ogg", None, "", -2.0),
    "step_4": (K + "footstep03.ogg", None, "", -2.0),
    "chair_1": (K + "creak1.ogg", None, "", 0.0),
    "chair_2": (K + "creak2.ogg", None, "", 0.0),
    "paper_take_1": (LU + "Paper Sound - 1.wav", None, "", 0.0),
    "paper_fold_1": (RD2 + "paper_01.ogg", None, "", 0.0),
    "paper_fold_2": (RD2 + "paper_04.ogg", None, "", 0.0),
    "paper_fold_3": (LU + "Paper Sound - 3.wav", None, "", 0.0),
    "paper_crease_1": (LU + "Paper Sound - 2.wav", None, "", 0.0),
    "paper_crease_2": ("dl/snd_close_map.wav", None, "", 0.0),
    "paper_flip_1": (RD2 + "paper_03.ogg", None, "", 0.0),
    "paper_unfold_1": ("dl/snd_use_map.wav", None, "", 0.0),
    "paper_unfold_2": (RD2 + "paper_02.ogg", None, "", 0.0),
    "paper_crumple_1": (LU + "Paper Crushed - 1.wav", None, "", 0.0),
    "paper_crumple_2": (LU + "Paper Crushed - 2.wav", None, "", 0.0),
    "finish_chime_1": ("dl/bell_ding2.wav", None, "", -4.0),
    "book_1": (K + "bookOpen.ogg", None, "", 0.0),
    "book_2": (K + "bookClose.ogg", None, "", 0.0),
    "page_turn_1": (SN + "book_flip.4.ogg", None, "", 0.0),
    "page_turn_2": (SN + "book_flip.8.ogg", None, "", 0.0),
    "coin_1": (RD + "item_coins_01.ogg", None, "", -2.0),
    "coin_2": (RD + "item_coins_02.ogg", None, "", -2.0),
    "coin_3": (RD + "item_coins_03.ogg", None, "", -2.0),
    "sleep_1": (OW + "Cloth_02.wav", None, "", 0.0),
}

FIRE = dict(src="dl/fire.wav", start=0.0, loop=24.0, xfade=2.0, filt="highpass=f=50", rms=-22.0)

# amb_room = low fridge-drone hum (low-passed to a soft room tone) + levelled, band-limited wind + one pitched-down creak
ROOM = dict(
    loop=12.0, xfade=1.5, rms=-24.0,
    drone=("ex/shop/TheShopCollection_convenience_store_drinks_fridge_drone_2.wav", 0.0,
           "highpass=f=40,lowpass=f=300,lowpass=f=300", -27.0),
    wind=("dl/wind background noise 2.wav", 10.0, "highpass=f=80,lowpass=f=700", -27.0),
    creak=(K + "creak3.ogg", "asetrate=48000*0.75,aresample=44100,lowpass=f=3000", -36.0, 4.0),
)


def decode(path, filt=""):
    af = ["-af", filt] if filt else []
    raw = subprocess.run(["ffmpeg", "-v", "error", "-nostdin", "-i", path, *af, "-ac", "1", "-ar", str(SR),
                          "-f", "f32le", "-"], capture_output=True, check=True).stdout
    return np.frombuffer(raw, dtype=np.float32).astype(np.float64)


def db(x):
    return 20.0 * np.log10(max(float(x), 1e-12))


def frames_rms(x, hop=441):
    n = max(1, len(x) // hop)
    return np.sqrt(np.mean(np.resize(x, n * hop).reshape(n, hop) ** 2, axis=1)) + 1e-12


def trim(x):
    hop = 441
    env = frames_rms(x, hop)
    on = np.where(20 * np.log10(env / env.max()) > -45.0)[0]
    a = max(0, on[0] * hop - hop)
    b = min(len(x), (on[-1] + 1) * hop + 2 * hop)
    return x[a:b]


def fades(x):
    x = x.copy()
    fi = int(0.005 * SR)
    fo = min(int(0.040 * SR), len(x) // 4)
    x[:fi] *= np.linspace(0.0, 1.0, fi)
    x[-fo:] *= np.cos(np.linspace(0.0, np.pi / 2, fo)) ** 2
    return x


def active_rms(x):
    env = frames_rms(x)
    act = env[20 * np.log10(env / env.max()) > -35.0]
    return float(np.sqrt(np.mean(act ** 2)))


def level(x, rms_db, peak_cap, rms=None):
    r = rms if rms is not None else active_rms(x)
    g = 10 ** ((rms_db - db(r)) / 20.0)
    peak = float(np.max(np.abs(x))) * g
    cap = 10 ** (peak_cap / 20.0)
    if peak > cap:
        g *= cap / peak
    return x * g


def loop(x, length, xfade):
    n, c = int(length * SR), int(xfade * SR)
    assert len(x) >= n + c, (len(x), n + c)
    y = x[:n].copy()
    t = np.linspace(0.0, np.pi / 2, c)
    y[:c] = x[:c] * np.sin(t) + x[n:n + c] * np.cos(t)
    return y


def write_ogg(x, path, quality):
    pcm = np.clip(np.round(x * 32767.0), -32768, 32767).astype("<i2")
    tmp = path + ".wav"
    with wave.open(tmp, "wb") as w:
        w.setnchannels(1)
        w.setsampwidth(2)
        w.setframerate(SR)
        w.writeframes(pcm.tobytes())
    subprocess.run(["ffmpeg", "-v", "error", "-nostdin", "-y", "-i", tmp, "-map_metadata", "-1", "-fflags", "+bitexact",
                    "-flags:a", "+bitexact", "-c:a", "libvorbis", "-q:a", str(quality), path], check=True)
    os.remove(tmp)


def report(key, src, x, path):
    print(f"{key}\t{src}\t{len(x) / SR:.3f}s\t{os.path.getsize(path)} B")


def build(src, out):
    os.makedirs(out, exist_ok=True)
    for key, (rel, window, filt, off) in ONESHOTS.items():
        f = "highpass=f=60" + ("," + filt if filt else "")
        x = decode(os.path.join(src, rel), f)
        if window:
            x = x[int(window[0] * SR):int(window[1] * SR)]
        x = level(fades(trim(x)), TARGET_RMS + off, PEAK_CAP)
        path = os.path.join(out, key + ".ogg")
        write_ogg(x, path, 4)
        report(key, rel, x, path)

    fire = decode(os.path.join(src, FIRE["src"]), FIRE["filt"])
    a = int(FIRE["start"] * SR)
    fire = fire[a:a + int((FIRE["loop"] + FIRE["xfade"]) * SR)]
    y = level(loop(fire, FIRE["loop"], FIRE["xfade"]), FIRE["rms"], LOOP_PEAK_CAP, rms=np.sqrt(np.mean(fire ** 2)))
    path = os.path.join(out, "amb_fire.ogg")
    write_ogg(y, path, 3)
    report("amb_fire", FIRE["src"], y, path)

    need = int((ROOM["loop"] + ROOM["xfade"]) * SR)
    rel, start, filt, rms = ROOM["drone"]
    drone = decode(os.path.join(src, rel), filt)[int(start * SR):][:need]
    drone = drone * 10 ** ((rms - db(np.sqrt(np.mean(drone ** 2)))) / 20.0)
    rel, start, filt, rms = ROOM["wind"]
    wind = decode(os.path.join(src, rel), filt)[int(start * SR):][:need]
    # level the gusts: divide by a 1.5 s moving RMS (gain clamped to 0.25..4) so the wind is a steady bed
    win = int(1.5 * SR)
    pw = np.convolve(wind ** 2, np.ones(win) / win, mode="same")
    ref = np.sqrt(np.mean(wind ** 2))
    wind = wind * np.clip(ref / np.sqrt(pw + 1e-12), 0.25, 4.0)
    wind = wind * 10 ** ((rms - db(np.sqrt(np.mean(wind ** 2)))) / 20.0)
    assert len(drone) == need and len(wind) == need, (len(drone), len(wind), need)
    mix = drone + wind
    rel, filt, rms, at = ROOM["creak"]
    creak = fades(trim(decode(os.path.join(src, rel), filt)))
    creak = creak * 10 ** ((rms - db(active_rms(creak))) / 20.0)
    i = int(at * SR)
    mix[i:i + len(creak)] += creak
    y = loop(mix, ROOM["loop"], ROOM["xfade"])
    y = level(y, ROOM["rms"], LOOP_PEAK_CAP, rms=np.sqrt(np.mean(y ** 2)))
    path = os.path.join(out, "amb_room.ogg")
    write_ogg(y, path, 3)
    report("amb_room", "drone + wind + creak", y, path)


if __name__ == "__main__":
    build(sys.argv[1], sys.argv[2])
