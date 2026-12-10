using UnityEngine;
using UnityEngine.Events;

public class GameManager : MonoBehaviour
{
    public static GameManager instance;

    [Header("Score (points per type)")]
    public int plasticScore = 0;
    public int paperScore = 0;
    public int metalScore = 0;
    public int TotalScore => plasticScore + paperScore + metalScore;

    [Header("Cleanup progress")]
    public int bottlesRemaining = 0;
    public int totalTrash = 0;
    public int collectedCount = 0;

    [Header("Crafted / reused products")]
    public int plantPots = 0;
    public int recycledPapers = 0;
    public int metalContainers = 0;

    [Header("Timer & lives")]
    public float timeLimit = 180f;      // 3 minutes
    public float timeRemaining = 180f;
    public int lives = 3;
    public bool gameStarted = false;
    public bool gameOver = false;

    public UnityEvent<int, int, int> onScoreChanged;
    public UnityEvent<int, int> onProgressChanged;   // collected, total
    public UnityEvent<float> onTimerChanged;
    public UnityEvent<int> onLivesChanged;
    public UnityEvent<string> onMessage;
    public UnityEvent<string> onCraftedChanged;      // status line for HUD/results
    public UnityEvent<bool> onGameOver;              // true = win
    public UnityEvent onAllRecycled;

    string[] tips =
    {
        "Plastic waste can harm marine animals.",
        "Reuse materials instead of throwing them away.",
        "Recycle plastic to reduce environmental pollution.",
        "Keep our oceans clean and protect marine life.",
        "Paper comes from trees - recycling paper saves forests!",
        "Metal cans can be recycled again and again forever.",
        "Blue Bin = Plastic   Green Bin = Paper   Yellow Bin = Metal"
    };
    public int TipCount => tips.Length;
    public string GetTip(int i) => tips[Mathf.Abs(i) % tips.Length];

    void Awake()
    {
        if (instance == null) instance = this;
        else Destroy(gameObject);
        if (onScoreChanged == null) onScoreChanged = new UnityEvent<int, int, int>();
        if (onProgressChanged == null) onProgressChanged = new UnityEvent<int, int>();
        if (onTimerChanged == null) onTimerChanged = new UnityEvent<float>();
        if (onLivesChanged == null) onLivesChanged = new UnityEvent<int>();
        if (onMessage == null) onMessage = new UnityEvent<string>();
        if (onCraftedChanged == null) onCraftedChanged = new UnityEvent<string>();
        if (onAllRecycled == null) onAllRecycled = new UnityEvent();
        if (onGameOver == null) onGameOver = new UnityEvent<bool>();
        timeRemaining = timeLimit;
    }

    void Update()
    {
        if (!gameStarted || gameOver) return;
        timeRemaining -= Time.deltaTime;
        if (timeRemaining <= 0f)
        {
            timeRemaining = 0f;
            onTimerChanged?.Invoke(timeRemaining);
            // The round only ends when the clock runs out. Win = cleaned all the trash that exists.
            bool won = totalTrash > 0 && collectedCount >= totalTrash;
            EndGame(won, won ? "All trash cleaned - Ocean saved!" : "Time's up!");
            return;
        }
        onTimerChanged?.Invoke(timeRemaining);
    }

    public void StartGame()
    {
        // Fall back to the real number of bottles in the scene if the total wasn't set at build time.
        if (totalTrash <= 0)
            totalTrash = GameObject.FindGameObjectsWithTag("Bottle").Length;
        if (bottlesRemaining <= 0)
            bottlesRemaining = totalTrash;

        gameStarted = true;
        gameOver = false;
        ShowMessage("Clean the ocean! Collect trash and sort it!");
    }

    public void AddScore(WasteType type, int amount)
    {
        switch (type)
        {
            case WasteType.Plastic: plasticScore += amount; break;
            case WasteType.Paper: paperScore += amount; break;
            case WasteType.Metal: metalScore += amount; break;
        }
        Debug.Log($"Plastic: {plasticScore}, Paper: {paperScore}, Metal: {metalScore}");
        onScoreChanged?.Invoke(plasticScore, paperScore, metalScore);
    }

    // Called when trash is correctly binned OR crafted (removed from ocean).
    public void BottleRemoved()
    {
        bottlesRemaining = Mathf.Max(0, bottlesRemaining - 1);
        collectedCount++;
        Debug.Log($"Cleaned: {collectedCount}");
        onProgressChanged?.Invoke(collectedCount, totalTrash);
        // No limit: cleaning keeps counting; the round ends only when the timer or lives run out.
    }

    public void RegisterCrafted(WasteType type)
    {
        string product = type switch
        {
            WasteType.Plastic => "Plant Pot",
            WasteType.Paper => "Recycled Paper",
            _ => "Metal Container"
        };
        switch (type)
        {
            case WasteType.Plastic: plantPots++; break;
            case WasteType.Paper: recycledPapers++; break;
            case WasteType.Metal: metalContainers++; break;
        }
        AddScore(type, 20); // reuse bonus
        string line = $"Reused! {product} made ({plantPots} pots, {recycledPapers} paper, {metalContainers} containers)";
        onCraftedChanged?.Invoke(line);
        ShowMessage(line);
        Debug.Log(line);
    }

    public void LoseLife(string reason)
    {
        if (!gameStarted || gameOver) return;
        lives = Mathf.Max(0, lives - 1);
        onLivesChanged?.Invoke(lives);
        ShowMessage(reason + $" Lives left: {lives}");
        if (lives <= 0) EndGame(false, "Out of lives!");
    }

    public void EndGame(bool won, string reason)
    {
        if (gameOver) return;
        gameOver = true;
        onGameOver?.Invoke(won);
        Debug.Log(won ? "All recycled! Ocean saved!" : $"Game over: {reason}");
    }

    public void ShowMessage(string msg) => onMessage?.Invoke(msg);

    public string CraftedSummary() =>
        $"Plant Pots: {plantPots}\nRecycled Paper: {recycledPapers}\nMetal Containers: {metalContainers}";
}
