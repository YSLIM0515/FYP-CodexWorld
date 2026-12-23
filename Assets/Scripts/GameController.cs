using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

public class GameController : MonoBehaviour
{
    [Header("Scene References")]
    [Tooltip("Level roots in play order (each has a LevelDefinition).")]
    public LevelDefinition[] levels;
    public PlayerAvatar avatar;
    public GodViewCamera cameraController;
    public GameUI ui;

    [Header("Level Settings")]
    [Tooltip("Level to load when entering Play mode (1-based). 0 = continue from saved progress.")]
    public int startAtLevel = 0;

    [Header("Rewards (XP)")]
    [Tooltip("XP awarded the first time a level is completed.")]
    public int baseXP = 100;
    [Tooltip("Extra XP for solving at or below the level's optimal command count.")]
    public int bonusXP = 50;

    [Header("Challenge Mode")]
    [Tooltip("HINT button (visible in challenge mode only).")]
    public UnityEngine.UI.Button hintButton;
    public UnityEngine.UI.Text hintLabel;

    [Header("Challenge Rewards (XP)")]
    [Tooltip("XP for clearing a challenge map, before the star bonus.")]
    public int challengeClearXP = 25;
    [Tooltip("Extra XP per star earned on a challenge map.")]
    public int challengeStarXP = 20;
    [Tooltip("Bonus XP for clearing all 5 maps in one run.")]
    public int challengeRunBonus = 100;

    [Header("Celebration")]
    [Tooltip("Particle prefab spawned on the goal tile when a level is solved.")]
    public GameObject winEffect;
    [Tooltip("Run summary shown after the last challenge map is cleared.")]
    public ChallengeSummary challengeSummary;

    int _levelIndex;
    LevelDefinition _level;
    readonly List<CommandToken> _queue = new List<CommandToken>();
    bool _isRunning;
    bool _failedThisLevel; 
    bool _clearedQueueThisLevel;
    float _levelStartTime;       
    TutorialGuide _tutorial;     

    // Challenge mode state
    bool _challenge;
    ChallengeMap[] _challengeMaps;
    int _challengeUnlocked;     
    int _hintTokens = 3;        
    int _hintTier;             
    bool _hintUsedThisMap;      
    bool _freeHint;             
    int _failsThisMap;

    int _runStars;
    int _runCleared;
    int _runHints;
    int _runXP;
    float _runStartTime;

    int CurrentBudget => _challenge && _challengeMaps != null ? _challengeMaps[_levelIndex].Budget : int.MaxValue;

    void Awake()
    {
        ProgressManager.BaseXP = baseXP;
        ProgressManager.BonusXP = bonusXP;
        _challenge = PlayerPrefs.GetInt("cw_mode", 0) == 1;
        if (_challenge) SetupChallenge();
        if (!_challenge) ProgressManager.LevelCount = levels.Length;

    }

    void Start()
    {
        int start = _challenge ? 0
            : startAtLevel > 0
                ? Mathf.Clamp(startAtLevel - 1, 0, levels.Length - 1)
                : Mathf.Clamp(ProgressManager.HighestUnlocked, 0, levels.Length - 1);
        LoadLevel(start);
    }


    void SetupChallenge()
    {
        var template = levels[levels.Length - 1];
        _runStartTime = Time.time;
        int seed = System.Environment.TickCount & 0xFFFFF;
        var maps = ChallengeGenerator.GenerateRun(seed);
        var parent = new GameObject("ChallengeLevels").transform;
        var defs = new LevelDefinition[maps.Length];
        for (int i = 0; i < maps.Length; i++)
        {
            defs[i] = maps[i] != null ? ChallengeLevelBuilder.Build(maps[i], i, template, parent) : null;
            if (defs[i] == null)
            {
                Debug.LogError("Codex World: challenge generation failed - falling back to beginner mode.");
                _challenge = false;
                return;
            }
        }
        foreach (var l in levels) l.gameObject.SetActive(false);
        _challengeMaps = maps;
        levels = defs;
        _challengeUnlocked = 0;
    }

    // ---------------- Level flow ----------------

    void LoadLevel(int index)
    {
        StopAllCoroutines();
        _isRunning = false;
        _failedThisLevel = false;
        _clearedQueueThisLevel = false;
        _levelStartTime = Time.time;
        _levelIndex = index;
        _level = levels[index];

        for (int j = 0; j < levels.Length; j++)
            levels[j].gameObject.SetActive(j == index);

        var state = _level.BuildGridState(out var start, out var facing);
        avatar.SnapTo(start, facing);

        var center = new Vector3((state.Width - 1) / 2f, 0f, (state.Height - 1) / 2f);
        float radius = Mathf.Max(state.Width, state.Height) * 0.5f + 1f;
        cameraController.SetTarget(center, radius);
        var cam = cameraController.GetComponent<Camera>();
        if (cam != null)
        {
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = _level.cameraBackground;
        }

        _queue.Clear();
        ui.ConfigureForLevel(_level, index, levels.Length, !_challenge && ProgressManager.IsCompleted(index));
        ui.RefreshXP();
        UpdateQueueText();
        ui.SetStatus("Build a command sequence, then press RUN.  (Left-drag rotates camera, right-drag moves view, scroll zooms)");

        _failsThisMap = 0;
        _hintTier = 0;
        _hintUsedThisMap = false;
        _freeHint = false;
        if (hintButton != null) hintButton.gameObject.SetActive(_challenge);
        if (_challenge)
        {
            UpdateHintLabel();
            ui.SetStatus($"CHALLENGE {index + 1}/5 - budget {CurrentBudget} commands (optimal {_level.optimalTokens}). Compress with loops and logic!");
        }

        if (_tutorial == null) _tutorial = FindAnyObjectByType<TutorialGuide>();
        if (_tutorial != null) _tutorial.OnLevelLoaded(_level, _challenge);

        ColorBlindMode.Refresh();
    }


    void PlayWinEffect()
    {
        if (winEffect == null || _level == null) return;
        Transform goal = null;
        foreach (var marker in _level.GetComponentsInChildren<CellMarker>(true))
            if (marker.type == CellType.Goal) { goal = marker.transform; break; }
        if (goal == null) return;
        var fx = Instantiate(winEffect, goal.position + Vector3.up * 0.6f, Quaternion.identity);
        Destroy(fx, 6f);
    }

    public void GoPrev()
    {
        if (_isRunning || _levelIndex == 0) return;
        LoadLevel(_levelIndex - 1);
    }

    public void GoNext()
    {
        if (_isRunning) return;
        int target = _levelIndex + 1;
        if (target >= levels.Length)
        {
            if (_challenge && challengeSummary != null)
            {
                ui.HideResultPanels();
                challengeSummary.Show(_runCleared, levels.Length, _runStars, _runHints,
                                      Time.time - _runStartTime, _challengeMaps[0].Seed, _runXP);
                return;
            }
            ReturnToMenu();
            return;
        }
        if (_challenge ? target > _challengeUnlocked : target > ProgressManager.HighestUnlocked)
        {
            ui.SetStatusBad("That region is still corrupted - complete this level to unlock it.");
            return;
        }
        LoadLevel(target);
    }

    // ----------------Hidden shortcuts Key----------------
    public void AutoSolve()
    {
        if (_isRunning || _level == null) return;

        var solution = SolutionForCurrentLevel();
        if (solution == null || solution.Count == 0)
        {
            ui.SetStatusBad("Auto-solve: no route to the beacon on this level.");
            return;
        }

        _queue.Clear();
        _queue.AddRange(solution);
        UpdateQueueText();

        if (_queue.Count > _level.optimalTokens)
            ui.SetStatusBad($"Auto-solve: {_queue.Count} blocks, optimal is {_level.optimalTokens} - this will score 2 stars.");
        else if (_failedThisLevel)
            ui.SetStatus($"Auto-solve: {_queue.Count} blocks (optimal). A failed run on this level caps it at 2 stars.");
        else
            ui.SetStatusGood($"Auto-solve: {_queue.Count} blocks - optimal, 3 stars. Press RUN.");
    }


    public void AutoSolveAndRun()
    {
        if (_isRunning) return;
        AutoSolve();
        if (_queue.Count > 0) Run();
    }

    List<CommandToken> SolutionForCurrentLevel()
    {
        var data = _level.GetComponent<ChallengeLevelData>();
        if (data != null && data.Map != null) return new List<CommandToken>(data.Map.Solution);


        var grid = _level.BuildGridState(out _, out _);
        return ChallengeGenerator.SolveGrid(grid, _level.allowLoops);
    }

    public void ResetSave()
    {
        if (_isRunning || _challenge) return;
        ProgressManager.ResetAll();
        AchievementManager.ResetAll();
        LoadLevel(0); 
        ui.SetStatus("Save data reset. Starting over in Sequence Valley.");
    }

    // ---------------- Command queue ----------------

    public void AddMoveForward() => AppendToken(CommandToken.Simple(CommandType.MoveForward));
    public void AddTurnLeft() => AppendToken(CommandToken.Simple(CommandType.TurnLeft));
    public void AddTurnRight() => AppendToken(CommandToken.Simple(CommandType.TurnRight));
    public void AddIfObstacle() => AppendToken(CommandToken.Simple(CommandType.IfObstacle));
    public void AddIfClear() => AppendToken(CommandToken.Simple(CommandType.IfClear));

  
    public void AddLoop(int count) => AppendToken(CommandToken.Loop(count));

    public void Run() => StartCoroutine(RunSequence());

    public void Retry()
    {
        if (_isRunning) return;
        ui.HideResultPanels();
        _level.BuildGridState(out var start, out var facing);
        avatar.SnapTo(start, facing);
        ui.SetStatus("Adjust your sequence, then press RUN again.");
    }

    public void RestartLevel()
    {
        LoadLevel(_levelIndex);
    }


    public void ReturnToMenu()
    {
        if (Application.CanStreamedLevelBeLoaded("MainMenu"))
            ScreenFader.LoadScene("MainMenu");
        else
            ui.SetStatusBad("MainMenu scene is not in Build Settings (File > Build Settings).");
    }

    Stack<char> OpenBlocks()
    {
        var stack = new Stack<char>();
        foreach (var t in _queue)
        {
            switch (t.Type)
            {
                case CommandType.LoopStart: stack.Push('L'); break;
                case CommandType.IfObstacle:
                case CommandType.IfClear: stack.Push('I'); break;
                case CommandType.LoopEnd:
                case CommandType.IfEnd: if (stack.Count > 0) stack.Pop(); break;
            }
        }
        return stack;
    }

    void AppendToken(CommandToken token)
    {
        if (_isRunning) return;
        _queue.Add(token);
        UpdateQueueText();
    }

    public void EndBlock()
    {
        if (_isRunning) return;
        var open = OpenBlocks();
        if (open.Count == 0)
        {
            ui.SetStatusBad("No open LOOP/IF block to close.");
            return;
        }
        _queue.Add(CommandToken.Simple(open.Peek() == 'L' ? CommandType.LoopEnd : CommandType.IfEnd));
        UpdateQueueText();
    }

    public void UndoToken()
    {
        if (_isRunning || _queue.Count == 0) return;
        _queue.RemoveAt(_queue.Count - 1);
        UpdateQueueText();
    }

    public void ClearQueue()
    {
        if (_isRunning) return;
        if (_queue.Count > 0) _clearedQueueThisLevel = true;
        _queue.Clear();
        UpdateQueueText();
        ui.SetStatus("Queue cleared.");
    }

    void UpdateQueueText()
    {
        if (_queue.Count == 0)
        {
            ui.SetQueue("Queue: (empty)");
            return;
        }
        var sb = new StringBuilder("Queue: ");
        foreach (var t in _queue)
        {
            sb.Append(t.Type switch
            {
                CommandType.MoveForward => "MOVE",
                CommandType.TurnLeft => "LEFT",
                CommandType.TurnRight => "RIGHT",
                CommandType.LoopStart => $"LOOP{t.LoopCount}{{",
                CommandType.IfObstacle => "IF_OBSTACLE{",
                CommandType.IfClear => "IF_CLEAR{",
                CommandType.LoopEnd => "}",
                CommandType.IfEnd => "}",
                _ => t.Type.ToString()
            });
            sb.Append(' ');
        }
        sb.Append($"  [{_queue.Count} blocks]");
        ui.SetQueue(sb.ToString());
    }

    // ---------------- Execution & playback ----------------

    IEnumerator RunSequence()
    {
        if (_isRunning) yield break;
        if (_queue.Count == 0)
        {
            ui.SetStatusBad("The queue is empty - add some commands first.");
            yield break;
        }
        if (OpenBlocks().Count > 0)
        {
            ui.SetStatusBad("You have an unclosed LOOP/IF block. Press End Block first.");
            yield break;
        }
        if (_challenge && _queue.Count > CurrentBudget)
        {
            ui.SetStatusBad($"Over budget! This sector allows {CurrentBudget} command blocks - you queued {_queue.Count}. Compress with loops/logic.");
            yield break;
        }

        _isRunning = true;
        ui.HideResultPanels();

        var state = _level.BuildGridState(out var start, out var facing);
        var result = CommandInterpreter.Run(_queue, state);

        avatar.SnapTo(start, facing);
        for (int i = 0; i < result.Snapshots.Count; i++)
        {
            var (pos, face) = result.Snapshots[i];
            ui.SetStatus($"Executing... step {i + 1}/{result.Snapshots.Count}");
            yield return avatar.AnimateTo(pos, face);
        }

        if (result.ReachedGoal)
        {
            yield return avatar.PlayWin();
            bool bonus = _queue.Count <= _level.optimalTokens;
            bool isLast = _levelIndex == levels.Length - 1;
            int stars = 1 + (bonus ? 1 : 0) + (_failedThisLevel ? 0 : 1);
            if (_challenge && _hintUsedThisMap) stars = Mathf.Min(stars, 2);

            int gained;
            if (_challenge)
            {
                int award = challengeClearXP + stars * challengeStarXP;
                if (isLast) award += challengeRunBonus;
                gained = ProgressManager.AwardXP(award);
                _runXP += gained;
            }
            else gained = ProgressManager.CompleteLevel(_levelIndex, bonus);
            ui.RefreshXP();
            string msg = _challenge
                ? (isLast ? "CHALLENGE COMPLETE! All 5 corrupted sectors purged."
                          : $"SECTOR CLEARED! {levels.Length - 1 - _levelIndex} corrupted sector(s) remain.")
                : (isLast ? "NULL VIRUS PURGED! All regions of Codex World are restored."
                          : "EXCELLENT WORK! You reached the data beacon.");
            if (_challenge)
            {
                _challengeUnlocked = Mathf.Max(_challengeUnlocked, _levelIndex + 1);
                _runCleared = Mathf.Max(_runCleared, _levelIndex + 1);
                _runStars += stars;
            }
            else ProgressManager.SetStars(_levelIndex, stars);
            PlayWinEffect();
            ui.SetStatusGood("SYSTEM RESTORED!" + (bonus ? "  (optimal solution!)" : ""));
            ui.ShowWin(stars, gained, isLast, msg);
            if (!_challenge) EvaluateAchievements(bonus, isLast);
            UnlockToast.CheckCodex(); 
        }
        else if (result.Failed)
        {
            _failedThisLevel = true;
            yield return avatar.PlayFail();
            ui.SetStatusBad($"ERROR: {result.FailureReason}.");
            ui.ShowFail($"Oops! {result.FailureReason}.", FailTip());
            if (!_challenge) RegisterFailAchievements();
        }
        else
        {
            _failedThisLevel = true;
            ui.SetStatusBad("The beacon was not reached.");
            ui.ShowFail("AXIOM's sequence ended before reaching the beacon.", FailTip());
            if (!_challenge) RegisterFailAchievements();
        }

        _isRunning = false;
    }

    // ---------------- Challenge hints----------------

    string FailTip()
    {
        if (!_challenge) return _level.hint;
        _failsThisMap++;
        if (_failsThisMap >= 2 && !_hintUsedThisMap) _freeHint = true;
        UpdateHintLabel();
        return _freeHint
            ? "Struggling? Press HINT - this one's free."
            : "No tips in Challenge Mode. Trace the route before you run.";
    }

    public void UseHint()
    {
        if (!_challenge || _isRunning) return;
        if (_hintTier > 2)
        {
            ui.SetStatus("All hints for this sector are already revealed.");
            return;
        }
        bool free = _freeHint;
        if (!free && _hintTokens <= 0)
        {
            ui.SetStatusBad("No hint tokens left this run - solve it with pure logic!");
            return;
        }
        var data = _level.GetComponent<ChallengeLevelData>();
        if (data == null || data.Map == null) return;

        switch (_hintTier)
        {
            case 0:
                StartCoroutine(GlowPath(data));
                ui.SetStatusGood("HINT 1: the optimal route lights up for a moment - memorize it!");
                break;
            case 1:
                int loops = 0, ifs = 0;
                foreach (var t in data.Map.Solution)
                {
                    if (t.Type == CommandType.LoopStart) loops++;
                    if (t.Type == CommandType.IfObstacle || t.Type == CommandType.IfClear) ifs++;
                }
                ui.SetStatusGood($"HINT 2: the optimal program is {data.Map.OptimalTokens} tokens - {loops} loop(s), {ifs} IF(s).");
                break;
            default:
                _queue.Clear();
                for (int i = 0; i < Mathf.Min(4, data.Map.Solution.Count); i++)
                    _queue.Add(data.Map.Solution[i]);
                UpdateQueueText();
                ui.SetStatusGood("HINT 3: the optimal program's first commands are in your queue - finish it.");
                break;
        }

        _hintTier++;
        _runHints++;         
        _hintUsedThisMap = true; 
        if (free) _freeHint = false; else _hintTokens--;
        UpdateHintLabel();
    }

    void UpdateHintLabel()
    {
        if (hintLabel != null)
            hintLabel.text = _freeHint ? "HINT (FREE)" : $"HINT x{_hintTokens}";
    }

    IEnumerator GlowPath(ChallengeLevelData data)
    {
        var originals = new List<(Renderer r, Color c)>();
        foreach (var r in data.PathTiles)
            if (r != null)
            {
                originals.Add((r, r.material.color));
                r.material.color = new Color(1f, 0.85f, 0.25f);
            }
        yield return new WaitForSeconds(3f);
        foreach (var (r, c) in originals)
            if (r != null) r.material.color = c;
    }

    // ---------------- Achievements ----------------

    void EvaluateAchievements(bool bonus, bool isLast)
    {
        bool usedTurn = false, usedLoop = false, usedIf = false, nested = false;
        int loopDepth = 0;
        foreach (var t in _queue)
        {
            switch (t.Type)
            {
                case CommandType.TurnLeft:
                case CommandType.TurnRight: usedTurn = true; break;
                case CommandType.LoopStart: if (loopDepth > 0) nested = true; loopDepth++; usedLoop = true; break;
                case CommandType.LoopEnd: if (loopDepth > 0) loopDepth--; break;
                case CommandType.IfObstacle:
                case CommandType.IfClear: usedIf = true; break;
            }
        }

        int bonusCount = 0;
        for (int i = 0; i < levels.Length; i++)
            if (ProgressManager.HasBonus(i)) bonusCount++;
        float elapsed = Time.time - _levelStartTime;

        var unlocked = new List<string>();
        void Try(int id, bool cond)
        {
            if (cond && AchievementManager.Unlock(id))
            {
                unlocked.Add(AchievementManager.Defs[id].Name);
                UnlockToast.Announce("ACHIEVEMENT UNLOCKED", AchievementManager.Defs[id].Name, UnlockToast.AchievementGold);
            }
        }

        Try(0, true);                                  // Hello World
        Try(1, _failedThisLevel);                      // Debugger
        Try(2, usedTurn);                              // Turn Around
        Try(3, _levelIndex == 2);                      // Valley Clear
        Try(4, bonus);                                 // Minimalist
        Try(5, elapsed < 30f);                         // Quick Thinker
        Try(6, usedLoop);                              // Loop Learner
        Try(7, bonusCount >= 3);                       // Efficient Coder
        Try(8, _clearedQueueThisLevel);                // Refactorer
        Try(9, _levelIndex == 5);                      // Factory Foreman
        Try(10, nested);                               // Nested Mind
        Try(12, usedIf);                               // Logic Master
        Try(13, usedLoop && usedIf);                   // Algorithm Architect
        Try(14, isLast);                               // Virus Purger
        Try(15, bonusCount >= levels.Length);          // Perfectionist
        Try(16, isLast && Time.realtimeSinceStartup < 1200f); // Speed Demon
        bool othersAll = true;
        for (int i = 0; i < 17; i++)
            if (!AchievementManager.IsUnlocked(i)) othersAll = false;
        Try(17, othersAll);                            // True Coder

        if (unlocked.Count > 0)
            ui.SetStatusGood("ACHIEVEMENT UNLOCKED: " + string.Join(", ", unlocked));
    }

    void RegisterFailAchievements()
    {
        int fails = AchievementManager.RegisterFail();
        if (fails >= 10 && AchievementManager.Unlock(11))
        {
            ui.SetStatus("ACHIEVEMENT UNLOCKED: " + AchievementManager.Defs[11].Name);
            UnlockToast.Announce("ACHIEVEMENT UNLOCKED", AchievementManager.Defs[11].Name, UnlockToast.AchievementGold);
        }
        UnlockToast.CheckCodex(); 
    }
}
