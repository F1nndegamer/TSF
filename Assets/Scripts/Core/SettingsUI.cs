using System.Collections.Generic;
using System.Data.Common;
using System.IO;
using System.Security.Cryptography;
using TMPro;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

using Unity.Scripting.LifecycleManagement;

[AutoStaticsCleanup]
public partial class SettingsUI : MonoBehaviour
{
    public static SettingsUI instance;

    public GameObject settingsPanel;
    public GameObject controlsTabContent;
    public GameObject generalTabContent;
    public Button controlsTabButton;
    public Button generalTabButton;
    public Image controlsTabImage;
    public Image generalTabImage;
    public Sprite activeTabsprite;
    public Sprite inactiveTabSprite;
    public Button closeButton;

    public Button resetHotkeysButton;
    public Button resetSaveButton;
    public InputRebind[] hotkeyRows;

    public Button resumeButton;
    public Button saveGameButton;
    public Button loadGameButton;
    public Button fullscreenToggleButton;
    public Button mouseModeToggleButton;
    public TextMeshProUGUI fullscreenButtonText;
    public TextMeshProUGUI mouseModeButtonText;

    public Slider musicSlider;
    public Slider sfxSlider;
    public Button quitButton;
    public TextMeshProUGUI statusText;

    public bool pauseTimeWhenOpen = true;

    public Transform hotkeyContentParent;
    public GameObject hotkeyRowPrefab;

    private const string MusicVolKey = "MusicVolume";
    private const string SfxVolKey = "SfxVolume";
    private const string FullscreenKey = "FullscreenEnabled";
    private const string MouseModeKey = "RelativeMouse";

    [ContextMenu("Get hotkeys")]
    private void FindHotKeyRows()
    {
        hotkeyRows = GetComponentsInChildren<InputRebind>(includeInactive: true);
    }
    void Awake()
    {
        instance = this;
    }

    void Start()
    {
        if (controlsTabButton != null)
            controlsTabButton.onClick.AddListener(() => SwitchTab(showGeneral: false));
        if (generalTabButton != null)
            generalTabButton.onClick.AddListener(() => SwitchTab(showGeneral: true));
        if (closeButton != null)
            closeButton.onClick.AddListener(() => SetSettingsOpen(false));
        if (resumeButton != null)
            resumeButton.onClick.AddListener(() => SetSettingsOpen(false));
        if (resetHotkeysButton != null)
            resetHotkeysButton.onClick.AddListener(ResetAllHotKeys);
        if (resetSaveButton != null)
            resetSaveButton.onClick.AddListener(ResetSave);
        if (saveGameButton != null)
            saveGameButton.onClick.AddListener(OnSaveGameClicked);
        if (loadGameButton != null)
            loadGameButton.onClick.AddListener(OnLoadGameClicked);
        if (fullscreenToggleButton != null)
            fullscreenToggleButton.onClick.AddListener(ToggleFullScreen);
        if (mouseModeToggleButton != null)
            mouseModeToggleButton.onClick.AddListener(ToggleMouseMode);
        if (quitButton != null)
            quitButton.onClick.AddListener(QuitGame);

        GenerateHotkeyRow();
        LoadGeneralSettings();
        if (musicSlider != null)
        {
            musicSlider.onValueChanged.AddListener(OnMusicVolumeChanged);
        }
        if (sfxSlider != null)
        {
            sfxSlider.onValueChanged.AddListener(OnSfxVolumeChanged);
        }
        if (settingsPanel != null)
        {
            settingsPanel.SetActive(false);
        }
    }
    public void ToggleSettings()
    {
        if (UIManager.instance.TogglePanel(UIPanel.Settings))
        {
            SwitchTab(showGeneral: false);
            RefreshAllHotkeys();
            RefreshFullscreenLabel();
            RefreshMouseMode();
        }
    }
    public void SetSettingsOpen(bool open)
    {
        if (open)
        {
            if (!UIManager.instance.OpenPanel(UIPanel.Settings))
                return;
            SwitchTab(showGeneral: false);
            RefreshAllHotkeys();
            RefreshFullscreenLabel();
            RefreshMouseMode();
        }
        else
        {
            UIManager.instance.ClosePanel(UIPanel.Settings);
        }
        statusText.text = "";
    }

    public void SwitchTab(bool showGeneral)
    {
        controlsTabContent.SetActive(!showGeneral);
        generalTabContent.SetActive(showGeneral);
        controlsTabImage.sprite = showGeneral ? inactiveTabSprite : activeTabsprite;
        generalTabImage.sprite = showGeneral ? activeTabsprite : inactiveTabSprite;
        if (!showGeneral)
        {
            if (hotkeyRows == null || hotkeyRows.Length == 0)
                GenerateHotkeyRow();
            else
                RefreshAllHotkeys();
        }
    }
    public void RefreshAllHotkeys()
    {
        if (hotkeyRows == null)
            return;
        foreach (InputRebind row in hotkeyRows)
        {
            if (row != null)
                row.RefreshUI();
        }
    }
    public void GenerateHotkeyRow()
    {
        for (int i = hotkeyContentParent.childCount - 1; i >= 0; i--)
        {
            GameObject oldChild = hotkeyContentParent.GetChild(i).gameObject;
            oldChild.SetActive(false);
            Destroy(oldChild);
        }

        List<InputRebind> spawnedRows = new();
        foreach (InputAction action in InputManager.instance.Getactions())
        {
            GameObject rowObj = Instantiate(hotkeyRowPrefab, hotkeyContentParent);
            InputRebind rebind = rowObj.GetComponentInChildren<InputRebind>();

            rebind.actionPath = action.actionMap.name + "/" + action.name;
            rebind.labelName = action.name;
            rebind.RefreshUI();
            spawnedRows.Add(rebind);
        }
        hotkeyRows = spawnedRows.ToArray();
        //I honestly have no clue what the next lines do, but a stranger online suggested it and it works, so.... idc
        Canvas.ForceUpdateCanvases();
        if (hotkeyContentParent is RectTransform contentRect)
        {
            LayoutRebuilder.ForceRebuildLayoutImmediate(contentRect);
        }
    }

    public void ResetAllHotKeys()
    {
        InputManager.instance.ResetBinding();
        RefreshAllHotkeys();
        SetStatus("Controlls reset to default");
    }
    public void ResetSave()
    {
        Coordinator.instance.ResetAndRestart();
        SetStatus("Reset Save");
    }

    public void LoadGeneralSettings()
    {
        float savedMusic = PlayerPrefs.GetFloat(MusicVolKey, 0.8f);
        float savedSFX = PlayerPrefs.GetFloat(SfxVolKey, 0.8f);
        bool savedFullscreen = PlayerPrefs.GetInt(FullscreenKey, Screen.fullScreen ? 1 : 0) == 1;
        bool savedMouseMode = PlayerPrefs.GetInt(MouseModeKey, MouseToGrid.Instance.RelativeMovement ? 1 : 0) == 0;

        musicSlider.SetValueWithoutNotify(savedMusic);
        sfxSlider.SetValueWithoutNotify(savedSFX);

        Screen.fullScreen = savedFullscreen;
        MouseToGrid.Instance.RelativeMovement = savedMouseMode;
        RefreshFullscreenLabel();
        RefreshMouseMode();
    }
    private void OnMusicVolumeChanged(float value)
    {
        PlayerPrefs.SetFloat(MusicVolKey, value);
        PlayerPrefs.Save();
    }
    private void OnSfxVolumeChanged(float value)
    {
        PlayerPrefs.SetFloat(SfxVolKey, value);
        PlayerPrefs.Save();
    }
    private void ToggleFullScreen()
    {
        Screen.fullScreen = !Screen.fullScreen;
        PlayerPrefs.SetInt(FullscreenKey, Screen.fullScreen ? 1 : 0);
        PlayerPrefs.Save();
        RefreshFullscreenLabel();
    }
    private void ToggleMouseMode()
    {
        MouseToGrid.Instance.RelativeMovement = !MouseToGrid.Instance.RelativeMovement;
        PlayerPrefs.SetInt(MouseModeKey, MouseToGrid.Instance.RelativeMovement ? 1 : 0);
        PlayerPrefs.Save();
        RefreshMouseMode();
    }
    private void RefreshFullscreenLabel()
    {
        fullscreenButtonText.text = Screen.fullScreen ? "Fullscreen: ON" : "Fullscreen: OFF";
    }
    private void RefreshMouseMode()
    {
        mouseModeButtonText.text = MouseToGrid.Instance.RelativeMovement ? "MOUSEMODE: RELATIVE" : "MOUSEMODE: ABSOLUTE";
    }
    private void OnSaveGameClicked()
    {
        Coordinator.instance.AutoSave();
        SetStatus("Saved!");
    }
    private void OnLoadGameClicked()
    {
        if (!SaveSystem.TryLoad(out _))
        {
            SetStatus("No save file found");
            return;
        }
        Coordinator.instance.LoadGameIfExists();
        SetStatus("Loaded!");
    }
    public void QuitGame()
    {
        Time.timeScale = 1f;
        Application.Quit();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }
    private void SetStatus(string message)
    {
        statusText.text = message;
    }
}