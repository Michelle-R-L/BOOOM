using UnityEngine;

public class ScrewPanelController : MonoBehaviour
{
    [Header("Corner Screws (Assign ButtonGlow on each screw)")]
    [SerializeField] private ButtonGlow simonScrewGlow;   // Top-Left
    [SerializeField] private ButtonGlow symbolScrewGlow;  // Top-Right
    [SerializeField] private ButtonGlow memoryScrewGlow;  // Bottom-Left
    [SerializeField] private ButtonGlow knobScrewGlow;    // Bottom-Right

    [Header("Screw GameObjects (Must have Collider + Rigidbody)")]
    [SerializeField] private GameObject simonScrew;
    [SerializeField] private GameObject symbolScrew;
    [SerializeField] private GameObject memoryScrew;
    [SerializeField] private GameObject knobScrew;

    [Header("Access Panel (Must have Collider + Rigidbody)")]
    [SerializeField] private GameObject accessPanel;

    [Header("Screwdriver (Optional for Laptop Testing)")]
    [SerializeField] private GameObject screwdriver;
    [Tooltip("Check this when you want to require clicking/holding the screwdriver before unscrewing.")]
    [SerializeField] private bool requireScrewdriver = false;
    private bool hasScrewdriver = false;

    [Header("Audio (Optional)")]
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip unscrewSound;
    [SerializeField] private AudioClip panelDropSound;

    // Track state for each of the 4 screws: 0=Simon, 1=Symbol, 2=Memory, 3=Knob
    private bool[] screwUnlocked = new bool[4];
    private bool[] screwRemoved = new bool[4];
    private int removedCount = 0;

    [Header("Core References")]
    [SerializeField] private BombManager bombManager;

    [SerializeField] private Module_Wires wireManager;

    void Start()
    {
        if (bombManager != null)
            bombManager.onModuleSolved.AddListener(UnlockScrew);
        else
            Debug.LogWarning("ScrewPanelController: BombManager is not assigned!");
    }

    void OnDestroy()
    {
        if (bombManager != null)
            bombManager.onModuleSolved.RemoveListener(UnlockScrew);
    }

    void Awake()
    {
        if (audioSource == null)
            audioSource = GetComponentInParent<AudioSource>();

        // Ensure screws and panel start frozen in place (kinematic, no gravity)
        SetPhysicsFrozen(simonScrew, true);
        SetPhysicsFrozen(symbolScrew, true);
        SetPhysicsFrozen(memoryScrew, true);
        SetPhysicsFrozen(knobScrew, true);
        SetPhysicsFrozen(accessPanel, true);
        SetPhysicsFrozen(screwdriver, true);
    }

    /// <summary>
    /// Hook this to BombManager -> On Module Solved (ModuleID) using the Dynamic ModuleID option!
    /// </summary>
    public void UnlockScrew(ModuleID moduleID)
    {
        int index = (int)moduleID;
        if (index < 0 || index >= 4 || screwUnlocked[index]) return;

        screwUnlocked[index] = true;

        ButtonGlow glow = GetScrewGlow(moduleID);
        if (glow != null)
            glow.SetEmission(true);

        Debug.Log($"ScrewPanel: {moduleID} screw unlocked and glowing green!");
    }

    /// <summary>
    /// Call this from a BombButton on the screwdriver (or AR grab event) to pick it up / drop it.
    /// </summary>
    public void PickupScrewdriver()
    {
        hasScrewdriver = true;
        Debug.Log("ScrewPanel: Screwdriver acquired! You can now remove unlocked screws.");

        // Drop the screwdriver with gravity for your Unity test
        if (screwdriver != null)
        {
            screwdriver.transform.SetParent(null); // Unparent so it falls cleanly in world space
            SetPhysicsFrozen(screwdriver, false);
        }
    }

    // Hook these 4 methods to each screw's BombButton -> On Pressed () event
    public void TryRemoveSimonScrew() => TryRemoveScrew(0, simonScrew, simonScrewGlow);
    public void TryRemoveSymbolScrew() => TryRemoveScrew(1, symbolScrew, symbolScrewGlow);
    public void TryRemoveMemoryScrew() => TryRemoveScrew(2, memoryScrew, memoryScrewGlow);
    public void TryRemoveKnobScrew() => TryRemoveScrew(3, knobScrew, knobScrewGlow);

    private void TryRemoveScrew(int index, GameObject screwObj, ButtonGlow glow)
    {
        if (screwRemoved[index]) return;

        if (!screwUnlocked[index])
        {
            Debug.Log("ScrewPanel: This screw is still locked! Solve its puzzle first.");
            return;
        }

        if (requireScrewdriver && !hasScrewdriver)
        {
            Debug.Log("ScrewPanel: You need to click/hold the screwdriver first!");
            return;
        }

        screwRemoved[index] = true;
        removedCount++;

        if (glow != null)
            glow.SetEmission(false);

        if (audioSource != null && unscrewSound != null)
            audioSource.PlayOneShot(unscrewSound);

        if (screwObj != null)
        {
            screwObj.transform.SetParent(null);
            SetPhysicsFrozen(screwObj, false);
        }

        Debug.Log($"ScrewPanel: Screw removed ({removedCount}/4).");

        if (removedCount >= 4)
        {
            DropAccessPanel();
        }
    }

    private void DropAccessPanel()
    {
        Debug.Log("ScrewPanel: All 4 screws removed! Dropping access panel.");

        if (audioSource != null && panelDropSound != null)
            audioSource.PlayOneShot(panelDropSound);

        if (accessPanel != null)
        {
            accessPanel.transform.SetParent(null);
            SetPhysicsFrozen(accessPanel, false);
        }

        wireManager.OpenWireBay();
    }

    private void SetPhysicsFrozen(GameObject obj, bool frozen)
    {
        if (obj == null) return;

        Rigidbody rb = obj.GetComponent<Rigidbody>();
        if (rb == null) return;

        rb.isKinematic = frozen;
        rb.useGravity = !frozen;
    }

    private ButtonGlow GetScrewGlow(ModuleID moduleID) => moduleID switch
    {
        ModuleID.SimonSays => simonScrewGlow,
        ModuleID.SymbolKeypad => symbolScrewGlow,
        ModuleID.Memory => memoryScrewGlow,
        ModuleID.RotaryKnob => knobScrewGlow,
        _ => null
    };
}