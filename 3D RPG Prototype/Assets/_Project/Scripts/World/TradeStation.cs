using System.Collections.Generic;
using UnityEngine;

namespace _3DRPGPrototype
{
    /// <summary>One item a trader buys or sells: the price in gold and how many units per day.</summary>
    [System.Serializable]
    public class TradeOffer
    {
        public ItemData item;
        [Min(1)] public int price = 1;              // gold per unit
        [Min(1)] public int dailyLimit = 50;        // units per day
    }

    /// <summary>
    /// A trader: the window has a "Sell goods" tab (the trader buys from the village) and a "Buy goods" tab
    /// (the trader sells to the village). The goods and the gold are in the village storage.
    /// A character with a trade bonus (the diplomat) gets better prices and bigger daily limits.
    /// </summary>
    public abstract class TradeStation : CrisisStation
    {
        const string StationBuys = "buys";          // the player sells
        const string StationSells = "sells";        // the player buys

        [Header("Trade")]
        [Tooltip("Unique key of this trader (the daily limits are saved under it)")]
        [SerializeField] protected string stationId = "trader";
        [SerializeField, Min(1f)] protected float tradeSeconds = 6f;
        [Tooltip("What this trader BUYS from the village (the player sells these)")]
        [SerializeField] protected List<TradeOffer> buys = new List<TradeOffer>();
        [Tooltip("What this trader SELLS to the village (the player buys these)")]
        [SerializeField] protected List<TradeOffer> sells = new List<TradeOffer>();

        protected int Gold => Cfg.goldItem != null ? State.storage.CountOf(Cfg.goldItem.id) : 0;

        string Key(string direction, TradeOffer offer) => $"{stationId}|{direction}|{offer.item.id}";

        // ---------- Specialty bonuses ----------
        static float PriceBonus(CharacterAgent agent) => agent != null ? agent.PriceBonusFor(JobKind.Talk) : 0f;
        static float LimitBonus(CharacterAgent agent) => agent != null ? agent.LimitBonusFor(JobKind.Talk) : 0f;

        int EffectiveLimit(TradeOffer offer, CharacterAgent agent)
        {
            return Mathf.RoundToInt(offer.dailyLimit * (1f + LimitBonus(agent)));
        }

        int LeftToday(string direction, TradeOffer offer, CharacterAgent agent)
        {
            return Mathf.Max(0, EffectiveLimit(offer, agent) - State.TradedToday(Key(direction, offer)));
        }

        /// <summary>What the village gets for selling these units.</summary>
        static int Revenue(int units, TradeOffer offer, float bonus)
        {
            return units <= 0 ? 0 : Mathf.RoundToInt(units * offer.price * (1f + bonus));
        }

        /// <summary>What the village pays for buying these units (at least 1 gold).</summary>
        static int Cost(int units, TradeOffer offer, float bonus)
        {
            return units <= 0 ? 0 : Mathf.Max(1, Mathf.RoundToInt(units * offer.price * (1f - bonus)));
        }

        /// <summary>The most units the storage gold can pay for.</summary>
        int MaxAffordable(TradeOffer offer, float bonus)
        {
            int n = Mathf.FloorToInt(Gold / Mathf.Max(0.01f, offer.price * (1f - bonus)));
            while (n > 0 && Cost(n, offer, bonus) > Gold) n--;
            return Mathf.Max(0, n);
        }

        /// <summary>A green line for the preview that tells the player about the character's trade bonus.</summary>
        static string BonusNote(CharacterAgent agent, bool selling)
        {
            float price = PriceBonus(agent);
            float limit = LimitBonus(agent);
            if (price <= 0f && limit <= 0f) return "";

            var parts = new List<string>();
            if (price > 0f) parts.Add(selling ? $"prices +{price:P0}" : $"prices -{price:P0}");
            if (limit > 0f) parts.Add($"daily limits +{limit:P0}");

            return $"\n<color=#7CFC7C>{agent.DisplayName} ({agent.CharacterSpecialty}): {string.Join(", ", parts)}</color>";
        }

        /// <summary>The trade may be refused at the moment the job ends (the merchant left meanwhile).</summary>
        protected virtual bool CanTradeNow()
        {
            return true;
        }

        protected override string UnavailableReason()
        {
            return Cfg.goldItem == null ? "Gold Item is not set in the config" : null;
        }

        protected override string WindowHeader()
        {
            return $"Gold in storage <b>{Gold}</b>";
        }

        protected override List<CrisisTab> BuildTabs(CharacterAgent agent)
        {
            var tabs = new List<CrisisTab>();

            List<TradeOffer> toBuy = buys.FindAll(o => o.item != null);
            List<TradeOffer> toSell = sells.FindAll(o => o.item != null);

            if (toBuy.Count > 0) tabs.Add(BuildSellTab(toBuy, agent));
            if (toSell.Count > 0) tabs.Add(BuildBuyTab(toSell, agent));

            return tabs;
        }

        // ---------- The player sells ----------
        CrisisTab BuildSellTab(List<TradeOffer> offers, CharacterAgent agent)
        {
            var tab = new CrisisTab
            {
                title = "Sell goods",
                intro = "The goods are taken from the village storage and paid in gold. " +
                        "The trader buys only so much of each item per day.",
                kind = JobKind.Talk,
                seconds = tradeSeconds
            };

            float bonus = PriceBonus(agent);

            foreach (TradeOffer o in offers)
            {
                TradeOffer offer = o;       // the lambda must not see a changing loop variable

                tab.sliders.Add(new CrisisSlider
                {
                    label = $"{offer.item.displayName} ({offer.price * (1f + bonus):0.##} gold each)",
                    max = () => Mathf.Min(State.storage.CountOf(offer.item.id), LeftToday(StationBuys, offer, agent))
                });
            }

            tab.preview = values =>
            {
                int gold = 0, units = 0;
                for (int i = 0; i < offers.Count && i < values.Length; i++)
                {
                    gold += Revenue(values[i], offers[i], bonus);
                    units += values[i];
                }

                return $"You get <b>{gold}</b> gold for {units} items\nGold in storage: {Gold} -> <b>{Gold + gold}</b>" +
                       BonusNote(agent, true);
            };

            tab.blockedReason = values =>
            {
                foreach (int v in values) if (v > 0) return null;
                return "Choose what to sell.";
            };

            tab.execute = (a, values) =>
            {
                if (!CanTradeNow())
                {
                    GameMessages.Show("The trader is gone, nothing was sold.", MessageKind.Warning);
                    return;
                }

                float b = PriceBonus(a);
                int revenue = 0, units = 0;

                for (int i = 0; i < offers.Count && i < values.Length; i++)
                {
                    TradeOffer offer = offers[i];
                    int n = Mathf.Min(values[i], State.storage.CountOf(offer.item.id), LeftToday(StationBuys, offer, a));
                    if (n <= 0 || !State.storage.Remove(offer.item.id, n)) continue;

                    State.RecordTrade(Key(StationBuys, offer), n);
                    revenue += Revenue(n, offer, b);
                    units += n;
                }

                if (revenue <= 0)
                {
                    GameMessages.Show("Nothing could be sold.", MessageKind.Warning);
                    return;
                }

                int leftover = State.storage.Add(Cfg.goldItem, revenue);

                Debug.Log($"[Trade] {displayName}: {a.DisplayName} sold {units} items for {revenue - leftover} gold (price bonus {b:P0})");
                GameMessages.Show($"Sold {units} items for {revenue - leftover} gold", MessageKind.Success);

                if (leftover > 0)
                    GameMessages.Show($"The storage is full: {leftover} gold was lost", MessageKind.Warning);
            };

            return tab;
        }

        // ---------- The player buys ----------
        CrisisTab BuildBuyTab(List<TradeOffer> offers, CharacterAgent agent)
        {
            var tab = new CrisisTab
            {
                title = "Buy goods",
                intro = "The goods are paid in gold from the village storage and go into the storage. " +
                        "The trader sells only so much of each item per day.",
                kind = JobKind.Talk,
                seconds = tradeSeconds
            };

            float bonus = PriceBonus(agent);

            foreach (TradeOffer o in offers)
            {
                TradeOffer offer = o;

                tab.sliders.Add(new CrisisSlider
                {
                    label = $"{offer.item.displayName} ({offer.price * (1f - bonus):0.##} gold each)",
                    max = () => Mathf.Min(LeftToday(StationSells, offer, agent), MaxAffordable(offer, bonus))
                });
            }

            tab.preview = values =>
            {
                int cost = 0, units = 0;
                for (int i = 0; i < offers.Count && i < values.Length; i++)
                {
                    cost += Cost(values[i], offers[i], bonus);
                    units += values[i];
                }

                string color = cost <= Gold ? "#ffffff" : "#ff6666";
                return $"You pay <color={color}><b>{cost}</b> gold</color> for {units} items\nGold in storage: {Gold} -> <b>{Gold - cost}</b>" +
                       BonusNote(agent, false);
            };

            tab.blockedReason = values =>
            {
                int cost = 0, units = 0;
                for (int i = 0; i < offers.Count && i < values.Length; i++)
                {
                    cost += Cost(values[i], offers[i], bonus);
                    units += values[i];
                }

                if (units <= 0) return "Choose what to buy.";
                if (cost > Gold) return $"Not enough gold: need {cost}, have {Gold}.";
                return null;
            };

            tab.execute = (a, values) =>
            {
                if (!CanTradeNow())
                {
                    GameMessages.Show("The trader is gone, nothing was bought.", MessageKind.Warning);
                    return;
                }

                float b = PriceBonus(a);

                int total = 0;
                for (int i = 0; i < offers.Count && i < values.Length; i++) total += Cost(values[i], offers[i], b);

                if (total > Gold)
                {
                    GameMessages.Show("Not enough gold in the storage.", MessageKind.Warning);
                    return;
                }

                int cost = 0, units = 0;

                for (int i = 0; i < offers.Count && i < values.Length; i++)
                {
                    TradeOffer offer = offers[i];
                    int n = Mathf.Min(values[i], LeftToday(StationSells, offer, a));
                    if (n <= 0) continue;

                    // only what fits into the storage is bought (and paid)
                    int leftover = State.storage.Add(offer.item, n);
                    int stored = n - leftover;

                    if (leftover > 0)
                        GameMessages.Show($"The storage is full: {leftover} {offer.item.displayName} was not bought", MessageKind.Warning);

                    if (stored <= 0) continue;

                    State.RecordTrade(Key(StationSells, offer), stored);
                    cost += Cost(stored, offer, b);
                    units += stored;
                }

                if (cost > 0) State.storage.Remove(Cfg.goldItem.id, cost);

                Debug.Log($"[Trade] {displayName}: {a.DisplayName} bought {units} items for {cost} gold (price bonus {b:P0})");
                if (units > 0) GameMessages.Show($"Bought {units} items for {cost} gold", MessageKind.Success);
            };

            return tab;
        }
    }
}