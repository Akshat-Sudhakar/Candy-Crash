using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

public class UIManager : MonoBehaviour
{
    public static UIManager Instance;

    [Header("Gameplay UI")]
    public TMP_Text scoreText;
    public TMP_Text movesText;
    public GameObject endPanel;
    public TMP_Text resultText;

    [Header("Optional: End Panel Action Button Text")]
    public TMP_Text actionButtonText;

    void Awake()
    {
        Instance = this;
        if (endPanel != null) endPanel.SetActive(false);
    }

    public void UpdateScore(int score)
    {
        if (scoreText != null)
            scoreText.text = "SCORE: " + score;
    }

    public void UpdateMoves(int moves)
    {
        if (movesText != null)
            movesText.text = "MOVES: " + moves;
    }

    public void ShowEndPanel(bool won)
    {
        if (endPanel != null) endPanel.SetActive(true);

        if (resultText != null)
        {
            resultText.text = won
                ? "LEVEL " + GameManager.currentLevel + " CLEARED!"
                : "LEVEL " + GameManager.currentLevel + " FAILED!";
        }

        // Automatically find the first button's text on endPanel if not manually assigned
        if (actionButtonText == null && endPanel != null)
        {
            Button btn = endPanel.GetComponentInChildren<Button>();
            if (btn != null)
                actionButtonText = btn.GetComponentInChildren<TMP_Text>();
        }

        // Dynamically change "RESTART" to "NEXT LEVEL" when won, or "RETRY" when lost!
        if (actionButtonText != null)
        {
            actionButtonText.text = won ? "NEXT LEVEL" : "RETRY";
        }
    }

    // Hooked to your existing Restart/Next Level button on EndPanel
    public void RestartGame()
    {
        if (GameManager.Instance != null && GameManager.Instance.score >= GameManager.Instance.targetScore)
        {
            GameManager.currentLevel++;
        }
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    // Dedicated Next Level method (in case you prefer selecting NextLevel() in OnClick)
    public void NextLevel()
    {
        GameManager.currentLevel++;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    // Hook this to your new "MAIN MENU" button on EndPanel!
    public void BackToMenu()
    {
        SceneManager.LoadScene("MainMenuScene");
    }

    public void PlayGame()
    {
        GameManager.currentLevel = 1;
        SceneManager.LoadScene("GameScene");
    }

    public void PlayLevel(int levelNumber)
    {
        GameManager.currentLevel = levelNumber;
        SceneManager.LoadScene("GameScene");
    }

    public void QuitGame()
    {
        Application.Quit();
    }
}
