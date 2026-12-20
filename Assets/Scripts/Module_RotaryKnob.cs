using UnityEngine;
#if UNITY_EDITOR
using UnityEngine.InputSystem;
#endif

public class RotaryKnobPuzzle : MonoBehaviour
{
    [Header("Core References")]
    [SerializeField] private BombManager bombManager;
    [SerializeField] private Transform knobTransform;

    [Header("Knob Rotation Settings")]
    [Tooltip("Set to the local axis your knob spins around (usually Y or Z depending on SolidWorks export).")]
    [SerializeField] private Vector3 rotationAxis = Vector3.up;
    [SerializeField] private bool invertDirection = true;

    [Header("8 LEDs (L1-L4 Top Row, L5-L8 Bottom Row)")]
    [SerializeField] private ButtonGlow[] leds = new ButtonGlow[8];

    [Header("Audio")]
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip turnClickSound;
    [SerializeField] private AudioClip wrongSound;

    private const int TotalRounds = 4;

    // 12 Clock Positions (Index 0 = 12 o'clock, 1 = 1 o'clock ... 11 = 11 o'clock)
    // Pattern A, Pattern B, Pattern C ('1' = ON, '0' = OFF)
    private readonly string[,] clockPatterns = new string[12, 3]
    {
        { "10100101", "11000011", "00111100" }, // 12 o'clock (0°)
        { "01101001", "10011100", "11010001" }, //  1 o'clock (30°)
        { "11100010", "00111010", "01001011" }, //  2 o'clock (60°)
        { "01011100", "10110100", "10000111" }, //  3 o'clock (90°)
        { "11010110", "01111000", "00101101" }, //  4 o'clock (120°)
        { "00011110", "10001101", "11000110" }, //  5 o'clock (150°)
        { "11110100", "01001111", "01100011" }, //  6 o'clock (180°)
        { "10111010", "01101110", "10011010" }, //  7 o'clock (210°)
        { "00101011", "11001001", "01110100" }, //  8 o'clock (240°)
        { "01010111", "10101101", "11100101" }, //  9 o'clock (270°)
        { "10010011", "01110010", "00011011" }, // 10 o'clock (300°)
        { "11101001", "00110101", "10101000" }  // 11 o'clock (330°)
    };

    private Quaternion initialKnobRotation;
    private int currentClockIndex = 0; // 0 = 12 o'clock, 1..11 = 1..11 o'clock
    private int targetClockIndex = 0;
    private int currentRound = 1;
    private bool isSolved = false;

    void Start()
    {
        if (audioSource == null)
            audioSource = GetComponentInParent<AudioSource>();

        if (knobTransform != null)
            initialKnobRotation = knobTransform.localRotation;

        UpdateKnobVisual();
        SetupRound();
    }

#if UNITY_EDITOR
    // Laptop rotation testing only (confirming is handled by pressing the knob's BombButton)
    void Update()
    {
        if (Keyboard.current == null) return;

        if (Keyboard.current.rightArrowKey.wasPressedThisFrame) RotateClockwise();
        if (Keyboard.current.leftArrowKey.wasPressedThisFrame) RotateCounterClockwise();
    }
#endif

    public void RotateClockwise()
    {
        if (isSolved) return;

        currentClockIndex = (currentClockIndex + 1) % 12;
        UpdateKnobVisual();
        PlaySound(turnClickSound);
        Debug.Log($"Knob turned CW -> {IndexToClockNumber(currentClockIndex)} o'clock");
    }

    public void RotateCounterClockwise()
    {
        if (isSolved) return;

        currentClockIndex = (currentClockIndex + 11) % 12;
        UpdateKnobVisual();
        PlaySound(turnClickSound);
        Debug.Log($"Knob turned CCW -> {IndexToClockNumber(currentClockIndex)} o'clock");
    }

    // Hook this to your knob's BombButton -> On Pressed () event in the Inspector
    public void ConfirmPosition()
    {
        if (isSolved) return;

        if (currentClockIndex == targetClockIndex)
        {
            int confirmedClockNumber = IndexToClockNumber(currentClockIndex);
            Debug.Log($"RotaryKnob: Round {currentRound}/{TotalRounds} Correct ({confirmedClockNumber} o'clock)!");

            if (currentRound >= TotalRounds)
            {
                SolveModule(confirmedClockNumber);
            }
            else
            {
                currentRound++;
                SetupRound();
            }
        }
        else
        {
            HandleMistake();
        }
    }

    // --- Helper methods for Quest grab-and-twist ---
    public int GetCurrentClockIndex() => currentClockIndex;

    public void SetRawAngle(float angle)
    {
        if (isSolved || knobTransform == null) return;
        float finalAngle = angle * (invertDirection ? -1f : 1f);
        knobTransform.localRotation = initialKnobRotation * Quaternion.AngleAxis(finalAngle, rotationAxis);
    }

    public void SetClockIndex(int index, bool playClick)
    {
        if (isSolved) return;

        currentClockIndex = ((index % 12) + 12) % 12;
        UpdateKnobVisual();
        if (playClick) PlaySound(turnClickSound);
    }
    // -----------------------------------------------

    private void SetupRound()
    {
        targetClockIndex = Random.Range(0, 12);
        int patternIndex = Random.Range(0, 3); // 0 = A, 1 = B, 2 = C
        string activePattern = clockPatterns[targetClockIndex, patternIndex];

        ApplyLedPattern(activePattern);

        char patternLetter = (char)('A' + patternIndex);
        Debug.Log($"RotaryKnob Round {currentRound} | Target: {IndexToClockNumber(targetClockIndex)} o'clock | Pattern {patternLetter}: {activePattern}");
    }

    private void ApplyLedPattern(string pattern)
    {
        for (int i = 0; i < leds.Length && i < pattern.Length; i++)
        {
            if (leds[i] != null)
                leds[i].SetEmission(pattern[i] == '1');
        }
    }

    private void UpdateKnobVisual()
    {
        if (knobTransform == null) return;

        float angle = currentClockIndex * 30f * (invertDirection ? 1f : -1f);
        knobTransform.localRotation = initialKnobRotation * Quaternion.AngleAxis(angle, rotationAxis);
    }

    private void HandleMistake()
    {
        Debug.Log($"RotaryKnob: Wrong! Submitted {IndexToClockNumber(currentClockIndex)} o'clock, expected {IndexToClockNumber(targetClockIndex)} o'clock.");
        PlaySound(wrongSound);

        if (bombManager != null)
            bombManager.RegisterStrike();
    }

    private void SolveModule(int finalClockPosition)
    {
        isSolved = true;
        ApplyLedPattern("11111111");

        Debug.Log($"RotaryKnob Solved! Key Value (Clock Position): {finalClockPosition}");

        if (bombManager != null)
            bombManager.RegisterModuleSolved(ModuleID.RotaryKnob, finalClockPosition);
    }

    private int IndexToClockNumber(int index) => index == 0 ? 12 : index;

    private void PlaySound(AudioClip clip)
    {
        if (audioSource != null && clip != null)
            audioSource.PlayOneShot(clip);
    }
}