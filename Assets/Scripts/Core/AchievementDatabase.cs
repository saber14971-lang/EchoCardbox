using System;
using System.Collections.Generic;

namespace EchoCardbox.Core
{
    public sealed class AchievementDef
    {
        public string Id;
        public string Name;
        public string Description;
        public string Hint;
        public bool Hidden;

        public AchievementDef(string id, string name, string description, string hint, bool hidden = false)
        {
            Id = id;
            Name = name;
            Description = description;
            Hint = hint;
            Hidden = hidden;
        }
    }

    public static class AchievementDatabase
    {
        private static readonly List<AchievementDef> Achievements = new List<AchievementDef>
        {
            new AchievementDef("first_echo", "初次拾响", "赢得第一场战斗。", "让一张残响牌发挥作用。"),
            new AchievementDef("archive_bound", "合上档案", "击败档案守响者。", "完成档案馆区的牌局。"),
            new AchievementDef("garden_clear", "穿过水镜", "击败花园守响者。", "沉没花园的根须会记住这场胜负。"),
            new AchievementDef("forge_clear", "重燃炉火", "击败熔炉守响者。", "让炉膛再次响起。"),
            new AchievementDef("loop_breaker", "钟声之外", "完成任意一种终局。", "在钟楼核心做出选择。"),
            new AchievementDef("hard_game", "旧日牌局", "击败旧日牌局难度下的守响者。", "选择带“旧日牌局”的守响者牌局节点。"),
            new AchievementDef("no_damage_warden", "不落一页", "无伤击败任意守响者。", "守住每一页，一次也不让墨迹溅到身上。", true),
            new AchievementDef("combo_architect", "共鸣编排", "单回合打出至少 4 张牌。", "让抽牌与共鸣在同一回合连起来。"),
            new AchievementDef("exhaust_echo", "归于余响", "单场战斗打出 3 张消耗牌。", "消耗不是失去，而是让回声停在正确的位置。"),
            new AchievementDef("thin_box", "轻装牌匣", "在牌组不超过 10 张时赢得战斗。", "少带一些记忆，也许会走得更远。", true),
            new AchievementDef("collector", "残响收藏家", "让牌组达到 16 张。", "在战后奖励中不断扩充牌匣。"),
            new AchievementDef("city_regular", "城市旧识", "在远征中遇见 4 位不同 NPC。", "多走几次事件房，城市里还有人记得你。")
        };

        public static IReadOnlyList<AchievementDef> All
        {
            get { return Achievements; }
        }

        public static int Count
        {
            get { return Achievements.Count; }
        }

        public static int IndexOf(string id)
        {
            for (int i = 0; i < Achievements.Count; i++)
            {
                if (Achievements[i].Id == id)
                {
                    return i;
                }
            }
            return -1;
        }

        public static bool IsUnlocked(ProgressData progress, string id)
        {
            int index = IndexOf(id);
            return index >= 0 && progress != null && (progress.AchievementMask & (1 << index)) != 0;
        }

        public static AchievementDef TryUnlock(ProgressData progress, string id)
        {
            int index = IndexOf(id);
            if (index < 0 || progress == null)
            {
                return null;
            }
            int bit = 1 << index;
            if ((progress.AchievementMask & bit) != 0)
            {
                return null;
            }
            progress.AchievementMask |= bit;
            return Achievements[index];
        }

        public static int UnlockedCount(ProgressData progress)
        {
            int count = 0;
            if (progress == null)
            {
                return count;
            }
            for (int i = 0; i < Achievements.Count; i++)
            {
                if ((progress.AchievementMask & (1 << i)) != 0)
                {
                    count++;
                }
            }
            return count;
        }

        public static void MarkNpcSeen(ProgressData progress, string npcId)
        {
            int index = NarrativeDatabase.NpcIndex(npcId);
            if (progress != null && index >= 0)
            {
                progress.NpcSeenMask |= 1 << index;
            }
        }

        public static int NpcSeenCount(ProgressData progress)
        {
            if (progress == null)
            {
                return 0;
            }
            int count = 0;
            for (int i = 0; i < NarrativeDatabase.Count; i++)
            {
                if ((progress.NpcSeenMask & (1 << i)) != 0)
                {
                    count++;
                }
            }
            return count;
        }
    }
}
