using UnityEngine;
using System.Text;
using _3DRPGPrototype;

/// <summary>Logic of the day/phase panel (the look is in the DebugPanel prefab).</summary>
public class DebugHUD : MonoBehaviour
{
    [SerializeField] DebugPanelView panelPrefab;

    GameManager game;
    DayCycleManager cycle;
    DebugPanelView view;

    readonly StringBuilder text = new StringBuilder();
    float nextRefresh;

    private void Awake()
    {
        game = GetComponent<GameManager>();
        cycle = GetComponent<DayCycleManager>();
    }

    private void Start()
    {
        if (panelPrefab == null || HudRoot.Instance == null)
        {
            Debug.LogError("DebugHUD: the panel prefab is not assigned or there is no HudRoot in the scene");
            enabled = false;
            return;
        }

        view = HudRoot.Instance.AddPanel(panelPrefab, HudSide.Left, 0);

        view.nextPhase.onClick.AddListener(() => cycle.NextPhase());
        view.speed1.onClick.AddListener(() => Time.timeScale = 1f);
        view.speed5.onClick.AddListener(() => Time.timeScale = 5f);
        view.speed20.onClick.AddListener(() => Time.timeScale = 20f);
    }

    private void Update()
    {
        // the text is rebuilt a few times per second, not every frame
        if (Time.unscaledTime < nextRefresh) return;
        nextRefresh = Time.unscaledTime + 0.2f;

        if (game == null || game.State == null || cycle == null || cycle.Clock == null) return;

        GameState s = game.State;
        GameClock clock = cycle.Clock;

        text.Clear();
        text.AppendLine($"<b>Day {s.day}</b>  |  {s.phase}");
        text.AppendLine(clock.IsTimed ? $"Remaining: {clock.Remaining:0}s" : "Waiting for the player");
        text.AppendLine($"People: {s.population.civilians} + {s.population.conscripts} + {s.population.soldiers} = {s.population.Total}");

        text.AppendLine();
        text.AppendLine("<b>Storage</b>");
        foreach (ItemData item in game.Items.All)
        {
            if (item == null) continue;
            int n = s.storage.CountOf(item.id);
            if (n > 0) text.AppendLine($"  {item.displayName}: {n}");
        }

        view.info.text = text.ToString().TrimEnd();
    }

    void OnDestroy()
    {
        Time.timeScale = 1f;
    }
}
