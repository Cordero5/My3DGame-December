using UnityEngine;
using UnityEngine.UI;

public class HUD : MonoBehaviour
{
    Text plasticScoreText, paperScoreText, metalScoreText;
    Text progressText, timerText, livesText, tipText, messageText, craftedText;
    GameObject resultsPanel;
    Text resultTitle, resultBody;

    Font font;
    float tipTimer = 0f;
    int tipIndex = 0;
    float messageTimer = 0f;

    void Start()
    {
        font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        var canvasGO = new GameObject("HUDCanvas");
        var canvas = canvasGO.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 10;
        canvasGO.AddComponent<GraphicRaycaster>();

        // Score texts, colored like their bins
        plasticScoreText = MakeText(canvasGO.transform, "Plastic Collected: 0", Color.cyan,
            TextAnchor.UpperLeft, new Vector2(20, -20), new Vector2(420, 40), 30);
        paperScoreText = MakeText(canvasGO.transform, "Paper Collected: 0", new Color(0.3f, 1f, 0.3f),
            TextAnchor.UpperLeft, new Vector2(20, -60), new Vector2(420, 40), 30);
        metalScoreText = MakeText(canvasGO.transform, "Metal Collected: 0", new Color(1f, 0.85f, 0.2f),
            TextAnchor.UpperLeft, new Vector2(20, -100), new Vector2(420, 40), 30);

        progressText = MakeText(canvasGO.transform, "Cleaned: 0", Color.white,
            TextAnchor.UpperLeft, new Vector2(20, -140), new Vector2(420, 36), 26);
        progressText.alignment = TextAnchor.MiddleCenter;

        // Top-right: timer + lives
        timerText = MakeText(canvasGO.transform, "Time: 3:00", Color.white,
            TextAnchor.UpperRight, new Vector2(-20, -20), new Vector2(300, 40), 32);
        timerText.alignment = TextAnchor.MiddleCenter;
        livesText = MakeText(canvasGO.transform, "Lives: 3", new Color(1f, 0.4f, 0.4f),
            TextAnchor.UpperRight, new Vector2(-20, -60), new Vector2(300, 36), 28);
        livesText.alignment = TextAnchor.MiddleCenter;

        // Bottom-center: educational tip
        tipText = MakeText(canvasGO.transform, "", new Color(0.8f, 1f, 1f),
            TextAnchor.LowerCenter, new Vector2(0, 30), new Vector2(1200, 40), 24);

        // Center: transient message (wrong bin / life lost / crafted)
        messageText = MakeText(canvasGO.transform, "", Color.white,
            TextAnchor.MiddleCenter, new Vector2(0, 140), new Vector2(1200, 44), 28);

        // Crafted summary (bottom-right)
        craftedText = MakeText(canvasGO.transform, "", new Color(1f, 0.7f, 0.4f),
            TextAnchor.LowerRight, new Vector2(-20, 30), new Vector2(400, 90), 22);

        BuildResultsPanel(canvasGO.transform);

        var gm = GameManager.instance;
        gm.onScoreChanged.AddListener(UpdateScore);
        gm.onProgressChanged.AddListener(UpdateProgress);
        gm.onTimerChanged.AddListener(UpdateTimer);
        gm.onLivesChanged.AddListener(UpdateLives);
        gm.onMessage.AddListener(ShowMessage);
        gm.onCraftedChanged.AddListener(OnCrafted);
        gm.onGameOver.AddListener(ShowResults);

        UpdateScore(gm.plasticScore, gm.paperScore, gm.metalScore);
        UpdateProgress(gm.taskCollected, gm.taskTarget);
        UpdateTimer(gm.timeRemaining);
        UpdateLives(gm.lives);
        OnCrafted("");
    }

    void Update()
    {
        var gm = GameManager.instance;

        // Rotate educational tips every 6 seconds
        tipTimer += Time.deltaTime;
        if (tipTimer >= 6f)
        {
            tipTimer = 0f;
            tipIndex++;
            tipText.text = gm.GetTip(tipIndex);
        }

        // Fade out transient messages
        if (messageTimer > 0f)
        {
            messageTimer -= Time.deltaTime;
            if (messageTimer <= 0f) messageText.text = "";
        }
    }

    Text MakeText(Transform parent, string text, Color color, TextAnchor anchor,
        Vector2 pos, Vector2 size, int fontSize)
    {
        var go = new GameObject("Text");
        go.transform.SetParent(parent, false);
        var t = go.AddComponent<Text>();
        t.text = text;
        t.font = font;
        t.fontSize = fontSize;
        t.color = color;
        t.alignment = anchor;
        t.horizontalOverflow = HorizontalWrapMode.Overflow;

        var rt = t.GetComponent<RectTransform>();
        bool right = (anchor == TextAnchor.UpperRight || anchor == TextAnchor.LowerRight);
        bool top = (anchor == TextAnchor.UpperLeft || anchor == TextAnchor.UpperRight);
        bool isLowerCenter = anchor == TextAnchor.LowerCenter;
        bool isMiddleCenter = anchor == TextAnchor.MiddleCenter;
        float ax = right ? 1f : (isLowerCenter || isMiddleCenter ? 0.5f : 0f);
        float ay = top ? 1f : (isMiddleCenter ? 0.5f : 0f);
        Vector2 a = new Vector2(ax, ay);
        rt.anchorMin = a;
        rt.anchorMax = a;
        rt.pivot = a;
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        return t;
    }

    void BuildResultsPanel(Transform parent)
    {
        resultsPanel = new GameObject("ResultsPanel");
        resultsPanel.transform.SetParent(parent, false);
        var img = resultsPanel.AddComponent<Image>();
        img.color = new Color(0.02f, 0.05f, 0.12f, 0.88f);
        var rt = resultsPanel.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;

        resultTitle = MakeText(resultsPanel.transform, "", Color.yellow,
            TextAnchor.MiddleCenter, new Vector2(0, 360), new Vector2(1400, 90), 64);

        resultBody = MakeText(resultsPanel.transform, "", Color.white,
            TextAnchor.MiddleCenter, new Vector2(0, 0), new Vector2(1200, 520), 30);

        var btnGO = new GameObject("RestartButton");
        btnGO.transform.SetParent(resultsPanel.transform, false);
        btnGO.AddComponent<Image>().color = new Color(0.15f, 0.6f, 0.85f, 0.95f);
        var btn = btnGO.AddComponent<Button>();
        btn.onClick.AddListener(RestartGame);
        var brt = btnGO.GetComponent<RectTransform>();
        brt.anchorMin = brt.anchorMax = new Vector2(0.5f, 0.5f);
        brt.pivot = new Vector2(0.5f, 0.5f);
        brt.anchoredPosition = new Vector2(0, -380);
        brt.sizeDelta = new Vector2(300, 70);

        var btnLabel = MakeText(btnGO.transform, "RESTART", Color.white,
            TextAnchor.MiddleCenter, Vector2.zero, new Vector2(300, 70), 34);
        var blrt = btnLabel.GetComponent<RectTransform>();
        blrt.anchorMin = blrt.anchorMax = new Vector2(0.5f, 0.5f);
        blrt.pivot = new Vector2(0.5f, 0.5f);
        blrt.anchoredPosition = Vector2.zero;

        resultsPanel.SetActive(false);
    }

    void UpdateScore(int plastic, int paper, int metal)
    {
        plasticScoreText.text = "Plastic Collected: " + plastic;
        paperScoreText.text = "Paper Collected: " + paper;
        metalScoreText.text = "Metal Collected: " + metal;
    }

    void UpdateProgress(int cleaned, int total)
    {
        progressText.text = $"Task {GameManager.instance.currentTask} · Cleaned: {cleaned} / {total}";
    }

    void UpdateTimer(float t)
    {
        int m = Mathf.FloorToInt(t / 60f);
        int s = Mathf.FloorToInt(t % 60f);
        timerText.text = $"Time: {m}:{s:00}";
        timerText.color = t <= 30f ? new Color(1f, 0.35f, 0.35f) : Color.white;
    }

    void UpdateLives(int lives)
    {
        livesText.text = "Lives: " + new string('♥', lives) + new string('♡', Mathf.Max(0, 3 - lives));
    }

    void OnCrafted(string line)
    {
        var gm = GameManager.instance;
        craftedText.text = $"Reused Products:\nPots: {gm.plantPots}  ·  Paper: {gm.recycledPapers}  ·  Cans: {gm.metalContainers}";
    }

    void ShowMessage(string msg)
    {
        messageText.text = msg;
        messageTimer = 3f;
    }

    void ShowResults(bool won)
    {
        var gm = GameManager.instance;
        resultTitle.text = won ? "OCEAN SAVED!" : "OUT OF HEARTS";
        resultTitle.color = won ? Color.yellow : new Color(1f, 0.4f, 0.4f);
        resultBody.text =
            $"Tasks Completed: {gm.currentTask - 1}\n" +
            $"Final Score: {gm.TotalScore}\n" +
            $"Plastic: {gm.plasticScore}   Paper: {gm.paperScore}   Metal: {gm.metalScore}\n\n" +
            $"Waste Cleaned (total): {gm.collectedCount}\n" +
            $"Materials Reused:\n{gm.CraftedSummary()}\n\n" +
            (won ? "Great job protecting the ocean!" : "Out of hearts - try again to reach more tasks!");
        resultsPanel.SetActive(true);

        var cc = Camera.main;
        if (cc != null)
        {
            var ctl = cc.GetComponent<ThirdPersonCamera>();
            if (ctl != null) ctl.enabled = false;
        }
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        Time.timeScale = 0f;
    }

    void RestartGame()
    {
        Time.timeScale = 1f;
        UnityEngine.SceneManagement.SceneManager.LoadScene(
            UnityEngine.SceneManagement.SceneManager.GetActiveScene().buildIndex);
    }
}
