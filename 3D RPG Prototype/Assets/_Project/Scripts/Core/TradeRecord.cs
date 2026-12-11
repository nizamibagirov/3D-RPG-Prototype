using UnityEngine;

namespace _3DRPGPrototype
{
    /// <summary>How much of one item a trader has bought or sold on one day (the daily limit).</summary>
    [System.Serializable]
    public class TradeRecord
    {
        public string key;      // "traderId|direction|itemId"
        public int day;
        public int amount;
    }
}
