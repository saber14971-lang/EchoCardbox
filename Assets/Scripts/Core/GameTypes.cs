using System;

namespace EchoCardbox.Core
{
    public enum RegionId
    {
        Archive = 0,
        Garden = 1,
        Forge = 2,
        Belfry = 3
    }

    public enum CardType
    {
        Attack,
        Skill,
        Power
    }

    public enum CardRarity
    {
        Starter,
        Common,
        Uncommon,
        Rare
    }

    public enum EffectType
    {
        Damage,
        DamageAll,
        Block,
        Draw,
        GainEnergy,
        ApplyWeak,
        ApplyVulnerable,
        ApplyWeakAll,
        ApplyVulnerableAll,
        ApplyStrength,
        Heal,
        LoseHp,
        DamageIfVulnerable,
        DamageIfWeak,
        DamageEqualToBlock
    }

    public enum BattlePhase
    {
        PlayerTurn,
        EnemyTurn,
        Victory,
        Defeat
    }

    public enum BattleEventKind
    {
        CardPlayed,
        DamageEnemy,
        EnemyBlocked,
        EnemyDied,
        PlayerBlock,
        PlayerDamage,
        PlayerHeal,
        Draw,
        Discard,
        Exhaust,
        Shuffle,
        Energy,
        EnemyAttack,
        EnemyBuff,
        EnemyDebuff,
        EnemyHeal,
        EnemyRegen,
        EnemyThorns,
        EnemyCurse,
        EnemyDrain,
        EnemyCleanse,
        Message
    }

    public enum EnemyActionKind
    {
        Attack,
        Defend,
        AttackDefend,
        Buff,
        DefendBuff,
        Debuff,
        AttackDebuff,
        Heal,
        Regen,
        Thorns,
        Curse,
        Drain,
        Cleanse
    }

    public enum NodeType
    {
        Battle,
        Event,
        Rest,
        Boss
    }

    public enum GameScreen
    {
        Title,
        Map,
        Battle,
        Reward,
        SafeNode,
        Victory,
        Defeat
    }

    public enum MenuPage
    {
        Closed,
        Root,
        Settings,
        Help,
        Achievements
    }

    public static class GameText
    {
        public static string RegionName(RegionId region)
        {
            switch (region)
            {
                case RegionId.Archive:
                    return "档案馆区";
                case RegionId.Garden:
                    return "沉没花园";
                case RegionId.Forge:
                    return "熔炉区";
                default:
                    return "共鸣钟楼";
            }
        }

        public static string RegionMotto(RegionId region)
        {
            switch (region)
            {
                case RegionId.Archive:
                    return "墨蓝与骨白 · 记录与遗忘";
                case RegionId.Garden:
                    return "青绿与铜锈 · 生长与扭曲";
                case RegionId.Forge:
                    return "暗红与熔金 · 锻造与消耗";
                default:
                    return "铜金与墨蓝 · 循环与选择";
            }
        }

        public static string CardTypeName(CardType type)
        {
            switch (type)
            {
                case CardType.Attack:
                    return "攻击";
                case CardType.Skill:
                    return "技能";
                default:
                    return "能力";
            }
        }

        public static string RarityName(CardRarity rarity)
        {
            switch (rarity)
            {
                case CardRarity.Starter:
                    return "基础";
                case CardRarity.Common:
                    return "普通";
                case CardRarity.Uncommon:
                    return "罕见";
                default:
                    return "稀有";
            }
        }
    }

    [Serializable]
    public sealed class ProgressData
    {
        public int EchoMarks;
        public int CompletedRuns;
        public int BestFloor;
        public int AchievementMask;
        public int NpcSeenMask;
    }
}
