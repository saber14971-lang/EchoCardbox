using System;
using System.Collections.Generic;

namespace EchoCardbox.Core
{
    [Serializable]
    public sealed class EffectSpec
    {
        public EffectType Type;
        public int Amount;
        public int BonusAmount;

        public EffectSpec(EffectType type, int amount, int bonusAmount = 0)
        {
            Type = type;
            Amount = amount;
            BonusAmount = bonusAmount;
        }
    }

    [Serializable]
    public sealed class CardDef
    {
        public string Id;
        public string Name;
        public string LatinName;
        public string IconKey;
        public string IconGlyph;
        public CardType Type;
        public CardRarity Rarity;
        public RegionId Affinity;
        public int Cost;
        public int UpgradeCost = -1;
        public string Description;
        public string UpgradedDescription;
        public string Flavor;
        public bool Exhaust;
        public bool UpgradeExhaust;
        public EffectSpec[] Effects;
        public EffectSpec[] UpgradeEffects;

        public int GetCost(bool upgraded)
        {
            return upgraded && UpgradeCost >= 0 ? UpgradeCost : Cost;
        }

        public bool GetsExhaust(bool upgraded)
        {
            return upgraded ? UpgradeExhaust : Exhaust;
        }

        public EffectSpec[] GetEffects(bool upgraded)
        {
            if (upgraded && UpgradeEffects != null && UpgradeEffects.Length > 0)
            {
                return UpgradeEffects;
            }
            return Effects ?? Array.Empty<EffectSpec>();
        }

        public string GetDescription(bool upgraded)
        {
            return upgraded && !string.IsNullOrEmpty(UpgradedDescription)
                ? UpgradedDescription
                : Description;
        }
    }

    [Serializable]
    public sealed class CardInstance
    {
        public string DefId;
        public bool Upgraded;

        public CardInstance(string defId, bool upgraded = false)
        {
            DefId = defId;
            Upgraded = upgraded;
        }

        public CardDef Definition
        {
            get { return ContentDatabase.GetCard(DefId); }
        }

        public CardInstance Clone()
        {
            return new CardInstance(DefId, Upgraded);
        }
    }
}
