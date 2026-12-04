using UnityEngine;
using DG.Tweening;

public class StuckInteractuable : MonoBehaviour
{
    public Material offMat;
    public Material onMat;
    public Material stuckMat1;
    public Material stuckMat2;

    [Header("Tiempos de Fade (DOTween)")]
    public float fadeDuration = 0.4f;
    public float blinkDuration = 0.5f;

    private Renderer rend;
    private Tween currentTween;


    void Awake()
    {
        rend = GetComponent<Renderer>();
    }

    void Start()
    {
        rend.material = new Material(offMat);
    }

    public void MaterialTurnOff()
    {
        FadeToMaterial(offMat);
    }

    public void MaterialTurnOn()
    {
        Debug.Log("Interactuable On");
        FadeToMaterial(onMat);
    }

    public void StartStuckBlink()
    {
        StopCurrentTween();

        // Copiamos texturas de stuckMat1 y hacemos fade a su color
        if (stuckMat1.mainTexture != null) rend.material.mainTexture = stuckMat1.mainTexture;

        currentTween = rend.material.DOColor(stuckMat1.color, fadeDuration).OnComplete(() =>
        {
            // Al llegar a stuckMat1, parpadea en bucle hacia el color de stuckMat2
            currentTween = rend.material.DOColor(stuckMat2.color, blinkDuration)
                .SetLoops(-1, LoopType.Yoyo)
                .SetEase(Ease.InOutSine);
        });
    }

    private void FadeToMaterial(Material targetMat)
    {
        StopCurrentTween();

        if (targetMat.mainTexture != null)
        {
            rend.material.mainTexture = targetMat.mainTexture;
        }

        currentTween = rend.material.DOColor(targetMat.color, fadeDuration);
    }

    private void StopCurrentTween()
    {
        if (currentTween != null && currentTween.IsActive())
        {
            currentTween.Kill();
        }
    }
}