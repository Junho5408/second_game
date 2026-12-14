using System;
using System.Collections.Generic;
using System.Globalization;
using SpiritDepths.Core.Content;
using SpiritDepths.Core.Media;
using SpiritDepths.Core.Session;
using SpiritDepths.Core.State;
using SpiritDepths.Runtime.Fx;
using SpiritDepths.Runtime.Systems;
using UnityEngine;

namespace SpiritDepths.Runtime.UI
{
    /// <summary>
    /// The P-25 victory screen (062, order 100, <see cref="ScreenId.Victory"/>): the full-screen gradient #1A1630 → #3A2440, the restored
    /// spring (<c>illust_spring_restored</c>; before the picture a #FFE8B0 disc r 20 with rings 28 / 36 / 44), its glow (r 56, alpha
    /// 0.20 ↔ 0.40 Pulse 3.0 s), the light rings (one every 2.0 s, r 36 → 120 over 2.0 s, alpha 0.5 → 0), the rising drops (one every
    /// 0.12 s), the party (hero + the allies of that moment, 2 up/ap, centre y 116, 40 up apart), the title and three story lines
    /// (CONTENT §16.6), the record board (<see cref="UiLayout.Victory"/>) and the two buttons (clickable from alpha 0.9 = 6.68 s).
    /// <para>Times come from <see cref="TransitionDirector.VictoryTime"/> (0 = the bellcrab banner; the scene starts at 2.40 s). A won run
    /// attached directly (tests, ShotTour) shows the end state.</para>
    /// </summary>
    public sealed class VictoryScreen : IUiLayer
    {
        public const string Title = "빛샘이 다시 빛나요!";

        public static readonly IReadOnlyList<string> Story = Array.AsReadOnly(new[]
        {
            "벼락종게가 비켜서자 빛샘이 따스하게 차올랐어요.", "숲의 정령들 몸에도 하나둘 빛이 돌아와요.", "작은 빛 하나가 해냈어요. 함께한 친구들 덕분이에요.",
        });

        public const string FirstWin = "첫 승리예요! 축하해요!";

        public const string SpringKey = "illust_spring_restored";

        public const string BackName = "victory-back", SpringName = "victory-spring", GlowName = "victory-glow", RingName = "victory-ring-",
                            DropName = "victory-drop-", PartyName = "victory-party-", TitleName = "victory-title", StoryName = "victory-story-";

        /// <summary>P-25 scene times (s, from the scene start = director 2.40 s).</summary>
        public const float RingEvery = 2.0f, RingSeconds = 2.0f, RingFrom = 36f, RingTo = 120f, RingAlpha = 0.5f, DropEvery = 0.12f,
                           DropSeconds = 1.5f, DropSpeed = 12f, GlowPeriod = 3.0f;

        /// <summary>P-25 times from the stage start.</summary>
        public const float TitleAt = 3.60f, TitleSeconds = 0.60f, StoryAt = 4.20f, StoryStep = 0.30f, StorySeconds = 0.40f, BoardAt = 5.40f,
                           BoardSeconds = 0.20f, BoardLinesAt = 5.60f, BoardLineStep = 0.08f, BoardLineSeconds = 0.30f;

        private static readonly Color32 Top = FxColors.Hex(0x1A1630), Bottom = FxColors.Hex(0x3A2440), Glow = FxColors.Hex(0xFFE8B0),
                                         DropColor = FxColors.Hex(0xFFF4C8), TitleColor = FxColors.Hex(0xFFFFFF), StoryColor = FxColors.Hex(0xF4F1E8),
                                         WinsColor = FxColors.Hex(0xFFE9A8);

        private readonly AppServices _s;
        private readonly ScreenFlow _flow;

        public VictoryScreen(AppServices services, ScreenFlow flow)
        {
            _s = services;
            _flow = flow;
        }

        public int Order => 100;

        public bool Visible => _flow.Current == ScreenId.Victory && _s.Host?.Session != null && _s.ContentErrors.Count == 0;

        /// <summary>Seconds since the stage start (+∞ = the end state).</summary>
        public float Time => _s.Transitions != null ? _s.Transitions.VictoryTime : float.PositiveInfinity;

        /// <summary>Seconds since the scene start (2.40 s); the end state → 60 s (rings and drops keep running in a fixed pose).</summary>
        public float SceneTime
        {
            get
            {
                float t = Time;
                return float.IsPositiveInfinity(t) ? 60f : Mathf.Max(0f, t - TransitionDirector.VictoryAt);
            }
        }

        /// <summary>The light rings at scene time <paramref name="s"/>: (radius up, rounded; alpha), oldest first.</summary>
        public static IReadOnlyList<(int Radius, float Alpha)> RingsAt(float s)
        {
            var list = new List<(int, float)>();
            if (s < 0f) return list;
            int newest = (int)Mathf.Floor(s / RingEvery + 1e-4f);
            for (int k = Math.Max(0, newest - 1); k <= newest; k++)
            {
                float age = s - k * RingEvery;
                if (age < -1e-4f || age >= RingSeconds) continue;
                float p = Mathf.Clamp01(age / RingSeconds);
                list.Add((Mathf.RoundToInt(RingFrom + (RingTo - RingFrom) * p), RingAlpha * (1f - p)));
            }
            return list;
        }

        /// <summary>062 (review W-5, IC-21l ③): ring textures come in <see cref="RingTextureStep"/> up steps from <see cref="RingFrom"/>
        /// to <see cref="RingTo"/>, all made on the scene's first frame; a ring of another radius scales the nearest one (its Rect).</summary>
        public const int RingTextureStep = 12;

        /// <summary>The texture radius used to draw a ring of <paramref name="radius"/> up.</summary>
        public static int RingTextureRadius(int radius)
        {
            int from = (int)RingFrom, to = (int)RingTo;
            int k = Mathf.RoundToInt((radius - from) / (float)RingTextureStep);
            return Mathf.Clamp(from + k * RingTextureStep, from, to);
        }

        private static void WarmRings(ColorSprites sw)
        {
            for (int r = (int)RingFrom; r <= (int)RingTo; r += RingTextureStep) sw.Circle(r, Glow, true);
        }

        /// <summary>The rings now (tests).</summary>
        public IReadOnlyList<(int Radius, float Alpha)> Rings => RingsAt(SceneTime);

        /// <summary>The board lines (CONTENT §16.6): party, records 1–4, wins.</summary>
        public static string[] BoardLines(World w, Profile p)
        {
            ContentDb db = w.Content;
            var party = new List<string>();
            if (w.Hero != null) party.Add(Name(db, w.Hero.SpeciesId));
            else party.Add(Name(db, w.Run.StarterId));
            foreach (Creature c in w.Allies) party.Add(Name(db, c.SpeciesId));
            Creature hero = w.Hero;
            int floor = Math.Max(w.Run.MaxFloorReached, w.Floor != null ? w.Floor.Number : 0);
            int wins = p != null ? p.WinsOf(w.Run.StarterId) : 1;
            int total = p != null ? p.Wins : 1;
            return new[]
            {
                "함께한 정령: " + string.Join(" · ", party),
                "도달 층 " + floor.ToString(CultureInfo.InvariantCulture) + "층",
                "주인공 " + (hero != null ? Name(db, hero.SpeciesId) + " Lv " + hero.Level.ToString(CultureInfo.InvariantCulture) : Name(db, w.Run.StarterId)),
                "총 시각 " + w.Now,
                "시드 " + w.Run.Seed.ToString(CultureInfo.InvariantCulture),
                total <= 1 ? FirstWin : Name(db, w.Run.StarterId) + " 승리 " + Math.Max(1, wins).ToString(CultureInfo.InvariantCulture) + "번째",
            };
        }

        private static string Name(ContentDb db, string speciesId) =>
            speciesId != null && db != null && db.TryGetSpecies(speciesId, out SpeciesDef d) ? d.Name : speciesId ?? "-";

        public void Build(int screenWidth, int screenHeight, IList<UiItem> into)
        {
            World w = _s.Host.Session.World;
            float t = Time;
            float s = SceneTime;
            int u = UiZoom.U(screenWidth, screenHeight);
            Vector2Int o = UiZoom.FrameOrigin(screenWidth, screenHeight);
            ColorSprites sw = _s.Swatches;
            into.Add(Icon(BackName, new Rect(0f, 0f, screenWidth, screenHeight), sw.Gradient(Top, Bottom), 1f));

            // spring, glow, rings, drops (centre (240, 60) up)
            float cx = o.x + 240f, cy = o.y + 60f;
            float glow = 0.20f + 0.20f * Ease.Pulse(s, GlowPeriod);
            into.Add(Icon(GlowName, Square(cx, cy, 56f, u), sw.Circle(56, Glow, false), glow));
            Sprite art = _s.Sprites != null && _s.Sprites.Has(SpringKey) ? _s.Sprites.Get(SpringKey) : null;
            if (art != null) into.Add(Icon(SpringName, Square(cx, cy, 32f, u), art, 1f));
            else
            {
                into.Add(Icon(SpringName, Square(cx, cy, 20f, u), sw.Circle(20, Glow, false), 1f));
                int[] radii = { 28, 36, 44 };
                float[] alphas = { 0.5f, 0.3f, 0.15f };
                for (int i = 0; i < 3; i++) into.Add(Icon(SpringName + "-ring-" + i, Square(cx, cy, radii[i], u), sw.Circle(radii[i], Glow, true), alphas[i]));
            }
            WarmRings(sw);
            IReadOnlyList<(int Radius, float Alpha)> rings = RingsAt(s);
            for (int i = 0; i < rings.Count; i++)
            {
                if (rings[i].Alpha <= 0f) continue;
                into.Add(Icon(RingName + i, Square(cx, cy, rings[i].Radius, u), sw.Circle(RingTextureRadius(rings[i].Radius), Glow, true),
                    rings[i].Alpha));
            }
            int newestDrop = (int)Mathf.Floor(s / DropEvery);
            int oldest = Math.Max(0, newestDrop - (int)Mathf.Ceil(DropSeconds / DropEvery));
            for (int k = oldest; k <= newestDrop; k++)
            {
                float age = s - k * DropEvery;
                if (age < 0f || age >= DropSeconds) continue;
                // a fixed spot per drop (no Random: the scene is a pure function of time)
                float ang = Hash(k) * 6.2831853f, rad = 60f * Mathf.Sqrt(Hash(k + 7919));
                float x = cx + Mathf.Cos(ang) * rad, y = cy + Mathf.Sin(ang) * rad - DropSpeed * age;
                into.Add(Icon(DropName + (k % 16), new Rect((x - 1f) * u, (y - 1f) * u, 2f * u, 2f * u), sw.Solid(DropColor), 1f - age / DropSeconds));
            }

            // the party (hero + allies of that moment), one row at centre y 116, 40 up apart
            var members = new List<Creature>();
            if (w.Hero != null) members.Add(w.Hero);
            members.AddRange(w.Allies);
            float first = 240f - 20f * (members.Count - 1);
            for (int i = 0; i < members.Count; i++)
            {
                float px = o.x + first + 40f * i;
                into.Add(new UiItem
                {
                    Name = PartyName + i,
                    Kind = UiItemKind.Icon,
                    Rect = new Rect((px - 16f) * u, (o.y + 116f - 16f) * u, 32f * u, 32f * u),
                    SpriteKey = SpriteKeys.Creature(members[i].SpeciesId),
                    ClickThrough = true,
                });
            }

            // title and story
            float ta = Ease.Apply(EaseKind.OutQuad, (t - TitleAt) / TitleSeconds);
            if (ta > 0f) Banner.AddText(into, TitleName, Title, screenWidth, (o.y + 152f) * u, Banner.BigUp * u, u, TitleColor, ta);
            for (int i = 0; i < Story.Count; i++)
            {
                float a = Ease.Apply(EaseKind.OutQuad, (t - (StoryAt + StoryStep * i)) / StorySeconds);
                if (a > 0f) Banner.AddText(into, StoryName + i, Story[i], screenWidth, (o.y + 174f + 12f * i) * u, Banner.LineUp * u, u, StoryColor, a);
            }

            // the record board and the buttons
            if (t + 1e-4f < BoardAt) return;
            IReadOnlyDictionary<string, Rect> r = UiLayout.Victory(screenWidth, screenHeight);
            UiItem board = UiItems.Panel(UiNames.VictoryBoard, r[UiNames.VictoryBoard], null, UiStyles.Modal);
            board.Alpha = Ease.Apply(EaseKind.OutQuad, (t - BoardAt) / BoardSeconds);
            into.Add(board);
            string[] lines = BoardLines(w, _s.Host.Profile);
            int body = UiZoom.FontPx(UiFont.Body, u);
            for (int i = 0; i < lines.Length; i++)
            {
                float a = ResultScreen.Squared(t, BoardLinesAt + BoardLineStep * i, BoardLineSeconds);
                if (a <= 0f) continue;
                into.Add(new UiItem
                {
                    Name = UiNames.VictoryLine + i,
                    Kind = UiItemKind.Label,
                    Rect = r[UiNames.VictoryLine + i],
                    Text = lines[i],
                    Style = UiStyles.Centered,
                    FontPx = body,
                    TextColor = i == lines.Length - 1 ? WinsColor : (Color32?)null,
                    Alpha = a,
                });
            }
            float ba = ResultScreen.Squared(t, TransitionDirector.VictoryButtonsAt, TransitionDirector.ButtonsSeconds);
            if (ba <= 0f) return;
            bool ready = ba + 1e-4f >= 0.9f;
            UiItem retry = UiItems.Button(UiNames.BtnRetry, r[UiNames.BtnRetry], ResultScreen.RetryText, UiStyles.Primary, _flow.ShowStarter);
            UiItem toTitle = UiItems.Button(UiNames.BtnTitle, r[UiNames.BtnTitle], ResultScreen.TitleText, UiStyles.Default, _flow.ShowTitle);
            retry.Alpha = toTitle.Alpha = ba;
            retry.Enabled = toTitle.Enabled = ready;
            into.Add(retry);
            into.Add(toTitle);
        }

        private static float Hash(int k)
        {
            unchecked
            {
                uint x = (uint)k * 2654435761u;
                x ^= x >> 15;
                x *= 2246822519u;
                x ^= x >> 13;
                return (x & 0xFFFFFF) / 16777216f;
            }
        }

        private static Rect Square(float cx, float cy, float radius, int u) =>
            new Rect((cx - radius) * u, (cy - radius) * u, (2f * radius + 1f) * u, (2f * radius + 1f) * u);

        private static UiItem Icon(string name, Rect r, Sprite sprite, float alpha) => new UiItem
        {
            Name = name,
            Kind = UiItemKind.Icon,
            Rect = r,
            Sprite = sprite,
            Alpha = alpha,
            ClickThrough = true,
        };
    }
}
