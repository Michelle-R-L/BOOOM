using System.Collections.Generic;
using UnityEngine;
using TMPro;

public class MemoryPuzzle : MonoBehaviour
{
    [Header("Core References")]
    [SerializeField] private BombManager bombManager;

    [Header("Text Displays (Digits Only - No Color/Glow Changes)")]
    [SerializeField] private TMP_Text displayText;
    [SerializeField] private TMP_Text[] buttonLabels = new TMP_Text[4]; // Pos 1, Pos 2, Pos 3, Pos 4

    [Header("Audio")]
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip wrongSound;

    private int currentStage = 1; // 1, 2, or 3
    private int currentDisplayDigit = 0;
    private int currentCase = 1;
    private int[] currentButtonDigits = new int[4];

    // History (positions stored as 0-3 internally; labels stored as 0-9)
    private int stage1Position = -1;
    private int stage1Label = -1;
    private int stage2Position = -1;
    private int stage2Label = -1;

    private bool isSolved = false;

    void Start()
    {
        if (audioSource == null)
            audioSource = GetComponentInParent<AudioSource>();

        ResetToStage1();
    }

    // Hook these 4 methods to each button's BombButton -> On Pressed () event in the Inspector
    public void PressPosition1() => HandleButtonPress(0);
    public void PressPosition2() => HandleButtonPress(1);
    public void PressPosition3() => HandleButtonPress(2);
    public void PressPosition4() => HandleButtonPress(3);

    private void ResetToStage1()
    {
        currentStage = 1;
        stage1Position = -1;
        stage1Label = -1;
        stage2Position = -1;
        stage2Label = -1;

        SetupStage();
    }

    private void SetupStage()
    {
        // Roll LED Display (0-9) and map to Case 1-4
        currentDisplayDigit = Random.Range(0, 10);
        currentCase = GetCaseFromDisplay(currentDisplayDigit);

        if (displayText != null)
            displayText.text = currentDisplayDigit.ToString();

        // Guarantee required label exists on the keypad for Stage 3 (Case 1 or Case 2)
        int requiredLabel = -1;
        if (currentStage == 3 && currentCase == 1) requiredLabel = stage2Label;
        if (currentStage == 3 && currentCase == 2) requiredLabel = stage1Label;

        GenerateButtonDigits(requiredLabel);

        for (int i = 0; i < 4; i++)
        {
            if (i < buttonLabels.Length && buttonLabels[i] != null)
                buttonLabels[i].text = currentButtonDigits[i].ToString();
        }

        int expectedPos = GetExpectedPositionIndex();
        Debug.Log($"Memory Stage {currentStage} | Display: {currentDisplayDigit} (Case {currentCase}) | Buttons: [{string.Join(", ", currentButtonDigits)}] | Expected Pos: {expectedPos + 1} (Label {currentButtonDigits[expectedPos]})");
    }

    private void GenerateButtonDigits(int requiredLabel)
    {
        List<int> pool = new List<int> { 0, 1, 2, 3, 4, 5, 6, 7, 8, 9 };
        List<int> chosen = new List<int>();

        if (requiredLabel >= 0 && requiredLabel <= 9)
        {
            chosen.Add(requiredLabel);
            pool.Remove(requiredLabel);
        }

        while (chosen.Count < 4)
        {
            int randIdx = Random.Range(0, pool.Count);
            chosen.Add(pool[randIdx]);
            pool.RemoveAt(randIdx);
        }

        // Shuffle the 4 chosen digits across Positions 1-4
        for (int i = chosen.Count - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            (chosen[i], chosen[j]) = (chosen[j], chosen[i]);
        }

        for (int i = 0; i < 4; i++)
            currentButtonDigits[i] = chosen[i];
    }

    private int GetCaseFromDisplay(int digit)
    {
        if (digit <= 2) return 1; // 0, 1, 2
        if (digit <= 5) return 2; // 3, 4, 5
        if (digit <= 7) return 3; // 6, 7
        return 4;                 // 8, 9
    }

    private int GetExpectedPositionIndex()
    {
        if (currentStage == 1)
        {
            switch (currentCase)
            {
                case 1: return 1; // Position 2
                case 2: return 2; // Position 3
                case 3: return 3; // Position 4
                default: return 0; // Position 1
            }
        }
        else if (currentStage == 2)
        {
            switch (currentCase)
            {
                case 1: return GetHighestLabelIndex();
                case 2: return stage1Position;
                case 3: return 0; // Position 1
                default: return stage1Position;
            }
        }
        else // Stage 3
        {
            switch (currentCase)
            {
                case 1: return FindLabelIndex(stage2Label);
                case 2: return FindLabelIndex(stage1Label);
                case 3: return 2; // Position 3
                default: return stage2Position;
            }
        }
    }

    private int GetHighestLabelIndex()
    {
        int bestIndex = 0;
        for (int i = 1; i < 4; i++)
        {
            if (currentButtonDigits[i] > currentButtonDigits[bestIndex])
                bestIndex = i;
        }
        return bestIndex;
    }

    private int FindLabelIndex(int targetLabel)
    {
        for (int i = 0; i < 4; i++)
        {
            if (currentButtonDigits[i] == targetLabel)
                return i;
        }
        return 0;
    }

    private void HandleButtonPress(int pressedIndex)
    {
        if (isSolved || pressedIndex < 0 || pressedIndex >= 4) return;

        int expectedIndex = GetExpectedPositionIndex();

        if (pressedIndex == expectedIndex)
        {
            int pressedLabel = currentButtonDigits[pressedIndex];
            Debug.Log($"Memory: Stage {currentStage} Correct! Pressed Pos {pressedIndex + 1} (Label {pressedLabel})");

            if (currentStage == 1)
            {
                stage1Position = pressedIndex;
                stage1Label = pressedLabel;
                currentStage = 2;
                SetupStage();
            }
            else if (currentStage == 2)
            {
                stage2Position = pressedIndex;
                stage2Label = pressedLabel;
                currentStage = 3;
                SetupStage();
            }
            else // Stage 3 solved
            {
                SolveModule(pressedLabel);
            }
        }
        else
        {
            HandleMistake();
        }
    }

    private void HandleMistake()
    {
        Debug.Log("Memory: Wrong button! Recording strike and resetting to Stage 1.");

        if (audioSource != null && wrongSound != null)
            audioSource.PlayOneShot(wrongSound);

        if (bombManager != null)
            bombManager.RegisterStrike();

        ResetToStage1();
    }

    private void SolveModule(int finalStageLabel)
    {
        isSolved = true;
        Debug.Log($"Memory Solved! Key Value (Stage 3 Label): {finalStageLabel}");

        if (bombManager != null)
            bombManager.RegisterModuleSolved(ModuleID.Memory, finalStageLabel);
    }
}