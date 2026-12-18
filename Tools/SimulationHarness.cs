using System;
using System.Collections.Generic;
using EchoCardbox.Core;

internal static class SimulationHarness
{
    private static int Main(string[] args)
    {
        int runs = 500;
        if (args.Length > 0)
        {
            runs = Math.Max(1, int.Parse(args[0]));
        }

        int victories = 0;
        int totalFloor = 0;
        int totalBattles = 0;
        int totalTurns = 0;
        for (int seed = 1; seed <= runs; seed++)
        {
            RunState run = RunGenerator.CreateNewRun(seed * 7919 + 17, seed % 4);
            bool trace = args.Length > 1 && args[1] == "trace" && seed <= 5;
            bool won = SimulateRun(run, seed, trace);
            if (won)
            {
                victories++;
            }
            totalFloor += run.Floor + 1;
            totalBattles += run.BattlesWon;
            totalTurns += run.TurnsTaken;
        }

        Console.WriteLine(
            "Runs={0} Victories={1} ({2:P1}) AvgFloor={3:F2} AvgBattles={4:F2} AvgTurns={5:F1}",
            runs,
            victories,
            victories / (double)runs,
            totalFloor / (double)runs,
            totalBattles / (double)runs,
            totalTurns / (double)runs);
        return 0;
    }

    private static bool SimulateRun(RunState run, int seed, bool trace)
    {
        int guard = 0;
        while (run.Floor <= RunState.FinalFloor && guard++ < 20)
        {
            List<MapNodeOption> options = RunGenerator.GenerateOptions(run);
            int pick;
            if (run.Floor % 2 == 1)
            {
                pick = run.Floor < RunState.FinalFloor && seed % 5 == 0 ? 1 : 0;
            }
            else if (run.Hp * 2 < run.MaxHp)
            {
                pick = options.FindIndex(x => x.Type == NodeType.Rest);
            }
            else
            {
                int firstBattle = options.FindIndex(x => x.Type == NodeType.Battle);
                int lastBattle = options.FindLastIndex(x => x.Type == NodeType.Battle);
                pick = seed % 3 == 0
                    ? options.FindIndex(x => x.Type == NodeType.Event)
                    : (seed % 2 == 0 ? firstBattle : lastBattle);
            }
            if (pick < 0)
            {
                pick = 0;
            }
            MapNodeOption option = options[pick];
            run.ActiveNode = option;

            if (option.Type == NodeType.Event || option.Type == NodeType.Rest)
            {
                RunGenerator.PrepareSafeNode(run, option);
                SafeResolution resolution = RunGenerator.ApplySafeChoice(run, run.Hp * 2 < run.MaxHp ? 0 : 1);
                if (!resolution.Success || run.Hp <= 0)
                {
                    return false;
                }
                run.Floor++;
                run.SafeResolved = false;
                continue;
            }

            EnemyDef enemy = ContentDatabase.GetEnemy(option.EnemyKey);
            BattleState battle = new BattleState(
                run.Deck,
                run.Hp,
                run.MaxHp,
                new List<EnemyDef> { enemy },
                run.Seed + run.Floor * 997 + (option.HardMode ? 71 : 0),
                option.HardMode ? 125 : 100);
            if (trace)
            {
                Console.WriteLine("seed {0} floor {1} enter {2}: hp {3}/{4}, deck {5}", seed, run.Floor, enemy.Name, run.Hp, run.MaxHp, run.Deck.Count);
            }

            int battleGuard = 0;
            while (battle.Phase != BattlePhase.Victory && battle.Phase != BattlePhase.Defeat && battleGuard++ < 100)
            {
                int safety = 0;
                while (safety++ < 20)
                {
                    int best = ChooseBestCard(battle);
                    if (best < 0)
                    {
                        break;
                    }
                    List<BattleEvent> events = new List<BattleEvent>();
                    if (battle.PlayCard(best, battle.FirstAliveEnemyIndex(), events))
                    {
                        run.CardsPlayed++;
                    }
                    else
                    {
                        break;
                    }
                }

                if (battle.Phase == BattlePhase.Victory || battle.Phase == BattlePhase.Defeat)
                {
                    break;
                }

                List<BattleEvent> endEvents = new List<BattleEvent>();
                battle.EndPlayerTurn(endEvents);
                run.TurnsTaken++;
                for (int e = 0; e < battle.Enemies.Count; e++)
                {
                    if (battle.Phase == BattlePhase.Defeat)
                    {
                        break;
                    }
                    battle.ExecuteEnemyTurn(e);
                }
                if (battle.Phase != BattlePhase.Defeat)
                {
                    battle.FinishEnemyTurn();
                    battle.BeginPlayerTurn(new List<BattleEvent>());
                }
            }

            run.Hp = battle.PlayerHp;
            if (trace)
            {
                Console.WriteLine("  result {0}: hp {1}/{2}, turns {3}, enemyHp {4}/{5}", battle.Phase, run.Hp, run.MaxHp, battle.Turn, battle.Enemies[0].Hp, battle.Enemies[0].MaxHp);
            }
            if (battle.Phase != BattlePhase.Victory)
            {
                return false;
            }
            if (battle.Phase == BattlePhase.Defeat)
            {
                return false;
            }
            run.BattlesWon++;
            if (option.Type == NodeType.Boss)
            {
                run.BossesDefeated++;
                run.Hp = Math.Min(run.MaxHp, run.Hp + 12);
            }
            if (run.Floor == RunState.FinalFloor)
            {
                return true;
            }
            List<CardInstance> rewards = RunGenerator.GenerateRewards(run, option.Type == NodeType.Boss, option.HardMode, 3);
            if (rewards.Count > 0 && run.Deck.Count < 18)
            {
                run.Deck.Add(rewards[0]);
            }
            run.Floor++;
        }
        return run.Floor > RunState.FinalFloor;
    }

    private static int ChooseBestCard(BattleState battle)
    {
        int bestIndex = -1;
        int bestScore = int.MinValue;
        for (int i = 0; i < battle.Hand.Count; i++)
        {
            if (!battle.CanPlayCard(i))
            {
                continue;
            }
            CardInstance card = battle.Hand[i];
            CardDef def = card.Definition;
            int score = 0;
            EffectSpec[] effects = def.GetEffects(card.Upgraded);
            for (int e = 0; e < effects.Length; e++)
            {
                switch (effects[e].Type)
                {
                    case EffectType.Damage:
                    case EffectType.DamageAll:
                        score += effects[e].Amount * 10;
                        break;
                    case EffectType.DamageIfVulnerable:
                    case EffectType.DamageIfWeak:
                        score += (effects[e].Amount + effects[e].BonusAmount) * 9;
                        break;
                    case EffectType.DamageEqualToBlock:
                        score += (effects[e].Amount + battle.PlayerBlock) * 8;
                        break;
                    case EffectType.Block:
                        score += effects[e].Amount * 7;
                        break;
                    case EffectType.Draw:
                    case EffectType.GainEnergy:
                        score += effects[e].Amount * 12;
                        break;
                    case EffectType.ApplyStrength:
                        score += effects[e].Amount * 16;
                        break;
                    default:
                        score += effects[e].Amount * 6;
                        break;
                }
            }
            score -= battle.GetCardCost(card) * 4;
            if (score > bestScore)
            {
                bestScore = score;
                bestIndex = i;
            }
        }
        return bestIndex;
    }
}
