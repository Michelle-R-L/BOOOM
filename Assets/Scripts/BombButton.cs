using System.Collections;
using UnityEngine;
using UnityEngine.Events;

public class BombButton : MonoBehaviour
{
    [Header("Movement Settings")]
    [Tooltip("Direction the button moves when pressed in local space. (Try 0, -1, 0 or 0, 0, -1 depending on SolidWorks export axis)")]
    public Vector3 pressAxis = Vector3.down;

    [Tooltip("Distance to move in local units.")]
    public float pressDepth = 0.0001f;

    [Tooltip("How fast the button moves down and back up (in seconds).")]
    public float pressDuration = 0.1f;

    [Header("Audio (Optional)")]
    private AudioSource audioSource;
    public AudioClip clickSound;

    [Header("Events")]
    public UnityEvent onPressed;

    private Vector3 restLocalPosition;
    private bool isAnimating = false;

    void Awake()
    {
        //Debug.Log("BombButton: AWAKE RUNNING on " + gameObject.name);
        restLocalPosition = transform.localPosition;
        audioSource = GetComponentInParent<AudioSource>();
        //Debug.Log("audioSource: " + audioSource);
    }

    // Call this from your AR tap/raycast script or XR Interaction Toolkit
    public void Press()
    {
        //Debug.Log("pressed");
        if (isAnimating) return;

        if (audioSource != null && clickSound != null)
        {
            //Debug.Log("Playing click sound");
            audioSource.PlayOneShot(clickSound);
        }

        onPressed?.Invoke();
        StartCoroutine(AnimatePress());
    }

    // Lets you test by clicking the button with your mouse in the Unity Editor
    private void OnMouseDown()
    {
        Press();
    }

    private IEnumerator AnimatePress()
    {
        isAnimating = true;

        Vector3 pressedPosition = restLocalPosition - (pressAxis.normalized * pressDepth);
        float halfDuration = pressDuration * 0.5f;

        // Move down
        float elapsed = 0f;
        while (elapsed < halfDuration)
        {
            elapsed += Time.deltaTime;
            transform.localPosition = Vector3.Lerp(restLocalPosition, pressedPosition, elapsed / halfDuration);
            yield return null;
        }
        transform.localPosition = pressedPosition;

        // Move back up
        elapsed = 0f;
        while (elapsed < halfDuration)
        {
            elapsed += Time.deltaTime;
            transform.localPosition = Vector3.Lerp(pressedPosition, restLocalPosition, elapsed / halfDuration);
            yield return null;
        }
        transform.localPosition = restLocalPosition;

        isAnimating = false;
    }


}