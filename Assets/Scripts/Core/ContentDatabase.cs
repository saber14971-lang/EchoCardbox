using System;
using System.Collections.Generic;

namespace EchoCardbox.Core
{
    [Serializable]
    public sealed class EnemyMoveDef
    {
        public string Name;
        public EnemyActionKind Kind;
        public int Damage;
        public int Hits = 1;
        public int Block;
        public int Strength;
        public int Weak;
        public int Vulnerable;
        public int Heal;
        public int Regen;
        public int Thorns;
        public int Drain;
        public int Curse;
        public int Cooldown;
        public string Hint;

        public EnemyMoveDef(
            string name,
            EnemyActionKind kind,
            string hint,
            int damage = 0,
            int hits = 1,
            int block = 0,
            int strength = 0,
            int weak = 0,
            int vulnerable = 0,
            int heal = 0,
            int regen = 0,
            int thorns = 0,
            int drain = 0,
            int curse = 0)
        {
            Name = name;
            Kind = kind;
            Hint = hint;
            Damage = damage;
            Hits = Math.Max(1, hits);
            Block = block;
            Strength = strength;
            Weak = weak;
            Vulnerable = vulnerable;
            Heal = heal;
            Regen = regen;
            Thorns = thorns;
            Drain = drain;
            Curse = curse;
        }
    }

    [Serializable]
    public sealed class EnemyDef
    {
        public string Key;
        public string Name;
        public string Epithet;
        public string SpriteKey;
        public int MaxHp;
        public bool Boss;
        public float VisualScale = 1.55f;
        public float BobHeight = 0.04f;
        public float GroundLift;
        public string TintHex = "#FFFFFF";
        public EnemyMoveDef[] Pattern;
    }

    public static class ContentDatabase
    {
        private static readonly Dictionary<string, CardDef> CardsById = new Dictionary<string, CardDef>();
        private static readonly List<CardDef> CardList = new List<CardDef>();
        private static readonly Dictionary<string, EnemyDef> EnemiesByKey = new Dictionary<string, EnemyDef>();

        public static IReadOnlyList<CardDef> AllCards
        {
            get { return CardList; }
        }

        static ContentDatabase()
        {
            BuildCards();
            BuildEnemies();
        }

        public static CardDef GetCard(string id)
        {
            CardDef card;
            if (!CardsById.TryGetValue(id, out card))
            {
                throw new KeyNotFoundException("Unknown card id: " + id);
            }
            return card;
        }

        public static EnemyDef GetEnemy(string key)
        {
            EnemyDef enemy;
            if (!EnemiesByKey.TryGetValue(key, out enemy))
            {
                throw new KeyNotFoundException("Unknown enemy key: " + key);
            }
            return enemy;
        }

        public static IReadOnlyDictionary<string, EnemyDef> AllEnemies
        {
            get { return EnemiesByKey; }
        }

        public static List<CardDef> RewardPool()
        {
            List<CardDef> pool = new List<CardDef>();
            foreach (CardDef card in CardList)
            {
                if (card.Rarity != CardRarity.Starter)
                {
                    pool.Add(card);
                }
            }
            return pool;
        }

        public static List<CardInstance> BuildStarterDeck()
        {
            return new List<CardInstance>
            {
                new CardInstance("ink_blade"),
                new CardInstance("ink_blade"),
                new CardInstance("ink_blade"),
                new CardInstance("ink_blade"),
                new CardInstance("bell_shield"),
                new CardInstance("bell_shield"),
                new CardInstance("bell_shield"),
                new CardInstance("echo_slash"),
                new CardInstance("dampen"),
                new CardInstance("page_turn")
            };
        }

        public static string RegionEnemyKey(RegionId region)
        {
            switch (region)
            {
                case RegionId.Archive:
                    return "ink_crawler";
                case RegionId.Garden:
                    return "pollen_moth";
                case RegionId.Forge:
                    return "slag_gear";
                default:
                    return "page_worm";
            }
        }

        public static string[] RegionEnemyKeys(RegionId region)
        {
            switch (region)
            {
                case RegionId.Archive:
                    return new[] { "ink_crawler", "blank_haunt" };
                case RegionId.Garden:
                    return new[] { "pollen_moth", "mirror_newt" };
                case RegionId.Forge:
                    return new[] { "slag_gear", "ember_hound" };
                default:
                    return new[] { "page_worm", "pendulum_acolyte" };
            }
        }

        public static string RegionBossKey(RegionId region)
        {
            switch (region)
            {
                case RegionId.Archive:
                    return "archive_warden";
                case RegionId.Garden:
                    return "garden_warden";
                case RegionId.Forge:
                    return "forge_warden";
                default:
                    return "belfry_warden";
            }
        }

        private static EffectSpec E(EffectType type, int amount, int bonusAmount = 0)
        {
            return new EffectSpec(type, amount, bonusAmount);
        }

        private static CardDef AddCard(
            string id,
            string name,
            string latin,
            string glyph,
            string iconKey,
            CardType type,
            CardRarity rarity,
            RegionId affinity,
            int cost,
            string description,
            string upgradedDescription,
            string flavor,
            EffectSpec[] effects,
            EffectSpec[] upgradedEffects,
            bool exhaust = false,
            bool upgradedExhaust = false,
            int upgradeCost = -1)
        {
            CardDef card = new CardDef
            {
                Id = id,
                Name = name,
                LatinName = latin,
                IconGlyph = glyph,
                IconKey = iconKey,
                Type = type,
                Rarity = rarity,
                Affinity = affinity,
                Cost = cost,
                UpgradeCost = upgradeCost,
                Description = description,
                UpgradedDescription = upgradedDescription,
                Flavor = flavor,
                Effects = effects,
                UpgradeEffects = upgradedEffects,
                Exhaust = exhaust,
                UpgradeExhaust = upgradedExhaust
            };
            CardsById.Add(id, card);
            CardList.Add(card);
            return card;
        }

        private static void BuildCards()
        {
            AddCard(
                "ink_blade", "墨刃", "INK BLADE", "刃", "icon_attack",
                CardType.Attack, CardRarity.Starter, RegionId.Archive, 1,
                "造成 6 点伤害。",
                "造成 9 点伤害。",
                "一段被磨得发亮的挥斩，连墨迹都来不及扩散。",
                new[] { E(EffectType.Damage, 6) },
                new[] { E(EffectType.Damage, 9) });

            AddCard(
                "bell_shield", "钟盾", "BELL SHIELD", "盾", "icon_skill",
                CardType.Skill, CardRarity.Starter, RegionId.Belfry, 1,
                "获得 5 点格挡。",
                "获得 8 点格挡。",
                "钟声落下之前，铜壁会替拾响人记住疼痛。",
                new[] { E(EffectType.Block, 5) },
                new[] { E(EffectType.Block, 8) });

            AddCard(
                "echo_slash", "回响斩", "ECHO SLASH", "响", "icon_attack",
                CardType.Attack, CardRarity.Starter, RegionId.Archive, 1,
                "造成 5 点伤害。抽 1 张牌。",
                "造成 7 点伤害。抽 1 张牌。",
                "第一击属于现在，第二道弧光来自刚才。",
                new[] { E(EffectType.Damage, 5), E(EffectType.Draw, 1) },
                new[] { E(EffectType.Damage, 7), E(EffectType.Draw, 1) });

            AddCard(
                "dampen", "定响", "DAMPEN", "定", "icon_skill",
                CardType.Skill, CardRarity.Starter, RegionId.Archive, 1,
                "使目标虚弱 2 回合。",
                "使目标虚弱 3 回合。",
                "让一段声音迟到，敌人的动作也会跟着迟疑。",
                new[] { E(EffectType.ApplyWeak, 2) },
                new[] { E(EffectType.ApplyWeak, 3) });

            AddCard(
                "page_turn", "翻页", "PAGE TURN", "页", "icon_skill",
                CardType.Skill, CardRarity.Starter, RegionId.Archive, 0,
                "抽 1 张牌。消耗。",
                "抽 2 张牌。消耗。",
                "书页翻过去的瞬间，下一段记忆已经来到手中。",
                new[] { E(EffectType.Draw, 1) },
                new[] { E(EffectType.Draw, 2) },
                true, true);

            AddCard(
                "arc_blade", "弧刃", "ARC BLADE", "弧", "icon_attack",
                CardType.Attack, CardRarity.Common, RegionId.Archive, 1,
                "对所有敌人造成 6 点伤害。",
                "对所有敌人造成 9 点伤害。",
                "把一次挥斩折成扇形，让每一页都同时受击。",
                new[] { E(EffectType.DamageAll, 6) },
                new[] { E(EffectType.DamageAll, 9) });

            AddCard(
                "copper_impact", "铜光冲击", "COPPER IMPACT", "铜", "icon_attack",
                CardType.Attack, CardRarity.Uncommon, RegionId.Forge, 2,
                "造成 16 点伤害。",
                "造成 21 点伤害。",
                "把整座钟楼的余响压进一记重击。",
                new[] { E(EffectType.Damage, 16) },
                new[] { E(EffectType.Damage, 21) });

            AddCard(
                "rebind_bell", "重铸之钟", "REBIND THE BELL", "铸", "icon_skill",
                CardType.Skill, CardRarity.Uncommon, RegionId.Forge, 2,
                "获得 12 点格挡。使目标虚弱 2 回合。",
                "获得 16 点格挡。使目标虚弱 3 回合。",
                "铜舌铁匠说，裂缝不是瑕疵，是下一次鸣响的入口。",
                new[] { E(EffectType.Block, 12), E(EffectType.ApplyWeak, 2) },
                new[] { E(EffectType.Block, 16), E(EffectType.ApplyWeak, 3) });

            AddCard(
                "resonance_surge", "余响共振", "RESONANCE SURGE", "振", "icon_skill",
                CardType.Skill, CardRarity.Common, RegionId.Belfry, 0,
                "获得 1 点共鸣和 1 点力量。消耗。",
                "获得 1 点共鸣和 2 点力量。消耗。",
                "两次钟声叠在一起，便多出一次行动，也多留下一分力量。",
                new[] { E(EffectType.GainEnergy, 1), E(EffectType.ApplyStrength, 1) },
                new[] { E(EffectType.GainEnergy, 1), E(EffectType.ApplyStrength, 2) },
                true, true);

            AddCard(
                "old_engraving", "旧日刻痕", "OLD ENGRAVING", "刻", "icon_power",
                CardType.Power, CardRarity.Uncommon, RegionId.Archive, 1,
                "获得 2 点力量。",
                "获得 3 点力量。",
                "旧牌手把勇气刻进金属，后来的人只需把它读完。",
                new[] { E(EffectType.ApplyStrength, 2) },
                new[] { E(EffectType.ApplyStrength, 3) });

            AddCard(
                "memory_shard", "记忆裂片", "MEMORY SHARD", "裂", "icon_attack",
                CardType.Attack, CardRarity.Uncommon, RegionId.Garden, 1,
                "造成 8 点伤害。使目标易伤 2 回合。",
                "造成 11 点伤害。使目标易伤 3 回合。",
                "被打碎的记忆反而更锋利，因为每一面都能割人。",
                new[] { E(EffectType.Damage, 8), E(EffectType.ApplyVulnerable, 2) },
                new[] { E(EffectType.Damage, 11), E(EffectType.ApplyVulnerable, 3) });

            AddCard(
                "forgotten_tide", "遗忘之潮", "FORGOTTEN TIDE", "潮", "icon_skill",
                CardType.Skill, CardRarity.Uncommon, RegionId.Garden, 1,
                "使所有敌人易伤 2 回合、虚弱 2 回合。",
                "使所有敌人易伤 3 回合、虚弱 3 回合。",
                "静默潮并不摧毁什么，它只是让敌人忘记如何站稳。",
                new[] { E(EffectType.ApplyVulnerableAll, 2), E(EffectType.ApplyWeakAll, 2) },
                new[] { E(EffectType.ApplyVulnerableAll, 3), E(EffectType.ApplyWeakAll, 3) });

            AddCard(
                "tongue_strike", "铜舌锻打", "TONGUE STRIKE", "锻", "icon_attack",
                CardType.Attack, CardRarity.Common, RegionId.Forge, 1,
                "造成 7 点伤害。获得 4 点格挡。",
                "造成 10 点伤害。获得 5 点格挡。",
                "攻与守同时落下，像铁匠一锤一锤把牌面敲平。",
                new[] { E(EffectType.Damage, 7), E(EffectType.Block, 4) },
                new[] { E(EffectType.Damage, 10), E(EffectType.Block, 5) });

            AddCard(
                "warden_pin", "守响者之钉", "WARDEN'S PIN", "钉", "icon_attack",
                CardType.Attack, CardRarity.Uncommon, RegionId.Belfry, 1,
                "造成 4 点伤害。获得 4 点格挡。抽 1 张牌。",
                "造成 6 点伤害。获得 6 点格挡。抽 1 张牌。",
                "把一段记忆钉在当前，不让它继续滑向静默。",
                new[] { E(EffectType.Damage, 4), E(EffectType.Block, 4), E(EffectType.Draw, 1) },
                new[] { E(EffectType.Damage, 6), E(EffectType.Block, 6), E(EffectType.Draw, 1) });

            AddCard(
                "primordial_echo", "原初·回声", "PRIMORDIAL ECHO", "原", "icon_attack",
                CardType.Attack, CardRarity.Rare, RegionId.Belfry, 2,
                "造成 20 点伤害。抽 2 张牌。消耗。",
                "造成 27 点伤害。抽 2 张牌。消耗。",
                "第一张牌第一次被敲响时的声音，仍在这张残页里。",
                new[] { E(EffectType.Damage, 20), E(EffectType.Draw, 2) },
                new[] { E(EffectType.Damage, 27), E(EffectType.Draw, 2) },
                true, true);

            AddCard(
                "clockwork_heart", "钟芯律动", "CLOCKWORK HEART", "芯", "icon_power",
                CardType.Power, CardRarity.Rare, RegionId.Belfry, 1,
                "获得 1 点力量，回复 4 点生命。",
                "获得 2 点力量，回复 6 点生命。",
                "只要钟芯还在跳，拾响人就不必独自维持节奏。",
                new[] { E(EffectType.ApplyStrength, 1), E(EffectType.Heal, 4) },
                new[] { E(EffectType.ApplyStrength, 2), E(EffectType.Heal, 6) });

            AddCard(
                "silent_rewind", "静默逆流", "SILENT REWIND", "逆", "icon_skill",
                CardType.Skill, CardRarity.Rare, RegionId.Garden, 1,
                "获得 10 点格挡。抽 1 张牌。",
                "获得 14 点格挡。抽 2 张牌。",
                "潮水退回去一寸，时间便多给一次选择。",
                new[] { E(EffectType.Block, 10), E(EffectType.Draw, 1) },
                new[] { E(EffectType.Block, 14), E(EffectType.Draw, 2) });

            AddCard(
                "clock_riposte", "钟摆反击", "PENDULUM RIPOSTE", "反", "icon_attack",
                CardType.Attack, CardRarity.Common, RegionId.Forge, 1,
                "造成等同于当前格挡 + 2 的伤害。",
                "造成等同于当前格挡 + 4 的伤害。",
                "先守住一拍，再把同样的重量还给对手。",
                new[] { E(EffectType.DamageEqualToBlock, 2) },
                new[] { E(EffectType.DamageEqualToBlock, 4) });

            AddCard(
                "cracked_echo", "裂响", "CRACKED ECHO", "裂", "icon_attack",
                CardType.Attack, CardRarity.Common, RegionId.Archive, 1,
                "造成 5 点伤害；若目标易伤，额外造成 6 点。",
                "造成 7 点伤害；若目标易伤，额外造成 8 点。",
                "裂痕已经存在，你只需要把回声敲在正确的位置。",
                new[] { E(EffectType.DamageIfVulnerable, 5, 6) },
                new[] { E(EffectType.DamageIfVulnerable, 7, 8) });

            AddCard(
                "suppression", "压制回声", "SUPPRESSED ECHO", "压", "icon_attack",
                CardType.Attack, CardRarity.Common, RegionId.Belfry, 1,
                "造成 5 点伤害；若目标虚弱，额外造成 6 点。",
                "造成 7 点伤害；若目标虚弱，额外造成 8 点。",
                "让敌人的节拍慢下来，再趁空隙落子。",
                new[] { E(EffectType.DamageIfWeak, 5, 6) },
                new[] { E(EffectType.DamageIfWeak, 7, 8) });

            AddCard(
                "ink_chain", "墨链", "INK CHAIN", "链", "icon_attack",
                CardType.Attack, CardRarity.Uncommon, RegionId.Archive, 1,
                "造成 4 点伤害。使目标易伤 2 回合。抽 1 张牌。",
                "造成 6 点伤害。使目标易伤 3 回合。抽 1 张牌。",
                "墨迹连成一条线，下一张牌便知道该落在哪里。",
                new[] { E(EffectType.Damage, 4), E(EffectType.ApplyVulnerable, 2), E(EffectType.Draw, 1) },
                new[] { E(EffectType.Damage, 6), E(EffectType.ApplyVulnerable, 3), E(EffectType.Draw, 1) });

            AddCard(
                "pale_fog", "白雾", "PALE FOG", "雾", "icon_skill",
                CardType.Skill, CardRarity.Common, RegionId.Garden, 1,
                "获得 5 点格挡。使所有敌人虚弱 2 回合。",
                "获得 7 点格挡。使所有敌人虚弱 3 回合。",
                "雾没有重量，却能让每一件兵器都慢下来。",
                new[] { E(EffectType.Block, 5), E(EffectType.ApplyWeakAll, 2) },
                new[] { E(EffectType.Block, 7), E(EffectType.ApplyWeakAll, 3) });

            AddCard(
                "copper_battery", "铜芯蓄能", "COPPER RESERVOIR", "蓄", "icon_skill",
                CardType.Skill, CardRarity.Common, RegionId.Forge, 0,
                "获得 1 点共鸣。抽 1 张牌。消耗。",
                "获得 1 点共鸣。抽 2 张牌。消耗。",
                "一小段被压紧的钟声，足够让下一张牌准时响起。",
                new[] { E(EffectType.GainEnergy, 1), E(EffectType.Draw, 1) },
                new[] { E(EffectType.GainEnergy, 1), E(EffectType.Draw, 2) },
                true, true);

            AddCard(
                "ash_echo", "灰烬回响", "ASHEN ECHO", "灰", "icon_attack",
                CardType.Attack, CardRarity.Common, RegionId.Forge, 1,
                "造成 9 点伤害。消耗。",
                "造成 13 点伤害。消耗。",
                "烧尽的牌不会回到弃牌堆，但响声会留在这一刻。",
                new[] { E(EffectType.Damage, 9) },
                new[] { E(EffectType.Damage, 13) },
                true, true);

            AddCard(
                "red_ink_cut", "朱墨裁页", "VERMILION CUT", "裁", "icon_attack",
                CardType.Attack, CardRarity.Rare, RegionId.Archive, 2,
                "造成 12 点伤害；若目标易伤，额外造成 10 点。抽 1 张牌。",
                "造成 16 点伤害；若目标易伤，额外造成 14 点。抽 1 张牌。",
                "红笔一落，错误的段落连同它的辩护一起消失。",
                new[] { E(EffectType.DamageIfVulnerable, 12, 10), E(EffectType.Draw, 1) },
                new[] { E(EffectType.DamageIfVulnerable, 16, 14), E(EffectType.Draw, 1) });

            AddCard(
                "forge_heart", "炉心过载", "OVERLOADED HEART", "炉", "icon_power",
                CardType.Power, CardRarity.Uncommon, RegionId.Forge, 1,
                "失去 4 点生命，获得 3 点力量。",
                "失去 4 点生命，获得 4 点力量。",
                "炉膛不会询问铁是否准备好了，它只负责把火烧旺。",
                new[] { E(EffectType.LoseHp, 4), E(EffectType.ApplyStrength, 3) },
                new[] { E(EffectType.LoseHp, 4), E(EffectType.ApplyStrength, 4) });

            AddCard(
                "garden_bloom", "花园盛放", "GARDEN BLOOM", "绽", "icon_skill",
                CardType.Skill, CardRarity.Uncommon, RegionId.Garden, 2,
                "使所有敌人易伤 2 回合、虚弱 2 回合。回复 3 点生命。",
                "使所有敌人易伤 3 回合、虚弱 3 回合。回复 5 点生命。",
                "扭曲的记忆也会开花，只是花香总让人忘记来路。",
                new[] { E(EffectType.ApplyVulnerableAll, 2), E(EffectType.ApplyWeakAll, 2), E(EffectType.Heal, 3) },
                new[] { E(EffectType.ApplyVulnerableAll, 3), E(EffectType.ApplyWeakAll, 3), E(EffectType.Heal, 5) });

            AddCard(
                "memory_knot", "记忆结", "MEMORY KNOT", "结", "icon_skill",
                CardType.Skill, CardRarity.Common, RegionId.Archive, 0,
                "抽 2 张牌。消耗。",
                "抽 3 张牌。消耗。",
                "把两段互不相干的记忆系在一起，下一条路就出现了。",
                new[] { E(EffectType.Draw, 2) },
                new[] { E(EffectType.Draw, 3) },
                true, true);

            AddCard(
                "bell_breaker", "断钟槌", "BELLBREAKER", "槌", "icon_attack",
                CardType.Attack, CardRarity.Rare, RegionId.Forge, 2,
                "造成等同于当前格挡 + 6 的伤害。",
                "造成等同于当前格挡 + 10 的伤害。",
                "当钟壁足够厚，守钟人也会忘记它原本是用来保护什么的。",
                new[] { E(EffectType.DamageEqualToBlock, 6) },
                new[] { E(EffectType.DamageEqualToBlock, 10) });

            AddCard(
                "static_noise", "静默杂音", "STATIC NOISE", "杂", "icon_exhaust",
                CardType.Skill, CardRarity.Starter, RegionId.Belfry, 99,
                "无法打出。被敌人塞入牌匣，占据手牌。",
                "无法打出。被敌人塞入牌匣，占据手牌。",
                "一段不属于任何记忆的空白，卡在指缝里。",
                Array.Empty<EffectSpec>(),
                Array.Empty<EffectSpec>());
        }

        private static EnemyMoveDef Move(
            string name,
            EnemyActionKind kind,
            string hint,
            int damage = 0,
            int hits = 1,
            int block = 0,
            int strength = 0,
            int weak = 0,
            int vulnerable = 0,
            int heal = 0,
            int regen = 0,
            int thorns = 0,
            int drain = 0,
            int curse = 0)
        {
            return new EnemyMoveDef(name, kind, hint, damage, hits, block, strength, weak, vulnerable, heal, regen, thorns, drain, curse);
        }

        private static void AddEnemy(
            string key,
            string name,
            string epithet,
            string spriteKey,
            int maxHp,
            bool boss,
            params EnemyMoveDef[] pattern)
        {
            EnemiesByKey.Add(key, new EnemyDef
            {
                Key = key,
                Name = name,
                Epithet = epithet,
                SpriteKey = spriteKey,
                MaxHp = maxHp,
                Boss = boss,
                Pattern = pattern
            });
            foreach (EnemyMoveDef move in pattern)
            {
                move.Cooldown = DefaultCooldown(move.Kind);
            }
        }

        private static int DefaultCooldown(EnemyActionKind kind)
        {
            switch (kind)
            {
                case EnemyActionKind.Buff:
                case EnemyActionKind.DefendBuff:
                case EnemyActionKind.Debuff:
                case EnemyActionKind.AttackDebuff:
                case EnemyActionKind.Drain:
                case EnemyActionKind.Cleanse:
                case EnemyActionKind.Heal:
                    return 2;
                case EnemyActionKind.Regen:
                case EnemyActionKind.Thorns:
                case EnemyActionKind.Curse:
                    return 3;
                default:
                    return 0;
            }
        }

        private static void StyleEnemy(
            string key,
            float visualScale,
            float bobHeight,
            float groundLift,
            string tintHex)
        {
            EnemyDef enemy = EnemiesByKey[key];
            enemy.VisualScale = visualScale;
            enemy.BobHeight = bobHeight;
            enemy.GroundLift = groundLift;
            enemy.TintHex = tintHex;
        }

        private static void BuildEnemies()
        {
            AddEnemy(
                "ink_crawler", "墨渍爬虫", "档案馆的残墨", "ink_crawler", 28, false,
                Move("渗墨", EnemyActionKind.Attack, "扑上来咬住记忆", 6),
                Move("溅裂", EnemyActionKind.AttackDebuff, "墨点会拖慢你的动作", 4, weak: 1),
                Move("凝墨", EnemyActionKind.Defend, "缩成一团乌黑的硬壳", block: 6),
                Move("结壳", EnemyActionKind.Thorns, "墨壳竖起尖刺，碰它的人会疼", thorns: 3));

            AddEnemy(
                "blank_haunt", "空页游魂", "被撕去正文的空白页", "blank_haunt", 26, false,
                Move("空白凝视", EnemyActionKind.Debuff, "它让你忘记下一句咒文", weak: 2),
                Move("纸角拍击", EnemyActionKind.Attack, "锋利的纸边贴地扫来", 6),
                Move("折起自己", EnemyActionKind.Defend, "它把自己折成一块薄盾", block: 7),
                Move("塞入空白", EnemyActionKind.Curse, "把一张空白页塞进你的牌匣", curse: 1));

            AddEnemy(
                "page_worm", "折页书虫", "被翻坏的目录", "page_worm", 34, false,
                Move("翻页咬合", EnemyActionKind.Attack, "两片书页同时合拢", 5, hits: 2),
                Move("卷册", EnemyActionKind.AttackDefend, "咬一口，再把身体卷紧", 7, block: 5),
                Move("缺字", EnemyActionKind.Debuff, "它咬掉了你下一句话", weak: 2),
                Move("蛀补", EnemyActionKind.Regen, "它啃食纸屑修补自己", regen: 3));

            AddEnemy(
                "pendulum_acolyte", "钟摆侍从", "无人敲响时仍在报时的侍者", "pendulum_acolyte", 36, false,
                Move("钟摆横扫", EnemyActionKind.Attack, "铜摆连续扫过两次", 5, hits: 2),
                Move("停钟", EnemyActionKind.Debuff, "它让上一拍迟迟不来", weak: 2),
                Move("回摆", EnemyActionKind.AttackDefend, "退后的摆锤同时护住身体", 6, block: 7),
                Move("整点", EnemyActionKind.Buff, "侍从重新校准了力量", strength: 2),
                Move("滞响", EnemyActionKind.Drain, "它拖住你下一拍的共鸣", drain: 1));

            AddEnemy(
                "pollen_moth", "铜粉鳞蛾", "沉没花园的幻觉", "pollen_moth", 32, false,
                Move("鳞粉", EnemyActionKind.Debuff, "呼吸会变得沉重", weak: 2, vulnerable: 2),
                Move("俯冲", EnemyActionKind.Attack, "翅缘像铜片一样切下", 8),
                Move("孢雾", EnemyActionKind.AttackDefend, "雾里藏着一次撞击", 5, block: 7),
                Move("褪鳞", EnemyActionKind.Cleanse, "它抖落鳞粉，抹去身上的异常"));

            AddEnemy(
                "mirror_newt", "镜水蝾螈", "把倒影当成记忆的池底生物", "mirror_newt", 30, false,
                Move("镜面凝视", EnemyActionKind.Debuff, "倒影中的动作总是慢半拍", vulnerable: 2),
                Move("铜尾击", EnemyActionKind.Attack, "镜面尾端突然抽来", 7),
                Move("沉入水镜", EnemyActionKind.AttackDefend, "它消失一瞬，又带着水花撞出", 5, block: 8),
                Move("水镜愈合", EnemyActionKind.Regen, "水面替它抚平伤口", regen: 4));

            AddEnemy(
                "slag_gear", "炉渣齿轮", "仍在空转的残件", "slag_gear", 38, false,
                Move("蓄热", EnemyActionKind.Buff, "炉膛正在变亮", strength: 2),
                Move("压碾", EnemyActionKind.Attack, "整只齿轮向你滚来", 9),
                Move("铁水喷口", EnemyActionKind.AttackDefend, "一面硬化，一面喷出余烬", 7, block: 6),
                Move("淬渣", EnemyActionKind.Thorns, "齿轮边缘淬出尖渣", thorns: 4));

            AddEnemy(
                "ember_hound", "熔渣炉犬", "循着旧牌气味追来的四足炉兽", "ember_hound", 34, false,
                Move("扑咬", EnemyActionKind.Attack, "炉犬压低身体后猛然扑来", 8),
                Move("喷焰", EnemyActionKind.AttackDebuff, "炉口喷出灼热的余烬", 5, vulnerable: 2),
                Move("磨牙", EnemyActionKind.Buff, "它把熔渣咬得更亮", strength: 2),
                Move("灼息", EnemyActionKind.Drain, "灼热让你下一拍迟缓", drain: 1));

            AddEnemy(
                "archive_warden", "档案守响者", "把记忆钉成书页的旧牌手", "archive_warden", 68, true,
                Move("墨刃", EnemyActionKind.Attack, "墨线沿着纸边切来", 9),
                Move("翻页成钉", EnemyActionKind.Attack, "每一页都锋利", 5, hits: 2),
                Move("合卷", EnemyActionKind.DefendBuff, "书脊合拢，旧技重新装上", block: 8, strength: 1),
                Move("删去姓名", EnemyActionKind.AttackDebuff, "被划掉的部分会变得迟钝", 11, weak: 2),
                Move("夹入空白", EnemyActionKind.Curse, "它把空白页夹进你的牌匣", curse: 1));

            AddEnemy(
                "garden_warden", "花园守响者", "让根须记住旧名字的守园人", "garden_warden", 70, true,
                Move("缠根", EnemyActionKind.AttackDebuff, "根须拖慢脚步", 10, weak: 1),
                Move("花粉幻梦", EnemyActionKind.Debuff, "现实暂时褪色", weak: 2, vulnerable: 2),
                Move("回芽", EnemyActionKind.AttackDefend, "藤甲包住伤口", 7, block: 8),
                Move("盛放", EnemyActionKind.Attack, "三根荆刺依次刺出", 5, hits: 3),
                Move("根须再生", EnemyActionKind.Regen, "根须持续修补藤甲", regen: 4));

            AddEnemy(
                "forge_warden", "熔炉守响者", "把牌烧成铁水的锻师", "forge_warden", 76, true,
                Move("炉压", EnemyActionKind.Buff, "压力表已经发红", strength: 2),
                Move("铜锤", EnemyActionKind.Attack, "整座锻台随锤落下", 12),
                Move("熔流", EnemyActionKind.AttackDefend, "熔渣冷却成一层硬壳", 8, block: 10),
                Move("过载", EnemyActionKind.AttackDebuff, "连续爆裂并灼出破绽", 6, hits: 2, vulnerable: 2),
                Move("熔壳反刺", EnemyActionKind.Thorns, "熔壳竖起反刺", thorns: 4));

            AddEnemy(
                "belfry_warden", "钟楼守响者", "旧日牌手之首 · 记得所有循环", "belfry_warden", 98, true,
                Move("三刻报时", EnemyActionKind.Attack, "三声钟响依次落下", 6, hits: 3),
                Move("停摆", EnemyActionKind.Debuff, "整座钟楼安静了一拍", weak: 2, vulnerable: 3),
                Move("守钟人之怒", EnemyActionKind.DefendBuff, "钟壁闭合，余响变得沉重", block: 8, strength: 2),
                Move("终声", EnemyActionKind.Attack, "最后一响足以震散牌匣", 15),
                Move("旧日回响", EnemyActionKind.AttackDefend, "旧牌手从你身后再出一次牌", 8, block: 10),
                Move("滞钟", EnemyActionKind.Drain, "它让下一拍共鸣迟到", drain: 1));

            StyleEnemy("ink_crawler", 1.5f, 0.035f, 0.02f, "#E6F6FF");
            StyleEnemy("blank_haunt", 1.45f, 0.15f, 0.72f, "#FFF7DD");
            StyleEnemy("page_worm", 1.5f, 0.055f, 0.04f, "#E5F5EC");
            StyleEnemy("pendulum_acolyte", 1.58f, 0.06f, 0.04f, "#F6F0DF");
            StyleEnemy("pollen_moth", 1.55f, 0.14f, 0.62f, "#E8FFF7");
            StyleEnemy("mirror_newt", 1.5f, 0.035f, 0.04f, "#DFFFF6");
            StyleEnemy("slag_gear", 1.6f, 0.03f, 0.02f, "#FFE6D7");
            StyleEnemy("ember_hound", 1.55f, 0.035f, 0.03f, "#FFE9DE");
            StyleEnemy("archive_warden", 1.62f, 0.035f, 0f, "#FFF5E6");
            StyleEnemy("garden_warden", 1.62f, 0.05f, 0.03f, "#F0FFF4");
            StyleEnemy("forge_warden", 1.68f, 0.035f, 0f, "#FFF0E6");
            StyleEnemy("belfry_warden", 1.64f, 0.045f, 0.02f, "#FFFBF0");
        }
    }
}
