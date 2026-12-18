
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class MainMenu : MonoBehaviour
{
    public string gameSceneName = "Game";
    public string tutorialSceneName = "Tutorial";

    public GameObject mainPanel;
    public GameObject confirmNewGamePanel;
    public GameObject tutorialPromptPanel;
    public GameObject settingsPanel;

    public Button continueButton;
    public Button newGameButton;
    public Button settingsButton;
    public Button quitButton;

    public Button confirmYesButton;
    public Button confirmNoButton;

    public Button tutorialYesButton;
    public Button tutorialNoButton;

    public Button settingsBackButton;
    public Button fullScreenButton;

    public Slider musicSlider;
    public Slider sfxSlider;
    public Button fullscreenButton;
    public TextMeshProUGUI fullscreenText;

    public TextMeshProUGUI versionText;

    private const string MusicVolKey = "MusicVolume";
    private const string SfxVolKey = "SfxVolume";
    private const string FullscreenKey = "FullscreenEnabled";

    private static bool HasSave => System.IO.File.Exists(SaveSystem.SavePath);

    private void Awake()
    {
        Time.timeScale = 1f; //if you come from pause
    }
    private void Start()
    {
        if (continueButton != null) continueButton.onClick.AddListener(Continue);
        if (newGameButton != null) newGameButton.onClick.AddListener(OnNewGameClicked);
        if (settingsButton != null) settingsButton.onClick.AddListener(() => ShowPanel(settingsPanel));
        if (quitButton != null) quitButton.onClick.AddListener(Quit);

        if (confirmYesButton != null) confirmYesButton.onClick.AddListener(BeginNewGame);
        if (confirmNoButton != null) confirmNoButton.onClick.AddListener(() => ShowPanel(mainPanel));

        if (tutorialYesButton != null) tutorialYesButton.onClick.AddListener(AcceptTutorial);
        if (tutorialNoButton != null) tutorialNoButton.onClick.AddListener(DeclineTutorial);

        if (settingsBackButton != null) settingsBackButton.onClick.AddListener(() => ShowPanel(mainPanel));
        if (fullScreenButton != null) fullScreenButton.onClick.AddListener(ToggelFullScreen);

        if (musicSlider != null)
        {
            musicSlider.SetValueWithoutNotify(PlayerPrefs.GetFloat(MusicVolKey, 0.8f));
            musicSlider.onValueChanged.AddListener(v =>
                {
                    if (MusicManager.instance != null) MusicManager.instance.SetMusicVolume(v);
                    else SaveFloat(MusicVolKey, v);
                });
        }
        if (sfxSlider != null)
        {
            sfxSlider.SetValueWithoutNotify(PlayerPrefs.GetFloat(SfxVolKey, 0.8f));
            sfxSlider.onValueChanged.AddListener(v =>
                {
                    if (MusicManager.instance != null) MusicManager.instance.SetSfxVolume(v);
                    else SaveFloat(SfxVolKey, v);
                });
        }

        if (PlayerPrefs.HasKey(FullscreenKey))
            Screen.fullScreen = PlayerPrefs.GetInt(FullscreenKey) == 1;
        RefreshFullScreenLabel();

        if (versionText != null)
            versionText.text = "v" + Application.version;

        if (continueButton != null)
            continueButton.interactable = HasSave;
        ShowPanel(mainPanel);
    }
    private void Update()
    {
        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            if (IsActive(confirmNewGamePanel) || IsActive(tutorialPromptPanel) || IsActive(settingsPanel))
                ShowPanel(mainPanel);
        }
    }
    private static bool IsActive(GameObject go) => go != null && go.activeSelf;

    private void ShowPanel(GameObject panel)
    {
        if (mainPanel != null) mainPanel.SetActive(panel == mainPanel);
        if (confirmNewGamePanel != null) confirmNewGamePanel.SetActive(panel == confirmNewGamePanel);
        if (tutorialPromptPanel != null) tutorialPromptPanel.SetActive(panel == tutorialPromptPanel);
        if (settingsPanel != null) settingsPanel.SetActive(panel == settingsPanel);
    }

    private void Continue()
    {
        if (!HasSave) return;
        LoadScene(gameSceneName);
    }
    private void OnNewGameClicked()
    {
        if (HasSave && confirmNewGamePanel != null)
            ShowPanel(confirmNewGamePanel);
        else
            BeginNewGame();
    }
    private void BeginNewGame()
    {
        if (!TutorialFlag.IsDone && tutorialPromptPanel != null)
            ShowPanel(tutorialPromptPanel);
        else
            StartFreshGame();
    }
    private void AcceptTutorial()
    {
        if (!ResetSave()) return;
        LoadScene(tutorialSceneName);
    }
    private void DeclineTutorial()
    {
        TutorialFlag.MarkDone();
        StartFreshGame();
    }
    private void StartFreshGame()
    {
        if (!ResetSave()) return;
        LoadScene(gameSceneName);
    }
    private bool ResetSave()
    {
        try
        {
            SaveSystem.Reset();
            return true;
        }
        catch (System.IO.IOException e)
        {
            Debug.Log(e.Message);
            return false;
        }
    }
    private void SaveFloat(string key, float value)
    {
        PlayerPrefs.SetFloat(key, value);
        PlayerPrefs.Save();
    }
    private void ToggelFullScreen()
    {
        Screen.fullScreen = !Screen.fullScreen;
        PlayerPrefs.SetInt(FullscreenKey, Screen.fullScreen ? 1 : 0);
        PlayerPrefs.Save();
        RefreshFullScreenLabel();
    }
    private void RefreshFullScreenLabel()
    {
        fullscreenText.text = Screen.fullScreen ? "FULLSCREEN: ON" : "FULLSCREEN: OFF";
    }
    private void LoadScene(string sceneName)
    {
        if (!Application.CanStreamedLevelBeLoaded(sceneName))
        {
            return;
        }
        SceneManager.LoadScene(sceneName);
    }
    private void Quit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
    private void OnDestroy()
    {
        PlayerPrefs.Save();
    }
}