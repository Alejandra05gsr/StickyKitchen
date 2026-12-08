using UnityEngine;
using TMPro;

public class FPSMonitor : MonoBehaviour
{
    public TextMeshProUGUI fpsText;
    public float intervaloActualizacion = 0.2f;

    private float tiempoAcumulado;
    private int frames;
    private float fpsActual;
    private float fpsMinimo = float.MaxValue;

    void Update()
    {
        // Presiona R para reiniciar el registro de FPS mínimos antes de disparar
        if (Input.GetKeyDown(KeyCode.R))
        {
            fpsMinimo = float.MaxValue;
        }

        float dt = Time.unscaledDeltaTime;
        float fpsInstante = 1f / dt;

        if (fpsInstante < fpsMinimo && Time.timeSinceLevelLoad > 1f)
        {
            fpsMinimo = fpsInstante;
        }

        tiempoAcumulado += dt;
        frames++;

        if (tiempoAcumulado >= intervaloActualizacion)
        {
            fpsActual = frames / tiempoAcumulado;
            fpsText.text = $"FPS: {fpsActual:F0}\nMin: {fpsMinimo:F0}";

            tiempoAcumulado = 0f;
            frames = 0;
        }
    }
}