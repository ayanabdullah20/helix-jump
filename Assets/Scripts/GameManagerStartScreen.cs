using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class GameManagerStartScreen : MonoBehaviour
{
    public GameObject StartScene;

    [Tooltip("Seconds of intro before the play buttons appear.")]
    public float buttonDelay = 1.5f;
    public Button levelButton;
    public TMP_Text levelButtonText;
    public Button endlessButton;

    void Start()
    {
        if (levelButtonText) levelButtonText.text = "LEVEL " + GameSession.Level;
        if (levelButton) levelButton.onClick.AddListener(startgame);
        if (endlessButton) endlessButton.onClick.AddListener(startEndless);
        Invoke(nameof(showstartgamebutton), buttonDelay);
    }
    void showstartgamebutton()
    {
        StartScene.SetActive(true);
    }

    // Plays the current level.
    public void startgame()
    {
        GameSession.Mode = GameMode.Levels;
        SceneManager.LoadScene("MainScene");
    }

    // Endless free play: no finish, chase the high score.
    public void startEndless()
    {
        GameSession.Mode = GameMode.Endless;
        SceneManager.LoadScene("MainScene");
    }
}
