using System;
using System.Collections.Generic;

namespace EchoCardbox.Core
{
    public static class CoreSelfTest
    {
        public static string Run()
        {
            if (ContentDatabase.AllCards.Count < 29)
            {
                throw new InvalidOperationException("Card database is unexpectedly small.");
            }
            if (ContentDatabase.AllEnemies.Count < 8)
            {
                throw new InvalidOperationException("Enemy database is incomplete.");
            }
            if (NarrativeDatabase.Count < 8 || AchievementDatabase.Count < 12)
            {
                throw new InvalidOperationException("Narrative or achievement database is incomplete.");
            }
            for (int floor = 0; floor <= RunState.FinalFloor; floor++)
            {
                PageStoryDef story = NarrativeDatabase.GetPageStory(floor);
                if (string.IsNullOrEmpty(story.Title) || string.IsNullOrEmpty(story.Narration))
                {
                    throw new InvalidOperationException("Missing page story at floor " + floor);
                }
            }
            ProgressData progress = new ProgressData();
            if (AchievementDatabase.TryUnlock(progress, "first_echo") == null
                || AchievementDatabase.TryUnlock(progress, "first_echo") != null
                || !AchievementDatabase.IsUnlocked(progress, "first_echo"))
            {
                throw new InvalidOperationException("Achievement unlock state is invalid.");
            }
            AchievementDatabase.MarkNpcSeen(progress, "white_page");
            if (AchievementDatabase.NpcSeenCount(progress) != 1)
            {
                throw new InvalidOperationException("NPC encounter tracking failed.");
            }

            foreach (CardDef card in ContentDatabase.AllCards)
            {
                if (string.IsNullOrEmpty(card.Id) || string.IsNullOrEmpty(card.Name))
                {
                    throw new InvalidOperationException("Card definition has an empty identity.");
                }
                if (card.Cost < 99 && card.GetEffects(false).Length == 0 && card.GetEffects(true).Length == 0)
                {
                    throw new InvalidOperationException("Card has no effects: " + card.Id);
                }
            }

            RunState run = RunGenerator.CreateNewRun(12345, 2);
            if (run.Deck.Count != 10 || run.Options.Count < 4 || run.MaxHp != 80)
            {
                throw new InvalidOperationException("New run defaults are invalid.");
            }

            for (int floor = 0; floor <= RunState.FinalFloor; floor++)
            {
                run.Floor = floor;
                run.Options = RunGenerator.GenerateOptions(run);
                int minimum = floor % 2 == 0 ? 4 : 2;
                if (run.Options.Count < minimum)
                {
                    throw new InvalidOperationException("Unexpected route count at floor " + floor);
                }
            }

            run.Floor = 2;
            run.Options = RunGenerator.GenerateOptions(run);
            MapNodeOption eventNode = null;
            for (int i = 0; i < run.Options.Count; i++)
            {
                if (run.Options[i].Type == NodeType.Event)
                {
                    eventNode = run.Options[i];
                    break;
                }
            }
            if (eventNode == null)
            {
                throw new InvalidOperationException("Every non-boss floor must offer an event.");
            }
            RunGenerator.PrepareSafeNode(run, eventNode);
            SafeResolution resolution = RunGenerator.ApplySafeChoice(run, 0);
            if (!run.SafeResolved || string.IsNullOrEmpty(resolution.Outcome))
            {
                throw new InvalidOperationException("Safe-node resolution failed.");
            }

            BattleState battle = new BattleState(
                ContentDatabase.BuildStarterDeck(),
                run.Hp,
                run.MaxHp,
                new List<EnemyDef> { ContentDatabase.GetEnemy("ink_crawler") },
                99);

            if (battle.Hand.Count != 5 || battle.Energy != 3 || battle.Enemies.Count != 1)
            {
                throw new InvalidOperationException("Battle initialization failed.");
            }

            List<BattleEvent> events = new List<BattleEvent>();
            int playable = -1;
            for (int i = 0; i < battle.Hand.Count; i++)
            {
                if (battle.CanPlayCard(i))
                {
                    playable = i;
                    break;
                }
            }
            if (playable < 0 || !battle.PlayCard(playable, 0, events))
            {
                throw new InvalidOperationException("No starting card could be played.");
            }

            battle.EndPlayerTurn(events);
            if (battle.Phase != BattlePhase.EnemyTurn)
            {
                throw new InvalidOperationException("Ending the player turn did not enter the enemy phase.");
            }
            battle.ExecuteEnemyTurn(0);
            if (battle.Phase == BattlePhase.EnemyTurn)
            {
                battle.FinishEnemyTurn();
                battle.BeginPlayerTurn(events);
            }
            if (battle.Phase == BattlePhase.PlayerTurn && battle.Energy != battle.MaxEnergy)
            {
                throw new InvalidOperationException("Resonance did not refill at the start of the next turn.");
            }
            battle.Hand.Clear();
            battle.Hand.Add(new CardInstance("ink_blade"));
            battle.Energy = 0;
            if (battle.HasPlayableCard())
            {
                throw new InvalidOperationException("Auto-end check reported a playable card at zero resonance.");
            }
            battle.Energy = 1;
            if (!battle.HasPlayableCard())
            {
                throw new InvalidOperationException("Auto-end check missed a playable card with sufficient resonance.");
            }

            // Vulnerability 2 must survive through the next two enemy turns, including buff/drain turns.
            // ember_hound cycle from index 1: 喷焰(5 dmg + vuln2), 磨牙(buff), 灼息(drain) -> only 5 damage lands.
            BattleState vulnerabilityBattle = new BattleState(
                new List<CardInstance>(),
                100,
                100,
                new List<EnemyDef> { ContentDatabase.GetEnemy("ember_hound") },
                404);
            vulnerabilityBattle.Enemies[0].PatternIndex = 1;
            for (int turn = 0; turn < 3; turn++)
            {
                vulnerabilityBattle.EndPlayerTurn(new List<BattleEvent>());
                vulnerabilityBattle.ExecuteEnemyTurn(0);
                vulnerabilityBattle.FinishEnemyTurn();
                vulnerabilityBattle.BeginPlayerTurn(new List<BattleEvent>());
            }
            if (vulnerabilityBattle.PlayerHp != 95 || vulnerabilityBattle.PlayerVulnerable != 0)
            {
                throw new InvalidOperationException(
                    "Enemy vulnerability timing is wrong: hp=" + vulnerabilityBattle.PlayerHp
                    + ", vulnerable=" + vulnerabilityBattle.PlayerVulnerable);
            }

            // Exercise every card definition in both its base and upgraded forms.
            foreach (CardDef card in ContentDatabase.AllCards)
            {
                if (card.Cost >= 99)
                {
                    continue; // unplayable curse cards are exercised via enemy Curse moves instead
                }
                for (int upgraded = 0; upgraded <= 1; upgraded++)
                {
                    List<CardInstance> testDeck = new List<CardInstance>();
                    for (int i = 0; i < 5; i++)
                    {
                        testDeck.Add(new CardInstance(card.Id, upgraded == 1));
                    }
                    BattleState cardBattle = new BattleState(
                        testDeck,
                        80,
                        80,
                        new List<EnemyDef> { ContentDatabase.GetEnemy("garden_warden"), ContentDatabase.GetEnemy("ink_crawler") },
                        7 + upgraded);
                    int playableCard = -1;
                    for (int i = 0; i < cardBattle.Hand.Count; i++)
                    {
                        if (cardBattle.CanPlayCard(i))
                        {
                            playableCard = i;
                            break;
                        }
                    }
                    if (playableCard < 0)
                    {
                        throw new InvalidOperationException("Card could not be played in isolation: " + card.Id);
                    }
                    cardBattle.PlayCard(playableCard, 0, new List<BattleEvent>());
                    if (card.Type == CardType.Power
                        && (cardBattle.ExhaustPile.Count != 1 || cardBattle.DiscardPile.Count != 0))
                    {
                        throw new InvalidOperationException("Power card returned to the shuffle pile: " + card.Id);
                    }
                }
            }

            // Run every enemy pattern long enough to cover a full cycle and boss enrage.
            foreach (EnemyDef enemyDef in ContentDatabase.AllEnemies.Values)
            {
                BattleState patternBattle = new BattleState(
                    ContentDatabase.BuildStarterDeck(),
                    600,
                    600,
                    new List<EnemyDef> { enemyDef },
                    31);
                for (int turn = 0; turn < enemyDef.Pattern.Length + 2; turn++)
                {
                    List<BattleEvent> patternEvents = new List<BattleEvent>();
                    patternBattle.EndPlayerTurn(patternEvents);
                    patternBattle.ExecuteEnemyTurn(0);
                    if (patternBattle.Phase == BattlePhase.Defeat)
                    {
                        throw new InvalidOperationException("Enemy pattern unexpectedly defeated the test player: " + enemyDef.Key);
                    }
                    patternBattle.FinishEnemyTurn();
                    patternBattle.BeginPlayerTurn(patternEvents);
                }
            }

            // Every region event and both anchor choices must resolve without invalid state.
            for (int regionIndex = 0; regionIndex < 4; regionIndex++)
            {
                RunState choiceRun = RunGenerator.CreateNewRun(900 + regionIndex, 0);
                choiceRun.Floor = regionIndex * 2;
                List<MapNodeOption> choiceOptions = RunGenerator.GenerateOptions(choiceRun);
                MapNodeOption eventChoice = null;
                for (int i = 0; i < choiceOptions.Count; i++)
                {
                    if (choiceOptions[i].Type == NodeType.Event)
                    {
                        eventChoice = choiceOptions[i];
                        break;
                    }
                }
                if (eventChoice == null)
                {
                    throw new InvalidOperationException("Missing regional event in region " + regionIndex);
                }
                for (int choice = 0; choice < 2; choice++)
                {
                    RunGenerator.PrepareSafeNode(choiceRun, eventChoice);
                    SafeResolution result = RunGenerator.ApplySafeChoice(choiceRun, choice);
                    if (!choiceRun.SafeResolved || (!result.PendingUpgrade && string.IsNullOrEmpty(result.Outcome)))
                    {
                        throw new InvalidOperationException("Regional event failed: " + eventChoice.Title);
                    }
                }
            }

            // Exercise all 8 NPCs and both choices directly, independent of route hash.
            for (int npcIndex = 0; npcIndex < NarrativeDatabase.Count; npcIndex++)
            {
                NpcEncounterDef npc = NarrativeDatabase.GetNpcByIndex(npcIndex);
                if (npc == null)
                {
                    throw new InvalidOperationException("NPC index lookup failed.");
                }
                for (int choice = 0; choice < 2; choice++)
                {
                    RunState npcRun = RunGenerator.CreateNewRun(3000 + npcIndex * 29 + choice, 0);
                    npcRun.Floor = (int)npc.Region * 2;
                    MapNodeOption npcOption = new MapNodeOption(
                        NodeType.Event,
                        npc.Region,
                        npcRun.Floor,
                        npc.Name,
                        npc.Role,
                        npc.MapHint,
                        "icon_echo",
                        "",
                        false,
                        npc.Id);
                    RunGenerator.PrepareSafeNode(npcRun, npcOption);
                    if (npcRun.SafeChoices.Count != 2 || npcRun.SafeChoices[choice].Id != (choice == 0 ? npc.ChoiceAId : npc.ChoiceBId))
                    {
                        throw new InvalidOperationException("NPC choice mapping failed: " + npc.Id);
                    }
                    SafeResolution npcResult = RunGenerator.ApplySafeChoice(npcRun, choice);
                    if (!npcRun.SafeResolved || (!npcResult.PendingUpgrade && string.IsNullOrEmpty(npcResult.Outcome)) || !npcResult.Success)
                    {
                        throw new InvalidOperationException("NPC choice resolution failed: " + npc.Id);
                    }
                }
            }

            return "Core self-test passed: "
                + ContentDatabase.AllCards.Count + " cards, "
                + ContentDatabase.AllEnemies.Count + " enemies, "
                + "8-floor route, all effects/patterns, deterministic combat loop.";
        }
    }
}
