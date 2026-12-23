using UnityEngine;
using UnityEngine.SceneManagement;

public class MainMenu : MonoBehaviour
{
    [Header("Optional Panels")]
    public GameObject levelSelectPanel;

    void Start()
    {
        if (levelSelectPanel != null)
            levelSelectPanel.SetActive(false);
    }

    // Starts Level 1 directly (or opens Level Select Panel if you assigned one!)
    public void PlayGame()
    {
        if (levelSelectPanel != null)
        {
            levelSelectPanel.SetActive(true);
        }
        else
        {
            GameManager.currentLevel = 1;
            SceneManager.LoadScene("GameScene");
        }
    }

    // Call this from Level 1, Level 2, Level 3 buttons (pass 1, 2, or 3 in Inspector!)
    public void SelectLevel(int levelNumber)
    {
        GameManager.currentLevel = levelNumber;
        SceneManager.LoadScene("GameScene");
    }

    public void CloseLevelSelect()
    {
        if (levelSelectPanel != null)
            levelSelectPanel.SetActive(false);
    }

    public void QuitGame()
    {
        Application.Quit();
    }
}
