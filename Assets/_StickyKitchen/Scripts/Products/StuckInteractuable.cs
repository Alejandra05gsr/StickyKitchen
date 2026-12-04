using System.Collections;
using UnityEngine;

public class StuckInteractuable : MonoBehaviour
{
    public Material offMat;
    public Material onMat;
    public Material stuckMat1;
    public Material stuckMat2;

    [Header("Opcional: dejar vacío para detectar automático")]
    public Renderer targetRenderer;
    [Tooltip("-1 cambia todos los materiales del objeto; 0 o 1 cambia solo ese índice")]
    public int materialIndex = -1;

    public float blinkDuration = 0.5f;

    private Renderer[] renderers;
    private Material[][] materials;
    private Coroutine blink;

    private void Awake()
    {
        renderers = targetRenderer != null ? new[] { targetRenderer } : GetComponentsInChildren<Renderer>();
        materials = new Material[renderers.Length][];

        for (int i = 0; i < renderers.Length; i++)
            materials[i] = renderers[i].sharedMaterials;

        ApplyMaterial(offMat);
    }

    private void OnDisable()
    {
        StopBlink();
    }

    public void MaterialTurnOn()
    {
        StopBlink();
        ApplyMaterial(onMat);
    }

    public void MaterialTurnOff()
    {
        StopBlink();
        ApplyMaterial(offMat);
    }

    public void StartStuckBlink()
    {
        StopBlink();
        ApplyMaterial(stuckMat1);
        if (isActiveAndEnabled && stuckMat1 != null) blink = StartCoroutine(Blink());
    }

    private IEnumerator Blink()
    {
        WaitForSeconds interval = new WaitForSeconds(Mathf.Max(0.05f, blinkDuration));
        while (true)
        {
            yield return interval;
            ApplyMaterial(stuckMat2 != null ? stuckMat2 : offMat);
            yield return interval;
            ApplyMaterial(stuckMat1);
        }
    }

    private void ApplyMaterial(Material material)
    {
        if (material == null) return;

        for (int i = 0; i < renderers.Length; i++)
        {
            if (renderers[i] == null) continue;

            Material[] slots = materials[i];
            for (int j = 0; j < slots.Length; j++)
            {
                if (materialIndex == -1 || materialIndex == j) slots[j] = material;
            }

            renderers[i].sharedMaterials = slots;
        }
    }

    private void StopBlink()
    {
        if (blink == null) return;
        StopCoroutine(blink);
        blink = null;
    }
}
