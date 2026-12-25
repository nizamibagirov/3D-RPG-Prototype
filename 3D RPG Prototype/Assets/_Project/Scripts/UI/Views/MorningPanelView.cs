using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace _3DRPGPrototype
{
    /// <summary>The look of the morning window: the report on the left, the decisions of the day on the right.</summary>
    public class MorningPanelView : MonoBehaviour
    {
        public TextMeshProUGUI title;

        [Header("Last night")]
        public GameObject nightGroup;           // hidden on the first day
        public TextMeshProUGUI nightResult;
        public GameObject nightReport;          // the battle, only after a raid
        public TextMeshProUGUI nightLines;
        public ScrollRect nightScroll;

        [Header("Village")]
        public TextMeshProUGUI prosperity;
        public TextMeshProUGUI unrest;
        public TextMeshProUGUI raidChance;
        public TextMeshProUGUI soldiers;
        public TextMeshProUGUI gold;
        public GameObject desertersRow;
        public TextMeshProUGUI deserters;
        public GameObject brokenRow;
        public TextMeshProUGUI broken;
        public GameObject bridgeRow;
        public TextMeshProUGUI bridge;
        public GameObject enemyRow;
        public TextMeshProUGUI enemy;
        public TextMeshProUGUI tasks;

        [Header("People")]
        public TextMeshProUGUI total;
        public LayoutElement[] parts;           // civilians, conscripts, soldiers
        public TextMeshProUGUI[] partLabels;
        public TextMeshProUGUI conscriptsLabel;
        public Slider conscripts;

        [Header("Food and work")]
        public GameObject housingRow;
        public TextMeshProUGUI housing;
        public TextMeshProUGUI foodNeed;
        public TextMeshProUGUI foodStored;
        public TextMeshProUGUI productionTitle;
        public RectTransform production;
        public HudChip productionTemplate;
        public TextMeshProUGUI netFood;

        public Button startButton;
    }
}
