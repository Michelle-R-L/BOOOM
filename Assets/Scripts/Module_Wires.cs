
using System;
using System.Collections.Generic;
using UnityEngine;

public enum WireColor
{
    Red,
    Blue,
    Yellow,
    Green,
    White
}

public class Module_Wires : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private BombManager bombManager;

    [Header("Debug Information")]
    [SerializeField] private List<WireColor> expectedSequence =
        new List<WireColor>();

    [SerializeField] private int currentCutIndex = 0;
    [SerializeField] private int checksum;
    [SerializeField] private int checksumRemainder;


    private bool sequenceInitialized = false;
    private bool puzzleResolved = false;

    // Called when the wire compartment is opened.
    public void OpenWireBay()
    {
        if (bombManager == null)
        {
            Debug.LogError("Module_Wires: BombManager is not assigned!");
            return;
        }

        if (bombManager.solveHistory.Count != 4)
        {
            Debug.LogError("Module_Wires: All four modules must be solved first!");
            return;
        }

        if (!BuildWireSequence())
            return;

        sequenceInitialized = true;
        puzzleResolved = false;
        currentCutIndex = 0;

        Debug.Log("Wire bay opened!");
        Debug.Log("Correct cutting sequence: " +
                  string.Join(" -> ", expectedSequence));
    }

    // Builds the correct sequence using BombManager.solveHistory.
    private bool BuildWireSequence()
    {
        expectedSequence.Clear();

        // Sort modules by completion order.
        List<ModuleSolveData> history =
            new List<ModuleSolveData>(bombManager.solveHistory);

        history.Sort((a, b) =>
            a.completionIndex.CompareTo(b.completionIndex));

        // Validate that all four modules have unique completion indices.
        HashSet<ModuleID> seenModules = new HashSet<ModuleID>();
        HashSet<int> seenIndices = new HashSet<int>();

        foreach (ModuleSolveData data in history)
        {
            if (!seenModules.Add(data.moduleID) ||
                !seenIndices.Add(data.completionIndex) ||
                data.completionIndex < 1 ||
                data.completionIndex > 4)
            {
                Debug.LogError("Invalid module solve history!");
                return false;
            }
        }

        if (seenModules.Count != 4 || seenIndices.Count != 4)
        {
            Debug.LogError("Incomplete module solve history!");
            return false;
        }

        // STEP 1: Build base sequence from completion order.
        foreach (ModuleSolveData data in history)
        {
            expectedSequence.Add(GetWireColor(data.moduleID));
        }

        Debug.Log("Base sequence: " + SequenceToString());

        // Retrieve key values by module ID.
        int simonValue = GetKeyValue(ModuleID.SimonSays);
        int keypadValue = GetKeyValue(ModuleID.SymbolKeypad);
        int memoryValue = GetKeyValue(ModuleID.Memory);
        int knobValue = GetKeyValue(ModuleID.RotaryKnob);

        // STEP 2: Apply modifiers IN ORDER.

        // Modifier 1: Simon odd -> swap first two wires.
        if (simonValue % 2 == 1)
        {
            WireColor temp = expectedSequence[0];
            expectedSequence[0] = expectedSequence[1];
            expectedSequence[1] = temp;

            Debug.Log("Simon modifier: Swapped first two wires.");
        }

        // Modifier 2: Keypad 4, 5, or 6 -> move last wire to front.
        if (keypadValue >= 4 && keypadValue <= 6)
        {
            int lastIndex = expectedSequence.Count - 1;
            WireColor lastWire = expectedSequence[lastIndex];

            expectedSequence.RemoveAt(lastIndex);
            expectedSequence.Insert(0, lastWire);

            Debug.Log("Keypad modifier: Moved last wire to front.");
        }

        // Modifier 3: Memory 0, 5, or 9 -> reverse sequence.
        if (memoryValue == 0 ||
            memoryValue == 5 ||
            memoryValue == 9)
        {
            expectedSequence.Reverse();

            Debug.Log("Memory modifier: Reversed sequence.");
        }

        Debug.Log("Modified primary sequence: " + SequenceToString());

        // STEP 3: Calculate master checksum.
        checksum = simonValue + keypadValue + memoryValue + knobValue;
        checksumRemainder = checksum % 3;

        Debug.Log("Master checksum: " + checksum);
        Debug.Log("Checksum remainder: " + checksumRemainder);

        // Resolve White wire.
        switch (checksumRemainder)
        {
            case 0:
                expectedSequence.Insert(0, WireColor.White);
                Debug.Log("WHITE must be cut FIRST.");
                break;

            case 1:
                expectedSequence.Add(WireColor.White);
                Debug.Log("WHITE must be cut LAST.");
                break;

            case 2:
                Debug.Log("WHITE must remain intact.");
                break;
        }

        Debug.Log("FINAL CUTTING SEQUENCE: " + SequenceToString());

        return true;
    }

    // Maps each module to its corresponding wire.
    private WireColor GetWireColor(ModuleID moduleID)
    {
        switch (moduleID)
        {
            case ModuleID.SimonSays:
                return WireColor.Red;

            case ModuleID.SymbolKeypad:
                return WireColor.Blue;

            case ModuleID.Memory:
                return WireColor.Yellow;

            case ModuleID.RotaryKnob:
                return WireColor.Green;

            default:
                throw new ArgumentOutOfRangeException(nameof(moduleID));
        }
    }

    // Retrieves a key value directly from solveHistory.
    private int GetKeyValue(ModuleID moduleID)
    {
        foreach (ModuleSolveData data in bombManager.solveHistory)
        {
            if (data.moduleID == moduleID)
                return data.keyValue;
        }

        throw new Exception("Missing key value for " + moduleID);
    }

    // Called whenever the player attempts to cut a wire.
    public void CutWire(WireColor wireColor)
    {
        Debug.Log("MODULE_WIRES RECEIVED CUT: " + wireColor);

        Debug.Log("Sequence initialized: " + sequenceInitialized);
        Debug.Log("Puzzle resolved: " + puzzleResolved);

        if (!sequenceInitialized)
        {
            Debug.LogError(
                "WIRE PUZZLE NOT INITIALIZED! OpenWireBay() was never called."
            );
            return;
        }

        if (puzzleResolved)
        {
            Debug.LogWarning("Puzzle already resolved!");
            return;
        }

        if (currentCutIndex >= expectedSequence.Count)
        {
            Debug.LogWarning("No more wires need to be cut.");
            return;
        }

        WireColor expectedWire = expectedSequence[currentCutIndex];

        Debug.Log("Player cut: " + wireColor);
        Debug.Log("Expected: " + expectedWire);

        if (wireColor != expectedWire)
        {
            Debug.LogWarning("WRONG WIRE! Registering strike.");

            bombManager.RegisterStrike();
            return;
        }

        Debug.Log("CORRECT WIRE!");

        currentCutIndex++;

        Debug.Log("Cut progress: " +
            currentCutIndex + "/" + expectedSequence.Count);

        if (currentCutIndex >= expectedSequence.Count)
        {
            puzzleResolved = true;

            Debug.Log("ALL REQUIRED WIRES CUT! BOMB DEFUSED!");

            bombManager.TriggerDefusal();
        }
        else
        {
            Debug.Log("Remaining wires: " +
                (expectedSequence.Count - currentCutIndex));
        }
    }

    private string SequenceToString()
    {
        return string.Join(" -> ", expectedSequence);
    }

    // Useful for displaying progress in the UI.
    public int GetCurrentCutIndex()
    {
        return currentCutIndex;
    }

    public int GetTotalRequiredCuts()
    {
        return expectedSequence.Count;
    }

    public bool IsPuzzleResolved()
    {
        return puzzleResolved;
    }
}
