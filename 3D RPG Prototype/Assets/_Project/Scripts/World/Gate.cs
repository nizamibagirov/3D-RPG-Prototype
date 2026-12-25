using System.Collections.Generic;
using UnityEngine;

namespace _3DRPGPrototype
{
    /// <summary>One of the two gates. Right click: bring iron, wood or cannons and deploy them to strengthen the defense.</summary>
    public class Gate : CrisisStation
    {
        [SerializeField] string gateId = "gate_a";          // must be unique: gate_a / gate_b
        [SerializeField, Min(1f)] float deploySeconds = 4f;

        GateState data;

        GateManager Manager => GateManager.Instance;

        GateState Data
        {
            get
            {
                if (data == null && Manager != null) data = Manager.Register(gateId, displayName);
                return data;
            }
        }

        void Reset()
        {
            displayName = "Gate";
            interactDistance = 3.5f;
        }

        void Start()
        {
            // register early, so the DefensiveManagement window already knows both gates
            if (Data == null) Debug.LogError($"Gate {gateId}: GateManager is missing on the Game object.");
        }

        protected override string UnavailableReason()
        {
            if (Manager == null || Data == null) return "GateManager is missing on the Game object";
            if (Cfg.defenseItems == null || Cfg.defenseItems.Count == 0) return "No defense items are set in the config";
            return null;
        }

        protected override string WindowHeader()
        {
            float points = Manager.DefensePoints(Data);

            return $"Garrison <b>{Data.garrison}</b> soldiers    Defense <b>{points:0}</b> points " +
                   $"(enemy power -<b>{Manager.ReductionFor(points):P0}</b>)\n" +
                   $"Deployed: {Manager.DeployedText(Data)}    Walls: {Manager.WallPoints:0} points";
        }

        protected override List<CrisisTab> BuildTabs(CharacterAgent agent)
        {
            var gifts = new List<GiftOffer>();
            foreach (DefenseItem def in Cfg.defenseItems)
            {
                if (def.item != null) gifts.Add(new GiftOffer { item = def.item, effectPerUnit = def.defensePoints });
            }

            var tab = new CrisisTab
            {
                title = "Deploy defense",
                intro = "Deploy what the character carries. Deployed items make the attackers weaker, " +
                        $"but they lose {Cfg.dailyDefenseWear:P0} every day and much more after a raid at this gate.",
                kind = JobKind.Carry,
                seconds = deploySeconds
            };

            List<GiftOffer> used = AddGiftSliders(tab, agent, gifts.ToArray(), "def.");

            tab.preview = values =>
            {
                float before = Manager.DefensePoints(Data);
                float after = before + GiftPower(used, values);

                return $"Defense: {before:0} -> <b>{after:0}</b> points\n" +
                       $"Enemy power: -{Manager.ReductionFor(before):P0} -> <b>-{Manager.ReductionFor(after):P0}</b>";
            };

            tab.blockedReason = values =>
            {
                foreach (int v in values) if (v > 0) return null;
                return "Choose what to deploy (the character must carry it).";
            };

            tab.execute = (a, values) =>
            {
                if (!TakeGifts(a, used, values)) return;

                int total = 0;
                for (int i = 0; i < used.Count && i < values.Length; i++)
                {
                    if (values[i] <= 0) continue;
                    Manager.Deploy(Data, used[i].item, values[i]);
                    total += values[i];
                }

                Debug.Log($"[Gate] {displayName}: deployed {total} items");
                GameMessages.Show($"{total} items deployed at {displayName}", MessageKind.Success);
            };

            return new List<CrisisTab> { tab };
        }

        public override string GetHoverText(CharacterAgent viewer)
        {
            if (Manager == null || Data == null) return $"<b>{displayName}</b>";

            float points = Manager.DefensePoints(Data);
            return $"<b>{displayName}</b>\nGarrison: {Data.garrison}\n" +
                   $"Defense: {points:0} points (enemy -{Manager.ReductionFor(points):P0})\n" +
                   $"Right-click to deploy defense";
        }
    }
}
