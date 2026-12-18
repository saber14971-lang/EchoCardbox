using System;
using System.Collections.Generic;

namespace EchoCardbox.Core
{
    public sealed class EnemyState
    {
        public EnemyDef Def;
        public int Hp;
        public int MaxHp;
        public int Block;
        public int Strength;
        public int Weak;
        public int Vulnerable;
        public int PatternIndex;
        public bool Enraged;
        public int Regen;
        public int Thorns;
        public int[] Cooldowns;

        public bool Alive
        {
            get { return Hp > 0; }
        }

        public EnemyMoveDef Intent
        {
            get { return Def.Pattern[PatternIndex % Def.Pattern.Length]; }
        }

        public EnemyState(EnemyDef def, int hpPercent)
        {
            Def = def;
            MaxHp = Math.Max(1, (def.MaxHp * hpPercent + 99) / 100);
            Hp = MaxHp;
            Cooldowns = new int[def.Pattern.Length];
        }
    }

    public sealed class BattleEvent
    {
        public BattleEventKind Kind;
        public int EnemyIndex;
        public int Amount;
        public int Blocked;
        public string Text;

        public BattleEvent(BattleEventKind kind, int enemyIndex = -1, int amount = 0, int blocked = 0, string text = "")
        {
            Kind = kind;
            EnemyIndex = enemyIndex;
            Amount = amount;
            Blocked = blocked;
            Text = text;
        }
    }

    public sealed class BattleState
    {
        public const int HandLimit = 10;
        public const int DefaultMaxEnergy = 3;

        public int PlayerHp;
        public int PlayerMaxHp;
        public int PlayerBlock;
        public int PlayerStrength;
        public int PlayerWeak;
        public int PlayerVulnerable;
        public int Energy;
        public int MaxEnergy = DefaultMaxEnergy;
        public int Turn;
        public int CardsPlayedThisTurn;
        public int MaxCardsPlayedInTurn;
        public int ExhaustCardsPlayed;
        public int PlayerDamageTaken;
        public int PlayerEnergyPenalty;
        public BattlePhase Phase = BattlePhase.PlayerTurn;

        public readonly List<EnemyState> Enemies = new List<EnemyState>();
        public readonly List<CardInstance> DrawPile = new List<CardInstance>();
        public readonly List<CardInstance> Hand = new List<CardInstance>();
        public readonly List<CardInstance> DiscardPile = new List<CardInstance>();
        public readonly List<CardInstance> ExhaustPile = new List<CardInstance>();

        private readonly Random _random;

        public BattleState(
            IList<CardInstance> deck,
            int playerHp,
            int playerMaxHp,
            IList<EnemyDef> enemyDefs,
            int seed,
            int enemyHpPercent = 100)
        {
            _random = new Random(seed);
            PlayerMaxHp = Math.Max(1, playerMaxHp);
            PlayerHp = Math.Max(1, Math.Min(playerHp, PlayerMaxHp));

            foreach (CardInstance card in deck)
            {
                DrawPile.Add(card.Clone());
            }
            Shuffle(DrawPile);

            foreach (EnemyDef def in enemyDefs)
            {
                Enemies.Add(new EnemyState(def, enemyHpPercent));
            }

            List<BattleEvent> ignored = new List<BattleEvent>();
            BeginPlayerTurn(ignored);
        }

        public int GetCardCost(CardInstance card)
        {
            return card.Definition.GetCost(card.Upgraded);
        }

        public bool CanPlayCard(int handIndex)
        {
            if (Phase != BattlePhase.PlayerTurn || handIndex < 0 || handIndex >= Hand.Count)
            {
                return false;
            }
            return Energy >= GetCardCost(Hand[handIndex]);
        }

        public bool HasPlayableCard()
        {
            if (Phase != BattlePhase.PlayerTurn)
            {
                return false;
            }
            for (int i = 0; i < Hand.Count; i++)
            {
                if (Energy >= GetCardCost(Hand[i]))
                {
                    return true;
                }
            }
            return false;
        }

        public int GetAliveEnemyCount()
        {
            int count = 0;
            for (int i = 0; i < Enemies.Count; i++)
            {
                if (Enemies[i].Alive)
                {
                    count++;
                }
            }
            return count;
        }

        public int FirstAliveEnemyIndex()
        {
            for (int i = 0; i < Enemies.Count; i++)
            {
                if (Enemies[i].Alive)
                {
                    return i;
                }
            }
            return -1;
        }

        public bool PlayCard(int handIndex, int targetEnemyIndex, List<BattleEvent> events)
        {
            if (!CanPlayCard(handIndex))
            {
                return false;
            }

            CardInstance card = Hand[handIndex];
            CardDef def = card.Definition;
            int cost = def.GetCost(card.Upgraded);

            Hand.RemoveAt(handIndex);
            Energy = Math.Max(0, Energy - cost);
            CardsPlayedThisTurn++;
            if (CardsPlayedThisTurn > MaxCardsPlayedInTurn)
            {
                MaxCardsPlayedInTurn = CardsPlayedThisTurn;
            }
            events.Add(new BattleEvent(
                BattleEventKind.CardPlayed,
                targetEnemyIndex,
                cost,
                0,
                (card.Upgraded ? "铭刻·" : "") + def.Name));

            EffectSpec[] effects = def.GetEffects(card.Upgraded);
            for (int i = 0; i < effects.Length; i++)
            {
                ApplyEffect(effects[i], targetEnemyIndex, events);
                if (Phase == BattlePhase.Defeat)
                {
                    break;
                }
            }

            bool isPower = def.Type == CardType.Power;
            bool getsExhaust = def.GetsExhaust(card.Upgraded);
            if (isPower || getsExhaust)
            {
                ExhaustPile.Add(card);
                if (getsExhaust)
                {
                    ExhaustCardsPlayed++;
                    events.Add(new BattleEvent(BattleEventKind.Exhaust, -1, 0, 0, def.Name));
                }
                else
                {
                    events.Add(new BattleEvent(BattleEventKind.Message, -1, 0, 0, def.Name + "已生效并离场"));
                }
            }
            else
            {
                DiscardPile.Add(card);
            }

            CheckVictory(events);
            return true;
        }

        public void EndPlayerTurn(List<BattleEvent> events)
        {
            if (Phase != BattlePhase.PlayerTurn)
            {
                return;
            }

            int discarded = Hand.Count;
            for (int i = 0; i < Hand.Count; i++)
            {
                DiscardPile.Add(Hand[i]);
            }
            Hand.Clear();
            if (discarded > 0)
            {
                events.Add(new BattleEvent(BattleEventKind.Discard, -1, discarded, 0, "弃去 " + discarded + " 张手牌"));
            }

            if (PlayerWeak > 0)
            {
                PlayerWeak--;
            }
            Phase = BattlePhase.EnemyTurn;
        }

        public void FinishEnemyTurn()
        {
            if (Phase == BattlePhase.Defeat)
            {
                return;
            }
            if (PlayerVulnerable > 0)
            {
                PlayerVulnerable--;
            }
        }

        public void BeginPlayerTurn(List<BattleEvent> events)
        {
            if (Phase == BattlePhase.Victory || Phase == BattlePhase.Defeat)
            {
                return;
            }

            Turn++;
            CardsPlayedThisTurn = 0;
            PlayerBlock = 0;
            Energy = Math.Max(0, MaxEnergy - PlayerEnergyPenalty);
            PlayerEnergyPenalty = 0;
            Phase = BattlePhase.PlayerTurn;
            DrawCards(5, events);
        }

        public List<BattleEvent> ExecuteEnemyTurn(int enemyIndex)
        {
            List<BattleEvent> events = new List<BattleEvent>();
            if (Phase != BattlePhase.EnemyTurn || enemyIndex < 0 || enemyIndex >= Enemies.Count)
            {
                return events;
            }

            EnemyState enemy = Enemies[enemyIndex];
            if (!enemy.Alive)
            {
                return events;
            }

            enemy.Block = 0;
            for (int c = 0; c < enemy.Cooldowns.Length; c++)
            {
                if (enemy.Cooldowns[c] > 0)
                {
                    enemy.Cooldowns[c]--;
                }
            }
            int moveIndex = ResolveIntentIndex(enemy);
            EnemyMoveDef move = enemy.Def.Pattern[moveIndex];

            if (enemy.Regen > 0 && enemy.Hp < enemy.MaxHp)
            {
                int regened = Math.Min(enemy.Regen, enemy.MaxHp - enemy.Hp);
                enemy.Hp += regened;
                events.Add(new BattleEvent(
                    BattleEventKind.EnemyRegen,
                    enemyIndex,
                    regened,
                    0,
                    enemy.Def.Name + "再生 " + regened + " 点生命"));
            }

            switch (move.Kind)
            {
                case EnemyActionKind.Attack:
                    ExecuteEnemyAttacks(enemyIndex, enemy, move, events);
                    break;

                case EnemyActionKind.Defend:
                    AddEnemyBlock(enemy, move.Block, events);
                    break;

                case EnemyActionKind.AttackDefend:
                    ExecuteEnemyAttacks(enemyIndex, enemy, move, events);
                    if (Phase != BattlePhase.Defeat)
                    {
                        AddEnemyBlock(enemy, move.Block, events);
                    }
                    break;

                case EnemyActionKind.Buff:
                    enemy.Strength += move.Strength;
                    events.Add(new BattleEvent(
                        BattleEventKind.EnemyBuff,
                        enemyIndex,
                        move.Strength,
                        0,
                        enemy.Def.Name + "获得 " + move.Strength + " 点力量"));
                    break;

                case EnemyActionKind.DefendBuff:
                    AddEnemyBlock(enemy, move.Block, events);
                    enemy.Strength += move.Strength;
                    events.Add(new BattleEvent(
                        BattleEventKind.EnemyBuff,
                        enemyIndex,
                        move.Strength,
                        0,
                        enemy.Def.Name + "获得 " + move.Strength + " 点力量"));
                    break;

                case EnemyActionKind.Debuff:
                    PlayerWeak += move.Weak;
                    ApplyPlayerVulnerable(move.Vulnerable);
                    events.Add(new BattleEvent(
                        BattleEventKind.EnemyDebuff,
                        enemyIndex,
                        0,
                        0,
                        BuildDebuffText(enemy.Def.Name, move.Weak, move.Vulnerable)));
                    break;

                case EnemyActionKind.AttackDebuff:
                    ExecuteEnemyAttacks(enemyIndex, enemy, move, events);
                    if (Phase != BattlePhase.Defeat)
                    {
                        PlayerWeak += move.Weak;
                        ApplyPlayerVulnerable(move.Vulnerable);
                        events.Add(new BattleEvent(
                            BattleEventKind.EnemyDebuff,
                            enemyIndex,
                            0,
                            0,
                            BuildDebuffText(enemy.Def.Name, move.Weak, move.Vulnerable)));
                    }
                    break;

                case EnemyActionKind.Heal:
                    int healed = Math.Min(move.Heal, enemy.MaxHp - enemy.Hp);
                    enemy.Hp += healed;
                    events.Add(new BattleEvent(
                        BattleEventKind.EnemyHeal,
                        enemyIndex,
                        healed,
                        0,
                        enemy.Def.Name + "回复 " + healed + " 点生命"));
                    break;

                case EnemyActionKind.Regen:
                    enemy.Regen += move.Regen;
                    events.Add(new BattleEvent(
                        BattleEventKind.EnemyRegen,
                        enemyIndex,
                        move.Regen,
                        0,
                        enemy.Def.Name + "获得 " + move.Regen + " 点再生"));
                    break;

                case EnemyActionKind.Thorns:
                    enemy.Thorns += move.Thorns;
                    events.Add(new BattleEvent(
                        BattleEventKind.EnemyThorns,
                        enemyIndex,
                        move.Thorns,
                        0,
                        enemy.Def.Name + "获得 " + move.Thorns + " 点荆棘"));
                    break;

                case EnemyActionKind.Curse:
                    for (int c = 0; c < move.Curse; c++)
                    {
                        DiscardPile.Add(new CardInstance("static_noise"));
                    }
                    events.Add(new BattleEvent(
                        BattleEventKind.EnemyCurse,
                        enemyIndex,
                        move.Curse,
                        0,
                        enemy.Def.Name + "塞入 " + move.Curse + " 张静默杂音"));
                    break;

                case EnemyActionKind.Drain:
                    PlayerEnergyPenalty += move.Drain;
                    events.Add(new BattleEvent(
                        BattleEventKind.EnemyDrain,
                        enemyIndex,
                        move.Drain,
                        0,
                        enemy.Def.Name + "使你下一拍共鸣 -" + move.Drain));
                    break;

                case EnemyActionKind.Cleanse:
                    enemy.Weak = 0;
                    enemy.Vulnerable = 0;
                    events.Add(new BattleEvent(
                        BattleEventKind.EnemyCleanse,
                        enemyIndex,
                        0,
                        0,
                        enemy.Def.Name + "抹去了身上的虚弱与易伤"));
                    break;
            }

            if (Phase == BattlePhase.Defeat)
            {
                return events;
            }

            if (enemy.Weak > 0)
            {
                enemy.Weak--;
            }
            if (enemy.Vulnerable > 0)
            {
                enemy.Vulnerable--;
            }

            enemy.Cooldowns[moveIndex] = move.Cooldown;
            enemy.PatternIndex = moveIndex + 1;

            if (enemy.Def.Boss && !enemy.Enraged && enemy.Alive && enemy.Hp * 2 <= enemy.MaxHp)
            {
                enemy.Enraged = true;
                enemy.Strength += 1;
                events.Add(new BattleEvent(
                    BattleEventKind.EnemyBuff,
                    enemyIndex,
                    1,
                    0,
                    enemy.Def.Name + "进入狂响：获得 1 点力量"));
            }

            return events;
        }

        public EnemyMoveDef GetIntent(EnemyState enemy)
        {
            return enemy.Def.Pattern[ResolveIntentIndex(enemy)];
        }

        public int ResolveIntentIndex(EnemyState enemy)
        {
            int length = enemy.Def.Pattern.Length;
            int start = enemy.PatternIndex % length;
            for (int offset = 0; offset < length; offset++)
            {
                int index = (start + offset) % length;
                if (enemy.Cooldowns[index] <= 0 && MoveReady(enemy, enemy.Def.Pattern[index]))
                {
                    return index;
                }
            }
            return start;
        }

        private bool MoveReady(EnemyState enemy, EnemyMoveDef move)
        {
            switch (move.Kind)
            {
                case EnemyActionKind.Regen:
                    return enemy.Regen == 0;
                case EnemyActionKind.Thorns:
                    return enemy.Thorns == 0;
                case EnemyActionKind.Cleanse:
                    return enemy.Weak > 0 || enemy.Vulnerable > 0;
                case EnemyActionKind.Heal:
                    return enemy.Hp < enemy.MaxHp;
                case EnemyActionKind.Debuff:
                case EnemyActionKind.AttackDebuff:
                    if (move.Weak > 0 && PlayerWeak > 0)
                    {
                        return false;
                    }
                    if (move.Vulnerable > 0 && PlayerVulnerable > 0)
                    {
                        return false;
                    }
                    return true;
                default:
                    return true;
            }
        }

        public int GetIntentHitDamage(EnemyState enemy)
        {
            EnemyMoveDef move = GetIntent(enemy);
            if (move.Damage <= 0)
            {
                return 0;
            }

            int damage = Math.Max(0, move.Damage + enemy.Strength);
            if (enemy.Weak > 0)
            {
                damage = (int)Math.Floor(damage * 0.75f);
            }
            if (PlayerVulnerable > 0)
            {
                damage = (int)Math.Floor(damage * 1.5f);
            }
            return Math.Max(0, damage);
        }

        public string DescribeIntent(EnemyState enemy)
        {
            EnemyMoveDef move = GetIntent(enemy);
            int hitDamage = GetIntentHitDamage(enemy);
            switch (move.Kind)
            {
                case EnemyActionKind.Attack:
                case EnemyActionKind.AttackDefend:
                case EnemyActionKind.AttackDebuff:
                    return move.Name + "  " + (move.Hits > 1 ? hitDamage + "×" + move.Hits : hitDamage.ToString());
                case EnemyActionKind.Defend:
                    return move.Name + "  格挡 " + move.Block;
                case EnemyActionKind.Buff:
                    return move.Name + "  力量+" + move.Strength;
                case EnemyActionKind.DefendBuff:
                    return move.Name + "  格挡 " + move.Block + " / 力量+" + move.Strength;
                case EnemyActionKind.Debuff:
                    return move.Name + "  虚弱 " + move.Weak + " / 易伤 " + move.Vulnerable;
                case EnemyActionKind.Heal:
                    return move.Name + "  回复 " + move.Heal;
                case EnemyActionKind.Regen:
                    return move.Name + "  再生+" + move.Regen;
                case EnemyActionKind.Thorns:
                    return move.Name + "  荆棘+" + move.Thorns;
                case EnemyActionKind.Curse:
                    return move.Name + "  塞入杂音 " + move.Curse;
                case EnemyActionKind.Drain:
                    return move.Name + "  共鸣-" + move.Drain;
                case EnemyActionKind.Cleanse:
                    return move.Name + "  净化自身";
                default:
                    return move.Name;
            }
        }

        private void ApplyEffect(EffectSpec effect, int targetEnemyIndex, List<BattleEvent> events)
        {
            switch (effect.Type)
            {
                case EffectType.Damage:
                {
                    EnemyState target = ResolveTarget(targetEnemyIndex);
                    if (target != null)
                    {
                        DealDamageToEnemy(target, ComputePlayerDamage(effect.Amount), events);
                    }
                    break;
                }

                case EffectType.DamageAll:
                {
                    int damage = ComputePlayerDamage(effect.Amount);
                    List<EnemyState> targets = AliveEnemies();
                    for (int i = 0; i < targets.Count; i++)
                    {
                        DealDamageToEnemy(targets[i], damage, events);
                    }
                    break;
                }

                case EffectType.Block:
                    PlayerBlock += Math.Max(0, effect.Amount);
                    events.Add(new BattleEvent(
                        BattleEventKind.PlayerBlock,
                        -1,
                        effect.Amount,
                        0,
                        "获得 " + effect.Amount + " 点格挡"));
                    break;

                case EffectType.Draw:
                    DrawCards(effect.Amount, events);
                    break;

                case EffectType.GainEnergy:
                    Energy += Math.Max(0, effect.Amount);
                    events.Add(new BattleEvent(
                        BattleEventKind.Energy,
                        -1,
                        effect.Amount,
                        0,
                        "共鸣 +" + effect.Amount));
                    break;

                case EffectType.ApplyWeak:
                {
                    EnemyState target = ResolveTarget(targetEnemyIndex);
                    if (target != null)
                    {
                        target.Weak += Math.Max(0, effect.Amount);
                        events.Add(new BattleEvent(
                            BattleEventKind.EnemyDebuff,
                            targetEnemyIndex,
                            effect.Amount,
                            0,
                            target.Def.Name + "虚弱 " + effect.Amount + " 回合"));
                    }
                    break;
                }

                case EffectType.ApplyVulnerable:
                {
                    EnemyState target = ResolveTarget(targetEnemyIndex);
                    if (target != null)
                    {
                        target.Vulnerable += Math.Max(0, effect.Amount);
                        events.Add(new BattleEvent(
                            BattleEventKind.EnemyDebuff,
                            targetEnemyIndex,
                            effect.Amount,
                            0,
                            target.Def.Name + "易伤 " + effect.Amount + " 回合"));
                    }
                    break;
                }

                case EffectType.ApplyWeakAll:
                {
                    List<EnemyState> targets = AliveEnemies();
                    for (int i = 0; i < targets.Count; i++)
                    {
                        targets[i].Weak += Math.Max(0, effect.Amount);
                        events.Add(new BattleEvent(
                            BattleEventKind.EnemyDebuff,
                            Enemies.IndexOf(targets[i]),
                            effect.Amount,
                            0,
                            targets[i].Def.Name + "虚弱 " + effect.Amount + " 回合"));
                    }
                    break;
                }

                case EffectType.ApplyVulnerableAll:
                {
                    List<EnemyState> targets = AliveEnemies();
                    for (int i = 0; i < targets.Count; i++)
                    {
                        targets[i].Vulnerable += Math.Max(0, effect.Amount);
                        events.Add(new BattleEvent(
                            BattleEventKind.EnemyDebuff,
                            Enemies.IndexOf(targets[i]),
                            effect.Amount,
                            0,
                            targets[i].Def.Name + "易伤 " + effect.Amount + " 回合"));
                    }
                    break;
                }

                case EffectType.ApplyStrength:
                    PlayerStrength += Math.Max(0, effect.Amount);
                    events.Add(new BattleEvent(
                        BattleEventKind.Message,
                        -1,
                        effect.Amount,
                        0,
                        "获得 " + effect.Amount + " 点力量"));
                    break;

                case EffectType.Heal:
                    HealPlayer(effect.Amount, events);
                    break;

                case EffectType.LoseHp:
                {
                    int loss = Math.Min(PlayerHp, Math.Max(0, effect.Amount));
                    PlayerHp -= loss;
                    PlayerDamageTaken += loss;
                    events.Add(new BattleEvent(
                        BattleEventKind.PlayerDamage,
                        -1,
                        loss,
                        0,
                        "失去 " + loss + " 点生命"));
                    if (PlayerHp <= 0)
                    {
                        Phase = BattlePhase.Defeat;
                        events.Add(new BattleEvent(BattleEventKind.Message, -1, 0, 0, "牌匣被静默潮冲散"));
                    }
                    break;
                }

                case EffectType.DamageIfVulnerable:
                {
                    EnemyState target = ResolveTarget(targetEnemyIndex);
                    if (target != null)
                    {
                        int baseDamage = effect.Amount + (target.Vulnerable > 0 ? effect.BonusAmount : 0);
                        DealDamageToEnemy(target, ComputePlayerDamage(baseDamage), events);
                    }
                    break;
                }

                case EffectType.DamageIfWeak:
                {
                    EnemyState target = ResolveTarget(targetEnemyIndex);
                    if (target != null)
                    {
                        int baseDamage = effect.Amount + (target.Weak > 0 ? effect.BonusAmount : 0);
                        DealDamageToEnemy(target, ComputePlayerDamage(baseDamage), events);
                    }
                    break;
                }

                case EffectType.DamageEqualToBlock:
                {
                    EnemyState target = ResolveTarget(targetEnemyIndex);
                    if (target != null)
                    {
                        DealDamageToEnemy(target, ComputePlayerDamage(PlayerBlock + effect.Amount), events);
                    }
                    break;
                }
            }
        }

        private List<EnemyState> AliveEnemies()
        {
            List<EnemyState> result = new List<EnemyState>();
            for (int i = 0; i < Enemies.Count; i++)
            {
                if (Enemies[i].Alive)
                {
                    result.Add(Enemies[i]);
                }
            }
            return result;
        }

        private EnemyState ResolveTarget(int requestedIndex)
        {
            if (requestedIndex >= 0 && requestedIndex < Enemies.Count && Enemies[requestedIndex].Alive)
            {
                return Enemies[requestedIndex];
            }
            int fallback = FirstAliveEnemyIndex();
            return fallback >= 0 ? Enemies[fallback] : null;
        }

        private int ComputePlayerDamage(int baseDamage)
        {
            int damage = Math.Max(0, baseDamage + PlayerStrength);
            if (PlayerWeak > 0)
            {
                damage = (int)Math.Floor(damage * 0.75f);
            }
            return Math.Max(0, damage);
        }

        private void DealDamageToEnemy(EnemyState enemy, int rawDamage, List<BattleEvent> events)
        {
            if (enemy == null || !enemy.Alive)
            {
                return;
            }

            int damage = Math.Max(0, rawDamage);
            if (enemy.Vulnerable > 0)
            {
                damage = (int)Math.Floor(damage * 1.5f);
            }

            int blocked = Math.Min(enemy.Block, damage);
            enemy.Block -= blocked;
            int remaining = damage - blocked;
            int hpDamage = Math.Min(enemy.Hp, remaining);
            enemy.Hp -= hpDamage;
            int enemyIndex = Enemies.IndexOf(enemy);

            if (blocked > 0)
            {
                events.Add(new BattleEvent(
                    BattleEventKind.EnemyBlocked,
                    enemyIndex,
                    hpDamage,
                    blocked,
                    enemy.Def.Name + " 格挡 " + blocked + "，受到 " + hpDamage + " 点伤害"));
            }
            else
            {
                events.Add(new BattleEvent(
                    BattleEventKind.DamageEnemy,
                    enemyIndex,
                    hpDamage,
                    0,
                    enemy.Def.Name + " 受到 " + hpDamage + " 点伤害"));
            }

            if (enemy.Thorns > 0)
            {
                events.Add(new BattleEvent(
                    BattleEventKind.EnemyThorns,
                    enemyIndex,
                    enemy.Thorns,
                    0,
                    enemy.Def.Name + "的荆棘反刺 " + enemy.Thorns + " 点"));
                ApplyDamageToPlayer(enemy.Thorns, events);
            }

            if (!enemy.Alive)
            {
                events.Add(new BattleEvent(
                    BattleEventKind.EnemyDied,
                    enemyIndex,
                    0,
                    0,
                    enemy.Def.Name + "的墨印散开了"));
            }
        }

        private void ApplyDamageToPlayer(int rawDamage, List<BattleEvent> events)
        {
            if (Phase == BattlePhase.Defeat)
            {
                return;
            }

            int damage = Math.Max(0, rawDamage);
            int blocked = Math.Min(PlayerBlock, damage);
            PlayerBlock -= blocked;
            int remaining = damage - blocked;
            int hpDamage = Math.Min(PlayerHp, remaining);
            PlayerHp -= hpDamage;
            PlayerDamageTaken += hpDamage;

            events.Add(new BattleEvent(
                BattleEventKind.PlayerDamage,
                -1,
                hpDamage,
                blocked,
                blocked > 0
                    ? "钟盾抵消 " + blocked + "，受到 " + hpDamage + " 点伤害"
                    : "受到 " + hpDamage + " 点伤害"));

            if (PlayerHp <= 0)
            {
                Phase = BattlePhase.Defeat;
                events.Add(new BattleEvent(BattleEventKind.Message, -1, 0, 0, "牌匣被静默潮冲散"));
            }
        }

        private void ExecuteEnemyAttacks(
            int enemyIndex,
            EnemyState enemy,
            EnemyMoveDef move,
            List<BattleEvent> events)
        {
            int hitDamage = GetIntentHitDamage(enemy);
            events.Add(new BattleEvent(
                BattleEventKind.EnemyAttack,
                enemyIndex,
                move.Hits,
                hitDamage,
                enemy.Def.Name + "使用「" + move.Name + "」"));

            for (int hit = 0; hit < move.Hits; hit++)
            {
                if (Phase == BattlePhase.Defeat)
                {
                    break;
                }
                ApplyDamageToPlayer(hitDamage, events);
            }
        }

        private void AddEnemyBlock(EnemyState enemy, int amount, List<BattleEvent> events)
        {
            if (amount <= 0)
            {
                return;
            }
            enemy.Block += amount;
            events.Add(new BattleEvent(
                BattleEventKind.EnemyBlocked,
                Enemies.IndexOf(enemy),
                0,
                amount,
                enemy.Def.Name + "获得 " + amount + " 点格挡"));
        }

        private void HealPlayer(int amount, List<BattleEvent> events)
        {
            int healed = Math.Min(Math.Max(0, amount), PlayerMaxHp - PlayerHp);
            PlayerHp += healed;
            events.Add(new BattleEvent(
                BattleEventKind.PlayerHeal,
                -1,
                healed,
                0,
                healed > 0 ? "回复 " + healed + " 点生命" : "生命已满"));
        }

        private void DrawCards(int count, List<BattleEvent> events)
        {
            int target = Math.Max(0, count);
            for (int i = 0; i < target; i++)
            {
                if (Hand.Count >= HandLimit)
                {
                    break;
                }
                if (DrawPile.Count == 0)
                {
                    if (DiscardPile.Count == 0)
                    {
                        break;
                    }
                    for (int d = 0; d < DiscardPile.Count; d++)
                    {
                        DrawPile.Add(DiscardPile[d]);
                    }
                    DiscardPile.Clear();
                    Shuffle(DrawPile);
                    events.Add(new BattleEvent(BattleEventKind.Shuffle, -1, DrawPile.Count, 0, "弃牌堆洗回牌库"));
                }

                int last = DrawPile.Count - 1;
                CardInstance drawn = DrawPile[last];
                DrawPile.RemoveAt(last);
                Hand.Add(drawn);
                events.Add(new BattleEvent(
                    BattleEventKind.Draw,
                    -1,
                    1,
                    0,
                    drawn.Definition.Name));
            }
        }

        private void CheckVictory(List<BattleEvent> events)
        {
            if (Phase == BattlePhase.Defeat)
            {
                return;
            }
            if (GetAliveEnemyCount() == 0)
            {
                Phase = BattlePhase.Victory;
                events.Add(new BattleEvent(BattleEventKind.Message, -1, 0, 0, "墨印已静"));
            }
        }

        private void Shuffle<T>(IList<T> list)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = _random.Next(i + 1);
                T temp = list[i];
                list[i] = list[j];
                list[j] = temp;
            }
        }

        private void ApplyPlayerVulnerable(int amount)
        {
            if (amount <= 0)
            {
                return;
            }
            // One extra tick is removed at the end of this enemy turn, so the displayed
            // duration matches the number of future enemy turns that remain vulnerable.
            PlayerVulnerable = Math.Max(PlayerVulnerable, amount + 1);
        }

        private static string BuildDebuffText(string enemyName, int weak, int vulnerable)
        {
            List<string> parts = new List<string>();
            if (weak > 0)
            {
                parts.Add("虚弱 " + weak);
            }
            if (vulnerable > 0)
            {
                parts.Add("易伤 " + vulnerable);
            }
            return parts.Count > 0
                ? enemyName + "使拾响人获得 " + string.Join("、", parts)
                : enemyName + "发出了一声空响";
        }
    }
}
