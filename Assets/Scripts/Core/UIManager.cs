using NUnit.Framework;
using UnityEngine;
using Unity.Scripting.LifecycleManagement;
public enum UIPanel
{
    None,
    Inventory,
    Settings,
    Journal,
    Shop,
    Experiment,
    Goal,
    Map,
}

[AutoStaticsCleanup]
public partial class UIManager : MonoBehaviour
{
    public static UIManager instance;

    public GameObject inventoryPanel;
    public GameObject settingsPanel;
    public GameObject journalPanel;
    public GameObject shopPanel;
    public GameObject experimentpanel;
    public GameObject Goalpanel;
    public GameObject Mappanel;

    public bool pauseTimeWhenSettings = true;

    public UIPanel currentPanel { get; private set; } = UIPanel.None;


    void Awake()
    {
        instance = this;
    }
    void Start()
    {
        CloseAllPanels();
        InputManager.instance.Close += HandleEscape;
    }
    void OnDestroy()
    {
        InputManager.instance.Close -= HandleEscape;
        Time.timeScale = 1f;
    }
    private GameObject GetPanel(UIPanel panel)
    {
        return panel switch
        {
            UIPanel.Inventory => inventoryPanel,
            UIPanel.Settings => settingsPanel,
            UIPanel.Journal => journalPanel,
            UIPanel.Shop => shopPanel,
            UIPanel.Experiment => experimentpanel,
            UIPanel.Map => Mappanel,
            UIPanel.Goal => Goalpanel,
            _ => null
        };
    }
    public bool IsOpen(UIPanel panel)
    {
        return currentPanel == panel;
    }
    public bool HasOpenPanel()
    {
        return currentPanel != UIPanel.None;
    }
    public bool OpenPanel(UIPanel panel)
    {
        GameObject target = GetPanel(panel);

        if (target == null || panel == UIPanel.None)
            return false;
        if (TutorialManager.BlocksPanel(panel))
            return false;
        if (currentPanel == panel)
            return true;

        CloseCurrentPanel();

        target.SetActive(true);
        currentPanel = panel;

        UpdateUIState();

        return true;
    }
    public void ClosePanel(UIPanel panel)
    {
        if (currentPanel != panel)
            return;
        CloseCurrentPanel();
    }
    public bool TogglePanel(UIPanel panel)
    {
        if (currentPanel == panel)
        {
            CloseCurrentPanel();
            return false;
        }
        return OpenPanel(panel);
    }
    public void CloseCurrentPanel()
    {
        if (currentPanel == UIPanel.None)
            return;
        if (currentPanel == UIPanel.Experiment)
            ExperimentManager.instance.ClearAllSlots();
        GameObject panel = GetPanel(currentPanel);

        if (panel != null)
            panel.SetActive(false);

        currentPanel = UIPanel.None;
        UpdateUIState();
    }
    private void HandleEscape()
    {
        if (HasOpenPanel())
            CloseCurrentPanel();
        else
            SettingsUI.instance.ToggleSettings();
    }
    private void CloseAllPanels()
    {
        inventoryPanel.SetActive(false);
        settingsPanel.SetActive(false);
        journalPanel.SetActive(false);
        shopPanel.SetActive(false);
        experimentpanel.SetActive(false);
        Mappanel.SetActive(false);
        Goalpanel.SetActive(false);

        currentPanel = UIPanel.None;
        UpdateUIState();
    }
    private void UpdateUIState()
    {
        bool isOpen = HasOpenPanel();
        MouseToGrid.Instance.ChangeCursor(isOpen);
        if (pauseTimeWhenSettings)
        {
            bool shouldStop = true;
            if (currentPanel == UIPanel.None || currentPanel == UIPanel.Map)
                shouldStop = false;
            Time.timeScale = shouldStop ? 0f : 1f;
        }
        else
        {
            Time.timeScale = 1f;
        }
    }
}