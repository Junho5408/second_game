using System;
using SpiritDepths.Core.Commands;
using SpiritDepths.Core.Content;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.State;

namespace SpiritDepths.Core.Session
{
    /// <summary>
    /// Fixed Korean texts (log, reject reasons, death causes — IC-09c, CODING_CONVENTION §1.7). IP rule (GAME_DESIGN): the only
    /// effectiveness phrases are <see cref="Strong"/> and <see cref="Weak"/>. Names come from content JSON.
    /// </summary>
    public static class Texts
    {
        public const string Strong = "상성 유리!";
        public const string Weak = "상성 불리…";
        public const string Immune = "면역";

        /// <summary>Death cause when the light ran out (R-011, R-027).</summary>
        public const string LightOut = "빛이 꺼짐";

        /// <summary>Unknown attacker / cause.</summary>
        public const string Unknown = "알 수 없음";

        /// <summary>CONTENT §16 "길이": a reject reason line fits one log line at every UI zoom — at most 27 characters
        /// (<c>string.Length</c>, spaces and punctuation included; IC-19e).</summary>
        public const int RejectMaxLength = 27;

        /// <summary>One-line reason of a rejected command (F-024 AC-03). None → empty string. Every line is at most
        /// <see cref="RejectMaxLength"/> characters (CONTENT §16 "길이", F-016 AC-17).</summary>
        public static string Reject(RejectReason r)
        {
            switch (r)
            {
                case RejectReason.None: return string.Empty;
                case RejectReason.Blocked: return "그쪽으로는 갈 수 없다.";
                case RejectReason.Icebound: return "꽁꽁 얼어서 움직일 수 없다.";
                case RejectReason.NoTarget: return "노릴 대상이 없다.";
                case RejectReason.OnCooldown: return "그 기술은 아직 다시 쓸 수 없다.";
                case RejectReason.NoMove: return "그 칸에는 기술이 없다.";
                case RejectReason.NotRecruitable: return "동료로 삼을 수 없는 상대다.";
                case RejectReason.PartyFull: return "동료가 이미 가득하다.";
                case RejectReason.BagFull: return "가방이 가득 찼다.";
                case RejectReason.NothingHere: return "여기에는 아무것도 없다.";
                case RejectReason.NotOnStairs: return "내려가는 계단 위가 아니다.";
                case RejectReason.NoPath: return "그곳으로 가는 길을 모른다.";
                case RejectReason.EnemyInSight: return "적이 깨어 있거나 바로 옆에 있어서 쉴 수 없다."; // CONTENT §16.7 (F-016 AC-17)
                case RejectReason.LearnPending: return "먼저 배울 기술을 정해야 한다.";
                case RejectReason.ItemChoicePending: return "먼저 아이템의 대상을 골라야 한다.";
                case RejectReason.RunEnded: return "모험은 이미 끝났다.";
                case RejectReason.InvalidItemTarget: return "그 대상에게는 쓸 수 없다.";
                case RejectReason.NoChoicePending: return "지금은 고를 것이 없다.";
                case RejectReason.InvalidChoice: return "고를 수 없는 선택이다.";
                case RejectReason.NotSupported: return "아직 할 수 없는 행동이다.";
                default: throw new ArgumentOutOfRangeException(nameof(r));
            }
        }

        /// <summary>
        /// R-027 death cause of the last damage (IC-09c table; the arguments are a DeathRecord's three values, AD-35):
        /// Attack/Drain → "흙강아지 · 기본 공격" (species <paramref name="sourceSpeciesId"/>'s name · move <paramref name="detailId"/>'s
        /// name), Burn → the burn status name ("그을음"), Light → <see cref="LightOut"/>, Trap → trap <paramref name="detailId"/>'s
        /// name ("가시 함정"), any other cause → the source species name. A null or unknown Id → <see cref="Unknown"/> for that part.
        /// Called by the Session's run-end announcement (the attacker may be gone by then, hence a species Id).
        /// </summary>
        /// <param name="sourceSpeciesId">Species Id of the damaging creature; may be null.</param>
        /// <param name="detailId">Move id (Attack/Drain) or trap id (Trap); may be null.</param>
        public static string DeathCause(World w, HpCause cause, string sourceSpeciesId, string detailId)
        {
            if (w == null) throw new ArgumentNullException(nameof(w));
            ContentDb db = w.Content;
            switch (cause)
            {
                case HpCause.Attack:
                case HpCause.Drain:
                    string move = detailId != null && db.TryGetMove(detailId, out MoveDef m) ? m.Name : Unknown;
                    return SpeciesNameOrUnknown(db, sourceSpeciesId) + " · " + move;
                case HpCause.Burn:
                    return db.TryGetStatus("burn", out StatusDef burn) ? burn.Name : Unknown;
                case HpCause.Light:
                    return LightOut;
                case HpCause.Trap:
                    return detailId != null && db.TryGetTrap(detailId, out TrapDef t) ? t.Name : Unknown;
                default:
                    return SpeciesNameOrUnknown(db, sourceSpeciesId);
            }
        }

        private static string SpeciesNameOrUnknown(ContentDb db, string speciesId) =>
            speciesId != null && db.TryGetSpecies(speciesId, out SpeciesDef d) ? d.Name : Unknown;

        /// <summary>
        /// Shown item name (R-023): an unidentified kind shows its assigned colour/glyph ("붉은 이슬", "별 부적"), otherwise the
        /// real name. Unknown ids are returned as is.
        /// </summary>
        public static string ItemName(World w, string itemId)
        {
            if (w == null) throw new ArgumentNullException(nameof(w));
            if (itemId == null || !w.Content.TryGetItem(itemId, out ItemDef def)) return itemId ?? Unknown;
            if (!def.Unidentified || w.Identify.IsIdentified(itemId)) return def.Name;
            if (!w.Identify.AssignedName.TryGetValue(itemId, out string nameId)) return CategoryWord(def.Category);
            NamePools pools = w.Content.Names;
            var list = def.Category == ItemCategory.Charm ? pools.CharmGlyphs : pools.DewColors;
            for (int i = 0; i < list.Count; i++)
            {
                if (string.Equals(list[i].Id, nameId, StringComparison.Ordinal)) return list[i].Name + " " + CategoryWord(def.Category);
            }
            return CategoryWord(def.Category);
        }

        private static string CategoryWord(ItemCategory c) => c == ItemCategory.Charm ? "부적" : "이슬";

        // ---- Korean particles (조사) ----

        /// <summary>Hangul syllables U+AC00..U+D7A3; final consonant index = (code − 0xAC00) % 28 (0 = none, 8 = ㄹ).</summary>
        private const char FirstSyllable = '\uAC00';
        private const char LastSyllable = '\uD7A3';
        private const int FinalCount = 28;
        private const int FinalRieul = 8;

        /// <summary>word + 이/가.</summary>
        internal static string IGa(string word) => word + (HasFinal(word) ? "이" : "가");

        /// <summary>word + 을/를.</summary>
        internal static string EulReul(string word) => word + (HasFinal(word) ? "을" : "를");

        /// <summary>word + 은/는.</summary>
        internal static string EunNeun(string word) => word + (HasFinal(word) ? "은" : "는");

        /// <summary>word + 으로/로 (ㄹ 받침 → 로).</summary>
        internal static string EuroRo(string word)
        {
            if (string.IsNullOrEmpty(word)) return word + "로";
            char last = word[word.Length - 1];
            if (last >= FirstSyllable && last <= LastSyllable)
            {
                int final = (last - FirstSyllable) % FinalCount;
                return word + (final == 0 || final == FinalRieul ? "로" : "으로");
            }
            if (last == '1' || last == '7' || last == '8') return word + "로"; // 일·칠·팔: ㄹ
            return word + (HasFinal(word) ? "으로" : "로");
        }

        /// <summary>The last Hangul syllable has a final consonant (받침). Other endings count as none, except digits read
        /// in Sino-Korean (0 영, 1 일, 3 삼, 6 육, 7 칠, 8 팔 have one).</summary>
        internal static bool HasFinal(string word)
        {
            if (string.IsNullOrEmpty(word)) return false;
            char last = word[word.Length - 1];
            if (last >= FirstSyllable && last <= LastSyllable) return (last - FirstSyllable) % FinalCount != 0;
            switch (last)
            {
                case '0':
                case '1':
                case '3':
                case '6':
                case '7':
                case '8':
                    return true;
                default:
                    return false;
            }
        }
    }
}
