using System;
using System.Collections.Generic;
using SpiritDepths.Core.Content;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Session;
using SpiritDepths.Core.State;
using SpiritDepths.Runtime.Fx;

namespace SpiritDepths.Runtime.Gameplay
{
    /// <summary>
    /// P-22 / F-029 5 boss banners (IC-21i, 062): which banner a step shows after its playback — defeat &gt; phase 2 &gt; wake, one per
    /// step — and the banner values (P-22 table) with the CONTENT §16.4 texts. The bellcrab defeat (the run's victory) is the victory
    /// stage's banner (<see cref="FinalDefeat"/>), so <see cref="For"/> returns null for it — and for any other run-ending step (a lost
    /// run's StepFinished comes at the end of the P-23 stage, over the result screen; review 062 R-3).
    /// </summary>
    public static class BossBanners
    {
        public const string WakeKind = "boss_wake", PhaseKind = "boss_phase", DefeatKind = "boss_defeat", FinalKind = "boss_final", DefeatedKind = "defeat";

        /// <summary>CONTENT §16.4 big lines that are not the boss name.</summary>
        public const string PhaseTitle = "기세가 바뀌었어요!";

        private static readonly Dictionary<string, string[]> Texts = new Dictionary<string, string[]>(StringComparer.Ordinal)
        {
            // wake small, phase small, defeat big, defeat small
            ["moundmother"] = new[]
            {
                "흙둔덕이 꿈틀! 둔덕어미가 눈을 떴어요.", "둔덕어미가 새끼 흙강아지들을 불러요!", "잠잠해졌어요", "둔덕어미가 얌전해졌어요. 아래로 길이 열렸어요.",
            },
            ["bellcrab"] = new[]
            {
                "데엥— 금 간 종이 울려요. 벼락종게가 깨어났어요!", "종이 붉게 달아올랐어요! 이제 불의 기운이에요.", "빛샘이 깨어나요", "벼락종게가 무거운 종을 내려놓았어요.",
            },
        };

        /// <summary>
        /// The boss banner of a played step, or null: a step that ends the run (<c>RunEnded</c>, victory or defeat) → null; else a
        /// <c>BossDefeated</c> → defeat, else a <c>BossPhaseChanged</c> → phase 2, else a boss's first wake
        /// (<see cref="ClipPlanner.IsBossWake"/>) → wake.
        /// </summary>
        public static BannerSpec For(StepResult r, World w, ContentDb db)
        {
            if (r == null) return null;
            db = db ?? w?.Content;
            BossDefeatedEvent defeat = null;
            BossPhaseChangedEvent phase = null;
            int wake = 0;
            bool ended = false;
            foreach (GameEvent e in r.Events)
            {
                switch (e)
                {
                    case BossDefeatedEvent d:
                        defeat = d;
                        break;
                    case BossPhaseChangedEvent p:
                        phase = p;
                        break;
                    case RunEndedEvent _:
                        ended = true;
                        break;
                    case AiStateChangedEvent ai when wake == 0 && ClipPlanner.IsBossWake(e, w):
                        wake = ai.Id;
                        break;
                }
            }
            if (ended) return null;
            if (defeat != null) return Defeat(db, defeat.SpeciesId);
            if (phase != null) return Phase(db, SpeciesOf(w, phase.BossId));
            if (wake != 0) return Wake(db, SpeciesOf(w, wake));
            return null;
        }

        /// <summary>P-22 wake: big = the boss's content name, #FFE9A8 → #E8B04A, small #F4F1E8, tint #000000, 0.30 / 1.50 / 0.40.</summary>
        public static BannerSpec Wake(ContentDb db, string speciesId) => new BannerSpec
        {
            Kind = WakeKind,
            Title = Name(db, speciesId),
            Lines = Small(speciesId, 0),
            TitleTop = FxColors.Hex(0xFFE9A8),
            TitleBottom = FxColors.Hex(0xE8B04A),
            LineColor = FxColors.Hex(0xF4F1E8),
            Tint = FxColors.Hex(0x000000),
            In = 0.30f,
            Hold = 1.50f,
            Out = 0.40f,
        };

        /// <summary>P-22 phase 2: #FF8A6A → #E0402E, small #FFD0C0, tint #E8402E, 0.20 / 1.00 / 0.30 (1.50 ≤ F-018 AC-14).</summary>
        public static BannerSpec Phase(ContentDb db, string speciesId) => new BannerSpec
        {
            Kind = PhaseKind,
            Title = PhaseTitle,
            Lines = Small(speciesId, 1),
            TitleTop = FxColors.Hex(0xFF8A6A),
            TitleBottom = FxColors.Hex(0xE0402E),
            LineColor = FxColors.Hex(0xFFD0C0),
            Tint = FxColors.Hex(0xE8402E),
            In = 0.20f,
            Hold = 1.00f,
            Out = 0.30f,
        };

        /// <summary>P-22 moundmother defeat: #FFFFFF → #FFE08A, small #F4F1E8, tint #FFFFFF, 0.30 / 2.50 / 0.50.</summary>
        public static BannerSpec Defeat(ContentDb db, string speciesId) => new BannerSpec
        {
            Kind = DefeatKind,
            Title = Text(speciesId, 2) ?? Name(db, speciesId),
            Lines = Small(speciesId, 3),
            TitleTop = FxColors.Hex(0xFFFFFF),
            TitleBottom = FxColors.Hex(0xFFE08A),
            LineColor = FxColors.Hex(0xF4F1E8),
            Tint = FxColors.Hex(0xFFFFFF),
            In = 0.30f,
            Hold = 2.50f,
            Out = 0.50f,
        };

        /// <summary>P-22 bellcrab defeat — the victory stage's banner (Stage: no input): 0.30 / 1.50 / 0.50 (2.30).</summary>
        public static BannerSpec FinalDefeat(ContentDb db, string speciesId)
        {
            BannerSpec s = Defeat(db, speciesId ?? "bellcrab");
            s.Kind = FinalKind;
            s.Hold = 1.50f;
            s.Stage = true;
            return s;
        }

        private static string SpeciesOf(World w, int id) => w?.Get(id)?.SpeciesId;

        private static string Name(ContentDb db, string speciesId) =>
            speciesId != null && db != null && db.TryGetSpecies(speciesId, out SpeciesDef d) ? d.Name : speciesId ?? "?";

        private static string Text(string speciesId, int i) =>
            speciesId != null && Texts.TryGetValue(speciesId, out string[] t) ? t[i] : null;

        private static IReadOnlyList<string> Small(string speciesId, int i)
        {
            string t = Text(speciesId, i);
            return t != null ? new[] { t } : new string[0];
        }
    }
}
