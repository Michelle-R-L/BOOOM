using System.Collections.Generic;
using UnityEngine;
using TMPro;

public class SymbolKeypadPuzzle : MonoBehaviour
{
    [Header("Core References")]
    [SerializeField] private BombManager bombManager;

    [Header("4 Keypad Text Labels (Top-Left, Top-Right, Bottom-Left, Bottom-Right)")]
    [SerializeField] private TMP_Text[] buttonLabels = new TMP_Text[4];

    [Header("Audio")]
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip wrongSound;

    private struct KeypadSet
    {
        public int columnNumber;
        public string[] orderedSymbols;

        public KeypadSet(int col, params string[] symbols)
        {
            columnNumber = col;
            orderedSymbols = symbols;
        }
    }

    // All 24 fixed 4-symbol combinations (lowercase Greek letters only) in top-to-bottom solution order
    private readonly KeypadSet[] allCombinations = new KeypadSet[]
    {
        new KeypadSet(1,  "α", "δ", "η", "λ"),
        new KeypadSet(2,  "β", "ε", "θ", "μ"),
        new KeypadSet(3,  "γ", "ζ", "κ", "ν"),
        new KeypadSet(4,  "δ", "η", "λ", "ξ"),
        new KeypadSet(5,  "ε", "θ", "μ", "π"),
        new KeypadSet(6,  "ζ", "κ", "ν", "ρ"),
        new KeypadSet(7,  "η", "λ", "ξ", "σ"),
        new KeypadSet(8,  "θ", "μ", "π", "τ"),
        new KeypadSet(9,  "κ", "ν", "ρ", "φ"),
        new KeypadSet(10, "λ", "ξ", "σ", "χ"),
        new KeypadSet(11, "μ", "π", "τ", "ψ"),
        new KeypadSet(12, "ν", "ρ", "φ", "ω"),
        new KeypadSet(13, "α", "η", "ξ", "χ"),
        new KeypadSet(14, "β", "θ", "π", "ψ"),
        new KeypadSet(15, "γ", "κ", "ρ", "ω"),
        new KeypadSet(16, "δ", "λ", "σ", "α"),
        new KeypadSet(17, "ε", "μ", "τ", "β"),
        new KeypadSet(18, "ζ", "ν", "φ", "γ"),
        new KeypadSet(19, "η", "ξ", "χ", "δ"),
        new KeypadSet(20, "θ", "π", "ψ", "ε"),
        new KeypadSet(21, "κ", "ρ", "ω", "ζ"),
        new KeypadSet(22, "λ", "σ", "α", "η"),
        new KeypadSet(23, "μ", "τ", "β", "θ"),
        new KeypadSet(24, "ν", "φ", "γ", "κ")
    };

    private KeypadSet activeSet;
    private string[] displayedSymbols = new string[4];
    private bool[] buttonSolved = new bool[4];
    private int currentStepIndex = 0;
    private bool isSolved = false;

    void Start()
    {
        if (audioSource == null)
            audioSource = GetComponentInParent<AudioSource>();

        SetupRandomPuzzle();
    }

    private void SetupRandomPuzzle()
    {
        activeSet = allCombinations[Random.Range(0, allCombinations.Length)];
        currentStepIndex = 0;
        isSolved = false;

        List<string> shuffled = new List<string>(activeSet.orderedSymbols);
        for (int i = shuffled.Count - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            (shuffled[i], shuffled[j]) = (shuffled[j], shuffled[i]);
        }

        for (int i = 0; i < 4; i++)
        {
            displayedSymbols[i] = shuffled[i];
            buttonSolved[i] = false;

            if (i < buttonLabels.Length && buttonLabels[i] != null)
            {
                buttonLabels[i].text = displayedSymbols[i];
                buttonLabels[i].color = Color.black;
            }
        }

        Debug.Log($"SymbolKeypad initialized | Column: {activeSet.columnNumber} | Order: {string.Join(" -> ", activeSet.orderedSymbols)}");
    }

    // Hook these 4 methods to each keypad button's BombButton -> On Pressed () event in the Inspector
    public void PressButton0() => HandleButtonPress(0);
    public void PressButton1() => HandleButtonPress(1);
    public void PressButton2() => HandleButtonPress(2);
    public void PressButton3() => HandleButtonPress(3);

    private void HandleButtonPress(int buttonIndex)
    {
        if (isSolved || buttonIndex < 0 || buttonIndex >= 4) return;
        if (buttonSolved[buttonIndex]) return;

        string pressedSymbol = displayedSymbols[buttonIndex];
        string expectedSymbol = activeSet.orderedSymbols[currentStepIndex];

        if (pressedSymbol == expectedSymbol)
        {
            Debug.Log($"SymbolKeypad: Correct ({pressedSymbol})! Step {currentStepIndex + 1}/4");
            buttonSolved[buttonIndex] = true;
            currentStepIndex++;

            if (currentStepIndex >= 4)
                SolveModule();
        }
        else
        {
            HandleMistake();
        }
    }

    private void HandleMistake()
    {
        Debug.Log("SymbolKeypad: Wrong button! Buzzing and resetting progress.");

        if (audioSource != null && wrongSound != null)
            audioSource.PlayOneShot(wrongSound);

        if (bombManager != null)
            bombManager.RegisterStrike();

        // Reset ALL progress so the player must re-press all four buttons in order
        currentStepIndex = 0;
        for (int i = 0; i < 4; i++)
        {
            buttonSolved[i] = false;
        }
    }

    private void SolveModule()
    {
        isSolved = true;
        Debug.Log($"SymbolKeypad Solved! Key Value (Column): {activeSet.columnNumber}");

        if (bombManager != null)
            bombManager.RegisterModuleSolved(ModuleID.SymbolKeypad, activeSet.columnNumber);
    }
}