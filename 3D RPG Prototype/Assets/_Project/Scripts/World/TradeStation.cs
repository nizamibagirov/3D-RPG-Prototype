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
    /// </summary>
    public abstract class TradeStation : CrisisStation
    {
        const string StationBuys = "buys";          // the player sells
        const string StationSells = "sells";        // the player buys

        [Header("Trade")]
        [Tooltip("Unique key of this trader (the daily limits are saved under it")]
        [SerializeField] protected string stationId = "trader";
        [SerializeField, Min(1f)] protected float tradeSeconds = 6f;
        [Tooltip("What this trader BUYS from the village (the player sells these")]
        [SerializeField] protected List<TradeOffer> buys = new List<TradeOffer>();
        [Tooltip("What this trader SELLS to the village (the player buys these")]
        [SerializeField] protected List<TradeOffer> sells = new List<TradeOffer>();

        protected int Gold => Cfg.goldItem != null ? State.storage.CountOf(Cfg.goldItem.id) : 0;

        string Key(string direction, TradeOffer offer) => $"{stationId}|{direction}|{offer.item.id}";

        int LeftToday(string direction, TradeOffer offer)
        {
            return Mathf.Max(0, offer.dailyLimit - State.TradedToday(Key(direction, offer)));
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

            if (toBuy.Count > 0) tabs.Add(BuildSellTab(toBuy));
            if (toSell.Count > 0) tabs.Add(BuildBuyTab(toSell));

            return tabs;
        }

        // ---------- The player sells ----------
        CrisisTab BuildSellTab(List<TradeOffer> offers)
        {
            var tab = new CrisisTab
            {
                title = "Sell goods",
                intro = "The goods are taken from the village storage and paid in gold. " +
                        "The trader buys only so much of each item per day.",
                kind = JobKind.Talk,
                seconds = tradeSeconds
            };

            foreach (TradeOffer o in offers)
            {
                TradeOffer offer = o;       // the lambda must not see a changing loop variable

                tab.sliders.Add(new CrisisSlider
                {
                    label = $"{offer.item.displayName} ({offer.price} gold each)",
                    max = () => Mathf.Min(State.storage.CountOf(offer.item.id), LeftToday(StationBuys, offer))
                });
            }

            tab.preview = values =>
            {
                int gold = 0, units = 0;
                for (int i = 0; i < offers.Count && i < values.Length; i++)
                {
                    gold += values[i] * offers[i].price;
                    units += values[i];
                }

                return $"You get <b>{gold}</b> gold for {units} items\nGold in storage: {Gold} -> <b>{Gold + gold}</b>";
            };

            tab.blockedReason = values =>
            {
                foreach (int v in values) if (v > 0) return null;
                return "Choose what to sell.";
            };

            tab.execute = (agent, values) =>
            {
                if (!CanTradeNow())
                {
                    GameMessages.Show("The trader is gone, nothing was sold.", MessageKind.Warning);
                    return;
                }

                int revenue = 0, units = 0;

                for (int i = 0; i < offers.Count && i < values.Length; i++)
                {
                    TradeOffer offer = offers[i];
                    int n = Mathf.Min(values[i], State.storage.CountOf(offer.item.id), LeftToday(StationBuys, offer));
                    if (n <= 0 || !State.storage.Remove(offer.item.id, n)) continue;

                    State.RecordTrade(Key(StationBuys, offer), n);
                    revenue += n * offer.price;
                    units += n;
                }

                if (revenue <= 0)
                {
                    GameMessages.Show("Nothing could be sold.", MessageKind.Warning);
                    return;
                }

                int leftover = State.storage.Add(Cfg.goldItem, revenue);

                Debug.Log($"[Trade] {displayName}: sold {units} items for {revenue - leftover} gold");
                GameMessages.Show($"Sold {units} items for {revenue - leftover} gold", MessageKind.Success);

                if (leftover > 0)
                    GameMessages.Show($"The storage is full: {leftover} gold was lost", MessageKind.Warning);
            };

            return tab;
        }

        // ---------- The player buys ----------
        CrisisTab BuildBuyTab(List<TradeOffer> offers)
        {
            var tab = new CrisisTab
            {
                title = "Buy goods",
                intro = "The goods are paid in gold from the village storage and go into the storage. " +
                        "The trader sells only so much of each item per day.",
                kind = JobKind.Talk,
                seconds = tradeSeconds
            };

            foreach (TradeOffer o in offers)
            {
                TradeOffer offer = o;

                tab.sliders.Add(new CrisisSlider
                {
                    label = $"{offer.item.displayName} ({offer.price} gold each)",
                    max = () => Mathf.Min(LeftToday(StationSells, offer), Gold / offer.price)
                });
            }

            tab.preview = values =>
            {
                int cost = 0, units = 0;
                for (int i = 0; i < offers.Count && i < values.Length; i++)
                {
                    cost += values[i] * offers[i].price;
                    units += values[i];
                }

                string color = cost <= Gold ? "#ffffff" : "#ff6666";
                return $"You pay <color={color}><b>{cost}</b> gold</color> for {units} items\nGold in storage: {Gold} -> <b>{Gold - cost}</b>";
            };

            tab.blockedReason = values =>
            {
                int cost = 0, units = 0;
                for (int i = 0; i < offers.Count && i < values.Length; i++)
                {
                    cost += values[i] * offers[i].price;
                    units += values[i];
                }

                if (units <= 0) return "Choose what to buy.";
                if (cost > Gold) return $"Not enough gold: need {cost}, have {Gold}.";
                return null;
            };

            tab.execute = (agent, values) =>
            {
                if (!CanTradeNow())
                {
                    GameMessages.Show("The trader is gone, nothing was bought.", MessageKind.Warning);
                    return;
                }

                int total = 0;
                for (int i = 0; i < offers.Count && i < values.Length; i++) total += values[i] * offers[i].price;

                if (total > Gold)
                {
                    GameMessages.Show("Not enough gold in the storage.", MessageKind.Warning);
                    return;
                }

                int cost = 0, units = 0;

                for (int i = 0; i < offers.Count && i < values.Length; i++)
                {
                    TradeOffer offer = offers[i];
                    int n = Mathf.Min(values[i], LeftToday(StationSells, offer));
                    if (n <= 0) continue;

                    // only what fits into the storage is bought (and paid)
                    int leftover = State.storage.Add(offer.item, n);
                    int stored = n - leftover;

                    if (leftover > 0)
                        GameMessages.Show($"The storage is full: {leftover} {offer.item.displayName} was not bought", MessageKind.Warning);

                    if (stored <= 0) continue;

                    State.RecordTrade(Key(StationSells, offer), stored);
                    cost += stored * offer.price;
                    units += stored;
                }

                if (cost > 0) State.storage.Remove(Cfg.goldItem.id, cost);

                Debug.Log($"[Trade] {displayName}: bought {units} items for {cost} gold");
                if (units > 0) GameMessages.Show($"Bought {units} items for {cost} gold", MessageKind.Success);
            };

            return tab;
        }
    }
}
