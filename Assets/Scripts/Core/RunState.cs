using System;
using System.Collections.Generic;

namespace EchoCardbox.Core
{
    [Serializable]
    public sealed class MapNodeOption
    {
        public NodeType Type;
        public RegionId Region;
        public int Floor;
        public string Title;
        public string Subtitle;
        public string Hint;
        public string IconKey;
        public string EnemyKey;
        public string EventKey;
        public bool HardMode;
        public bool Elite;

        public MapNodeOption(
            NodeType type,
            RegionId region,
            int floor,
            string title,
            string subtitle,
            string hint,
            string iconKey,
            string enemyKey = "",
            bool hardMode = false,
            string eventKey = "",
            bool elite = false)
        {
            Type = type;
            Region = region;
            Floor = floor;
            Title = title;
            Subtitle = subtitle;
            Hint = hint;
            IconKey = iconKey;
            EnemyKey = enemyKey;
            EventKey = eventKey;
            HardMode = hardMode;
            Elite = elite;
        }
    }

    [Serializable]
    public sealed class SafeChoice
    {
        public string Id;
        public string Label;
        public string Hint;

        public SafeChoice(string id, string label, string hint)
        {
            Id = id;
            Label = label;
            Hint = hint;
        }
    }

    [Serializable]
    public sealed class RunState
    {
        public const int FinalFloor = 7;

        public int Seed;
        public int Floor;
        public int Hp;
        public int MaxHp;
        public int EchoMarksStart;
        public int BattlesWon;
        public int BossesDefeated;
        public int CardsPlayed;
        public int TurnsTaken;
        public int DamageDealt;
        public int CardsRemoved;
        public int CardsUpgraded;
        public int BattlesSinceEvent;
        public int ElitesDefeated;
        public bool ElitePending;
        public bool SafeResolved;
        public bool RunWon;
        public bool RunLost;
        public MapNodeOption ActiveNode;
        public List<CardInstance> Deck = new List<CardInstance>();
        public List<MapNodeOption> Options = new List<MapNodeOption>();
        public List<CardInstance> RewardChoices = new List<CardInstance>();
        public List<SafeChoice> SafeChoices = new List<SafeChoice>();
        public string SafeTitle = "";
        public string SafeBody = "";
        public string SafeOutcome = "";
        public string StoryTitle = "";
        public string StoryNarration = "";
        public string NpcEncounterId = "";

        [NonSerialized]
        private Random _random;

        public double Rng()
        {
            if (_random == null)
            {
                _random = new Random(Seed ^ 0x5F3759DF);
            }
            return _random.NextDouble();
        }

        public int RngIndex(int count)
        {
            if (count <= 1)
            {
                return 0;
            }
            return (int)(Rng() * count) % count;
        }

        public RegionId Region
        {
            get
            {
                int value = Floor / 2;
                if (value < 0)
                {
                    value = 0;
                }
                if (value > 3)
                {
                    value = 3;
                }
                return (RegionId)value;
            }
        }
    }
}
