using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

[RequireComponent(typeof(XRGrabInteractable))]
public class RotaryKnobGrab : MonoBehaviour
{
    [Header("Reference to Module Script")]
    [SerializeField] private RotaryKnobPuzzle rotaryKnobPuzzle;

    [Header("Twist Settings")]
    [Tooltip("Match the same local axis used in RotaryKnobPuzzle (usually Y or Z).")]
    [SerializeField] private Vector3 knobLocalAxis = Vector3.up;
    [SerializeField] private bool invertTwist = false;

    [Header("Haptics (Per 30° Notch)")]
    [SerializeField] private float hapticAmplitude = 0.25f;
    [SerializeField] private float hapticDuration = 0.03f;

    private XRGrabInteractable grabInteractable;
    private IXRSelectInteractor activeInteractor;
    private Transform interactorTransform;

    private Quaternion startControllerRotation;
    private float startKnobAngle;
    private int lastClockIndex = 0;

    void Awake()
    {
        grabInteractable = GetComponent<XRGrabInteractable>();

        // Keep the knob bolted to the bomb while grabbed
        grabInteractable.trackPosition = false;
        grabInteractable.trackRotation = false;

        grabInteractable.selectEntered.AddListener(OnGrabbed);
        grabInteractable.selectExited.AddListener(OnReleased);
    }

    void OnDestroy()
    {
        if (grabInteractable == null) return;
        grabInteractable.selectEntered.RemoveListener(OnGrabbed);
        grabInteractable.selectExited.RemoveListener(OnReleased);
    }

    private void OnGrabbed(SelectEnterEventArgs args)
    {
        activeInteractor = args.interactorObject;
        interactorTransform = activeInteractor.GetAttachTransform(grabInteractable);
        startControllerRotation = interactorTransform.rotation;

        if (rotaryKnobPuzzle != null)
        {
            lastClockIndex = rotaryKnobPuzzle.GetCurrentClockIndex();
            startKnobAngle = lastClockIndex * 30f;
        }
    }

    private void OnReleased(SelectExitEventArgs args)
    {
        activeInteractor = null;
        interactorTransform = null;

        // Snap cleanly to the nearest 30-degree clock position on release
        if (rotaryKnobPuzzle != null)
            rotaryKnobPuzzle.SetClockIndex(lastClockIndex, playClick: false);
    }

    void Update()
    {
        if (activeInteractor == null || interactorTransform == null || rotaryKnobPuzzle == null)
            return;

        Vector3 worldKnobAxis = transform.TransformDirection(knobLocalAxis).normalized;
        Quaternion deltaRot = interactorTransform.rotation * Quaternion.Inverse(startControllerRotation);
        deltaRot.ToAngleAxis(out float angle, out Vector3 axis);

        if (angle > 180f) angle -= 360f;
        float twistAngle = angle * Vector3.Dot(axis, worldKnobAxis);
        if (invertTwist) twistAngle = -twistAngle;

        float rawAngle = startKnobAngle + twistAngle;
        int newClockIndex = Mathf.RoundToInt(Mathf.Repeat(rawAngle / 30f, 12f)) % 12;

        rotaryKnobPuzzle.SetRawAngle(rawAngle);

        if (newClockIndex != lastClockIndex)
        {
            lastClockIndex = newClockIndex;
            rotaryKnobPuzzle.SetClockIndex(newClockIndex, playClick: true);

            if (activeInteractor is XRBaseInputInteractor inputInteractor)
                inputInteractor.SendHapticImpulse(hapticAmplitude, hapticDuration);
        }
    }
}