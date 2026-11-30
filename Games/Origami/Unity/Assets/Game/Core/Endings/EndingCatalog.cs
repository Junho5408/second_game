using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace Origami.Core.Endings
{
    /// <summary>The 4 v3 endings in priority order (C-335, D-335 = GAME_RULES R-018 table = CONTENT §8).</summary>
    public static class EndingCatalog
    {
        /// <summary>Epilogue line added to GOOD/TRUE when final money ≥ <c>RuleConstants.EpilogueMoney</c>.</summary>
        public const string EpilogueText = "공방의 등불은 그 뒤로도 꺼지지 않았다.";

        private static readonly EndingDefinition[] EndingArray =
        {
            new EndingDefinition(EndingIds.Debt, 1, "빚",
                "그날 밤 등불이 꺼졌다. 아침, 판매대 위에 처음 보는 종이 인형이 놓였다.", RetryKind.Chapter),
            new EndingDefinition(EndingIds.FoldedNight, 2, "접힌 밤",
                "마지막 등불이 꺼졌다. 당신은 용의 마지막 주름이 되었다.", RetryKind.LastNight),
            new EndingDefinition(EndingIds.RisingDragon, 3, "날아오른 용",
                "용이 날개를 펴고 달 속으로 날아갔다. 새벽, 열린 문 앞에 스승이 서 있었다.", RetryKind.None),
            new EndingDefinition(EndingIds.Dawn, 4, "새벽",
                "펼쳐진 종이 위에 스승의 글씨가 남았다. \"고맙다. 이제 네 공방이다.\" 문이 열렸다.", RetryKind.None),
        };

        private static readonly IReadOnlyList<EndingDefinition> EndingList = new ReadOnlyCollection<EndingDefinition>(EndingArray);

        /// <summary>Priority order: BAD-1, BAD-2, TRUE, GOOD (read-only).</summary>
        public static IReadOnlyList<EndingDefinition> Endings => EndingList;

        /// <summary>The ending, or null for null/unknown IDs (Ordinal).</summary>
        public static EndingDefinition Find(string id)
        {
            if (id == null) return null;
            foreach (var e in EndingArray)
                if (string.Equals(e.Id, id, StringComparison.Ordinal)) return e;
            return null;
        }
    }
}
