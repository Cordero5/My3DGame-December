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

    [Header("Tasks")]
    // Task 1: collect 10 within 3:00. Each later task adds 5 more trash and
    // the clock runs faster. Failing a task costs one heart and restarts it.
    public int currentTask = 1;
    public int taskTarget = 10;
    public int taskCollected = 0;
    public int baseTrash = 10;
    public int trashPerTask = 5;
    public float baseTimeLimit = 180f;
    public float timePerTaskReduction = 45f;  // each task's clock runs faster
    public float minTimeLimit = 60f;

    public int TargetForTask(int task) => baseTrash + trashPerTask * (task - 1);
    public float TaskTimeLimit(int task) =>
        Mathf.Max(minTimeLimit, baseTimeLimit - timePerTaskReduction * (task - 1));

    public UnityEvent<int, int, int> onScoreChanged;
    public UnityEvent<int, int> onProgressChanged;   // collected, total
    public UnityEvent<float> onTimerChanged;
    public UnityEvent<int> onLivesChanged;
    public UnityEvent<string> onMessage;
    public UnityEvent<string> onCraftedChanged;      // status line for HUD/results
    public UnityEvent<bool> onGameOver;              // true = win
    public UnityEvent onAllRecycled;
    public UnityEvent onTaskAdvanced;                // fired when a task is completed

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
        if (onTaskAdvanced == null) onTaskAdvanced = new UnityEvent();
        timeRemaining = timeLimit;
    }

    void Update()
    {
        if (!gameStarted || gameOver) return;
        timeRemaining -= Time.deltaTime;
        if (timeRemaining <= 0f)
        {
            // The clock beat the task: lose a heart and restart the task's timer.
            FailTask();
            return;
        }
        onTimerChanged?.Invoke(timeRemaining);
    }

    public void StartGame()
    {
        // Task 1: collect the base trash (10) within the base time limit (3:00).
        // Start from a clean beach and spawn exactly the task's amount of trash.
        ClearAllTrash();
        currentTask = 1;
        taskTarget = TargetForTask(currentTask);
        taskCollected = 0;
        SpawnTaskTrash(currentTask, taskTarget);
        timeLimit = TaskTimeLimit(currentTask);
        timeRemaining = timeLimit;
        gameStarted = true;
        gameOver = false;
        int m = Mathf.FloorToInt(timeLimit / 60f);
        int s = Mathf.FloorToInt(timeLimit % 60f);
        ShowMessage($"Task {currentTask}: collect {taskTarget} trash in {m}:{s:00}!");
        onTimerChanged?.Invoke(timeRemaining);
        onLivesChanged?.Invoke(lives);
        onProgressChanged?.Invoke(taskCollected, taskTarget);
    }

    // A task's clock ran out: lose a heart and restart the SAME task from the
    // beginning - same goal, same number of items, full timer.
    void FailTask()
    {
        if (gameOver) return;
        lives = Mathf.Max(0, lives - 1);
        onLivesChanged?.Invoke(lives);
        if (lives <= 0)
        {
            EndGame(false, $"Out of hearts on Task {currentTask}!");
            return;
        }
        RestartTask();
        ShowMessage($"Task {currentTask} failed - out of time! Heart lost ({lives} left), task restarted.");
    }

    // Task goal reached: move to the next task - the trash to collect grows by
    // +5 and the clock runs faster.
    void AdvanceTask()
    {
        if (gameOver) return;
        currentTask++;
        taskTarget = TargetForTask(currentTask);
        RestartTask();
        int m = Mathf.FloorToInt(timeRemaining / 60f);
        int s = Mathf.FloorToInt(timeRemaining % 60f);
        ShowMessage($"Task {currentTask}! Collect {taskTarget} in {m}:{s:00} - +{trashPerTask} trash, faster clock.");
        onTaskAdvanced?.Invoke();
    }

    // Reset the beach to this task's goal: clear the old trash, spawn a fresh
    // set of the task's target, and refill the timer.
    void RestartTask()
    {
        ClearAllTrash();
        taskCollected = 0;
        SpawnTaskTrash(currentTask, taskTarget);
        timeRemaining = TaskTimeLimit(currentTask);
        onTimerChanged?.Invoke(timeRemaining);
        onProgressChanged?.Invoke(taskCollected, taskTarget);
    }

    void ClearAllTrash()
    {
        var found = FindObjectsByType<Bottle>(FindObjectsSortMode.None);
        foreach (var b in found)
            Destroy(b.gameObject);
        totalTrash = 0;
        bottlesRemaining = 0;

        // Release any trash the robot is holding so the next task starts clean.
        var player = FindFirstObjectByType<PlayerController>();
        if (player != null) player.ClearCarried();
    }

    // Spawn `count` trash items at random beach spots, avoiding the player start
    // and other trash. Deterministic per task so retries give the same layout.
    void SpawnTaskTrash(int task, int count)
    {
        var root = transform.parent != null ? transform.parent : transform;
        var rng = new System.Random(7919 * task);
        int spawned = 0, guard = 0;
        while (spawned < count && guard++ < 400)
        {
            float x = (float)(rng.NextDouble() * 52f - 26f);
            float z = (float)(rng.NextDouble() * 52f - 26f);
            if (Mathf.Abs(x) < 3f && Mathf.Abs(z) < 3f) continue;   // keep player start clear
            bool tooClose = false;
            foreach (var b in root.GetComponentsInChildren<Bottle>())
                if (Vector3.Distance(new Vector3(x, 0f, z), b.transform.position) < 2.5f) { tooClose = true; break; }
            if (tooClose) continue;
            var t = OceanBuilder.BuildTrash(root, rng.Next(3));
            t.transform.position = new Vector3(x, 0f, z);
            spawned++;
        }
        totalTrash += spawned;
        bottlesRemaining += spawned;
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
        taskCollected++;
        Debug.Log($"Cleaned: {collectedCount}");
        onProgressChanged?.Invoke(taskCollected, taskTarget);
        // Reaching this task's goal moves on to the next (harder) task.
        if (taskCollected >= taskTarget)
            AdvanceTask();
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
