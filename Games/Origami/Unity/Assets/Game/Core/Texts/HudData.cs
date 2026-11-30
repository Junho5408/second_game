using System.Collections.Generic;
using System.Collections.ObjectModel;
using Origami.Core.Run;

namespace Origami.Core.Texts
{
    /// <summary>HUD values and display lines (C-370, F-013, F-016). Built by <see cref="GameTexts.Hud"/>. Immutable.</summary>
    public sealed class HudData
    {
        internal HudData(int day, int money, int sheetsLeft, string popularName, string popularBookId, QuotaInfo nextQuota,
            bool isBoss, int bossSheetsLeft, int bossLamps, int bossHp, List<string> lines)
        {
            Day = day;
            Money = money;
            SheetsLeft = sheetsLeft;
            PopularName = popularName;
            PopularBookId = popularBookId;
            NextQuota = nextQuota;
            IsBoss = isBoss;
            BossSheetsLeft = bossSheetsLeft;
            BossLamps = bossLamps;
            BossHp = bossHp;
            Lines = new ReadOnlyCollection<string>(lines.ToArray());
        }

        public int Day { get; }
        public int Money { get; }
        public int SheetsLeft { get; }

        /// <summary>[T5 뜻] Today's popular book title "「…」"; "" on day 13.</summary>
        public string PopularName { get; }

        /// <summary>[T5] Today's popular book; null on day 13.</summary>
        public string PopularBookId { get; }

        /// <summary>[T5] Next quota (R-022); null on day 13.</summary>
        public QuotaInfo NextQuota { get; }

        /// <summary>[T6] Mode Boss (the boss night is on); false otherwise (also after the end).</summary>
        public bool IsBoss { get; }

        /// <summary>[T6] Boss sheets left (F-016 HUD: shown instead of the money); 0 when not <see cref="IsBoss"/>.</summary>
        public int BossSheetsLeft { get; }

        /// <summary>[T6] Lit lamps 0..3; 0 when not <see cref="IsBoss"/>.</summary>
        public int BossLamps { get; }

        /// <summary>[T6] Boss HP 0..12 (= paper pieces on the window frame); 0 when not <see cref="IsBoss"/>.</summary>
        public int BossHp { get; }

        /// <summary>C-370 "Hud(s).Lines" rows (see <see cref="GameTexts.Hud"/>).</summary>
        public IReadOnlyList<string> Lines { get; }
    }
}
