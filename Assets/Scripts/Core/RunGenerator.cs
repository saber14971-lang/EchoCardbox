using System;
using System.Collections.Generic;

namespace EchoCardbox.Core
{
    public sealed class SafeResolution
    {
        public string Outcome;
        public bool Success = true;
        public bool PendingUpgrade;
        public bool AttackOnly;
    }

    public static class RunGenerator
    {
        public static RunState CreateNewRun(int seed, int echoMarks)
        {
            RunState run = new RunState
            {
                Seed = seed,
                Floor = 0,
                EchoMarksStart = Math.Max(0, echoMarks),
                MaxHp = 72 + Math.Min(12, Math.Max(0, echoMarks) * 4),
                Deck = ContentDatabase.BuildStarterDeck()
            };
            run.Hp = run.MaxHp;
            if (echoMarks >= 3)
            {
                CardInstance bonus = new CardInstance("echo_slash", true);
                run.Deck.Add(bonus);
            }
            SyncStory(run);
            run.Options = GenerateOptions(run);
            return run;
        }

        public static void SyncStory(RunState run)
        {
            PageStoryDef story = NarrativeDatabase.GetPageStory(run.Floor);
            run.StoryTitle = story.Title;
            run.StoryNarration = story.Narration;
        }

        public static List<MapNodeOption> GenerateOptions(RunState run)
        {
            List<MapNodeOption> options = new List<MapNodeOption>();
            RegionId region = run.Region;
            int floor = run.Floor;

            if (floor % 2 == 0)
            {
                string[] enemyKeys = ContentDatabase.RegionEnemyKeys(region);
                for (int enemyIndex = 0; enemyIndex < enemyKeys.Length; enemyIndex++)
                {
                    EnemyDef normal = ContentDatabase.GetEnemy(enemyKeys[enemyIndex]);
                    options.Add(new MapNodeOption(
                        NodeType.Battle,
                        region,
                        floor,
                        normal.Name,
                        (enemyIndex == 0 ? "战斗 · " : "轮替战斗 · ") + normal.Epithet,
                        "击败它，从三张残响牌中选择一张。",
                        enemyIndex == 0 ? "icon_attack" : "icon_echo",
                        normal.Key));
                }

                AddEventMeta(options, run, region, floor);

                if (run.Rng() < 0.4)
                {
                    string[] eliteKeys = ContentDatabase.RegionEnemyKeys(region);
                    EnemyDef elite = ContentDatabase.GetEnemy(eliteKeys[run.RngIndex(eliteKeys.Length)]);
                    options.Add(new MapNodeOption(
                        NodeType.Battle,
                        region,
                        floor,
                        "精英 · " + elite.Name,
                        "精英 · 敌人生命 +40%",
                        "更凶险的墨印：奖励四选一，且必含一张罕见以上。",
                        "icon_power",
                        elite.Key,
                        false,
                        "",
                        true));
                }

                bool extraEvent = run.ElitePending || (run.BattlesSinceEvent >= 3 && run.Rng() < 0.6);
                if (extraEvent)
                {
                    NpcEncounterDef extra = NarrativeDatabase.GetRandomEventNpc(region, run);
                    options.Add(new MapNodeOption(
                        NodeType.Event,
                        region,
                        floor,
                        extra.Name,
                        "偶遇 · " + extra.Role,
                        extra.MapHint,
                        "icon_echo",
                        "",
                        false,
                        extra.Id));
                }

                options.Add(new MapNodeOption(
                    NodeType.Rest,
                    region,
                    floor,
                    "共鸣锚点",
                    "钟楼印记仍在发光",
                    "回复生命，或把一张牌铭刻为升级版本。",
                    "icon_anchor"));
            }
            else
            {
                EnemyDef boss = ContentDatabase.GetEnemy(ContentDatabase.RegionBossKey(region));
                options.Add(new MapNodeOption(
                    NodeType.Boss,
                    region,
                    floor,
                    boss.Name,
                    "守响者 · " + boss.Epithet,
                    "击败后推进远征，并让钟楼印记多记下一段稳定记忆。",
                    "icon_power",
                    boss.Key,
                    false));

                options.Add(new MapNodeOption(
                    NodeType.Boss,
                    region,
                    floor,
                    "旧日牌局 · " + boss.Name,
                    "强敌 · 敌人生命 +25%",
                    "更危险的牌局，奖励中必有一张已铭刻的残响牌。",
                    "icon_echo",
                    boss.Key,
                    true));
            }

            return options;
        }

        private static void AddEventMeta(List<MapNodeOption> options, RunState run, RegionId region, int floor)
        {
            NpcEncounterDef npc = NarrativeDatabase.GetEventNpc(region, run.Seed, floor);
            options.Add(new MapNodeOption(
                NodeType.Event,
                region,
                floor,
                npc.Name,
                npc.Role,
                npc.MapHint,
                region == RegionId.Forge ? "icon_anchor" : (region == RegionId.Belfry ? "icon_power" : "icon_echo"),
                "",
                false,
                npc.Id));
        }

        public static List<CardInstance> GenerateRewards(RunState run, bool boss, bool hardMode, int count = 3, bool elite = false)
        {
            List<CardDef> pool = ContentDatabase.RewardPool();
            List<CardInstance> result = new List<CardInstance>();
            List<string> used = new List<string>();

            for (int pick = 0; pick < count; pick++)
            {
                CardDef selected = null;
                double totalWeight = 0.0;
                for (int i = 0; i < pool.Count; i++)
                {
                    CardDef card = pool[i];
                    if (used.Contains(card.Id))
                    {
                        continue;
                    }
                    if (elite && pick == 0 && card.Rarity == CardRarity.Common)
                    {
                        continue;
                    }
                    totalWeight += RewardWeight(card, run.Region, boss, hardMode);
                }

                double roll = run.Rng() * totalWeight;
                double cursor = 0.0;
                for (int i = 0; i < pool.Count; i++)
                {
                    CardDef card = pool[i];
                    if (used.Contains(card.Id))
                    {
                        continue;
                    }
                    if (elite && pick == 0 && card.Rarity == CardRarity.Common)
                    {
                        continue;
                    }
                    cursor += RewardWeight(card, run.Region, boss, hardMode);
                    if (cursor >= roll)
                    {
                        selected = card;
                        break;
                    }
                }

                if (selected == null)
                {
                    for (int i = 0; i < pool.Count; i++)
                    {
                        if (!used.Contains(pool[i].Id))
                        {
                            selected = pool[i];
                            break;
                        }
                    }
                }

                if (selected == null)
                {
                    break;
                }

                used.Add(selected.Id);
                bool upgraded = hardMode && pick == 0;
                result.Add(new CardInstance(selected.Id, upgraded));
            }

            return result;
        }

        private static double RewardWeight(CardDef card, RegionId region, bool boss, bool hardMode)
        {
            double weight;
            switch (card.Rarity)
            {
                case CardRarity.Common:
                    weight = boss ? 3.5 : 6.5;
                    break;
                case CardRarity.Uncommon:
                    weight = boss ? 5.5 : 3.6;
                    break;
                case CardRarity.Rare:
                    weight = boss ? 2.8 : (hardMode ? 2.0 : 1.25);
                    break;
                default:
                    weight = 0.0;
                    break;
            }

            if (card.Affinity == region)
            {
                weight += 2.2;
            }
            if (hardMode && card.Rarity == CardRarity.Rare)
            {
                weight += 2.0;
            }
            return weight;
        }

        public static void PrepareSafeNode(RunState run, MapNodeOption option)
        {
            run.SafeResolved = false;
            run.SafeOutcome = "";
            run.SafeChoices.Clear();

            if (option.Type == NodeType.Rest)
            {
                run.SafeTitle = "共鸣锚点";
                run.SafeBody = "钟声在头顶停了一拍。你可以在这里恢复，也可以把一段记忆重新刻深。";
                int heal = Math.Max(1, (run.MaxHp * 30 + 99) / 100);
                run.SafeChoices.Add(new SafeChoice("rest_heal", "鸣钟休整", "回复 " + heal + " 点生命。"));
                run.SafeChoices.Add(new SafeChoice("rest_upgrade", "铭刻记忆", "随机升级一张尚未铭刻的牌。"));
                return;
            }

            NpcEncounterDef npc = string.IsNullOrEmpty(option.EventKey)
                ? NarrativeDatabase.GetEventNpc(option.Region, run.Seed, option.Floor)
                : NarrativeDatabase.GetNpc(option.EventKey);
            if (npc == null)
            {
                npc = NarrativeDatabase.GetEventNpc(option.Region, run.Seed, option.Floor);
            }
            run.NpcEncounterId = npc.Id;
            run.SafeTitle = npc.Name;
            run.SafeBody = npc.Intro;
            run.SafeChoices.Add(new SafeChoice(npc.ChoiceAId, npc.ChoiceALabel, npc.ChoiceAHint));
            run.SafeChoices.Add(new SafeChoice(npc.ChoiceBId, npc.ChoiceBLabel, npc.ChoiceBHint));
        }

        public static SafeResolution ApplySafeChoice(RunState run, int choiceIndex)
        {
            SafeResolution resolution = new SafeResolution();
            if (run.SafeResolved || choiceIndex < 0 || choiceIndex >= run.SafeChoices.Count)
            {
                resolution.Success = false;
                resolution.Outcome = "这一页已经翻过去了。";
                return resolution;
            }

            SafeChoice choice = run.SafeChoices[choiceIndex];
            switch (choice.Id)
            {
                case "rest_heal":
                {
                    int amount = Math.Max(1, (run.MaxHp * 30 + 99) / 100);
                    resolution.Outcome = "钟声把裂开的牌页重新压平。你回复了 " + Heal(run, amount) + " 点生命。";
                    break;
                }

                case "rest_upgrade":
                    resolution.PendingUpgrade = true;
                    resolution.Outcome = "";
                    break;

                case "archive_remember":
                {
                    run.MaxHp += 4;
                    run.Hp += 4;
                    CardInstance reward = RandomCardByRarity(run, CardRarity.Common);
                    run.Deck.Add(reward);
                    resolution.Outcome = "生命上限 +4。你记下了缺页，并获得「" + reward.Definition.Name + "」。";
                    break;
                }

                case "archive_restore":
                    resolution.Outcome = "白页合上了书。你回复了 " + Heal(run, 18) + " 点生命。";
                    break;

                case "garden_gamble":
                    if (run.Rng() < 0.5)
                    {
                        CardInstance rare = RandomCardByRarity(run, CardRarity.Rare);
                        rare.Upgraded = true;
                        run.Deck.Add(rare);
                        resolution.Outcome = "幺九翻开牌面，是一张发亮的稀有牌：「铭刻·" + rare.Definition.Name + "」。";
                    }
                    else
                    {
                        int lost = Math.Min(run.Hp, 8);
                        run.Hp -= lost;
                        resolution.Outcome = "牌背朝上。你的记忆被抽走了一小段，失去 " + lost + " 点生命。";
                        resolution.Success = run.Hp > 0;
                    }
                    break;

                case "garden_decline":
                    resolution.Outcome = "水面慢慢合拢。你回复了 " + Heal(run, 10) + " 点生命。";
                    break;

                case "forge_upgrade":
                    resolution.PendingUpgrade = true;
                    resolution.Outcome = "";
                    break;

                case "forge_remove":
                    resolution.Outcome = RemoveRandomStarter(run);
                    break;

                case "belfry_touch":
                {
                    int lost = Math.Min(run.Hp, 6);
                    run.Hp -= lost;
                    run.MaxHp += 20;
                    run.Hp += 20;
                    resolution.PendingUpgrade = true;
                    resolution.Outcome = "指针倒转。你失去 " + lost + " 点生命，生命上限 +20 并回复 20 点生命。";
                    resolution.Success = run.Hp > 0;
                    break;
                }

                case "belfry_listen":
                    resolution.Outcome = "残影安静下来。你回复了 " + Heal(run, 22) + " 点生命。";
                    break;

                case "dots_sort":
                {
                    CardInstance reward = RandomCardByRarity(run, CardRarity.Common);
                    reward.Upgraded = true;
                    run.Deck.Add(reward);
                    resolution.Outcome = "墨点把残页按错字排好。你获得「铭刻·" + reward.Definition.Name + "」。";
                    break;
                }

                case "dots_rhyme":
                    run.MaxHp += 4;
                    run.Hp += 4;
                    resolution.Outcome = "他念错你的名字，却让你想起自己是谁。生命上限 +4，并回复了 " + Heal(run, 10) + " 点生命。";
                    break;

                case "moss_salvage":
                {
                    int lost = Math.Min(run.Hp, 5);
                    run.Hp -= lost;
                    CardInstance reward = RandomCardByRarity(run, CardRarity.Uncommon);
                    run.Deck.Add(reward);
                    resolution.Outcome = "苔衣从水镜里捞起「" + reward.Definition.Name + "」。你失去 " + lost + " 点生命。";
                    resolution.Success = run.Hp > 0;
                    break;
                }

                case "moss_net":
                    resolution.Outcome = "空网滴着水。你回复了 " + Heal(run, 12) + " 点生命。";
                    break;

                case "bellows_temper":
                    resolution.PendingUpgrade = true;
                    resolution.AttackOnly = true;
                    resolution.Outcome = "";
                    break;

                case "bellows_rest":
                    resolution.Outcome = "炉火替你烘干了牌页。你回复了 " + Heal(run, 14) + " 点生命。";
                    break;

                case "night_polish":
                    run.MaxHp += 8;
                    run.Hp += 8;
                    resolution.PendingUpgrade = true;
                    resolution.Outcome = "钟面亮了一寸。生命上限 +8。";
                    break;

                case "night_watch":
                    resolution.Outcome = "长夜没有说话，只把钟声放轻。你回复了 " + Heal(run, 18) + " 点生命。";
                    break;

                case "spine_bind":
                    run.MaxHp += 3;
                    run.Hp += 3;
                    resolution.PendingUpgrade = true;
                    resolution.Outcome = "脊线把散页缝紧。生命上限 +3。";
                    break;

                case "spine_trim":
                    resolution.Outcome = RemoveRandomStarter(run) + " 并回复了 " + Heal(run, 8) + " 点生命。";
                    break;

                case "prune_cut":
                    resolution.Outcome = RemoveRandomStarter(run) + " 并回复了 " + Heal(run, 6) + " 点生命。";
                    break;

                case "prune_graft":
                {
                    int lost = Math.Min(run.Hp, 4);
                    run.Hp -= lost;
                    CardInstance reward = RandomCardByRarity(run, CardRarity.Uncommon);
                    run.Deck.Add(reward);
                    resolution.Outcome = "剪枝接上一枝残响「" + reward.Definition.Name + "」。你失去 " + lost + " 点生命。";
                    resolution.Success = run.Hp > 0;
                    break;
                }

                case "ember_trade":
                {
                    int lost = Math.Min(run.Hp, 6);
                    run.Hp -= lost;
                    CardInstance rare = RandomCardByRarity(run, CardRarity.Rare);
                    rare.Upgraded = true;
                    run.Deck.Add(rare);
                    resolution.Outcome = "炭心递来「铭刻·" + rare.Definition.Name + "」。你失去 " + lost + " 点生命。";
                    resolution.Success = run.Hp > 0;
                    break;
                }

                case "ember_sift":
                {
                    CardInstance reward = RandomCardByRarity(run, CardRarity.Common);
                    run.Deck.Add(reward);
                    resolution.Outcome = "你筛出「" + reward.Definition.Name + "」，并回复了 " + Heal(run, 6) + " 点生命。";
                    break;
                }

                case "bird_mark":
                    run.MaxHp += 6;
                    run.Hp += 6;
                    resolution.PendingUpgrade = true;
                    resolution.Outcome = "刻羽落进牌匣。生命上限 +6。";
                    break;

                case "bird_song":
                {
                    CardInstance reward = RandomCardByRarity(run, CardRarity.Common);
                    run.Deck.Add(reward);
                    resolution.Outcome = "旧钟唱完，你回复了 " + Heal(run, 16) + " 点生命，并获得「" + reward.Definition.Name + "」。";
                    break;
                }
            }

            run.SafeResolved = true;
            run.SafeOutcome = resolution.Outcome;
            return resolution;
        }

        private static int Heal(RunState run, int amount)
        {
            int before = run.Hp;
            run.Hp = Math.Min(run.MaxHp, run.Hp + Math.Max(0, amount));
            return run.Hp - before;
        }

        private static CardInstance RandomCardByRarity(RunState run, CardRarity rarity)
        {
            List<CardDef> pool = ContentDatabase.RewardPool();
            List<CardDef> filtered = new List<CardDef>();
            for (int i = 0; i < pool.Count; i++)
            {
                if (pool[i].Rarity == rarity)
                {
                    filtered.Add(pool[i]);
                }
            }
            if (filtered.Count == 0)
            {
                filtered = pool;
            }
            CardDef selected = filtered[run.RngIndex(filtered.Count)];
            return new CardInstance(selected.Id);
        }

        private static string RemoveRandomStarter(RunState run)
        {
            List<CardInstance> candidates = new List<CardInstance>();
            for (int i = 0; i < run.Deck.Count; i++)
            {
                CardInstance card = run.Deck[i];
                if (!card.Upgraded && (card.DefId == "ink_blade" || card.DefId == "bell_shield"))
                {
                    candidates.Add(card);
                }
            }

            if (candidates.Count == 0)
            {
                int healed = Heal(run, 8);
                return "牌匣里已经没有可拆的基础牌，改为回复 " + healed + " 点生命。";
            }

            CardInstance selected = candidates[run.RngIndex(candidates.Count)];
            run.Deck.Remove(selected);
            run.CardsRemoved++;
            return "「" + selected.Definition.Name + "」被拆下，牌组变得更轻。";
        }

    }
}
