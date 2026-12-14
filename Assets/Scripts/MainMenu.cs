using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

// Ocean Saver main menu: Start / How to Play / Pause (Esc) overlay.
public class MainMenu : MonoBehaviour
{
    GameObject menuPanel, howPanel, pausePanel;

    void Start()
    {
        // Ensure UI button clicks can reach buttons
        if (FindAnyObjectByType<EventSystem>() == null)
        {
            var es = new GameObject("EventSystem");
            es.AddComponent<EventSystem>();
            es.AddComponent<StandaloneInputModule>();
        }

        Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        var canvasGO = new GameObject("MenuCanvas");
        var canvas = canvasGO.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 20;
        canvasGO.AddComponent<GraphicRaycaster>();

        menuPanel = MakePanel(canvasGO.transform, new Color(0.02f, 0.08f, 0.18f, 0.82f));
        AddLabel(menuPanel.transform, "OCEAN SAVER", Color.yellow, new Vector2(0, 190), 72);
        AddLabel(menuPanel.transform, "Save the Ocean · Reduce Waste · Reuse · Recycle", Color.white,
            new Vector2(0, 115), 26);
        MakeButton(menuPanel.transform, "START GAME", new Vector2(0, 10), font, StartGame);
        MakeButton(menuPanel.transform, "HOW TO PLAY", new Vector2(0, -75), font, () => ShowHow(true));
        MakeButton(menuPanel.transform, "EXIT", new Vector2(0, -160), font, QuitGame);

        howPanel = MakePanel(canvasGO.transform, new Color(0.02f, 0.08f, 0.18f, 0.92f));
        AddLabel(howPanel.transform,
            "HOW TO PLAY\n\n" +
            "W A S D — Move\n" +
            "Walk into trash to pick it up with your hand.\n\n" +
            "MISSIONS\n" +
            "Task 1: collect 10 trash within 3:00.\n" +
            "Each next task adds +5 trash and the clock runs faster!\n" +
            "Fail a task = lose 1 heart, the task restarts from the beginning.\n" +
            "Lose all 3 hearts and it's game over.\n\n" +
            "Sort it in the right bin:\n" +
            "Blue = Plastic    Green = Paper    Yellow = Metal\n\n" +
            "Or bring trash to the Crafting Station to REUSE it:\n" +
            "Plastic → Plant Pot    Paper → Recycled Paper\n" +
            "Metal → Metal Container\n\n" +
            "Avoid rocks and coral — hitting them costs a heart too!\n\n" +
            "Esc — Pause", Color.white, new Vector2(0, 40), 28);
        MakeButton(howPanel.transform, "BACK", new Vector2(0, -300), font, () => ShowHow(false));
        howPanel.SetActive(false);

        pausePanel = MakePanel(canvasGO.transform, new Color(0, 0, 0, 0.65f));
        AddLabel(pausePanel.transform, "PAUSED", Color.yellow, new Vector2(0, 120), 56);
        MakeButton(pausePanel.transform, "RESUME", new Vector2(0, 10), font, () => TogglePause(false));
        MakeButton(pausePanel.transform, "RESTART", new Vector2(0, -75), font, RestartGame);
        MakeButton(pausePanel.transform, "MAIN MENU", new Vector2(0, -160), font, RestartGame);
        pausePanel.SetActive(false);

        Time.timeScale = 0f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        // HUD.Start may run after this; re-notify so timer/progress show the right values.
        if (GameManager.instance != null)
            GameManager.instance.onProgressChanged?.Invoke(
                GameManager.instance.taskCollected, GameManager.instance.taskTarget);
    }

    void Update()
    {
        var gm = GameManager.instance;
        if (gm == null) return;

        // If the game hasn't started yet, any movement key / Space / Enter starts it.
        // This guarantees the robot can never be "stuck" on the menu without moving.
        if (!gm.gameStarted && !gm.gameOver && !howPanel.activeSelf)
        {
            bool moving = Mathf.Abs(Input.GetAxis("Horizontal")) > 0.1f ||
                          Mathf.Abs(Input.GetAxis("Vertical")) > 0.1f;
            if (moving || Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return))
            {
                StartGame();
                return;
            }
        }

        if (Input.GetKeyDown(KeyCode.Escape) && gm.gameStarted && !gm.gameOver)
        {
            TogglePause(!pausePanel.activeSelf);
        }
    }

    GameObject MakePanel(Transform parent, Color color)
    {
        var go = new GameObject("Panel");
        go.transform.SetParent(parent, false);
        go.AddComponent<Image>().color = color;
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        return go;
    }

    void AddLabel(Transform parent, string text, Color color, Vector2 pos, int size)
    {
        var go = new GameObject("Label");
        go.transform.SetParent(parent, false);
        var t = go.AddComponent<Text>();
        t.text = text;
        t.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        t.fontSize = size;
        t.color = color;
        t.alignment = TextAnchor.MiddleCenter;
        var rt = t.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = new Vector2(1200, 400);
    }

    void MakeButton(Transform parent, string text, Vector2 pos, Font font, UnityEngine.Events.UnityAction onClick)
    {
        var go = new GameObject(text + "Button");
        go.transform.SetParent(parent, false);
        go.AddComponent<Image>().color = new Color(0.12f, 0.55f, 0.8f, 0.95f);
        var btn = go.AddComponent<Button>();
        btn.onClick.AddListener(onClick);
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = new Vector2(380, 70);
        var labelGO = new GameObject("Label");
        labelGO.transform.SetParent(go.transform, false);
        var t = labelGO.AddComponent<Text>();
        t.text = text;
        t.font = font;
        t.fontSize = 30;
        t.color = Color.white;
        t.alignment = TextAnchor.MiddleCenter;
        var lrt = t.GetComponent<RectTransform>();
        lrt.anchorMin = Vector2.zero;
        lrt.anchorMax = Vector2.one;
        lrt.offsetMin = Vector2.zero;
        lrt.offsetMax = Vector2.zero;
    }

    void ShowHow(bool show)
    {
        howPanel.SetActive(show);
        menuPanel.SetActive(!show);
    }

    void StartGame()
    {
        menuPanel.SetActive(false);
        howPanel.SetActive(false);
        pausePanel.SetActive(false);
        Time.timeScale = 1f;
        if (GameManager.instance != null) GameManager.instance.StartGame();
    }

    void TogglePause(bool pause)
    {
        pausePanel.SetActive(pause);
        Time.timeScale = pause ? 0f : 1f;
        Cursor.lockState = pause ? CursorLockMode.None : CursorLockMode.Locked;
        Cursor.visible = pause;
    }

    void RestartGame()
    {
        Time.timeScale = 1f;
        UnityEngine.SceneManagement.SceneManager.LoadScene(
            UnityEngine.SceneManagement.SceneManager.GetActiveScene().buildIndex);
    }

    void QuitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
