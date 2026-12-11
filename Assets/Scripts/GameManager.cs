using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class GameManager : MonoBehaviour
{
    public AudioSource mainaudio;
    public AudioSource gameoveraudio;
    public PlayfabManager playfabManager;
    public static GameManager instance;
    public Player player;

    public TMP_Text scoretext;
    public GameObject gameoverpanel;
    public TMP_Text scoreongameovertext;
    public TMP_Text highscoreongameovertext;

    [Header("Game over panel")]
    public TMP_Text gameOverHeading;
    public GameObject leaderboardView;

    [Header("Levels mode")]
    public GameObject levelBar;
    public RectTransform levelFill;
    public TMP_Text levelCurrentText;
    public TMP_Text levelNextText;
    public GameObject levelCompletePanel;
    public TMP_Text levelCompleteText;
    public Button nextLevelButton;
    public Button[] menuButtons;

    [Tooltip("Scene with the start screen.")]
    public string menuSceneName = "PlayGameScene";

    [Header("Sound and vibration buttons")]
    public Button vibrationButton;
    public Image vibrationIcon;
    public Image muteIcon;
    public Color iconOffColor = new Color(1f, 1f, 1f, 0.35f);

    [Header("Coins")]
    public int coinsPerStack = 1;
    public int comboBonusCoins = 1;
    public int levelCompleteCoins = 10;
    private int coinsThisRun;

    public float score = 0;
    private float playerhighscore = 0;
    private float bestAtStart = 0;
    private HelixController helix;

    private bool isMuted = false;   // <-- Track mute state

    bool IsLevels => GameSession.Mode == GameMode.Levels;

    void Awake()
    {
        instance = this;
        if (!GetComponent<GameFeel>()) gameObject.AddComponent<GameFeel>();
    }

    void Start()
    {
        playerhighscore = PlayerPrefs.GetFloat("highscore", 0);
        bestAtStart = playerhighscore;
        helix = FindAnyObjectByType<HelixController>();

        // Load mute state if saved before
        isMuted = PlayerPrefs.GetInt("Muted", 0) == 1;
        AudioListener.volume = isMuted ? 0 : 1;

        GetComponent<GameFeel>().Init(player, scoretext);

        if (vibrationButton) vibrationButton.onClick.AddListener(ToggleVibration);
        UpdateToggleIcons();

        if (nextLevelButton) nextLevelButton.onClick.AddListener(NextLevel);
        if (menuButtons != null)
            foreach (var b in menuButtons) if (b) b.onClick.AddListener(GoToMenu);

        if (levelCompletePanel) levelCompletePanel.SetActive(false);
        if (levelBar) levelBar.SetActive(IsLevels);
        if (IsLevels)
        {
            if (levelCurrentText) levelCurrentText.text = GameSession.Level.ToString();
            if (levelNextText) levelNextText.text = (GameSession.Level + 1).ToString();
            SetProgress(0f);
        }
    }

    public void addscore(float val)
    {
        managedifficulty();
        score += val;
        scoretext.text = "Score: " + score.ToString("0");

        // The high score belongs to Endless mode. It is saved once, at game over.
        if (!IsLevels && score > playerhighscore)
        {
            playerhighscore = score;
        }
    }

    // Called by the helix each time a stack is cleared or smashed.
    public void OnStackCleared(int multiplier)
    {
        addscore(10 * multiplier);
        if (multiplier >= 2 && GameFeel.Instance) GameFeel.Instance.OnCombo(multiplier);
        AddRunCoins(coinsPerStack + (multiplier >= 2 ? comboBonusCoins : 0));
        if (IsLevels && helix && helix.TotalStacks > 0)
            SetProgress((float)helix.ClearedStacks / helix.TotalStacks);
    }

    void AddRunCoins(int amount)
    {
        coinsThisRun += amount;
        Skins.AddCoins(amount);
    }

    string CoinsLine => "  <color=#FFE14D>+" + coinsThisRun + " coins</color>";

    void SetProgress(float t)
    {
        if (!levelFill) return;
        var max = levelFill.anchorMax;
        max.x = Mathf.Clamp01(t);
        levelFill.anchorMax = max;
    }

    public void ongameover()
    {
        scoretext.gameObject.SetActive(false);
        mainaudio.Stop();
        gameoveraudio.Play();
        gameoverpanel.SetActive(true);
        if (levelBar) levelBar.SetActive(false);
        Skins.Save();
        scoreongameovertext.textWrappingMode = TextWrappingModes.NoWrap;
        highscoreongameovertext.textWrappingMode = TextWrappingModes.NoWrap;

        if (IsLevels)
        {
            int percent = helix && helix.TotalStacks > 0 ? Mathf.RoundToInt(100f * helix.ClearedStacks / helix.TotalStacks) : 0;
            if (gameOverHeading) gameOverHeading.text = "Level " + GameSession.Level + " Failed";
            scoreongameovertext.text = "Progress: " + percent + "%";
            highscoreongameovertext.text = "Score: " + score.ToString("0") + CoinsLine;
            if (leaderboardView) leaderboardView.SetActive(false);
            return; // Restart replays the same level.
        }

        bool newBest = playerhighscore > bestAtStart;
        if (gameOverHeading && newBest) gameOverHeading.text = "New Best!";
        scoreongameovertext.text = "Score: " + score.ToString("0") + CoinsLine;
        highscoreongameovertext.text = "High Score: " + playerhighscore.ToString("0");
        if (leaderboardView) leaderboardView.SetActive(true);

        var pf = PlayfabManager.Instance;
        if (newBest)
        {
            PlayerPrefs.SetFloat("highscore", playerhighscore);
            PlayerPrefs.Save();
            bestAtStart = playerhighscore;
            if (pf) pf.PostHighScore((int)playerhighscore);
        }
        else if (pf)
        {
            pf.GetHighScores(100); // still show the leaderboard
        }
    }

    // Called by the ball when it lands on the finish platform.
    public void OnLevelComplete()
    {
        int finished = GameSession.Level;
        GameSession.Level = finished + 1;
        AddRunCoins(levelCompleteCoins);
        Skins.Save();
        SetProgress(1f);
        if (GameFeel.Instance) GameFeel.Instance.OnLevelComplete();
        if (levelCompleteText) levelCompleteText.text = "Level " + finished + "\nComplete!\n<size=55%><color=#FFFFFF>Score: " + score.ToString("0") + "</color>" + CoinsLine + "</size>";
        Invoke(nameof(ShowLevelComplete), 0.5f);
    }

    void ShowLevelComplete()
    {
        if (!levelCompletePanel) return;
        scoretext.gameObject.SetActive(false);
        if (levelBar) levelBar.SetActive(false);
        levelCompletePanel.SetActive(true);
        if (GameFeel.Instance) GameFeel.Instance.PopIn(levelCompletePanel.transform.GetChild(0));
    }

    public void NextLevel()
    {
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    public void GoToMenu()
    {
        SceneManager.LoadScene(menuSceneName);
    }

    public void restartgame()
    {
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    public void managedifficulty()
    {
        if (player.speed < 4)
        {
            player.speed += 0.15f;
        }
    }

    // 🔊 MUTE BUTTON FUNCTION
    public void ToggleMute()
    {
        isMuted = !isMuted;

        AudioListener.volume = isMuted ? 0 : 1;

        // Save mute state
        PlayerPrefs.SetInt("Muted", isMuted ? 1 : 0);
        PlayerPrefs.Save();
        UpdateToggleIcons();
    }

    public void ToggleVibration()
    {
        Haptics.Enabled = !Haptics.Enabled;
        if (Haptics.Enabled) Haptics.Pulse(40); // let the player feel it is on
        UpdateToggleIcons();
    }

    // A faded icon means that option is off.
    void UpdateToggleIcons()
    {
        if (muteIcon) muteIcon.color = isMuted ? iconOffColor : Color.white;
        if (vibrationIcon) vibrationIcon.color = Haptics.Enabled ? Color.white : iconOffColor;
    }
}
