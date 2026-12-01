namespace SpiritDepths.Tests.Support
{
    /// <summary>
    /// A complete, valid content set (all 15 files) transcribed from CONTENT_SPECS for validator and loader tests
    /// (inline fixture — P02 owns the real data files). JSON is written with ' instead of " (Json() converts).
    /// Guide texts and item descriptions are short placeholders (the validator only checks that they are not empty).
    /// </summary>
    internal static class ContentFixture
    {
        /// <summary>File name ("species") → JSON text of the valid fixture.</summary>
        internal static string Json(string fileName)
        {
            switch (fileName)
            {
                case "elements": return Q(Elements);
                case "species": return Q(Species);
                case "moves": return Q(Moves);
                case "statuses": return Q(Statuses);
                case "items": return Q(Items);
                case "traps": return Q(Traps);
                case "names": return Q(Names);
                case "floors": return Q(Floors);
                case "regions": return Q(Regions);
                case "rooms": return Q(Rooms);
                case "item_decks": return Q(ItemDecks);
                case "bosses": return Q(Bosses);
                case "progression": return Q(Progression);
                case "balance": return Q(Balance);
                case "guides": return Q(Guides);
                default: return null;
            }
        }

        private static string Q(string s) => s.Replace('\'', '"');

        private const string Elements =
            "{'version': 1, 'ring': ['water', 'fire', 'ice', 'earth', 'electric'], 'multipliers': {'strong': 150, 'normal': 100, 'weak': 67}, 'elements': [{'id': 'water', 'name': '물', 'color': '#4A9BE8', 'immuneStatus': 'soaked'}," +
            "{'id': 'fire', 'name': '불', 'color': '#F26B3A', 'immuneStatus': 'burn'}," +
            "{'id': 'ice', 'name': '얼음', 'color': '#A8E6F0', 'immuneStatus': 'icebound'}," +
            "{'id': 'earth', 'name': '땅', 'color': '#B5835A', 'immuneStatus': 'slowed'}," +
            "{'id': 'electric', 'name': '전기', 'color': '#F2D74A', 'immuneStatus': 'dazed'}," +
            "{'id': 'plain', 'name': '무', 'color': '#C8C8C8', 'immuneStatus': null}]}";

        private const string Species =
            "{'version': 1, 'species': [{'id': 'sparknut', 'name': '불씨톨', 'element': 'fire', 'stage': 'first', 'evolvesTo': 'hearthtail', 'base': {'hp': 20, 'atk': 7, 'def': 4, 'agi': 6}, 'growth': {'hp': 4.0, 'atk': 1.5, 'def': 0.9, 'agi': 0.6}, 'speed': 'normal', 'fleeThreshold': null, 'recruitable': true, 'starter': true, 'learnset': [{'level': 1, 'move': 'spark_flick'}," +
            "{'level': 3, 'move': 'cinder_nip'}," +
            "{'level': 5, 'move': 'hearth_glow'}]}," +
            "{'id': 'hearthtail', 'name': '화롯다람쥐', 'element': 'fire', 'stage': 'second', 'evolvesTo': null, 'base': {'hp': 24, 'atk': 8, 'def': 5, 'agi': 7}, 'growth': {'hp': 4.5, 'atk': 1.8, 'def': 1.1, 'agi': 0.7}, 'speed': 'normal', 'fleeThreshold': null, 'recruitable': true, 'starter': false, 'learnset': [{'level': 9, 'move': 'ash_wave'}," +
            "{'level': 11, 'move': 'boulder_ram'}," +
            "{'level': 13, 'move': 'bonfire_lance'}]}," +
            "{'id': 'puddlit', 'name': '퐁당이', 'element': 'water', 'stage': 'first', 'evolvesTo': 'wellfawn', 'base': {'hp': 23, 'atk': 6, 'def': 5, 'agi': 5}, 'growth': {'hp': 4.5, 'atk': 1.3, 'def': 1.1, 'agi': 0.5}, 'speed': 'normal', 'fleeThreshold': null, 'recruitable': true, 'starter': true, 'learnset': [{'level': 1, 'move': 'splash_shot'}," +
            "{'level': 3, 'move': 'drench'}," +
            "{'level': 5, 'move': 'spring_mend'}]}," +
            "{'id': 'wellfawn', 'name': '샘사슴', 'element': 'water', 'stage': 'second', 'evolvesTo': null, 'base': {'hp': 27, 'atk': 7, 'def': 6, 'agi': 6}, 'growth': {'hp': 5.0, 'atk': 1.5, 'def': 1.3, 'agi': 0.6}, 'speed': 'normal', 'fleeThreshold': null, 'recruitable': true, 'starter': false, 'learnset': [{'level': 9, 'move': 'ripple_ring'}," +
            "{'level': 11, 'move': 'quake_stomp'}," +
            "{'level': 13, 'move': 'geyser'}]}," +
            "{'id': 'frostbun', 'name': '서리토', 'element': 'ice', 'stage': 'first', 'evolvesTo': 'iciclehare', 'base': {'hp': 25, 'atk': 5, 'def': 6, 'agi': 4}, 'growth': {'hp': 5.0, 'atk': 1.2, 'def': 1.2, 'agi': 0.5}, 'speed': 'normal', 'fleeThreshold': null, 'recruitable': true, 'starter': true, 'learnset': [{'level': 1, 'move': 'frost_flick'}," +
            "{'level': 3, 'move': 'frost_snare'}," +
            "{'level': 5, 'move': 'warmth_steal'}]}," +
            "{'id': 'iciclehare', 'name': '고드름토끼', 'element': 'ice', 'stage': 'second', 'evolvesTo': null, 'base': {'hp': 30, 'atk': 6, 'def': 7, 'agi': 5}, 'growth': {'hp': 5.5, 'atk': 1.4, 'def': 1.4, 'agi': 0.6}, 'speed': 'normal', 'fleeThreshold': null, 'recruitable': true, 'starter': false, 'learnset': [{'level': 9, 'move': 'hail_burst'}," +
            "{'level': 11, 'move': 'geyser'}," +
            "{'level': 13, 'move': 'snow_quilt'}]}," +
            "{'id': 'clodpup', 'name': '흙강아지', 'element': 'earth', 'stage': 'first', 'evolvesTo': 'cairnhound', 'base': {'hp': 22, 'atk': 6, 'def': 6, 'agi': 4}, 'growth': {'hp': 4.5, 'atk': 1.3, 'def': 1.3, 'agi': 0.4}, 'speed': 'normal', 'fleeThreshold': null, 'recruitable': true, 'starter': false, 'learnset': [{'level': 1, 'move': 'mud_toss'}," +
            "{'level': 4, 'move': 'clay_shell'}," +
            "{'level': 6, 'move': 'sludge_snare'}]}," +
            "{'id': 'cairnhound', 'name': '돌무지견', 'element': 'earth', 'stage': 'second', 'evolvesTo': null, 'base': {'hp': 27, 'atk': 8, 'def': 7, 'agi': 5}, 'growth': {'hp': 5.0, 'atk': 1.6, 'def': 1.5, 'agi': 0.5}, 'speed': 'normal', 'fleeThreshold': null, 'recruitable': true, 'starter': false, 'learnset': [{'level': 9, 'move': 'quake_stomp'}," +
            "{'level': 12, 'move': 'boulder_ram'}]}," +
            "{'id': 'staticfluff', 'name': '찌릿솜', 'element': 'electric', 'stage': 'first', 'evolvesTo': 'stormjelly', 'base': {'hp': 16, 'atk': 6, 'def': 4, 'agi': 8}, 'growth': {'hp': 3.5, 'atk': 1.4, 'def': 0.9, 'agi': 0.8}, 'speed': 'fast', 'fleeThreshold': 25, 'recruitable': true, 'starter': false, 'learnset': [{'level': 1, 'move': 'zap_shot'}," +
            "{'level': 4, 'move': 'static_tap'}," +
            "{'level': 6, 'move': 'quick_current'}]}," +
            "{'id': 'stormjelly', 'name': '우레해파리', 'element': 'electric', 'stage': 'second', 'evolvesTo': null, 'base': {'hp': 20, 'atk': 7, 'def': 5, 'agi': 9}, 'growth': {'hp': 4.0, 'atk': 1.7, 'def': 1.0, 'agi': 0.9}, 'speed': 'fast', 'fleeThreshold': 25, 'recruitable': true, 'starter': false, 'learnset': [{'level': 9, 'move': 'bolt_line'}," +
            "{'level': 12, 'move': 'crackle_ring'}]}," +
            "{'id': 'frostcap', 'name': '서리갓', 'element': 'ice', 'stage': 'single', 'evolvesTo': null, 'base': {'hp': 18, 'atk': 5, 'def': 5, 'agi': 3}, 'growth': {'hp': 4.0, 'atk': 1.2, 'def': 1.0, 'agi': 0.4}, 'speed': 'normal', 'fleeThreshold': null, 'recruitable': true, 'starter': false, 'learnset': [{'level': 1, 'move': 'frost_flick'}," +
            "{'level': 2, 'move': 'snow_lull'}," +
            "{'level': 5, 'move': 'warmth_steal'}," +
            "{'level': 9, 'move': 'snow_quilt'}," +
            "{'level': 11, 'move': 'hail_burst'}]}," +
            "{'id': 'diverbug', 'name': '물방개', 'element': 'water', 'stage': 'single', 'evolvesTo': null, 'base': {'hp': 15, 'atk': 6, 'def': 6, 'agi': 6}, 'growth': {'hp': 3.5, 'atk': 1.3, 'def': 1.1, 'agi': 0.6}, 'speed': 'normal', 'fleeThreshold': null, 'recruitable': true, 'starter': false, 'learnset': [{'level': 1, 'move': 'splash_shot'}," +
            "{'level': 4, 'move': 'drench'}," +
            "{'level': 7, 'move': 'ripple_ring'}," +
            "{'level': 11, 'move': 'geyser'}]}," +
            "{'id': 'foxfire', 'name': '도깨비불', 'element': 'fire', 'stage': 'single', 'evolvesTo': null, 'base': {'hp': 14, 'atk': 8, 'def': 3, 'agi': 9}, 'growth': {'hp': 3.5, 'atk': 1.6, 'def': 0.8, 'agi': 0.8}, 'speed': 'fast', 'fleeThreshold': 25, 'recruitable': true, 'starter': false, 'learnset': [{'level': 1, 'move': 'spark_flick'}," +
            "{'level': 1, 'move': 'cinder_nip'}," +
            "{'level': 8, 'move': 'ash_wave'}," +
            "{'level': 11, 'move': 'bonfire_lance'}]}," +
            "{'id': 'flickfinch', 'name': '번쩍깃새', 'element': 'electric', 'stage': 'single', 'evolvesTo': null, 'base': {'hp': 15, 'atk': 7, 'def': 4, 'agi': 10}, 'growth': {'hp': 3.5, 'atk': 1.5, 'def': 0.9, 'agi': 0.9}, 'speed': 'fast', 'fleeThreshold': null, 'recruitable': true, 'starter': false, 'learnset': [{'level': 1, 'move': 'zap_shot'}," +
            "{'level': 7, 'move': 'quick_current'}," +
            "{'level': 8, 'move': 'bolt_line'}," +
            "{'level': 11, 'move': 'crackle_ring'}]}," +
            "{'id': 'moundmother', 'name': '둔덕어미', 'element': 'earth', 'stage': 'boss', 'evolvesTo': null, 'base': {'hp': 180, 'atk': 13, 'def': 13, 'agi': 3}, 'speed': 'normal', 'fleeThreshold': null, 'recruitable': false, 'starter': false, 'learnset': [], 'boss': {'displayLevel': 8, 'script': 'moundmother', 'phases': [{'element': 'earth', 'atkPct': 100, 'moves': ['mud_toss', 'sludge_snare', 'mound_quake']}," +
            "{'element': 'earth', 'atkPct': 100, 'moves': ['mud_toss', 'sludge_snare', 'mound_quake', 'burrow_call']}]}}," +
            "{'id': 'bellcrab', 'name': '벼락종게', 'element': 'electric', 'stage': 'boss', 'evolvesTo': null, 'base': {'hp': 360, 'atk': 22, 'def': 20, 'agi': 7}, 'speed': 'normal', 'fleeThreshold': null, 'recruitable': false, 'starter': false, 'learnset': [], 'boss': {'displayLevel': 15, 'script': 'bellcrab', 'phases': [{'element': 'electric', 'atkPct': 100, 'moves': ['zap_shot', 'static_tap', 'bell_storm']}," +
            "{'element': 'fire', 'atkPct': 120, 'moves': ['molten_rain', 'ash_wave', 'cinder_nip']}]}}]}";

        private const string Moves =
            "{'version': 1, 'moves': [{'id': 'bump', 'name': '기본 공격', 'element': 'plain', 'shape': 'melee', 'range': 1, 'power': 4, 'accuracy': 90, 'cooldown': 0, 'bossOnly': false, 'effects': []}," +
            "{'id': 'spark_flick', 'name': '불티 튕기기', 'element': 'fire', 'shape': 'bolt', 'range': 4, 'power': 6, 'accuracy': 90, 'cooldown': 2, 'bossOnly': false, 'effects': []}," +
            "{'id': 'cinder_nip', 'name': '불씨 깨물기', 'element': 'fire', 'shape': 'melee', 'range': 1, 'power': 9, 'accuracy': 95, 'cooldown': 3, 'bossOnly': false, 'effects': [{'type': 'status', 'status': 'burn', 'turns': 3, 'chance': 30}]}," +
            "{'id': 'hearth_glow', 'name': '화롯불 지피기', 'element': 'fire', 'shape': 'self', 'range': 0, 'power': 0, 'accuracy': null, 'cooldown': 12, 'bossOnly': false, 'effects': [{'type': 'selfStatus', 'status': 'empowered', 'turns': 5}]}," +
            "{'id': 'ash_wave', 'name': '잿불 물결', 'element': 'fire', 'shape': 'burst', 'range': 1, 'power': 10, 'accuracy': 85, 'cooldown': 6, 'bossOnly': false, 'effects': [{'type': 'status', 'status': 'burn', 'turns': 3, 'chance': 20}]}," +
            "{'id': 'bonfire_lance', 'name': '화톳불 창', 'element': 'fire', 'shape': 'beam', 'range': 5, 'power': 16, 'accuracy': 85, 'cooldown': 8, 'bossOnly': false, 'effects': [{'type': 'status', 'status': 'burn', 'turns': 3, 'chance': 30}]}," +
            "{'id': 'splash_shot', 'name': '물방울 쏘기', 'element': 'water', 'shape': 'bolt', 'range': 4, 'power': 6, 'accuracy': 95, 'cooldown': 2, 'bossOnly': false, 'effects': []}," +
            "{'id': 'drench', 'name': '흠뻑 적시기', 'element': 'water', 'shape': 'bolt', 'range': 3, 'power': 5, 'accuracy': 100, 'cooldown': 4, 'bossOnly': false, 'effects': [{'type': 'status', 'status': 'soaked', 'turns': 4, 'chance': 100}]}," +
            "{'id': 'spring_mend', 'name': '샘물 치유', 'element': 'water', 'shape': 'ally', 'range': 3, 'power': 0, 'accuracy': null, 'cooldown': 10, 'bossOnly': false, 'effects': [{'type': 'healPct', 'pct': 30}]}," +
            "{'id': 'ripple_ring', 'name': '물결 고리', 'element': 'water', 'shape': 'burst', 'range': 1, 'power': 9, 'accuracy': 90, 'cooldown': 6, 'bossOnly': false, 'effects': [{'type': 'status', 'status': 'soaked', 'turns': 4, 'chance': 30}]}," +
            "{'id': 'geyser', 'name': '간헐천', 'element': 'water', 'shape': 'beam', 'range': 5, 'power': 16, 'accuracy': 85, 'cooldown': 8, 'bossOnly': false, 'effects': []}," +
            "{'id': 'frost_flick', 'name': '서리 튕기기', 'element': 'ice', 'shape': 'bolt', 'range': 2, 'power': 7, 'accuracy': 95, 'cooldown': 2, 'bossOnly': false, 'effects': []}," +
            "{'id': 'frost_snare', 'name': '발 얼리기', 'element': 'ice', 'shape': 'bolt', 'range': 4, 'power': 3, 'accuracy': 90, 'cooldown': 5, 'bossOnly': false, 'effects': [{'type': 'status', 'status': 'icebound', 'turns': 3, 'chance': 100}]}," +
            "{'id': 'snow_lull', 'name': '눈꽃 자장가', 'element': 'ice', 'shape': 'burst', 'range': 1, 'power': 0, 'accuracy': 75, 'cooldown': 12, 'bossOnly': false, 'effects': [{'type': 'status', 'status': 'asleep', 'turns': 4, 'chance': 100}]}," +
            "{'id': 'warmth_steal', 'name': '온기 훔치기', 'element': 'ice', 'shape': 'melee', 'range': 1, 'power': 9, 'accuracy': 95, 'cooldown': 5, 'bossOnly': false, 'effects': [{'type': 'drain', 'pct': 50}]}," +
            "{'id': 'hail_burst', 'name': '우박 터뜨리기', 'element': 'ice', 'shape': 'burst', 'range': 1, 'power': 15, 'accuracy': 85, 'cooldown': 8, 'bossOnly': false, 'effects': []}," +
            "{'id': 'snow_quilt', 'name': '눈 이불', 'element': 'ice', 'shape': 'self', 'range': 0, 'power': 0, 'accuracy': null, 'cooldown': 15, 'bossOnly': false, 'effects': [{'type': 'selfStatus', 'status': 'regrowth', 'turns': 6}]}," +
            "{'id': 'mud_toss', 'name': '진흙 경단', 'element': 'earth', 'shape': 'bolt', 'range': 4, 'power': 6, 'accuracy': 90, 'cooldown': 2, 'bossOnly': false, 'effects': [{'type': 'status', 'status': 'slowed', 'turns': 3, 'chance': 20}]}," +
            "{'id': 'clay_shell', 'name': '흙 껍질', 'element': 'earth', 'shape': 'self', 'range': 0, 'power': 0, 'accuracy': null, 'cooldown': 10, 'bossOnly': false, 'effects': [{'type': 'selfStatus', 'status': 'guarded', 'turns': 5}]}," +
            "{'id': 'sludge_snare', 'name': '질척 늪', 'element': 'earth', 'shape': 'bolt', 'range': 4, 'power': 4, 'accuracy': 95, 'cooldown': 6, 'bossOnly': false, 'effects': [{'type': 'status', 'status': 'slowed', 'turns': 4, 'chance': 100}]}," +
            "{'id': 'quake_stomp', 'name': '쿵쿵 발구름', 'element': 'earth', 'shape': 'burst', 'range': 1, 'power': 11, 'accuracy': 90, 'cooldown': 6, 'bossOnly': false, 'effects': []}," +
            "{'id': 'boulder_ram', 'name': '바위 들이받기', 'element': 'earth', 'shape': 'melee', 'range': 1, 'power': 14, 'accuracy': 85, 'cooldown': 5, 'bossOnly': false, 'effects': []}," +
            "{'id': 'zap_shot', 'name': '찌릿 탄', 'element': 'electric', 'shape': 'bolt', 'range': 5, 'power': 6, 'accuracy': 95, 'cooldown': 2, 'bossOnly': false, 'effects': []}," +
            "{'id': 'static_tap', 'name': '정전기 톡', 'element': 'electric', 'shape': 'melee', 'range': 1, 'power': 8, 'accuracy': 90, 'cooldown': 4, 'bossOnly': false, 'effects': [{'type': 'status', 'status': 'dazed', 'turns': 2, 'chance': 25}]}," +
            "{'id': 'quick_current', 'name': '재빠른 전류', 'element': 'electric', 'shape': 'self', 'range': 0, 'power': 0, 'accuracy': null, 'cooldown': 14, 'bossOnly': false, 'effects': [{'type': 'selfStatus', 'status': 'hasted', 'turns': 5}]}," +
            "{'id': 'bolt_line', 'name': '번개 줄기', 'element': 'electric', 'shape': 'beam', 'range': 6, 'power': 11, 'accuracy': 90, 'cooldown': 6, 'bossOnly': false, 'effects': []}," +
            "{'id': 'crackle_ring', 'name': '지지직 고리', 'element': 'electric', 'shape': 'burst', 'range': 2, 'power': 13, 'accuracy': 85, 'cooldown': 9, 'bossOnly': false, 'effects': [{'type': 'status', 'status': 'dazed', 'turns': 2, 'chance': 30}]}," +
            "{'id': 'mound_quake', 'name': '둔덕 흔들기', 'element': 'earth', 'shape': 'burst', 'range': 2, 'power': 12, 'accuracy': 90, 'cooldown': 5, 'bossOnly': true, 'effects': []}," +
            "{'id': 'burrow_call', 'name': '흙강아지 부르기', 'element': 'earth', 'shape': 'summon', 'range': 0, 'power': 0, 'accuracy': null, 'cooldown': 15, 'bossOnly': true, 'effects': [{'type': 'summon', 'species': 'clodpup', 'level': 5, 'max': 2, 'cap': 4}]}," +
            "{'id': 'bell_storm', 'name': '벼락 종소리', 'element': 'electric', 'shape': 'burst', 'range': 3, 'power': 14, 'accuracy': 85, 'cooldown': 6, 'bossOnly': true, 'effects': [{'type': 'status', 'status': 'dazed', 'turns': 1, 'chance': 40}]}," +
            "{'id': 'molten_rain', 'name': '녹물 비', 'element': 'fire', 'shape': 'beam', 'range': 7, 'power': 18, 'accuracy': 85, 'cooldown': 5, 'bossOnly': true, 'effects': [{'type': 'status', 'status': 'burn', 'turns': 3, 'chance': 50}]}]}";

        private const string Statuses =
            "{'version': 1, 'statuses': [{'id': 'burn', 'name': '그을음', 'polarity': 'bad', 'timing': 'turns', 'immuneElement': 'fire', 'bossImmune': false, 'bossHalfDuration': false, 'wildOnly': false, 'iconColor': '#F26B3A', 'params': {'tickPct': 5, 'bossTickPct': 2}}," +
            "{'id': 'icebound', 'name': '꽁꽁', 'polarity': 'bad', 'timing': 'turns', 'immuneElement': 'ice', 'bossImmune': false, 'bossHalfDuration': true, 'wildOnly': false, 'iconColor': '#A8E6F0', 'params': {}}," +
            "{'id': 'soaked', 'name': '젖음', 'polarity': 'bad', 'timing': 'turns', 'immuneElement': 'water', 'bossImmune': false, 'bossHalfDuration': false, 'wildOnly': false, 'iconColor': '#4A9BE8', 'params': {'agiDelta': -4}}," +
            "{'id': 'dazed', 'name': '멍함', 'polarity': 'bad', 'timing': 'actions', 'immuneElement': 'electric', 'bossImmune': true, 'bossHalfDuration': false, 'wildOnly': false, 'iconColor': '#F2D74A', 'params': {'immuneTurns': 5}}," +
            "{'id': 'slowed', 'name': '둔화', 'polarity': 'bad', 'timing': 'turns', 'immuneElement': 'earth', 'bossImmune': false, 'bossHalfDuration': true, 'wildOnly': false, 'iconColor': '#B5835A', 'params': {'costPct': 200}}," +
            "{'id': 'asleep', 'name': '꾸벅잠', 'polarity': 'bad', 'timing': 'actions', 'immuneElement': null, 'bossImmune': true, 'bossHalfDuration': false, 'wildOnly': false, 'iconColor': '#3A4A8C', 'params': {}}," +
            "{'id': 'empowered', 'name': '강화', 'polarity': 'good', 'timing': 'turns', 'immuneElement': null, 'bossImmune': false, 'bossHalfDuration': false, 'wildOnly': false, 'iconColor': '#D83A3A', 'params': {'atkPct': 130}}," +
            "{'id': 'guarded', 'name': '단단함', 'polarity': 'good', 'timing': 'turns', 'immuneElement': null, 'bossImmune': false, 'bossHalfDuration': false, 'wildOnly': false, 'iconColor': '#9A9A9A', 'params': {'defPct': 150}}," +
            "{'id': 'hasted', 'name': '신속', 'polarity': 'good', 'timing': 'turns', 'immuneElement': null, 'bossImmune': false, 'bossHalfDuration': false, 'wildOnly': false, 'iconColor': '#F4F4F4', 'params': {'costPct': 50}}," +
            "{'id': 'regrowth', 'name': '재생', 'polarity': 'good', 'timing': 'turns', 'immuneElement': null, 'bossImmune': false, 'bossHalfDuration': false, 'wildOnly': false, 'iconColor': '#5AC85A', 'params': {'tickPct': 5}}," +
            "{'id': 'scared', 'name': '겁먹음', 'polarity': 'bad', 'timing': 'turns', 'immuneElement': null, 'bossImmune': true, 'bossHalfDuration': false, 'wildOnly': true, 'iconColor': '#9A5AC8', 'params': {}}]}";

        private const string Items =
            "{'version': 1, 'items': [{'id': 'glow_fruit', 'name': '빛열매', 'category': 'fruit', 'unidentified': false, 'stackMax': 20, 'description': '빛열매 설명', 'params': {'light': 300}}," +
            "{'id': 'small_glow_fruit', 'name': '작은 빛열매', 'category': 'fruit', 'unidentified': false, 'stackMax': 20, 'description': '작은 빛열매 설명', 'params': {'light': 150}}," +
            "{'id': 'bond_ribbon', 'name': '인연 리본', 'category': 'ribbon', 'unidentified': false, 'stackMax': 20, 'description': '인연 리본 설명', 'params': {}}," +
            "{'id': 'revival_lamp', 'name': '되살림 등잔', 'category': 'special', 'unidentified': false, 'stackMax': 20, 'description': '되살림 등잔 설명', 'params': {'hpPct': 50}}," +
            "{'id': 'sturdy_knot', 'name': '단단 매듭', 'category': 'knot', 'unidentified': false, 'stackMax': 20, 'description': '단단 매듭 설명', 'params': {'def': 3}}," +
            "{'id': 'nimble_knot', 'name': '날쌘 매듭', 'category': 'knot', 'unidentified': false, 'stackMax': 20, 'description': '날쌘 매듭 설명', 'params': {'agi': 3}}," +
            "{'id': 'resonance_knot', 'name': '공명 매듭', 'category': 'knot', 'unidentified': false, 'stackMax': 20, 'description': '공명 매듭 설명', 'params': {'stab': 150}}," +
            "{'id': 'dew_heal', 'name': '회복 이슬', 'category': 'dew', 'unidentified': true, 'stackMax': 20, 'description': '회복 이슬 설명', 'params': {'healPct': 60}}," +
            "{'id': 'dew_sturdy', 'name': '튼튼 이슬', 'category': 'dew', 'unidentified': true, 'stackMax': 20, 'description': '튼튼 이슬 설명', 'params': {'maxHp': 6}}," +
            "{'id': 'dew_cleanse', 'name': '정화 이슬', 'category': 'dew', 'unidentified': true, 'stackMax': 20, 'description': '정화 이슬 설명', 'params': {}}," +
            "{'id': 'dew_haste', 'name': '신속 이슬', 'category': 'dew', 'unidentified': true, 'stackMax': 20, 'description': '신속 이슬 설명', 'params': {'turns': 10}}," +
            "{'id': 'dew_insight', 'name': '깨달음 이슬', 'category': 'dew', 'unidentified': true, 'stackMax': 20, 'description': '깨달음 이슬 설명', 'params': {}}," +
            "{'id': 'dew_cinder', 'name': '불티 이슬', 'category': 'dew', 'unidentified': true, 'stackMax': 20, 'description': '불티 이슬 설명', 'params': {'drinkTurns': 5, 'shatterTurns': 4}}," +
            "{'id': 'dew_slumber', 'name': '잠 이슬', 'category': 'dew', 'unidentified': true, 'stackMax': 20, 'description': '잠 이슬 설명', 'params': {'drinkTurns': 6, 'shatterTurns': 4}}," +
            "{'id': 'charm_temper', 'name': '단련 부적', 'category': 'charm', 'unidentified': true, 'stackMax': 20, 'description': '단련 부적 설명', 'params': {'atk': 1, 'def': 1}}," +
            "{'id': 'charm_map', 'name': '지도 부적', 'category': 'charm', 'unidentified': true, 'stackMax': 20, 'description': '지도 부적 설명', 'params': {}}," +
            "{'id': 'charm_identify', 'name': '감정 부적', 'category': 'charm', 'unidentified': true, 'stackMax': 20, 'description': '감정 부적 설명', 'params': {}}," +
            "{'id': 'charm_blink', 'name': '순간이동 부적', 'category': 'charm', 'unidentified': true, 'stackMax': 20, 'description': '순간이동 부적 설명', 'params': {'minWalk': 10}}," +
            "{'id': 'charm_dread', 'name': '위협 부적', 'category': 'charm', 'unidentified': true, 'stackMax': 20, 'description': '위협 부적 설명', 'params': {'turns': 8}}," +
            "{'id': 'charm_lure', 'name': '부름 부적', 'category': 'charm', 'unidentified': true, 'stackMax': 20, 'description': '부름 부적 설명', 'params': {}}]}";

        private const string Traps =
            "{'version': 1, 'traps': [{'id': 'trap_spike', 'name': '가시 함정', 'description': '가시', 'params': {'damagePct': 15}}," +
            "{'id': 'trap_bog', 'name': '늪 함정', 'description': '늪', 'params': {'turns': 4}}," +
            "{'id': 'trap_alarm', 'name': '경보 함정', 'description': '경보', 'params': {}}," +
            "{'id': 'trap_warp', 'name': '순간이동 함정', 'description': '순간이동', 'params': {}}]}";

        private const string Names =
            "{'version': 1, 'dewColors': [{'id': 'red', 'name': '붉은', 'color': '#D8453A'}," +
            "{'id': 'orange', 'name': '주황', 'color': '#E8873A'}," +
            "{'id': 'yellow', 'name': '노란', 'color': '#E8D43A'}," +
            "{'id': 'green', 'name': '초록', 'color': '#4AB84A'}," +
            "{'id': 'blue', 'name': '푸른', 'color': '#3A6AD8'}," +
            "{'id': 'purple', 'name': '보라', 'color': '#8A4AC8'}," +
            "{'id': 'white', 'name': '하얀', 'color': '#F0F0F0'}," +
            "{'id': 'gray', 'name': '회색', 'color': '#8A8A8A'}], 'charmGlyphs': [{'id': 'star', 'name': '별'}," +
            "{'id': 'moon', 'name': '달'}," +
            "{'id': 'fish', 'name': '물고기'}," +
            "{'id': 'leaf', 'name': '나뭇잎'}," +
            "{'id': 'snowflake', 'name': '눈송이'}," +
            "{'id': 'key', 'name': '열쇠'}," +
            "{'id': 'ring', 'name': '고리'}," +
            "{'id': 'bird', 'name': '새'}]}";

        private const string Floors =
            "{'version': 1, 'floors': [{'floor': 1, 'region': 'moss', 'kind': 'normal', 'normalRooms': 5, 'initialWilds': 4, 'levelMin': 1, 'levelMax': 2, 'traps': 1, 'randomItemsMin': 3, 'randomItemsMax': 4, 'specialRooms': 1, 'secretRoomPct': 0, 'sleepPct': 70, 'spawnDeck': [{'id': 'frostcap', 'weight': 3}," +
            "{'id': 'diverbug', 'weight': 1}," +
            "{'id': 'clodpup', 'weight': 3}," +
            "{'id': 'staticfluff', 'weight': 1}," +
            "{'id': '@unchosen1', 'weight': 1}," +
            "{'id': '@unchosen2', 'weight': 1}]}," +
            "{'floor': 2, 'region': 'moss', 'kind': 'normal', 'normalRooms': 5, 'initialWilds': 5, 'levelMin': 2, 'levelMax': 3, 'traps': 2, 'randomItemsMin': 3, 'randomItemsMax': 4, 'specialRooms': 1, 'secretRoomPct': 35, 'sleepPct': 60, 'spawnDeck': [{'id': 'frostcap', 'weight': 3}," +
            "{'id': 'diverbug', 'weight': 1}," +
            "{'id': 'clodpup', 'weight': 3}," +
            "{'id': 'staticfluff', 'weight': 2}," +
            "{'id': '@unchosen1', 'weight': 1}," +
            "{'id': '@unchosen2', 'weight': 1}]}," +
            "{'floor': 3, 'region': 'moss', 'kind': 'normal', 'normalRooms': 6, 'initialWilds': 5, 'levelMin': 3, 'levelMax': 4, 'traps': 2, 'randomItemsMin': 3, 'randomItemsMax': 4, 'specialRooms': 1, 'secretRoomPct': 35, 'sleepPct': 60, 'spawnDeck': [{'id': 'frostcap', 'weight': 2}," +
            "{'id': 'diverbug', 'weight': 2}," +
            "{'id': 'clodpup', 'weight': 3}," +
            "{'id': 'staticfluff', 'weight': 2}," +
            "{'id': 'foxfire', 'weight': 1}," +
            "{'id': '@unchosen1', 'weight': 1}," +
            "{'id': '@unchosen2', 'weight': 1}]}," +
            "{'floor': 4, 'region': 'moss', 'kind': 'normal', 'normalRooms': 6, 'initialWilds': 6, 'levelMin': 4, 'levelMax': 5, 'traps': 3, 'randomItemsMin': 3, 'randomItemsMax': 4, 'specialRooms': 1, 'secretRoomPct': 35, 'sleepPct': 60, 'spawnDeck': [{'id': 'frostcap', 'weight': 2}," +
            "{'id': 'diverbug', 'weight': 2}," +
            "{'id': 'clodpup', 'weight': 2}," +
            "{'id': 'staticfluff', 'weight': 3}," +
            "{'id': 'foxfire', 'weight': 1}," +
            "{'id': '@unchosen1', 'weight': 1}," +
            "{'id': '@unchosen2', 'weight': 1}]}," +
            "{'floor': 5, 'region': 'moss', 'kind': 'boss', 'boss': 'moundmother'}," +
            "{'floor': 6, 'region': 'kiln', 'kind': 'normal', 'normalRooms': 6, 'initialWilds': 6, 'levelMin': 7, 'levelMax': 8, 'traps': 3, 'randomItemsMin': 3, 'randomItemsMax': 4, 'specialRooms': 1, 'secretRoomPct': 35, 'sleepPct': 60, 'spawnDeck': [{'id': 'frostcap', 'weight': 1}," +
            "{'id': 'diverbug', 'weight': 2}," +
            "{'id': 'foxfire', 'weight': 3}," +
            "{'id': 'flickfinch', 'weight': 2}," +
            "{'id': 'cairnhound', 'weight': 2}," +
            "{'id': 'stormjelly', 'weight': 1}," +
            "{'id': '@unchosen1', 'weight': 1}," +
            "{'id': '@unchosen2', 'weight': 1}]}," +
            "{'floor': 7, 'region': 'kiln', 'kind': 'normal', 'normalRooms': 7, 'initialWilds': 7, 'levelMin': 8, 'levelMax': 9, 'traps': 4, 'randomItemsMin': 3, 'randomItemsMax': 4, 'specialRooms': 1, 'secretRoomPct': 35, 'sleepPct': 60, 'spawnDeck': [{'id': 'frostcap', 'weight': 1}," +
            "{'id': 'diverbug', 'weight': 1}," +
            "{'id': 'foxfire', 'weight': 3}," +
            "{'id': 'flickfinch', 'weight': 3}," +
            "{'id': 'cairnhound', 'weight': 2}," +
            "{'id': 'stormjelly', 'weight': 2}," +
            "{'id': '@unchosen1', 'weight': 1}," +
            "{'id': '@unchosen2', 'weight': 1}]}," +
            "{'floor': 8, 'region': 'kiln', 'kind': 'normal', 'normalRooms': 7, 'initialWilds': 7, 'levelMin': 9, 'levelMax': 10, 'traps': 4, 'randomItemsMin': 3, 'randomItemsMax': 4, 'specialRooms': 1, 'secretRoomPct': 35, 'sleepPct': 60, 'spawnDeck': [{'id': 'frostcap', 'weight': 1}," +
            "{'id': 'diverbug', 'weight': 1}," +
            "{'id': 'foxfire', 'weight': 2}," +
            "{'id': 'flickfinch', 'weight': 3}," +
            "{'id': 'cairnhound', 'weight': 3}," +
            "{'id': 'stormjelly', 'weight': 2}," +
            "{'id': '@unchosen1', 'weight': 1}," +
            "{'id': '@unchosen2', 'weight': 1}]}," +
            "{'floor': 9, 'region': 'kiln', 'kind': 'normal', 'normalRooms': 7, 'initialWilds': 8, 'levelMin': 10, 'levelMax': 11, 'traps': 5, 'randomItemsMin': 3, 'randomItemsMax': 4, 'specialRooms': 1, 'secretRoomPct': 35, 'sleepPct': 60, 'spawnDeck': [{'id': 'frostcap', 'weight': 1}," +
            "{'id': 'diverbug', 'weight': 1}," +
            "{'id': 'foxfire', 'weight': 2}," +
            "{'id': 'flickfinch', 'weight': 2}," +
            "{'id': 'cairnhound', 'weight': 3}," +
            "{'id': 'stormjelly', 'weight': 3}," +
            "{'id': '@unchosen1', 'weight': 1}," +
            "{'id': '@unchosen2', 'weight': 1}]}," +
            "{'floor': 10, 'region': 'kiln', 'kind': 'boss', 'boss': 'bellcrab'}]}";

        private const string Regions =
            "{'version': 1, 'bossMusic': 'bgm_boss', 'regions': [{'id': 'moss', 'name': '이끼 굴', 'floors': [1, 2, 3, 4, 5], 'palette': 'moss', 'music': 'bgm_moss', 'roomDeck': [{'id': 'room_empty', 'weight': 4}," +
            "{'id': 'room_pillars', 'weight': 2}," +
            "{'id': 'room_grass', 'weight': 3}," +
            "{'id': 'room_pond', 'weight': 3}], 'trapDeck': [{'id': 'trap_spike', 'weight': 3}," +
            "{'id': 'trap_bog', 'weight': 3}," +
            "{'id': 'trap_alarm', 'weight': 1}," +
            "{'id': 'trap_warp', 'weight': 1}]}," +
            "{'id': 'kiln', 'name': '가마 광맥', 'floors': [6, 7, 8, 9, 10], 'palette': 'kiln', 'music': 'bgm_kiln', 'roomDeck': [{'id': 'room_empty', 'weight': 4}," +
            "{'id': 'room_pillars', 'weight': 4}," +
            "{'id': 'room_grass', 'weight': 1}," +
            "{'id': 'room_pond', 'weight': 1}," +
            "{'id': 'room_ash', 'weight': 3}], 'trapDeck': [{'id': 'trap_spike', 'weight': 3}," +
            "{'id': 'trap_bog', 'weight': 2}," +
            "{'id': 'trap_alarm', 'weight': 2}," +
            "{'id': 'trap_warp', 'weight': 2}]}]}";

        private const string Rooms =
            "{'version': 1, 'roomTypes': [{'id': 'room_empty', 'name': '빈 방', 'kind': 'normal', 'params': {}}," +
            "{'id': 'room_pillars', 'name': '기둥 방', 'kind': 'normal', 'params': {'minInner': 6, 'pillarsMin': 2, 'pillarsMax': 4}}," +
            "{'id': 'room_grass', 'name': '풀숲 방', 'kind': 'normal', 'params': {'minPct': 40, 'maxPct': 60}}," +
            "{'id': 'room_pond', 'name': '물웅덩이 방', 'kind': 'normal', 'params': {'minPct': 30, 'maxPct': 50}}," +
            "{'id': 'room_ash', 'name': '잿더미 방', 'kind': 'normal', 'params': {}}," +
            "{'id': 'room_shrine', 'name': '샘터', 'kind': 'special', 'params': {}}," +
            "{'id': 'room_nest', 'name': '둥지', 'kind': 'special', 'params': {'wilds': 3, 'items': 1, 'levelBonus': 0}}," +
            "{'id': 'room_vault', 'name': '보물방', 'kind': 'special', 'params': {'items': 2, 'guardians': 1, 'levelBonus': 1}}," +
            "{'id': 'room_secret', 'name': '비밀 방', 'kind': 'secret', 'params': {'items': 1, 'extraKnotPct': 30}}], 'specialDeck': [{'id': 'room_shrine', 'weight': 3}," +
            "{'id': 'room_nest', 'weight': 3}," +
            "{'id': 'room_vault', 'weight': 2}], 'layout': {'mapWidth': 40, 'mapHeight': 30, 'roomMin': 4, 'roomMax': 8, 'endRoomMin': 4, 'endRoomMax': 6, 'minStairsWalk': 20, 'minWildWalk': 8, 'trapClearance': 2, 'maxAttempts': 100}}";

        private const string ItemDecks =
            "{'version': 1, 'categoryDeck': [{'id': 'dew', 'weight': 6}," +
            "{'id': 'charm', 'weight': 5}," +
            "{'id': 'fruit', 'weight': 2}," +
            "{'id': 'ribbon', 'weight': 1}," +
            "{'id': 'knot', 'weight': 1}], 'kindDecks': [{'category': 'dew', 'kinds': [{'id': 'dew_heal', 'weight': 4}," +
            "{'id': 'dew_cleanse', 'weight': 2}," +
            "{'id': 'dew_haste', 'weight': 2}," +
            "{'id': 'dew_insight', 'weight': 1}," +
            "{'id': 'dew_cinder', 'weight': 2}," +
            "{'id': 'dew_slumber', 'weight': 2}]}," +
            "{'category': 'charm', 'kinds': [{'id': 'charm_map', 'weight': 3}," +
            "{'id': 'charm_identify', 'weight': 3}," +
            "{'id': 'charm_blink', 'weight': 2}," +
            "{'id': 'charm_dread', 'weight': 2}," +
            "{'id': 'charm_lure', 'weight': 2}]}," +
            "{'category': 'fruit', 'kinds': [{'id': 'small_glow_fruit', 'weight': 3}," +
            "{'id': 'glow_fruit', 'weight': 1}]}," +
            "{'category': 'ribbon', 'kinds': [{'id': 'bond_ribbon', 'weight': 1}]}," +
            "{'category': 'knot', 'kinds': [{'id': 'sturdy_knot', 'weight': 1}," +
            "{'id': 'nimble_knot', 'weight': 1}," +
            "{'id': 'resonance_knot', 'weight': 1}]}], 'guarantees': [{'floors': [1, 2, 3, 4], 'items': [{'item': 'dew_sturdy', 'count': 2}," +
            "{'item': 'charm_temper', 'count': 3}," +
            "{'item': 'bond_ribbon', 'count': 2}]}," +
            "{'floors': [6, 7, 8, 9], 'items': [{'item': 'dew_sturdy', 'count': 2}," +
            "{'item': 'charm_temper', 'count': 3}," +
            "{'item': 'bond_ribbon', 'count': 2}]}], 'floorFruit': 'glow_fruit', 'lamp': {'item': 'revival_lamp', 'floors': [2, 3, 4, 6, 7, 8]}, 'startBag': [{'item': 'bond_ribbon', 'count': 1}," +
            "{'item': 'small_glow_fruit', 'count': 1}], 'dropChancePct': 10}";

        private const string Bosses =
            "{'version': 1, 'bosses': [{'species': 'moundmother', 'floor': 5, 'map': ['#####################', '#####################', '#####################', '###...............###', '###.......x.......###', '###...............###', '###...P.......P...###', '###.......B.......###', '###...............###', '###...............###', '###...............###', '###...............###', '###...............###', '###...............###', '###...P.......P...###', '###...............###', '###...............###', '###...............###', '##########.##########', '##########<##########', '#####################'], 'phase2HpPct': 50, 'phase2': {'selfStatus': 'guarded', 'selfStatusTurns': 10, 'forcedMove': 'burrow_call', 'clearStatuses': false}, 'reward': [{'item': 'dew_sturdy', 'count': 1}," +
            "{'item': 'bond_ribbon', 'count': 1}," +
            "{'item': 'glow_fruit', 'count': 1}], 'killExp': 40, 'victory': false, 'expectedAllyCells': [[10, 18], [10, 17]]}," +
            "{'species': 'bellcrab', 'floor': 10, 'map': ['#####################', '#####################', '#####################', '###...............###', '###.ww.........ww.###', '###.ww.........ww.###', '###...............###', '###....P.....P....###', '###.......B.......###', '###...............###', '###...............###', '###...............###', '###...............###', '###....P.....P....###', '###...............###', '###.ww.........ww.###', '###.ww.........ww.###', '###...............###', '##########.##########', '##########<##########', '#####################'], 'phase2HpPct': 50, 'phase2': {'selfStatus': null, 'selfStatusTurns': 0, 'forcedMove': null, 'clearStatuses': true}, 'reward': [], 'killExp': 0, 'victory': true, 'expectedAllyCells': [[10, 18], [10, 17]]}]}";

        private const string Progression =
            "{'version': 1, 'maxLevel': 20, 'evolveLevel': 7, 'need': {'mul': 5, 'add': 1}, 'killExpBase': 2, 'decay': [{'maxDiff': 2, 'pct': 100}," +
            "{'maxDiff': 4, 'pct': 50}," +
            "{'maxDiff': null, 'pct': 0}]}";

        private const string Balance =
            "{'version': 1, 'values': {'wildHpPct': 75, 'wildAtkPct': 70, 'respawnInterval': 60, 'regenInterval': 10, 'regenPct': 5, 'restMaxTurns': 200, 'lightMax': 500, 'lightStart': 500, 'lightDim': 100, 'lightOutHpInterval': 5, 'sightRadiusSq': 72, 'bagSlots': 16, 'throwRange': 5, 'searchRadius': 3, 'manualDiscoverPct': 25, 'hiddenTrapPct': 60, 'waterAgiBonus': 3, 'hitMin': 20, 'hitMax': 100, 'hitAgiFactor': 3, 'varianceMin': 90, 'varianceMax': 110, 'stabPct': 125, 'wakePct': 30, 'investigateWaits': 3, 'traitFleeTurns': 8, 'focusUnseenTurns': 5, 'allyHealHpPct': 40, 'allyFollowDistance': 2, 'followTargetRange': 3, 'buffRange': 3, 'recruitBase': 20, 'recruitHpFactorTenths': 6, 'recruitStatusBonus': 15, 'recruitLevelPenalty': 10, 'recruitMin': 5, 'recruitMax': 95, 'respawnMinWalk': 10}}";

        private const string Guides =
            "{'version': 1, 'guides': [{'id': 'G01', 'text': '가이드 1'}," +
            "{'id': 'G02', 'text': '가이드 2'}," +
            "{'id': 'G03', 'text': '가이드 3'}," +
            "{'id': 'G04', 'text': '가이드 4'}," +
            "{'id': 'G05', 'text': '가이드 5'}," +
            "{'id': 'G06', 'text': '가이드 6'}," +
            "{'id': 'G07', 'text': '가이드 7'}," +
            "{'id': 'G08', 'text': '가이드 8'}," +
            "{'id': 'G09', 'text': '가이드 9'}," +
            "{'id': 'G10', 'text': '가이드 10'}," +
            "{'id': 'G11', 'text': '가이드 11'}," +
            "{'id': 'G12', 'text': '가이드 12'}]}";
    }
}
