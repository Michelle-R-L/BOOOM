using UnityEngine;

public class ButtonGlow : MonoBehaviour
{
    [SerializeField] private Renderer targetRenderer;

    private Material buttonMaterial;
    private Color savedEmissionColor;

    void Awake()
    {
        if (targetRenderer == null)
            targetRenderer = GetComponent<Renderer>();

        // Creates a unique material instance for this button
        buttonMaterial = targetRenderer.material;

        // Read and save the exact Emission Color you set in the Inspector
        savedEmissionColor = buttonMaterial.GetColor("_EmissionColor");

        // Start turned off
        SetEmission(false);
    }

    public void SetEmission(bool isOn)
    {
        if (isOn)
        {
            buttonMaterial.EnableKeyword("_EMISSION");
            buttonMaterial.SetColor("_EmissionColor", savedEmissionColor);
        }
        else
        {
            buttonMaterial.DisableKeyword("_EMISSION");
            buttonMaterial.SetColor("_EmissionColor", Color.black);
        }
    }
}