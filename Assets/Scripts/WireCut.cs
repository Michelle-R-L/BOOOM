
using UnityEngine;
using System.Collections;
using UnityEngine.InputSystem;

public class WireCut : MonoBehaviour
{

    [Header("Wire Puzzle References")]
    [SerializeField] private Module_Wires wireManager;
    [SerializeField] private WireColor wireColor;

    public Renderer originalRenderer;
    public GameObject leftSegment;
    public GameObject rightSegment;
    public ParticleSystem wireSparks;

    public float snapDistance = 0.15f;
    public float snapDuration = 0.25f;

    private bool isCut = false;

    private Vector3 leftStart;
    private Vector3 rightStart;

    void Start()
    {
        leftSegment.SetActive(false);
        rightSegment.SetActive(false);

        leftStart = leftSegment.transform.localPosition;
        rightStart = rightSegment.transform.localPosition;
    }

    void Update()
    {
        if (isCut) return;

        // Detect mouse click OR controller button press
        bool pressed = false;

        // Mouse
        if (Mouse.current != null &&
            Mouse.current.leftButton.wasPressedThisFrame)
        {
            pressed = true;
        }

        // Xbox / PlayStation controller
        if (Gamepad.current != null &&
            Gamepad.current.rightTrigger.wasPressedThisFrame)
        {
            pressed = true;
        }

        // Keyboard (E key)
        if (Keyboard.current != null &&
            Keyboard.current.eKey.wasPressedThisFrame)
        {
            pressed = true;
        }

        if (pressed)
        {
            Ray ray;

            if (Mouse.current != null &&
                Mouse.current.leftButton.wasPressedThisFrame)
            {
                ray = Camera.main.ScreenPointToRay(
                    Mouse.current.position.ReadValue()
                );
            }
            else
            {
                // Controller: aim at the center of the screen
                ray = Camera.main.ViewportPointToRay(
                    new Vector3(0.5f, 0.5f, 0f)
                );
            }

            RaycastHit hit;

            if (Physics.Raycast(ray, out hit, 1000f))
            {
                if (hit.collider.transform == transform ||
                    hit.collider.transform.IsChildOf(transform))
                {
                    CutWire();
                }
            }
        }
    }

    void CutWire()
    {
        if (isCut) return;

        isCut = true;

        Debug.Log("WIRE CUT!");

        originalRenderer.enabled = false;

        leftSegment.SetActive(true);
        rightSegment.SetActive(true);

        wireSparks.Play();

        StartCoroutine(SnapWire());
    }

    IEnumerator SnapWire()
    {
        float elapsed = 0f;

        Vector3 leftEnd = leftStart + Vector3.down * snapDistance;
        Vector3 rightEnd = rightStart + Vector3.up * snapDistance;

        while (elapsed < snapDuration)
        {
            elapsed += Time.deltaTime;

            float t = Mathf.Clamp01(elapsed / snapDuration);
            float easedT = 1f - Mathf.Pow(1f - t, 3f);

            leftSegment.transform.localPosition =
                Vector3.Lerp(leftStart, leftEnd, easedT);

            rightSegment.transform.localPosition =
                Vector3.Lerp(rightStart, rightEnd, easedT);

            yield return null;
        }

        leftSegment.transform.localPosition = leftEnd;
        rightSegment.transform.localPosition = rightEnd;

        Debug.Log("Wire successfully cut!");
        Debug.Log("This wire's assigned color is: " + wireColor);

        if (wireManager != null)
        {
            wireManager.CutWire(wireColor);
        }
        else
        {
            Debug.LogError("WireCut: Module_Wires is not assigned!");
        }
    }
}
