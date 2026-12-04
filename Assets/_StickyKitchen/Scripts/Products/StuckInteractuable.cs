using System.Collections.Generic;
using UnityEngine;
using DG.Tweening;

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

    [Header("Tiempos de Fade (DOTween)")]
    public float fadeDuration = 0.4f;
    public float blinkDuration = 0.5f;

    private List<Material> instancedMaterials = new List<Material>();
    private List<Tween> activeTweens = new List<Tween>();

    void Awake()
    {
        if (offMat == null) return;

        Renderer[] renderers = targetRenderer != null
            ? new Renderer[] { targetRenderer }
            : GetComponentsInChildren<Renderer>();

        foreach (Renderer r in renderers)
        {
            Material[] mats = r.materials;
            for (int i = 0; i < mats.Length; i++)
            {
                if (materialIndex == -1 || materialIndex == i)
                {
                    mats[i] = new Material(offMat);
                    instancedMaterials.Add(mats[i]);
                }
            }
            r.materials = mats;
        }
    }

    public void MaterialTurnOff()
    {
        FadeToMaterial(offMat);
    }

    public void MaterialTurnOn()
    {
        FadeToMaterial(onMat);
    }

    public void StartStuckBlink()
    {
        if (instancedMaterials.Count == 0 || stuckMat1 == null || stuckMat2 == null) return;
        StopAllTweens();

        Color c1 = GetMaterialColor(stuckMat1);
        Color c2 = GetMaterialColor(stuckMat2);

        foreach (Material mat in instancedMaterials)
        {
            if (stuckMat1.mainTexture != null) mat.mainTexture = stuckMat1.mainTexture;

            Tween t = TweenColor(mat, c1, fadeDuration).OnComplete(() =>
            {
                Tween blink = TweenColor(mat, c2, blinkDuration)
                    .SetLoops(-1, LoopType.Yoyo)
                    .SetEase(Ease.InOutSine);
                activeTweens.Add(blink);
            });
            activeTweens.Add(t);
        }
    }

    private void FadeToMaterial(Material targetMat)
    {
        if (instancedMaterials.Count == 0 || targetMat == null) return;
        StopAllTweens();

        Color targetColor = GetMaterialColor(targetMat);

        foreach (Material mat in instancedMaterials)
        {
            if (targetMat.mainTexture != null) mat.mainTexture = targetMat.mainTexture;
            activeTweens.Add(TweenColor(mat, targetColor, fadeDuration));
        }
    }

    private Color GetMaterialColor(Material mat)
    {
        if (mat.HasProperty("_BaseColor")) return mat.GetColor("_BaseColor");
        if (mat.HasProperty("_Color")) return mat.GetColor("_Color");
        return Color.white;
    }

    private Tween TweenColor(Material mat, Color color, float duration)
    {
        if (mat.HasProperty("_BaseColor"))
            return mat.DOColor(color, "_BaseColor", duration);
        return mat.DOColor(color, duration);
    }

    private void StopAllTweens()
    {
        foreach (Tween t in activeTweens)
        {
            if (t != null && t.IsActive()) t.Kill();
        }
        activeTweens.Clear();
    }
}