using System;
using System.Collections.Generic;
using SpiritDepths.Core.Content;
using SpiritDepths.Core.Map;
using SpiritDepths.Core.Media;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Util;
using SpiritDepths.Runtime.Fx;
using SpiritDepths.Runtime.Systems;
using UnityEngine;

namespace SpiritDepths.Runtime.Gameplay
{
    /// <summary>P-34 door picture phase of a cell.</summary>
    public enum DoorPhase
    {
        None,
        Closed,
        Half,
        Open,
    }

    /// <summary>
    /// 064 terrain and item feedback (PRESENTATION P-34 terrain events, P-35 traps, P-36 floor items, P-37 front leaves):
    /// overlays drawn over the terrain texture until the end-of-step sync repaints it (door phases, cross-fades), rings, spikes, the
    /// used-trap marks of the floor, the item offset / shadow / heap dot / lamp glow / drop arc and the tall-grass front leaves. Only
    /// visible cells get event effects (§1.6). Missing 065 / 069 pictures fall back (no half door → the open picture at 0.05 s, no
    /// <c>fx_spike</c> → code spikes (frame 1 of the picture at the peak height, 077), no <c>grass_front</c> → the tall grass tile's bottom rows).
    /// </summary>
    public sealed partial class BoardView
    {
        /// <summary>P-34 times.</summary>
        public const float DoorSeconds = 0.10f, DoorHalfSeconds = 0.05f, SecretFadeSeconds = 0.60f, SpringFadeSeconds = 0.60f,
                           StairsFadeSeconds = 0.60f, StairsSparkSeconds = 1.0f, TileFadeSeconds = 0.30f, TrapRevealSeconds = 0.60f,
                           SearchRingSeconds = 0.60f, SearchRingDelayPerCell = 0.05f, AlarmRingSeconds = 0.50f, AlarmSecondRing = 0.25f,
                           TrampleSeconds = 0.15f;

        public const int StairsSparkles = 12, SearchRingFromAp = 14, SearchRingToAp = 8, AlarmRadiusCells = 4;

        /// <summary>P-35: the trap picture's white flash, the spikes (rise by 0.05, back by 0.15), the used mark colour / alpha.</summary>
        public const float TrapFlashSeconds = 0.05f, SpikeRiseSeconds = 0.05f, SpikeSeconds = 0.15f, UsedTrapAlpha = 0.6f;

        /// <summary>P-36: the item sits 3 ap below the cell centre; the drop arc (8 ap, 0.27 s) + a 1 ap bounce (0.08 s).</summary>
        public const int ItemDropAp = 3;

        public const float DropArcSeconds = 0.27f, DropBounceSeconds = 0.08f, DropArcAp = 8f, LampPulseSeconds = 1.6f;

        /// <summary>
        /// P-37: the front leaves sway (2 frames, 0.60 s, phase by cell hash). They cover the bottom <see cref="FrontLeafRows"/> ap of the
        /// cell (the bottom 8 rows of the grass picture, 064 review W-7). With the P-49 lift of 3 ap a creature's picture row r lies
        /// 3 + r … 4 + r ap above its cell's bottom, so the leaves hide its rows 0–4 (P-37 "가리는 줄"; a floating species rows 0–2).
        /// </summary>
        public const float LeafSwaySeconds = 0.60f, LeafPushSeconds = 0.15f;

        public const int FrontLeafRows = 8, FrontLeafHeight = 8;

        /// <summary>
        /// P-40 / IC-21g: whether the board grid is on (the profile's <c>Settings.Grid</c>, set by <see cref="Systems.AppSettings.Apply"/>).
        /// 064 stores the value; 066 draws it: "희미" = 1 ap #000000 at <see cref="GridAlpha"/> on the four edges of every known walkable
        /// cell with an even x + y. A change repaints the whole board on the next <see cref="Tick"/> (or the next sync).
        /// </summary>
        public bool ShowGrid { get; set; }

        private static readonly Color32 SearchBlue = FxColors.Hex(0x8FD8FF), AlarmRed = FxColors.Hex(0xFF6B5A), SpikeColour = FxColors.Hex(0xE8E0D0),
                                        UsedTrap = FxColors.Hex(0x3A3440), SpringSpark = FxColors.Hex(0x9FE8FF), HeapDot = FxColors.Hex(0xF4F1E8),
                                        LampGlow = FxColors.Hex(0xFFE8B0), MossLeaf = FxColors.Hex(0x7FC86A), KilnLeaf = FxColors.Hex(0xC8A070),
                                        BogBrown = FxColors.Hex(0x8A6A3A), WarpPurple = FxColors.Hex(0xB08AF0);

        private readonly Dictionary<Pos, DoorAnim> _doors = new Dictionary<Pos, DoorAnim>();
        private readonly Dictionary<Pos, FxSprite> _fades = new Dictionary<Pos, FxSprite>();
        private readonly List<BoxRing> _rings = new List<BoxRing>();
        private readonly List<SpriteRenderer> _ringPool = new List<SpriteRenderer>();
        private readonly Dictionary<Pos, SpriteRenderer> _usedTraps = new Dictionary<Pos, SpriteRenderer>();
        private readonly Dictionary<Pos, FxSprite> _drops = new Dictionary<Pos, FxSprite>();
        private readonly Dictionary<Pos, SpriteRenderer> _leaves = new Dictionary<Pos, SpriteRenderer>();
        private readonly Dictionary<Pos, float> _leafFade = new Dictionary<Pos, float>();
        private readonly Dictionary<Pos, Vector2> _leafPush = new Dictionary<Pos, Vector2>();
        private readonly HashSet<Pos> _leafSeen = new HashSet<Pos>();
        private float _boardClock;

        // ------------------------------------------------------------------ queries (tests)

        /// <summary>P-34: the door picture phase drawn over a cell now (None = no door animation).</summary>
        public DoorPhase DoorPhaseAt(Pos cell) => _doors.TryGetValue(cell, out DoorAnim d) ? d.Phase : DoorPhase.None;

        /// <summary>P-34: the new picture's alpha of a cell's cross-fade (0..1); none → −1.</summary>
        public float CrossFadeAt(Pos cell) => _fades.TryGetValue(cell, out FxSprite f) ? f.R.color.a : -1f;

        /// <summary>P-34 search: the ring over a cell now — its alpha and its size in ap; none / not started → alpha 0, size 0.</summary>
        public float SearchRingAlpha(Pos cell)
        {
            foreach (BoxRing r in _rings)
            {
                if (r.Tag == "search" && r.Cell == cell && r.Started) return r.Alpha;
            }
            return 0f;
        }

        /// <summary>P-34 search: the ring of a cell exists (waiting or shown).</summary>
        public bool SearchRingExists(Pos cell)
        {
            foreach (BoxRing r in _rings)
            {
                if (r.Tag == "search" && r.Cell == cell) return true;
            }
            return false;
        }

        /// <summary>P-34 search: the ring of a cell has started (its delay is over).</summary>
        public bool SearchRingStarted(Pos cell)
        {
            foreach (BoxRing r in _rings)
            {
                if (r.Tag == "search" && r.Cell == cell) return r.Started;
            }
            return false;
        }

        /// <summary>P-34 alarm: rings alive now (waiting included).</summary>
        public int AlarmRingCount
        {
            get
            {
                int n = 0;
                foreach (BoxRing r in _rings)
                {
                    if (r.Tag == "alarm") n++;
                }
                return n;
            }
        }

        /// <summary>P-35: the spikes over a cell are drawn now / their height out of the ground in ap.</summary>
        public int SpikeHeightAp(Pos cell)
        {
            foreach (FxSprite f in _fx)
            {
                if (f.Tag == "spike" && f.Cell == cell) return f.R.enabled ? Mathf.RoundToInt(SpikeOut(f.Age) * 5f) : 0;
            }
            return 0;
        }

        /// <summary>P-35: the "used trap" mark lies on a cell of this floor.</summary>
        public bool UsedTrapAt(Pos cell) => _usedTraps.ContainsKey(cell);

        /// <summary>P-36: the drawn centre of the item on a cell (world units); none → null.</summary>
        public Vector2? ItemCenterAt(Pos cell)
        {
            for (int i = 0; i < _itemsShown; i++)
            {
                if (_itemCells[i] == cell && _items[i].enabled) return _items[i].transform.localPosition;
            }
            return null;
        }

        /// <summary>P-36: the heap dot is drawn on a cell's item.</summary>
        public bool HeapDotAt(Pos cell)
        {
            for (int i = 0; i < _itemsShown; i++)
            {
                if (_itemCells[i] == cell && _itemDots[i] != null && _itemDots[i].enabled) return true;
            }
            return false;
        }

        /// <summary>P-36: the lamp glow's alpha on a cell's item (0 = none).</summary>
        public float ItemGlowAt(Pos cell)
        {
            for (int i = 0; i < _itemsShown; i++)
            {
                if (_itemCells[i] == cell && _itemGlows[i] != null && _itemGlows[i].enabled) return _itemGlows[i].color.a;
            }
            return 0f;
        }

        /// <summary>P-36: a dropping item's height above its floor place in ap; none → null.</summary>
        public float? DropHeightAp(Pos cell)
        {
            if (!_drops.TryGetValue(cell, out FxSprite f)) return null;
            return DropLift(f.Age) * CellPixels;
        }

        /// <summary>P-37: the front leaf frame drawn on a cell (0 / 1); none → −1.</summary>
        public int FrontLeafFrame(Pos cell) => _leaves.TryGetValue(cell, out SpriteRenderer r) && r.enabled ? LeafFrame(cell) : -1;

        /// <summary>P-37: front leaf renderers shown now.</summary>
        public int FrontLeafCount
        {
            get
            {
                int n = 0;
                foreach (SpriteRenderer r in _leaves.Values)
                {
                    if (r.enabled) n++;
                }
                return n;
            }
        }

        // ------------------------------------------------------------------ P-34 playback API

        /// <summary>
        /// P-34 문 열림 / 닫힘 (N 0.10): a visible door cell shows closed → half (0.05 s) → open (or the reverse). Without a half picture
        /// (DS-33 <c>door_front_half</c>) the half phase draws the starting picture, so it opens at 0.05 s.
        /// </summary>
        public void BeginDoor(Pos cell, bool open)
        {
            if (World == null || ShadeAt(cell) != CellShade.Visible) return;
            if (_doors.TryGetValue(cell, out DoorAnim old)) UnityEngine.Object.Destroy(old.R.gameObject);
            var d = new DoorAnim { Cell = cell, Open = open, Fresh = true, R = NewRenderer("Door", BoardLayers.Terrain + 5) };
            d.R.transform.localPosition = CellCenter(cell);
            d.Closed = DoorSprite(cell, 0);
            d.Opened = DoorSprite(cell, 2);
            Sprite half = DoorSprite(cell, 1);   // 066: the oriented door's half picture (069), else the starting picture
            d.Half = half != null ? half : open ? d.Closed : d.Opened;
            _doors[cell] = d;
            DrawDoor(d);
        }

        /// <summary>
        /// P-34 cross-fade (N): the cell's picture as drawn now fades into <paramref name="newTile"/> (with the visible trap when
        /// <paramref name="withTrap"/>) over <paramref name="seconds"/>. Visible cells only.
        /// </summary>
        public void CrossFade(Pos cell, Tile newTile, float seconds, bool withTrap = false)
        {
            if (World?.Floor == null || _tex == null || ShadeAt(cell) != CellShade.Visible || seconds <= 0f) return;
            if (_fades.TryGetValue(cell, out FxSprite old))
            {
                old.Life = 0f;
                _fades.Remove(cell);
            }
            Color32[] before = _tex.GetPixels32();
            var oldPx = new uint[CellPixels * CellPixels];
            int tw = _tex.width;
            for (int y = 0; y < CellPixels; y++)
            {
                int row = (_h - 1 - cell.Y) * CellPixels + (CellPixels - 1 - y);
                for (int x = 0; x < CellPixels; x++) oldPx[y * CellPixels + x] = SpriteBank.Pack(before[row * tw + cell.X * CellPixels + x]);
            }
            uint[] newPx = CellPicture(cell, newTile, false, withTrap);   // 066: the piece, shadows and grid the cell will be painted with
            Sprite oldS = OwnedSprite(oldPx, out Texture2D oldT), newS = OwnedSprite(newPx, out Texture2D newT);
            FxSprite under = AddFx("fade_old", oldS, BoardLayers.Terrain + 3, seconds, f => f.Go.transform.localPosition = CellCenter(cell));
            under.OwnedSprite = oldS;
            under.OwnedTexture = oldT;
            float life = seconds;
            FxSprite over = AddFx("fade_new", newS, BoardLayers.Terrain + 4, seconds, f =>
            {
                f.Go.transform.localPosition = CellCenter(cell);
                f.R.color = new Color(1f, 1f, 1f, Mathf.Clamp01(f.Age / life));
            });
            over.Cell = cell;
            over.OwnedSprite = newS;
            over.OwnedTexture = newT;
            over.OnEnd = () =>
            {
                if (_fades.TryGetValue(cell, out FxSprite cur) && ReferenceEquals(cur, over)) _fades.Remove(cell);
            };
            _fades[cell] = over;
        }

        /// <summary>P-34 TileChanged on a visible cell: trample (leaves, front leaves fade), dry spring, stairs, other (cross-fade 0.30).</summary>
        public void OnTileChanged(Pos cell, Tile newTile)
        {
            if (World?.Floor == null || ShadeAt(cell) != CellShade.Visible) return;
            Vector2 c = CellCenter(cell);
            switch (newTile)
            {
                case Tile.ShortGrass when _leaves.ContainsKey(cell):
                    Particles.Burst(ParticleSpec.Leaf.WithColor(PaletteOf(World) == "kiln" ? KilnLeaf : MossLeaf), c, 4);
                    _leafFade[cell] = 0f;
                    break;
                case Tile.SpringDry:
                    Particles.Burst(ParticleSpec.RiseSparkle.WithColor(SpringSpark).Named("spring_sparkle"), c, 10);
                    Particles.Burst(ParticleSpec.Drip.WithColor(FxColors.Hex(0x8FD0E8)), c, 4);
                    CrossFade(cell, newTile, SpringFadeSeconds);
                    break;
                case Tile.StairsDown:
                    for (int i = 0; i < StairsSparkles; i++)
                    {
                        float delay = i * StairsSparkSeconds / StairsSparkles;
                        AddFx("stairs_spark_emitter", null, BoardLayers.Effect, delay, null).OnEnd = () =>
                            Particles.EmitAt(ParticleSpec.RiseSparkle.Named("stairs_sparkle"), c + new Vector2(0f, -0.4f), new Vector2(0f, 24f), 0.8f);
                    }
                    CrossFade(cell, newTile, StairsFadeSeconds);
                    break;
                default:
                    if (newTile != Tile.ShortGrass) CrossFade(cell, newTile, TileFadeSeconds);
                    break;
            }
        }

        /// <summary>P-34 비밀 문 발견: wall → door over 0.60 s, 6 puffs (visible cell).</summary>
        public void OnSecretDoor(Pos cell)
        {
            if (ShadeAt(cell) != CellShade.Visible) return;
            Particles.Burst(ParticleSpec.Puff, CellCenter(cell), 6);
            CrossFade(cell, Tile.Door, SecretFadeSeconds);
        }

        /// <summary>P-34 함정 드러남 (Search / Manual): the trap picture fades in over 0.60 s with 3 #FFE36A sparkles.</summary>
        public void OnTrapRevealed(Pos cell)
        {
            if (World?.Floor == null || ShadeAt(cell) != CellShade.Visible) return;
            Particles.Burst(ParticleSpec.Sparkle.WithColor(FxColors.Hex(0xFFE36A)), CellCenter(cell), 3);
            CrossFade(cell, World.Floor.Grid[cell], TrapRevealSeconds, true);
        }

        /// <summary>
        /// P-34 수색 파동: every visible cell within Chebyshev <paramref name="radius"/> of <paramref name="hero"/> gets a 14×14 ap border
        /// (1 ap #8FD8FF, alpha 0.8) shrinking to 8×8 and fading to 0 over 0.60 s, starting 0.05 × distance s later.
        /// </summary>
        public void BeginSearch(Pos hero, int radius, Func<Pos, bool> cellVisible)
        {
            for (int y = hero.Y - radius; y <= hero.Y + radius; y++)
            {
                for (int x = hero.X - radius; x <= hero.X + radius; x++)
                {
                    var p = new Pos(x, y);
                    if (_floor == null || !_floor.Grid.InBounds(p)) continue;
                    if (cellVisible != null ? !cellVisible(p) : ShadeAt(p) != CellShade.Visible) continue;
                    int d = Pos.Chebyshev(hero, p);
                    AddRing("search", p, CellCenter(p), SearchRingFromAp, SearchRingToAp, 0.8f, 0f, d * SearchRingDelayPerCell, SearchRingSeconds, SearchBlue);
                }
            }
        }

        /// <summary>P-34 경보: two rings (the second 0.25 s later) from the cell grow to 4 cells over 0.50 s, alpha 1 → 0 (#FF6B5A).</summary>
        public void BeginAlarm(Pos cell)
        {
            if (ShadeAt(cell) != CellShade.Visible) return;
            int to = CellPixels * (1 + 2 * AlarmRadiusCells);
            AddRing("alarm", cell, CellCenter(cell), 2, to, 1f, 0f, 0f, AlarmRingSeconds, AlarmRed);
            AddRing("alarm", cell, CellCenter(cell), 2, to, 1f, 0f, AlarmSecondRing, AlarmRingSeconds, AlarmRed);
        }

        // ------------------------------------------------------------------ P-35

        /// <summary>
        /// P-35 발동 on a visible cell: the trap picture is white for 0.05 s and the cell keeps the "used trap" mark until the floor
        /// changes; spike → 3 spikes (rise by 0.05 s, back by 0.15 s — <paramref name="spikeSeconds"/> scales them), bog → 6 mud bubbles
        /// and a brown tint 0.4 → 0 over 0.60 s, warp → 8 purple souls gathering from 8 ap over 0.30 s.
        /// </summary>
        public void OnTrapTriggered(Pos cell, string trapId, float spikeSeconds)
        {
            if (World?.Floor == null || ShadeAt(cell) != CellShade.Visible) return;
            int code = TrapCode(World.Content, trapId);
            Vector2 c = CellCenter(cell);
            if (code > 0)
            {
                uint[] trap = TrapPixels(World.Content, code);
                var white = new uint[trap.Length];
                for (int i = 0; i < trap.Length; i++) white[i] = (trap[i] & 0xFF) != 0 ? 0xFFFFFFFFu : 0u;
                Sprite flash = _sprites.FromPixels("trap_white_" + trapId, CellPixels, CellPixels, white);
                AddFx("trap_flash", flash, BoardLayers.Decal + 30, TrapFlashSeconds, f => f.Go.transform.localPosition = c);
                MarkUsedTrap(cell, trapId, trap);
            }
            switch (trapId)
            {
                case ClipPlanner.SpikeTrapId:
                {
                    float scale = spikeSeconds > 0f ? spikeSeconds / SpikeSeconds : 1f;
                    Sprite low = SpikeSprite(0), peak = SpikeSprite(1);   // 065 fx_spike frames 0 / 1 (the code spike for both without it)
                    for (int k = 0; k < 3; k++)
                    {
                        float dx = (k - 1) * 5f / CellPixels;
                        bool peakShown = false;
                        FxSprite s = AddFx("spike", low, BoardLayers.Creature + 99, SpikeSeconds * scale, f =>
                        {
                            float t = f.Age / scale;
                            float h = SpikeOut(t);
                            f.Go.transform.localPosition = new Vector3(c.x + dx, c.y - 0.5f + (h * 5f - 2.5f) / CellPixels, 0f);
                            f.R.enabled = h > 0f;
                            // 077 (DECISIONS 065 ruling): frame 1 at the peak height — while the spike is out its full 5 ap (rounded),
                            // and at least the first frame after the rise if a long frame stepped over the peak.
                            bool top = h > 0f && (h >= SpikePeakFrom || (t >= SpikeRiseSeconds && !peakShown));
                            if (top) peakShown = true;
                            Sprite want = top ? peak : low;
                            if (f.R.sprite != want) f.R.sprite = want;
                        });
                        s.Cell = cell;
                    }
                    break;
                }
                case "trap_bog":
                    Particles.Burst(ParticleSpec.MudBubble, c, 6);
                    TintCells(new[] { cell }, BogBrown, 0.4f, 0.60f);
                    break;
                case "trap_warp":
                    for (int i = 0; i < 8; i++)
                    {
                        float ang = 2f * Mathf.PI * i / 8f;
                        var off = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * 8f;
                        Particles.EmitAt(ParticleSpec.Mote.WithColor(WarpPurple), c + off / CellPixels, -off / 0.30f, 0.30f);
                    }
                    break;
            }
        }

        /// <summary>Spike height 0..1 at clip time t: up over 0.05 s, down over 0.10 s.</summary>
        private static float SpikeOut(float t)
        {
            if (t < 0f) return 0f;
            if (t < SpikeRiseSeconds) return Mathf.Clamp01(t / SpikeRiseSeconds);
            return Mathf.Clamp01(1f - (t - SpikeRiseSeconds) / (SpikeSeconds - SpikeRiseSeconds));
        }

        /// <summary>077: the spike shows <c>fx_spike</c> frame 1 from this height fraction on (4.5 of 5 ap = the full height, rounded).</summary>
        private const float SpikePeakFrom = 0.9f;

        /// <summary>P-35 spike picture: 065 <c>fx_spike</c> frame <paramref name="frame"/> (0 rising / falling, 1 at the peak), else the code
        /// spike (#E8E0D0, one picture for both).</summary>
        private Sprite SpikeSprite(int frame)
        {
            if (_sprites.Has(SpriteKeys.FxSpike)) return _sprites.Get(SpriteKeys.FxSpike, frame);
            uint c = SpriteBank.Pack(SpikeColour), k = 0x1B1426FFu;
            string rows = ".#." + ".#." + "###" + "###" + "#k#";
            var px = new uint[15];
            for (int i = 0; i < 15; i++) px[i] = rows[i] == '#' ? c : rows[i] == 'k' ? k : 0u;
            return _sprites.FromPixels("spike_code", 3, 5, px);
        }

        private void MarkUsedTrap(Pos cell, string trapId, uint[] trap)
        {
            if (_usedTraps.ContainsKey(cell)) return;
            uint used = SpriteBank.Pack(UsedTrap);
            var px = new uint[trap.Length];
            for (int i = 0; i < trap.Length; i++)
            {
                int x = i % CellPixels, y = i / CellPixels;
                bool crack = x == y && x >= 4 && x <= 11;   // a 1 ap crack line across the picture
                px[i] = (trap[i] & 0xFF) != 0 || crack ? used : 0u;
            }
            SpriteRenderer r = NewRenderer("UsedTrap", BoardLayers.Decal + 20);
            r.sprite = _sprites.FromPixels("used_" + trapId, CellPixels, CellPixels, px);
            r.color = new Color(1f, 1f, 1f, UsedTrapAlpha);
            r.transform.localPosition = CellCenter(cell);
            _usedTraps[cell] = r;
        }

        // ------------------------------------------------------------------ P-36

        /// <summary>
        /// P-36 떨어짐 on a visible cell (N 0.35): the item rises and falls 8 ap over 0.27 s (8 × 4u(1 − u)), bounces 1 ap over 0.08 s,
        /// 2 puffs on landing. The pile picture of that cell waits until it lands.
        /// </summary>
        public void BeginDrop(Pos cell, Sprite item)
        {
            if (item == null || ShadeAt(cell) != CellShade.Visible) return;
            if (_drops.TryGetValue(cell, out FxSprite old)) old.Life = 0f;
            Vector2 rest = ItemRest(cell);
            bool landed = false;
            FxSprite f = AddFx("drop", item, BoardLayers.Item + 1, DropArcSeconds + DropBounceSeconds, x =>
            {
                x.Go.transform.localPosition = new Vector3(rest.x, rest.y + Mathf.Round(DropLift(x.Age) * CellPixels) / CellPixels, 0f);
                if (!landed && x.Age + 1e-5f >= DropArcSeconds)
                {
                    landed = true;
                    Particles.Burst(ParticleSpec.Puff, rest + new Vector2(0f, -0.2f), 2);
                    Ripple(cell, true);   // 066 P-44: an item landing in water rings it (+3 drops); other cells → nothing
                }
            });
            f.Cell = cell;
            f.OnEnd = () =>
            {
                if (_drops.TryGetValue(cell, out FxSprite cur) && ReferenceEquals(cur, f)) _drops.Remove(cell);
                if (World != null) SyncItems(World);
            };
            _drops[cell] = f;
            if (World != null) SyncItems(World);
        }

        /// <summary>World units above the rest place at drop age t.</summary>
        private static float DropLift(float t)
        {
            if (t < DropArcSeconds)
            {
                float u = Mathf.Clamp01(t / DropArcSeconds);
                return DropArcAp * 4f * u * (1f - u) / CellPixels;
            }
            float b = Mathf.Clamp01((t - DropArcSeconds) / DropBounceSeconds);
            return b >= 1f ? 0f : Mathf.Sin(Mathf.PI * b) / CellPixels;
        }

        private static Vector2 ItemRest(Pos cell) => (Vector2)CellCenter(cell) + new Vector2(0f, -ItemDropAp / (float)CellPixels);

        private readonly List<Pos> _itemCells = new List<Pos>();
        private readonly List<SpriteRenderer> _itemShadows = new List<SpriteRenderer>(), _itemDots = new List<SpriteRenderer>(), _itemGlows = new List<SpriteRenderer>();

        /// <summary>The P-36 decorations of item renderer <paramref name="index"/>: offset, shadow, heap dot, lamp glow; a cell whose drop is
        /// still in the air hides its picture.</summary>
        private void DecorateItem(int index, Pos cell, string itemId, int stacks)
        {
            while (_itemCells.Count <= index)
            {
                _itemCells.Add(default);
                _itemShadows.Add(null);
                _itemDots.Add(null);
                _itemGlows.Add(null);
            }
            _itemCells[index] = cell;
            SpriteRenderer sr = _items[index];
            Vector2 rest = ItemRest(cell);
            sr.transform.localPosition = new Vector3(rest.x, rest.y, 0f);
            sr.enabled = !_drops.ContainsKey(cell);
            Sprite s = sr.sprite;
            float h = s != null ? s.rect.height / s.pixelsPerUnit : 10f / CellPixels;
            float w = s != null ? s.rect.width / s.pixelsPerUnit : 10f / CellPixels;
            if (_itemShadows[index] == null)
            {
                SpriteRenderer shadow = NewRenderer("ItemShadow", BoardLayers.Item - 1);
                shadow.sprite = _sprites.Pattern("item_shadow", 10, 3, "..######..##########..######..");
                shadow.color = new Color(0f, 0f, 0f, 0.4f);
                _itemShadows[index] = shadow;
            }
            SpriteRenderer sh = _itemShadows[index];
            sh.transform.localPosition = new Vector3(rest.x, rest.y - h / 2f - 2.5f / CellPixels, 0f);
            sh.enabled = sr.enabled && sr.gameObject.activeSelf;
            if (_itemDots[index] == null)
            {
                SpriteRenderer dot = NewRenderer("HeapDot", BoardLayers.Item + 2);
                var px = new uint[16];
                for (int i = 0; i < 16; i++)
                {
                    int x = i % 4, y = i / 4;
                    px[i] = x >= 1 && x <= 2 && y >= 1 && y <= 2 ? SpriteBank.Pack(HeapDot) : 0x1B1426FFu;
                }
                dot.sprite = _sprites.FromPixels("heap_dot", 4, 4, px);
                _itemDots[index] = dot;
            }
            SpriteRenderer d = _itemDots[index];
            d.transform.localPosition = new Vector3(rest.x + w / 2f, rest.y + h / 2f, 0f);
            d.enabled = sr.enabled && stacks >= 2;
            bool lamp = itemId == "revival_lamp";
            if (lamp && _itemGlows[index] == null)
            {
                SpriteRenderer glow = NewRenderer("LampGlow", BoardLayers.Item - 2);
                glow.sprite = DiscSprite(10);
                _itemGlows[index] = glow;
            }
            if (_itemGlows[index] != null)
            {
                SpriteRenderer g = _itemGlows[index];
                g.transform.localPosition = new Vector3(rest.x, rest.y, 0f);
                g.enabled = lamp && sr.enabled;
                g.color = new Color(LampGlow.r / 255f, LampGlow.g / 255f, LampGlow.b / 255f, 0.15f + 0.30f * Ease.Pulse(_boardClock, LampPulseSeconds));
            }
        }

        private void HideItemDecor(int index)
        {
            if (index >= _itemCells.Count) return;
            if (_itemShadows[index] != null) _itemShadows[index].enabled = false;
            if (_itemDots[index] != null) _itemDots[index].enabled = false;
            if (_itemGlows[index] != null) _itemGlows[index].enabled = false;
        }

        private Sprite DiscSprite(int radius)
        {
            int n = 2 * radius + 1;
            var px = new uint[n * n];
            for (int y = 0; y < n; y++)
            {
                for (int x = 0; x < n; x++)
                {
                    int dx = x - radius, dy = y - radius;
                    px[y * n + x] = dx * dx + dy * dy <= radius * radius ? 0xFFFFFFFFu : 0u;
                }
            }
            return _sprites.FromPixels("disc" + radius, n, n, px);
        }

        // ------------------------------------------------------------------ P-37 front leaves

        private void SyncLeaves(World w)
        {
            _leafSeen.Clear();
            FloorState f = w.Floor;
            string palette = PaletteOf(w);
            for (int i = 0; i < _cellSig.Length; i++)
            {
                Pos p = f.Grid.PosOf(i);
                if (f.Grid[p] != Tile.TallGrass) continue;
                CellShade shade = ShadeAt(p);
                if (shade == CellShade.Unknown) continue;
                _leafSeen.Add(p);
                if (!_leaves.TryGetValue(p, out SpriteRenderer r))
                {
                    r = NewRenderer("FrontLeaves", LeafOrder(p));
                    _leaves[p] = r;
                }
                r.enabled = true;
                r.color = Color.white;   // 066: remembered leaves are drawn as is (the fog darkens them) and do not sway
                DrawLeaves(p, r, palette, shade == CellShade.Visible);
            }
            var gone = new List<Pos>();
            foreach (KeyValuePair<Pos, SpriteRenderer> kv in _leaves)
            {
                if (!_leafSeen.Contains(kv.Key)) gone.Add(kv.Key);
            }
            foreach (Pos p in gone)
            {
                UnityEngine.Object.Destroy(_leaves[p].gameObject);
                _leaves.Remove(p);
                _leafFade.Remove(p);
                _leafPush.Remove(p);
            }
        }

        /// <summary>P-37 sway frame: 2 frames, 0.60 s each, phase = the cell hash.</summary>
        private int LeafFrame(Pos p)
        {
            if (ShadeAt(p) != CellShade.Visible) return 0;
            uint hsh = (uint)(p.X * 73856093) ^ (uint)(p.Y * 19349663);
            float phase = (hsh % 1000u) / 1000f * 2f * LeafSwaySeconds;
            return ((int)Math.Floor((_boardClock + phase) / LeafSwaySeconds)) % 2;
        }

        /// <summary>
        /// Ruling E-3 (review 066 R-9): the leaves of row y share the creature order of row y (<c>Creature + 1 + y</c>) and sit nearer than
        /// every actor (<see cref="LeafZ"/>) — in front of that row's creatures, behind the rows further down (drawn later), so the lifted
        /// head and the HP bar of a creature south of tall grass are never covered.
        /// </summary>
        private static int LeafOrder(Pos p) => BoardLayers.Creature + 1 + Mathf.Clamp(p.Y, 0, 98);

        /// <summary>The leaves' depth: nearer than any actor (<c>ActorZ</c> ≥ −1.6383), so they win the tie in their row's order.</summary>
        private const float LeafZ = -2f;

        private void DrawLeaves(Pos p, SpriteRenderer r, string palette, bool visible)
        {
            int frame = visible ? LeafFrame(p) : 0;
            r.sprite = CachedLeafSprite(palette, p, frame);
            Vector2 push = _leafPush.TryGetValue(p, out Vector2 v) ? v : Vector2.zero;
            r.transform.localPosition = new Vector3(p.X + 0.5f + push.x / CellPixels, -p.Y - 1f + FrontLeafRows / 2f / CellPixels, LeafZ);
            if (_leafFade.TryGetValue(p, out float age))
            {
                Color c = r.color;
                c.a = Mathf.Clamp01(1f - age / TrampleSeconds);
                r.color = c;
            }
        }

        /// <summary>P-46 (tests): the front-leaf variant of a tall grass cell — the cell's grass variant (<see cref="Autotile.GrassVariant"/>).</summary>
        public int FrontLeafVariant(Pos cell) => Autotile.GrassVariant(Autotile.CellHash(_runSeed, _floor != null ? _floor.Number : 0, cell.X, cell.Y));

        // 088 (CODING_CONVENTION §3): the front-leaf pictures drawn every frame, kept per grass variant (0 / 1) and sway frame (0 / 1)
        // of the palette in use — LeafSprite builds its key strings and pixel arrays on every call. The picture depends only on those
        // three (the bank caches it by a name made of them). The board's bank is fixed (constructor); a torn-down sprite (Unity null,
        // SpriteBank.Destroy) is made again.
        private readonly Sprite[] _leafArt = new Sprite[4];
        private string _leafArtPalette;

        private Sprite CachedLeafSprite(string palette, Pos p, int frame)
        {
            int variant = FrontLeafVariant(p);
            if (variant < 0 || variant > 1 || frame < 0 || frame > 1) return LeafSprite(palette, p, frame);
            if (!string.Equals(palette, _leafArtPalette, StringComparison.Ordinal))
            {
                Array.Clear(_leafArt, 0, _leafArt.Length);
                _leafArtPalette = palette;
            }
            int slot = variant * 2 + frame;
            if (_leafArt[slot] == null) _leafArt[slot] = LeafSprite(palette, p, frame);
            return _leafArt[slot];
        }

        /// <summary>The front-leaf picture's bottom <see cref="FrontLeafRows"/> rows: 069's <c>grass_front_&lt;v&gt;</c> (v = the cell's grass
        /// variant, P-46; 2 frames), else the bottom 8 rows of the cell's tall grass picture (frame 1 shifted 1 ap right).</summary>
        private Sprite LeafSprite(string palette, Pos p, int frame)
        {
            int variant = FrontLeafVariant(p);
            string key = SpriteKeys.Tile(palette, "grass_front_" + variant);
            string grass = variant == 1 && _sprites.Has(SpriteKeys.Tile(palette, "grass_tall_1")) ? "grass_tall_1" : "grass_tall";
            string name = "leaves_" + (_sprites.Has(key) ? key : palette + "_" + grass + "_fallback") + "_" + frame;
            uint[] src;
            int w, h;
            if (_sprites.Has(key))
            {
                src = _sprites.RenderPixels(key, frame, out w, out h);
            }
            else
            {
                uint[] tall = grass == "grass_tall" ? LegacyTile(grass, Tile.TallGrass, false, 0) : PiecePixels(grass, CellPixels);
                w = CellPixels;
                h = FrontLeafHeight;
                src = new uint[w * h];
                for (int y = 0; y < h; y++)
                {
                    for (int x = 0; x < w; x++) src[y * w + x] = tall[(CellPixels - h + y) * CellPixels + ((x - frame + CellPixels) % CellPixels)];
                }
            }
            if (src == null || w <= 0 || h < FrontLeafRows) return null;
            var px = new uint[w * FrontLeafRows];
            Array.Copy(src, (h - FrontLeafRows) * w, px, 0, px.Length);
            return _sprites.FromPixels(name, w, FrontLeafRows, px);
        }

        /// <summary>P-37: a creature entering a tall grass cell pushes its leaves 1 ap that way for 0.15 s.</summary>
        private void PushLeaves(Pos to, Pos from)
        {
            if (!_leaves.ContainsKey(to)) return;
            _leafPush[to] = new Vector2(Math.Sign(to.X - from.X), 0f);
            _leafPushAge[to] = 0f;
        }

        private readonly Dictionary<Pos, float> _leafPushAge = new Dictionary<Pos, float>();

        // 088 (CODING_CONVENTION §3): TickTerrainFx's cell lists, cleared and refilled every frame instead of made anew.
        private readonly List<Pos> _doorsDone = new List<Pos>(), _fxCells = new List<Pos>();

        private void TickTerrainFx(float dt)
        {
            _boardClock += dt;
            List<Pos> done = _doorsDone;
            done.Clear();
            foreach (KeyValuePair<Pos, DoorAnim> kv in _doors)
            {
                DoorAnim d = kv.Value;
                if (d.Fresh) d.Fresh = false;
                else d.Age += dt;
                if (d.Age + 1e-5f >= DoorSeconds) done.Add(kv.Key);
                else DrawDoor(d);
            }
            foreach (Pos p in done)
            {
                UnityEngine.Object.Destroy(_doors[p].R.gameObject);
                _doors.Remove(p);
            }
            done.Clear();
            for (int i = _rings.Count - 1; i >= 0; i--)
            {
                BoxRing r = _rings[i];
                if (r.Fresh) r.Fresh = false;
                else r.Age += dt;
                if (r.Age + 1e-5f >= r.Delay + r.Seconds)
                {
                    foreach (SpriteRenderer s in r.Sides)
                    {
                        s.gameObject.SetActive(false);
                        _ringPool.Add(s);
                    }
                    _rings.RemoveAt(i);
                    continue;
                }
                DrawRing(r);
            }
            // The keys are copied first (a dictionary cannot change while it is enumerated); foreach over Keys, not AddRange, which
            // makes a temporary array in Unity's class library.
            List<Pos> cells = _fxCells;
            cells.Clear();
            foreach (Pos p in _leafFade.Keys) cells.Add(p);
            foreach (Pos p in cells) _leafFade[p] = _leafFade[p] + dt;
            cells.Clear();
            foreach (Pos p in _leafPushAge.Keys) cells.Add(p);
            foreach (Pos p in cells)
            {
                float age = _leafPushAge[p] + dt;
                if (age >= LeafPushSeconds)
                {
                    _leafPushAge.Remove(p);
                    _leafPush.Remove(p);
                }
                else _leafPushAge[p] = age;
            }
            cells.Clear();
            if (World?.Floor != null && _leaves.Count > 0)
            {
                string palette = PaletteOf(World);
                foreach (KeyValuePair<Pos, SpriteRenderer> kv in _leaves)
                {
                    if (kv.Value.enabled) DrawLeaves(kv.Key, kv.Value, palette, ShadeAt(kv.Key) == CellShade.Visible);
                }
            }
            for (int i = 0; i < _itemsShown && i < _itemGlows.Count; i++)
            {
                SpriteRenderer g = _itemGlows[i];
                if (g != null && g.enabled)
                    g.color = new Color(LampGlow.r / 255f, LampGlow.g / 255f, LampGlow.b / 255f, 0.15f + 0.30f * Ease.Pulse(_boardClock, LampPulseSeconds));
            }
        }

        private void DrawDoor(DoorAnim d)
        {
            if (d.Age < DoorHalfSeconds - 1e-5f)
            {
                d.Phase = DoorPhase.Half;
                d.R.sprite = d.Half;
            }
            else
            {
                d.Phase = d.Open ? DoorPhase.Open : DoorPhase.Closed;
                d.R.sprite = d.Open ? d.Opened : d.Closed;
            }
        }

        /// <summary>066: the oriented door picture of a door cell (P-43) in a state (0 closed, 1 half, 2 open) as a sprite, cached per palette,
        /// piece and the cell's shadow / grid; a missing half picture → null.</summary>
        private Sprite DoorSprite(Pos cell, int state)
        {
            uint[] px = DoorPicture(cell, state);
            if (px == null) return null;
            uint h = 2166136261u;
            foreach (uint c in px) h = unchecked((h ^ c) * 16777619u);
            return _sprites.FromPixels("door_" + _palette + "_" + state + "_" + h.ToString("x8"), CellPixels, CellPixels, px);
        }

        private Sprite OwnedSprite(uint[] px, out Texture2D tex)
        {
            tex = new Texture2D(CellPixels, CellPixels, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave,
            };
            var colors = new Color32[px.Length];
            for (int y = 0; y < CellPixels; y++)
            {
                for (int x = 0; x < CellPixels; x++) colors[(CellPixels - 1 - y) * CellPixels + x] = SpriteBank.Unpack(px[y * CellPixels + x]);
            }
            tex.SetPixels32(colors);
            tex.Apply(false);
            Sprite s = Sprite.Create(tex, new Rect(0, 0, CellPixels, CellPixels), new Vector2(0.5f, 0.5f), CellPixels);
            s.hideFlags = HideFlags.HideAndDontSave;
            return s;
        }

        private void AddRing(string tag, Pos cell, Vector2 centre, int fromAp, int toAp, float alphaFrom, float alphaTo, float delay, float seconds, Color32 colour)
        {
            var r = new BoxRing
            {
                Tag = tag,
                Cell = cell,
                Centre = centre,
                FromAp = fromAp,
                ToAp = toAp,
                AlphaFrom = alphaFrom,
                AlphaTo = alphaTo,
                Delay = delay,
                Seconds = seconds,
                Colour = colour,
                Fresh = true,
                Sides = new SpriteRenderer[4],
            };
            for (int i = 0; i < 4; i++)
            {
                SpriteRenderer s;
                if (_ringPool.Count > 0)
                {
                    s = _ringPool[_ringPool.Count - 1];
                    _ringPool.RemoveAt(_ringPool.Count - 1);
                    s.gameObject.SetActive(true);
                }
                else
                {
                    s = NewRenderer("Ring", BoardLayers.Effect + 6);
                    s.sprite = Pixel();
                }
                r.Sides[i] = s;
            }
            _rings.Add(r);
            DrawRing(r);
        }

        private static void DrawRing(BoxRing r)
        {
            float t = r.Age - r.Delay;
            bool on = t >= -1e-5f;
            float u = Mathf.Clamp01(t / r.Seconds);
            int size = Mathf.RoundToInt(r.FromAp + (r.ToAp - r.FromAp) * u);
            r.Alpha = on ? r.AlphaFrom + (r.AlphaTo - r.AlphaFrom) * u : 0f;
            r.Size = size;
            r.Started = on;
            float half = size / 2f / CellPixels, ap = 1f / CellPixels;
            var c = new Color(r.Colour.r / 255f, r.Colour.g / 255f, r.Colour.b / 255f, r.Alpha);
            Place(r.Sides[0], r.Centre.x, r.Centre.y + half - ap / 2f, size, 1);
            Place(r.Sides[1], r.Centre.x, r.Centre.y - half + ap / 2f, size, 1);
            Place(r.Sides[2], r.Centre.x - half + ap / 2f, r.Centre.y, 1, Math.Max(0, size - 2));
            Place(r.Sides[3], r.Centre.x + half - ap / 2f, r.Centre.y, 1, Math.Max(0, size - 2));

            void Place(SpriteRenderer s, float x, float y, int w, int h)
            {
                s.transform.localPosition = new Vector3(x, y, 0f);
                s.transform.localScale = new Vector3(w, h, 1f);
                s.color = c;
                s.enabled = on && w > 0 && h > 0;
            }
        }

        /// <summary>A new floor: the used-trap marks go; overlays of the old floor too.</summary>
        private void ClearTerrainFx(bool newFloor)
        {
            foreach (DoorAnim d in _doors.Values) UnityEngine.Object.Destroy(d.R.gameObject);
            _doors.Clear();
            _fades.Clear();
            foreach (BoxRing r in _rings)
            {
                foreach (SpriteRenderer s in r.Sides)
                {
                    s.gameObject.SetActive(false);
                    _ringPool.Add(s);
                }
            }
            _rings.Clear();
            _drops.Clear();
            _leafFade.Clear();
            _leafPush.Clear();
            _leafPushAge.Clear();
            if (!newFloor) return;
            foreach (SpriteRenderer r in _usedTraps.Values) UnityEngine.Object.Destroy(r.gameObject);
            _usedTraps.Clear();
            foreach (SpriteRenderer r in _leaves.Values) UnityEngine.Object.Destroy(r.gameObject);
            _leaves.Clear();
        }

        private sealed class DoorAnim
        {
            public Pos Cell;
            public bool Open, Fresh;
            public float Age;
            public DoorPhase Phase;
            public Sprite Closed, Half, Opened;
            public SpriteRenderer R;
        }

        private sealed class BoxRing
        {
            public string Tag;
            public Pos Cell;
            public Vector2 Centre;
            public int FromAp, ToAp, Size;
            public float AlphaFrom, AlphaTo, Alpha, Delay, Seconds, Age;
            public bool Fresh, Started;
            public Color32 Colour;
            public SpriteRenderer[] Sides;
        }
    }
}
