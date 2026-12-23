using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Board : MonoBehaviour
{
    public static Board Instance;

    [Header("Board Dimensions")]
    public int width = 8;
    public int height = 8;
    public float spacing = 1.1f;
    public Vector2 boardOffset = new Vector2(0f, -2f);

    [Header("Prefabs & Audio")]
    public Candy[] candyPrefabs;
    public AudioSource audioSource;
    public AudioClip swapClip;
    public AudioClip matchClip;

    [Header("Optional: Background Sprite to Auto-Fit")]
    public SpriteRenderer backgroundSprite;

    public Candy[,] grid;
    public bool isProcessing = false;

    private List<Candy> validPrefabs = new List<Candy>();
    private int maxCandyTypes;

    // Direct touch/mouse swipe tracking
    private Candy selectedCandy;
    private Vector2 startTouchWorldPos;
    private bool isSwiping = false;
    private const float swipeThreshold = 0.25f;

    // Cached timers for smooth 60 FPS mobile performance
    private readonly WaitForSeconds swapWait = new WaitForSeconds(0.25f);
    private readonly WaitForSeconds popWait = new WaitForSeconds(0.46f);
    private readonly WaitForSeconds fallWait = new WaitForSeconds(0.3f);

    void Awake()
    {
        Instance = this;
    }

    void Start()
    {
        // Filter out any null/empty slots in candyPrefabs so it NEVER crashes
        validPrefabs.Clear();
        if (candyPrefabs != null)
        {
            foreach (Candy c in candyPrefabs)
            {
                if (c != null) validPrefabs.Add(c);
            }
        }

#if UNITY_EDITOR
        // If the Inspector array got wiped in Unity Editor, auto-load Candy_0..Candy_5 from Assets/Prefabs!
        if (validPrefabs.Count == 0)
        {
            string[] guids = UnityEditor.AssetDatabase.FindAssets("Candy_ t:Prefab", new[] { "Assets/Prefabs" });
            foreach (string guid in guids)
            {
                string path = UnityEditor.AssetDatabase.GUIDToAssetPath(guid);
                Candy prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<Candy>(path);
                if (prefab != null) validPrefabs.Add(prefab);
            }
            candyPrefabs = validPrefabs.ToArray();
        }
#endif

        if (validPrefabs.Count == 0)
        {
            Debug.LogError("Candy Prefabs list is empty! Select 'Board' in Hierarchy and drag Candy_0 to Candy_5 from Assets/Prefabs into Candy Prefabs.");
            return;
        }

        if (GameManager.Instance != null)
        {
            width = GameManager.Instance.levelWidth;
            height = GameManager.Instance.levelHeight;
            maxCandyTypes = Mathf.Clamp(GameManager.Instance.activeCandyColors, 1, validPrefabs.Count);
        }
        else
        {
            maxCandyTypes = validPrefabs.Count;
        }

        AdjustCameraAndBackground();
        grid = new Candy[width, height];
        SetupBoard();
    }

    void Update()
    {
        if (isProcessing || grid == null) return;
        if (GameManager.Instance != null && GameManager.Instance.isGameOver) return;

        // 1. Detect initial press / finger touch
        if (Input.GetMouseButtonDown(0))
        {
            Vector2 worldPos = Camera.main.ScreenToWorldPoint(Input.mousePosition);
            selectedCandy = GetCandyAtWorldPos(worldPos);
            if (selectedCandy != null)
            {
                startTouchWorldPos = worldPos;
                isSwiping = true;
            }
        }
        // 2. Trigger swap as soon as finger/mouse drags past swipeThreshold
        else if (Input.GetMouseButton(0) && isSwiping && selectedCandy != null)
        {
            Vector2 currentWorldPos = Camera.main.ScreenToWorldPoint(Input.mousePosition);
            Vector2 diff = currentWorldPos - startTouchWorldPos;

            if (diff.magnitude >= swipeThreshold)
            {
                isSwiping = false;
                Vector2Int dir;

                if (Mathf.Abs(diff.x) > Mathf.Abs(diff.y))
                    dir = diff.x > 0 ? Vector2Int.right : Vector2Int.left;
                else
                    dir = diff.y > 0 ? Vector2Int.up : Vector2Int.down;

                SwapCandies(selectedCandy, dir);
                selectedCandy = null;
            }
        }
        // 3. Reset on release
        else if (Input.GetMouseButtonUp(0))
        {
            isSwiping = false;
            selectedCandy = null;
        }
    }

    Candy GetCandyAtWorldPos(Vector2 worldPos)
    {
        float startX = -(width - 1) * spacing / 2f + boardOffset.x;
        float startY = -(height - 1) * spacing / 2f + boardOffset.y;

        int x = Mathf.RoundToInt((worldPos.x - startX) / spacing);
        int y = Mathf.RoundToInt((worldPos.y - startY) / spacing);

        if (x >= 0 && x < width && y >= 0 && y < height)
        {
            return grid[x, y];
        }
        return null;
    }

    void AdjustCameraAndBackground()
    {
        Camera cam = Camera.main;
        cam.transform.position = new Vector3(0, 0, -10f);

        float aspect = (float)Screen.width / Screen.height;
        float boardWidth = width * spacing;
        float requiredSize = (boardWidth / (2f * aspect)) + 0.8f;
        cam.orthographicSize = Mathf.Max(5f, requiredSize);

        // Automatically find the "Background" object if not assigned in Inspector
        if (backgroundSprite == null)
        {
            GameObject bgObj = GameObject.Find("Background");
            if (bgObj != null) backgroundSprite = bgObj.GetComponent<SpriteRenderer>();
        }

        // Perfectly stretch/fit the background sprite to the exact camera view!
        if (backgroundSprite != null && backgroundSprite.sprite != null)
        {
            backgroundSprite.transform.position = new Vector3(0f, 0f, 0f);

            float camHeight = cam.orthographicSize * 2f;
            float camWidth = camHeight * aspect;

            Vector2 spriteSize = backgroundSprite.sprite.bounds.size;
            float scaleX = camWidth / spriteSize.x;
            float scaleY = camHeight / spriteSize.y;

            backgroundSprite.transform.localScale = new Vector3(scaleX, scaleY, 1f);
        }
    }

    Vector2 GetWorldPos(int x, int y)
    {
        float startX = -(width - 1) * spacing / 2f + boardOffset.x;
        float startY = -(height - 1) * spacing / 2f + boardOffset.y;
        return new Vector2(startX + x * spacing, startY + y * spacing);
    }

    void SetupBoard()
    {
        for (int x = 0; x < width; x++)
        {
            for (int y = 0; y < height; y++)
            {
                int index = Random.Range(0, maxCandyTypes);
                int safety = 0;

                while (HasStartMatch(x, y, validPrefabs[index].name) && safety < 50)
                {
                    index = Random.Range(0, maxCandyTypes);
                    safety++;
                }

                SpawnCandy(x, y, index, GetWorldPos(x, y));
            }
        }
    }

    bool HasStartMatch(int x, int y, string typeName)
    {
        if (x > 1 && grid[x - 1, y] != null && grid[x - 2, y] != null)
        {
            if (grid[x - 1, y].candyType == typeName && grid[x - 2, y].candyType == typeName)
                return true;
        }
        if (y > 1 && grid[x, y - 1] != null && grid[x, y - 2] != null)
        {
            if (grid[x, y - 1].candyType == typeName && grid[x, y - 2].candyType == typeName)
                return true;
        }
        return false;
    }

    Candy SpawnCandy(int x, int y, int prefabIndex, Vector2 spawnPos)
    {
        Candy c = Instantiate(validPrefabs[prefabIndex], spawnPos, Quaternion.identity, transform);
        c.Init(x, y, validPrefabs[prefabIndex].name, GetWorldPos(x, y));
        grid[x, y] = c;
        return c;
    }

    public void SwapCandies(Candy c1, Vector2Int dir)
    {
        if (isProcessing || (GameManager.Instance != null && GameManager.Instance.isGameOver)) return;

        int targetX = c1.x + dir.x;
        int targetY = c1.y + dir.y;

        if (targetX >= 0 && targetX < width && targetY >= 0 && targetY < height)
        {
            Candy c2 = grid[targetX, targetY];
            if (c2 != null)
            {
                StartCoroutine(SwapRoutine(c1, c2));
            }
        }
    }

    IEnumerator SwapRoutine(Candy c1, Candy c2)
    {
        isProcessing = true;

        if (audioSource != null && swapClip != null)
            audioSource.PlayOneShot(swapClip);

        PerformSwap(c1, c2);
        yield return swapWait;

        List<Candy> matches = FindAllMatches();
        if (matches.Count > 0)
        {
            if (GameManager.Instance != null)
                GameManager.Instance.UseMove();

            yield return StartCoroutine(ProcessMatchesRoutine(matches));
        }
        else
        {
            if (audioSource != null && swapClip != null)
                audioSource.PlayOneShot(swapClip);

            PerformSwap(c1, c2);
            yield return swapWait;
            isProcessing = false;
        }
    }

    void PerformSwap(Candy c1, Candy c2)
    {
        int tempX = c1.x;
        int tempY = c1.y;

        grid[c1.x, c1.y] = c2;
        grid[c2.x, c2.y] = c1;

        c1.SetGridPos(c2.x, c2.y, GetWorldPos(c2.x, c2.y));
        c2.SetGridPos(tempX, tempY, GetWorldPos(tempX, tempY));
    }

    List<Candy> FindAllMatches()
    {
        HashSet<Candy> matched = new HashSet<Candy>();

        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width - 2; x++)
            {
                Candy c1 = grid[x, y], c2 = grid[x + 1, y], c3 = grid[x + 2, y];
                if (c1 != null && c2 != null && c3 != null &&
                    c1.candyType == c2.candyType && c1.candyType == c3.candyType)
                {
                    matched.Add(c1); matched.Add(c2); matched.Add(c3);
                }
            }
        }

        for (int x = 0; x < width; x++)
        {
            for (int y = 0; y < height - 2; y++)
            {
                Candy c1 = grid[x, y], c2 = grid[x, y + 1], c3 = grid[x, y + 2];
                if (c1 != null && c2 != null && c3 != null &&
                    c1.candyType == c2.candyType && c1.candyType == c3.candyType)
                {
                    matched.Add(c1); matched.Add(c2); matched.Add(c3);
                }
            }
        }

        return new List<Candy>(matched);
    }

    IEnumerator ProcessMatchesRoutine(List<Candy> matches)
    {
        while (matches.Count > 0)
        {
            if (audioSource != null && matchClip != null)
                audioSource.PlayOneShot(matchClip);

            if (GameManager.Instance != null)
                GameManager.Instance.AddScore(matches.Count * 20);

            foreach (Candy c in matches)
            {
                if (c != null)
                {
                    grid[c.x, c.y] = null;
                    c.PopAndDestroy();
                }
            }

            yield return popWait;

            CollapseColumns();
            yield return fallWait;

            RefillBoard();
            yield return fallWait;

            matches = FindAllMatches();
        }

        isProcessing = false;
    }

    void CollapseColumns()
    {
        for (int x = 0; x < width; x++)
        {
            int emptyY = -1;
            for (int y = 0; y < height; y++)
            {
                if (grid[x, y] == null && emptyY == -1)
                {
                    emptyY = y;
                }
                else if (grid[x, y] != null && emptyY != -1)
                {
                    Candy c = grid[x, y];
                    grid[x, emptyY] = c;
                    grid[x, y] = null;
                    c.SetGridPos(x, emptyY, GetWorldPos(x, emptyY));
                    emptyY++;
                }
            }
        }
    }

    void RefillBoard()
    {
        for (int x = 0; x < width; x++)
        {
            for (int y = 0; y < height; y++)
            {
                if (grid[x, y] == null)
                {
                    int index = Random.Range(0, maxCandyTypes);
                    Vector2 spawnPos = GetWorldPos(x, height + 1);
                    SpawnCandy(x, y, index, spawnPos);
                }
            }
        }
    }
}
