using UnityEngine;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance;

    // Static so it survives when loading between Menu and Game scenes!
    public static int currentLevel = 1;

    [Header("Level Parameters (Auto-set by Level)")]
    public int score = 0;
    public int moves = 15;
    public int targetScore = 500;
    public bool isGameOver = false;

    [Header("Board Level Settings")]
    public int levelWidth = 8;
    public int levelHeight = 8;
    public int activeCandyColors = 6;

    void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);

        // Lock mobile performance to smooth 60 FPS
        Application.targetFrameRate = 60;

        ConfigureLevel(currentLevel);
    }

    void Start()
    {
        if (UIManager.Instance != null)
        {
            UIManager.Instance.UpdateScore(score);
            UIManager.Instance.UpdateMoves(moves);
        }
    }

    void ConfigureLevel(int level)
    {
        switch (level)
        {
            case 1: // LEVEL 1: Cozy 6x6 board, only 4 candy colors (huge cascades!)
                levelWidth = 6;
                levelHeight = 6;
                activeCandyColors = 4;
                moves = 18;
                targetScore = 400;
                break;

            case 2: // LEVEL 2: Medium 7x7 board, 5 candy colors
                levelWidth = 7;
                levelHeight = 7;
                activeCandyColors = 5;
                moves = 15;
                targetScore = 700;
                break;

            case 3: // LEVEL 3: Full 8x8 board, all 6 candy colors, tight moves!
                levelWidth = 8;
                levelHeight = 8;
                activeCandyColors = 6;
                moves = 14;
                targetScore = 1000;
                break;

            default: // LEVEL 4+: Endless scaling challenge!
                levelWidth = 8;
                levelHeight = 8;
                activeCandyColors = 6;
                moves = Mathf.Max(10, 16 - level);
                targetScore = 400 + (level * 300);
                break;
        }
    }

    public void AddScore(int amount)
    {
        if (isGameOver) return;

        score += amount;
        if (UIManager.Instance != null)
            UIManager.Instance.UpdateScore(score);

        if (score >= targetScore)
        {
            isGameOver = true;
            if (UIManager.Instance != null)
                UIManager.Instance.ShowEndPanel(true);
        }
    }

    public void UseMove()
    {
        if (isGameOver) return;

        moves--;
        if (UIManager.Instance != null)
            UIManager.Instance.UpdateMoves(moves);

        if (moves <= 0 && score < targetScore)
        {
            isGameOver = true;
            if (UIManager.Instance != null)
                UIManager.Instance.ShowEndPanel(false);
        }
    }
}
