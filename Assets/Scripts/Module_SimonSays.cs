using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public enum SimonColor
{
    Red = 0,    // Top    -> Key Value 1
    Blue = 1,   // Left   -> Key Value 2
    Green = 2,  // Right  -> Key Value 3
    Yellow = 3  // Bottom -> Key Value 4
}

public class SimonSaysPuzzle : MonoBehaviour
{
    [Header("Core References")]
    [SerializeField] private BombManager bombManager;
    [SerializeField] private TimerBehavior bombTimer;

    [Header("Button Glows (Red, Blue, Green, Yellow)")]
    [SerializeField] private ButtonGlow redGlow;
    [SerializeField] private ButtonGlow blueGlow;
    [SerializeField] private ButtonGlow greenGlow;
    [SerializeField] private ButtonGlow yellowGlow;

    [Header("Timing Settings")]
    [SerializeField] private float flashDuration = 0.45f;
    [SerializeField] private float gapBetweenFlashes = 0.25f;
    [SerializeField] private float delayBetweenRounds = 0.9f;
    [SerializeField] private float playerPressGlowTime = 0.2f;

    [Header("Audio (Optional)")]
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip redTone;
    [SerializeField] private AudioClip blueTone;
    [SerializeField] private AudioClip greenTone;
    [SerializeField] private AudioClip yellowTone;
    [SerializeField] private AudioClip errorSound;
    //error stuff
    [SerializeField] private int errorFlashCount = 3;
    [SerializeField] private float errorFlashDuration = 0.5f;
    [SerializeField] private float errorFlashGap = 0.15f;

    private const int TotalRounds = 4;

    private List<SimonColor> flashSequence = new List<SimonColor>();
    private int currentRound = 1;       // 1..4
    private int currentInputIndex = 0;  // Tracks progress within the current round
    private bool roundMinutesEven = true;
    private bool isAcceptingInput = false;
    private bool isSolved = false;
    private Coroutine sequenceCoroutine;

    void Start()
    {
        Debug.Log("ran Start() in SimonSaysPuzzle");    
        if (audioSource == null)
            audioSource = GetComponentInParent<AudioSource>();

        // Pre-generate the full 4-flash sequence
        flashSequence.Clear();
        for (int i = 0; i < TotalRounds; i++)
        {
            flashSequence.Add((SimonColor)Random.Range(0, 4));
        }

        // Snapshot timer parity when Round 1 begins
        CaptureRoundParity();
        StartSequencePlayback(0.5f);
    }

    // Hook these 4 methods to each button's BombButton -> On Pressed () event in the Inspector
    public void PressRed() => HandleButtonPress(SimonColor.Red);
    public void PressBlue() => HandleButtonPress(SimonColor.Blue);
    public void PressGreen() => HandleButtonPress(SimonColor.Green);
    public void PressYellow() => HandleButtonPress(SimonColor.Yellow);

    private void HandleButtonPress(SimonColor pressedColor)
    {
        Debug.Log($"Pressed: {pressedColor} | AcceptingInput: {isAcceptingInput} | Solved: {isSolved}");
        if (isSolved || !isAcceptingInput) return;

        // Briefly illuminate the pressed button for tactile feedback
        StartCoroutine(FlashButtonOnce(pressedColor, playerPressGlowTime, playSound: true));

        int strikes = bombManager != null ? bombManager.GetCurrentStrikes() : 0;
        SimonColor expectedColor = GetExpectedResponse(flashSequence[currentInputIndex], roundMinutesEven, strikes);
        Debug.Log($"Expecting: {expectedColor} | Flashed: {flashSequence[currentInputIndex]} | EvenMin: {roundMinutesEven} | Strikes: {strikes}");
        if (pressedColor == expectedColor)
        {
            Debug.Log($"Correct! Progress: {currentInputIndex}/{currentRound}");
            currentInputIndex++;

            // Finished all presses for the current round
            if (currentInputIndex >= currentRound)
            {
                if (currentRound >= TotalRounds)
                {
                    SolveModule(pressedColor);
                }
                else
                {
                    currentRound++;
                    currentInputIndex = 0;
                    CaptureRoundParity();
                    StartSequencePlayback(delayBetweenRounds);
                }
            }
        }
        else
        {
            HandleMistake();
        }
    }

    private void HandleMistake()
    {
        Debug.Log("Simon Says: Wrong button! Recording strike and replaying current round.");
        if (audioSource != null && errorSound != null)
            audioSource.PlayOneShot(errorSound);

        if (bombManager != null)
            bombManager.RegisterStrike();

        // Reset current round input
        currentInputIndex = 0;
        CaptureRoundParity();

        // Cancel any running flash sequence, flash red 3 times, then replay the round
        if (sequenceCoroutine != null)
            StopCoroutine(sequenceCoroutine);

        sequenceCoroutine = StartCoroutine(ErrorFlashAndReplayRoutine());
    }

    private IEnumerator ErrorFlashAndReplayRoutine()
    {
        isAcceptingInput = false;
        SetAllButtonsGlow(false);

        for (int i = 0; i < errorFlashCount; i++)
        {
            if (redGlow != null) redGlow.SetEmission(true);
            yield return new WaitForSeconds(errorFlashDuration);

            if (redGlow != null) redGlow.SetEmission(false);
            yield return new WaitForSeconds(errorFlashGap);
        }

        // Replay the current round's sequence
        yield return StartCoroutine(PlaySequenceRoutine(delayBetweenRounds));
    }

    private void SolveModule(SimonColor finalPressedColor)
    {
        isSolved = true;
        isAcceptingInput = false;

        if (sequenceCoroutine != null)
            StopCoroutine(sequenceCoroutine);

        // Light all four buttons solid green on completion
        SetAllButtonsGlow(true);

        // Key Value: Red = 1, Blue = 2, Green = 3, Yellow = 4
        int keyValue = (int)finalPressedColor + 1;

        if (bombManager != null)
            bombManager.RegisterModuleSolved(ModuleID.SimonSays, keyValue);
    }

    private void CaptureRoundParity()
    {
        if (bombTimer != null)
            roundMinutesEven = (bombTimer.GetMinutesDigit() % 2 == 0);
        else
            roundMinutesEven = true;
    }

    private void StartSequencePlayback(float initialDelay)
    {
        if (sequenceCoroutine != null)
            StopCoroutine(sequenceCoroutine);

        sequenceCoroutine = StartCoroutine(PlaySequenceRoutine(initialDelay));
    }

    private IEnumerator PlaySequenceRoutine(float initialDelay)
    {
        isAcceptingInput = false;
        SetAllButtonsGlow(false);

        yield return new WaitForSeconds(initialDelay);

        for (int i = 0; i < currentRound; i++)
        {
            yield return StartCoroutine(FlashButtonOnce(flashSequence[i], flashDuration, playSound: true));
            yield return new WaitForSeconds(gapBetweenFlashes);
        }

        isAcceptingInput = true;
    }

    private IEnumerator FlashButtonOnce(SimonColor color, float duration, bool playSound)
    {
        ButtonGlow glow = GetGlow(color);
        if (glow != null) glow.SetEmission(true);

        if (playSound && audioSource != null)
        {
            AudioClip clip = GetTone(color);
            if (clip != null) audioSource.PlayOneShot(clip);
        }

        yield return new WaitForSeconds(duration);

        if (!isSolved && glow != null)
            glow.SetEmission(false);
    }

    private void SetAllButtonsGlow(bool isOn)
    {
        if (redGlow != null) redGlow.SetEmission(isOn);
        if (blueGlow != null) blueGlow.SetEmission(isOn);
        if (greenGlow != null) greenGlow.SetEmission(isOn);
        if (yellowGlow != null) yellowGlow.SetEmission(isOn);
    }

    /// <summary>
    /// Exact lookup for Table 1A (Minutes EVEN) and Table 1B (Minutes ODD).
    /// Strikes are clamped to 2 max so 2+ strikes always use the 2-strike row.
    /// </summary>
    private SimonColor GetExpectedResponse(SimonColor flashed, bool minutesEven, int strikes)
    {
        int s = Mathf.Clamp(strikes, 0, 2);
        int f = (int)flashed;

        if (minutesEven)
        {
            // Table 1A: Timer Minutes Digit is EVEN (0, 2, 4, 6, 8)
            switch (s)
            {
                case 0: // R->B, B->R, G->Y, Y->G
                    return new[] { SimonColor.Blue, SimonColor.Red, SimonColor.Yellow, SimonColor.Green }[f];
                case 1: // R->Y, B->G, G->B, Y->R
                    return new[] { SimonColor.Yellow, SimonColor.Green, SimonColor.Blue, SimonColor.Red }[f];
                default: // 2 Strikes: R->G, B->R, G->Y, Y->B
                    return new[] { SimonColor.Green, SimonColor.Red, SimonColor.Yellow, SimonColor.Blue }[f];
            }
        }
        else
        {
            // Table 1B: Timer Minutes Digit is ODD (1, 3, 5, 7, 9)
            switch (s)
            {
                case 0: // R->B, B->Y, G->G, Y->R
                    return new[] { SimonColor.Blue, SimonColor.Yellow, SimonColor.Green, SimonColor.Red }[f];
                case 1: // R->R, B->B, G->Y, Y->G
                    return new[] { SimonColor.Red, SimonColor.Blue, SimonColor.Yellow, SimonColor.Green }[f];
                default: // 2 Strikes: R->Y, B->G, G->B, Y->R
                    return new[] { SimonColor.Yellow, SimonColor.Green, SimonColor.Blue, SimonColor.Red }[f];
            }
        }
    }

    private ButtonGlow GetGlow(SimonColor color) => color switch
    {
        SimonColor.Red => redGlow,
        SimonColor.Blue => blueGlow,
        SimonColor.Green => greenGlow,
        SimonColor.Yellow => yellowGlow,
        _ => null
    };

    private AudioClip GetTone(SimonColor color) => color switch
    {
        SimonColor.Red => redTone,
        SimonColor.Blue => blueTone,
        SimonColor.Green => greenTone,
        SimonColor.Yellow => yellowTone,
        _ => null
    };
}