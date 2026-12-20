using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

public enum ModuleID
{
    SimonSays,   // Top-Left
    SymbolKeypad,// Top-Right
    Memory,      // Bottom-Left
    RotaryKnob   // Bottom-Right
}

[Serializable]
public struct ModuleSolveData
{
    public ModuleID moduleID;
    public int completionIndex; // 1 = first solved, 2 = second, etc.
    public int keyValue;        // Output value passed to the final wire puzzle
}

public class BombManager : MonoBehaviour
{
    [Header("Core References")]
    [SerializeField] private TimerBehavior bombTimer;
    [SerializeField] private float startingTimeInSeconds = 300f; // 5:00

    [Header("Strikes & Penalties (Optional)")]
    [SerializeField] private int maxStrikes = 3;
    [SerializeField] private float strikeTimePenalty = 15f;
    private int currentStrikes = 0;

    [Header("State Tracking")]
    [SerializeField] private int totalModules = 4;
    public List<ModuleSolveData> solveHistory = new List<ModuleSolveData>();

    [Header("Game Events")]
    public UnityEvent<ModuleID> onModuleSolved; // Hook up screw unlock animations/glow here
    public UnityEvent onAllModulesSolved;       // Hook up screwdriver/access panel unlock here
    public UnityEvent onBombDefused;            // Hook up win screen/audio
    public UnityEvent onBombExploded;           // Hook up lose screen/audio

    private bool isGameActive = false;

    void Start()
    {
        StartGame();
    }

    public void StartGame()
    {
        solveHistory.Clear();
        currentStrikes = 0;
        isGameActive = true;

        if (bombTimer != null)
        {
            // Automatically explode the bomb if the timer hits 0
            bombTimer.onTimerExpired.AddListener(TriggerExplosion);
            bombTimer.StartTimer(startingTimeInSeconds);
        }
        else
        {
            Debug.LogWarning("BombManager: TimerBehavior is not assigned in the Inspector!");
        }
    }

    /// <summary>
    /// Call this from any of the four puzzle scripts when the player completes it.
    /// </summary>
    public void RegisterModuleSolved(ModuleID moduleID, int keyValue)
    {
        if (!isGameActive) return;

        // Prevent duplicate entries if called twice
        if (solveHistory.Exists(m => m.moduleID == moduleID)) return;

        ModuleSolveData data = new ModuleSolveData
        {
            moduleID = moduleID,
            completionIndex = solveHistory.Count + 1,
            keyValue = keyValue
        };

        solveHistory.Add(data);
        Debug.Log($"Module Solved: {moduleID} (#{data.completionIndex}) | Key Value: {keyValue}");

        onModuleSolved?.Invoke(moduleID);

        if (solveHistory.Count >= totalModules)
        {
            Debug.Log("All 4 modules solved! Screws unlocked—ready for the wire bay.");
            onAllModulesSolved?.Invoke();
        }
    }

    /// <summary>
    /// Call this from any puzzle when the player makes a mistake.
    /// </summary>
    public void RegisterStrike()
    {
        if (!isGameActive) return;

        currentStrikes++;
        Debug.Log($"Strike {currentStrikes}/{maxStrikes}");

        if (bombTimer != null && strikeTimePenalty > 0f)
        {
            bombTimer.AddOrSubtractTime(-strikeTimePenalty);
        }

        if (currentStrikes >= maxStrikes)
        {
            TriggerExplosion();
        }
    }

    public int GetCurrentStrikes() => currentStrikes;

    public void TriggerDefusal()
    {
        if (!isGameActive) return;

        isGameActive = false;
        if (bombTimer != null) bombTimer.StopTimer();

        Debug.Log("Bomb Defused!");
        onBombDefused?.Invoke();
    }

    public void TriggerExplosion()
    {
        if (!isGameActive) return;

        isGameActive = false;
        if (bombTimer != null) bombTimer.StopTimer();

        Debug.Log("BOOM! Bomb Exploded.");
        onBombExploded?.Invoke();
    }
}