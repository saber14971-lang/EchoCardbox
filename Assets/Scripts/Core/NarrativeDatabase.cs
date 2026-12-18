using System;
using System.Collections.Generic;

namespace EchoCardbox.Core
{
    public sealed class PageStoryDef
    {
        public int Floor;
        public string Title;
        public string Narration;
        public string BattleLine;
        public string BossLine;
        public bool BossPage;
    }

    public sealed class NpcEncounterDef
    {
        public string Id;
        public RegionId Region;
        public string Name;
        public string Role;
        public string Intro;
        public string MapHint;
        public string ChoiceAId;
        public string ChoiceALabel;
        public string ChoiceAHint;
        public string ChoiceBId;
        public string ChoiceBLabel;
        public string ChoiceBHint;
    }

    public static class NarrativeDatabase
    {
        private static readonly PageStoryDef[] PageStories =
        {
            new PageStoryDef
            {
                Floor = 0, Title = "仍写着名字的门", BossPage = false,
                Narration = "档案馆的门牌还记得你。至少，现在还记得。",
                BattleLine = "门后的墨渍像一枚还没干的句号。",
                BossLine = ""
            },
            new PageStoryDef
            {
                Floor = 1, Title = "被删去的姓名", BossPage = true,
                Narration = "书脊之间传来翻页声，像有人不断核对一份缺席的名单。",
                BattleLine = "",
                BossLine = "“凡被写下的，都该留在这里。”"
            },
            new PageStoryDef
            {
                Floor = 2, Title = "下沉的目录", BossPage = false,
                Narration = "石阶向下，目录却漂在水面上。每一页都指向不同的池底。",
                BattleLine = "水镜里有一个比你更早抬手的倒影。",
                BossLine = ""
            },
            new PageStoryDef
            {
                Floor = 3, Title = "根须记住的旧名", BossPage = true,
                Narration = "根须缠住断裂的牌面，把褪色的名字一圈圈藏在年轮里。",
                BattleLine = "",
                BossLine = "“忘记不是消失，只是开出另一朵花。”"
            },
            new PageStoryDef
            {
                Floor = 4, Title = "炉门未冷", BossPage = false,
                Narration = "炉门还开着，像在等一批迟到的牌。热浪替你翻开了下一页。",
                BattleLine = "齿轮咬合，炉火把你的影子拉得很长。",
                BossLine = ""
            },
            new PageStoryDef
            {
                Floor = 5, Title = "铁水里的旧牌", BossPage = true,
                Narration = "铁水映出你手里的牌，也映出一些你从未打出的选择。",
                BattleLine = "",
                BossLine = "“烧掉它们，才不会输给下一次潮汐。”"
            },
            new PageStoryDef
            {
                Floor = 6, Title = "没有指针的钟面", BossPage = false,
                Narration = "钟楼每一层台阶都响着不同的时间。你踩中的那一层，恰好通向现在。",
                BattleLine = "钟摆停在半空，等你先迈出一步。",
                BossLine = ""
            },
            new PageStoryDef
            {
                Floor = 7, Title = "所有循环的回声", BossPage = true,
                Narration = "钟面没有指针，只有无数张你曾经打出的牌。它们同时转向你。",
                BattleLine = "",
                BossLine = "“我记得每一次。包括这一次。”"
            }
        };

        private static readonly List<NpcEncounterDef> Npcs = new List<NpcEncounterDef>
        {
            new NpcEncounterDef
            {
                Id = "white_page", Region = RegionId.Archive, Name = "档案员 · 白页", Role = "她的书又少了几页",
                Intro = "“你的名字还写在目录里。可惜，关于你的那一页又薄了一点。”她把羽毛笔递给你。",
                MapHint = "记下一页换取残响，或替她补回缺失的段落。",
                ChoiceAId = "archive_remember", ChoiceALabel = "记下缺页", ChoiceAHint = "生命上限 +4，获得一张普通残响牌。",
                ChoiceBId = "archive_restore", ChoiceBLabel = "替她补页", ChoiceBHint = "回复 18 点生命。"
            },
            new NpcEncounterDef
            {
                Id = "ink_dot", Region = RegionId.Archive, Name = "校书童 · 墨点", Role = "把错字当成路标的孩子",
                Intro = "“这张牌的字排错了。可是错着读，好像也能读到你。”墨点把一摞残页推到你面前。",
                MapHint = "认下一张写错的牌，或听他念完你的名字。",
                ChoiceAId = "dots_sort", ChoiceALabel = "替他整理残页", ChoiceAHint = "获得一张已铭刻的普通牌。",
                ChoiceBId = "dots_rhyme", ChoiceBLabel = "听他念错名字", ChoiceBHint = "生命上限 +4，并回复 10 点生命。"
            },
            new NpcEncounterDef
            {
                Id = "gambler_19", Region = RegionId.Garden, Name = "赌牌幽灵 · 幺九", Role = "他推来一摞没有正面的牌",
                Intro = "“抽一张吧，拾响人。正面是记忆，背面也是记忆，只是其中一张会让你疼。”",
                MapHint = "押上一点记忆，可能赢得稀有残响，也可能失去生命。",
                ChoiceAId = "garden_gamble", ChoiceALabel = "押上一点记忆", ChoiceAHint = "五成概率获得一张已铭刻稀有牌，失败失去 8 点生命。",
                ChoiceBId = "garden_decline", ChoiceBLabel = "不赌，听一会儿水声", ChoiceBHint = "回复 10 点生命。"
            },
            new NpcEncounterDef
            {
                Id = "moss_coat", Region = RegionId.Garden, Name = "打捞人 · 苔衣", Role = "从水镜里捞回别人忘掉的东西",
                Intro = "“今天捞到一张好牌，也捞到一具空壳。你要哪一个？只能带一个走。”",
                MapHint = "带走一张罕见牌（失去 5 点生命），或收网休息回复 12 点生命。",
                ChoiceAId = "moss_salvage", ChoiceALabel = "打捞沉牌", ChoiceAHint = "获得一张罕见残响牌，失去 5 点生命。",
                ChoiceBId = "moss_net", ChoiceBLabel = "收网休息", ChoiceBHint = "回复 12 点生命。"
            },
            new NpcEncounterDef
            {
                Id = "copper_tongue", Region = RegionId.Forge, Name = "铁匠 · 铜舌", Role = "炉火仍记得你死过几次",
                Intro = "“牌不是纸，是可以重新发响的金属。你带来哪一段旧响，想让我怎么敲？”",
                MapHint = "让他锻打一张牌，或拆掉一段累赘的旧响。",
                ChoiceAId = "forge_upgrade", ChoiceALabel = "锻打一张牌", ChoiceAHint = "随机升级一张尚未铭刻的牌。",
                ChoiceBId = "forge_remove", ChoiceBLabel = "拆掉一段旧响", ChoiceBHint = "随机移除一张基础墨刃或钟盾。"
            },
            new NpcEncounterDef
            {
                Id = "ash_bell", Region = RegionId.Forge, Name = "送风匠 · 灰铃", Role = "守着炉膛最后一口气",
                Intro = "“火不能一直烧，也不能一直灭。你把它吹旺，或者坐下来等它替你暖手。”",
                MapHint = "趁热锻打一张攻击牌，或借炉火休整。",
                ChoiceAId = "bellows_temper", ChoiceALabel = "吹旺炉火", ChoiceAHint = "随机升级一张攻击牌。",
                ChoiceBId = "bellows_rest", ChoiceBLabel = "坐下来烤火", ChoiceBHint = "回复 14 点生命。"
            },
            new NpcEncounterDef
            {
                Id = "clock_shadow", Region = RegionId.Belfry, Name = "守钟人残影", Role = "它偶尔会说出循环真相",
                Intro = "“第……次循环。你把钟楼修好，又把钟楼打碎。你总是这样。”残影的指针开始倒转。",
                MapHint = "触碰残影换取力量，或安静听完这一轮钟声。",
                ChoiceAId = "belfry_touch", ChoiceALabel = "触碰残影", ChoiceAHint = "失去 6 点生命，生命上限 +20 并回复 20 点生命，再随机升级一张牌。",
                ChoiceBId = "belfry_listen", ChoiceBLabel = "听完这一声钟", ChoiceBHint = "回复 22 点生命。"
            },
            new NpcEncounterDef
            {
                Id = "long_night", Region = RegionId.Belfry, Name = "擦钟妇 · 长夜", Role = "她记得每一任守钟人的名字",
                Intro = "“钟面可以擦亮，名字擦不亮。你决定留下什么，钟就会照出什么。”",
                MapHint = "把名字刻在钟上，或陪她守完一段夜。",
                ChoiceAId = "night_polish", ChoiceALabel = "把名字刻在钟上", ChoiceAHint = "生命上限 +8，并随机升级一张牌。",
                ChoiceBId = "night_watch", ChoiceBLabel = "陪她守夜", ChoiceBHint = "回复 18 点生命。"
            },
            new NpcEncounterDef
            {
                Id = "spine_line", Region = RegionId.Archive, Name = "装订匠 · 脊线", Role = "替散页重新穿上书脊",
                Intro = "“牌散了可以装订，记忆散了也可以。你要我把哪一段重新缝紧？”脊线把针线递过来。",
                MapHint = "缝紧一段记忆（升级+生命上限），或拆掉累赘的旧页。",
                ChoiceAId = "spine_bind", ChoiceALabel = "缝紧一段记忆", ChoiceAHint = "生命上限 +3，并随机升级一张牌。",
                ChoiceBId = "spine_trim", ChoiceBLabel = "拆掉累赘旧页", ChoiceBHint = "随机移除一张基础牌，并回复 8 点生命。"
            },
            new NpcEncounterDef
            {
                Id = "prune_shear", Region = RegionId.Garden, Name = "回声园丁 · 剪枝", Role = "剪掉多余回声的人",
                Intro = "“记忆长得太密，就会互相遮住光。剪一刀，或者接一枝，你选。”剪枝的剪刀闪着铜绿。",
                MapHint = "剪掉一张基础牌，或接一枝罕见残响（失去 4 点生命）。",
                ChoiceAId = "prune_cut", ChoiceALabel = "剪掉多余回声", ChoiceAHint = "随机移除一张基础牌，并回复 6 点生命。",
                ChoiceBId = "prune_graft", ChoiceBLabel = "接一枝残响", ChoiceBHint = "获得一张罕见残响牌，失去 4 点生命。"
            },
            new NpcEncounterDef
            {
                Id = "coal_heart", Region = RegionId.Forge, Name = "余烬拾荒者 · 炭心", Role = "在炉渣里翻找旧牌",
                Intro = "“烧剩的东西里也有好牌。拿命换，还是拿时间换？”炭心把两块余烬摊在掌心。",
                MapHint = "用生命换一张已铭刻稀有牌，或慢慢筛出一张普通牌并休整。",
                ChoiceAId = "ember_trade", ChoiceALabel = "拿命换好牌", ChoiceAHint = "失去 6 点生命，获得一张已铭刻稀有牌。",
                ChoiceBId = "ember_sift", ChoiceBLabel = "慢慢筛余烬", ChoiceBHint = "获得一张普通牌，并回复 6 点生命。"
            },
            new NpcEncounterDef
            {
                Id = "hour_bird", Region = RegionId.Belfry, Name = "报时鸟 · 刻羽", Role = "羽毛上刻着错过的整点",
                Intro = "“我替钟楼记着那些没被敲响的整点。分你一根羽毛，或者唱给你听。”刻羽歪了歪头。",
                MapHint = "收下刻羽（生命上限+6并升级），或听它唱完一段旧钟。",
                ChoiceAId = "bird_mark", ChoiceALabel = "收下刻羽", ChoiceAHint = "生命上限 +6，并随机升级一张牌。",
                ChoiceBId = "bird_song", ChoiceBLabel = "听它唱旧钟", ChoiceBHint = "回复 16 点生命，并获得一张普通牌。"
            }
        };

        public static int Count
        {
            get { return Npcs.Count; }
        }

        public static PageStoryDef GetPageStory(int floor)
        {
            int index = Math.Max(0, Math.Min(PageStories.Length - 1, floor));
            return PageStories[index];
        }

        public static NpcEncounterDef GetNpc(string id)
        {
            for (int i = 0; i < Npcs.Count; i++)
            {
                if (Npcs[i].Id == id)
                {
                    return Npcs[i];
                }
            }
            return null;
        }

        public static NpcEncounterDef GetNpcByIndex(int index)
        {
            if (index < 0 || index >= Npcs.Count)
            {
                return null;
            }
            return Npcs[index];
        }

        public static int NpcIndex(string id)
        {
            for (int i = 0; i < Npcs.Count; i++)
            {
                if (Npcs[i].Id == id)
                {
                    return i;
                }
            }
            return -1;
        }

        public static NpcEncounterDef GetRandomEventNpc(RegionId region, RunState run)
        {
            List<NpcEncounterDef> candidates = new List<NpcEncounterDef>();
            for (int i = 0; i < Npcs.Count; i++)
            {
                if (Npcs[i].Region == region)
                {
                    candidates.Add(Npcs[i]);
                }
            }
            if (candidates.Count == 0)
            {
                return Npcs[run.RngIndex(Npcs.Count)];
            }
            return candidates[run.RngIndex(candidates.Count)];
        }

        public static NpcEncounterDef GetEventNpc(RegionId region, int seed, int floor)
        {
            List<NpcEncounterDef> candidates = new List<NpcEncounterDef>();
            for (int i = 0; i < Npcs.Count; i++)
            {
                if (Npcs[i].Region == region)
                {
                    candidates.Add(Npcs[i]);
                }
            }
            if (candidates.Count == 0)
            {
                return Npcs[0];
            }
            uint mixed = unchecked((uint)(seed / (floor + 3)) ^ (uint)(floor * 17 + 5));
            int variant = (int)(mixed % (uint)candidates.Count);
            return candidates[variant];
        }
    }
}
