using System.Collections;
using UnityEngine;

public class TutorialBoard : MonoBehaviour
{
    [Header("Letreros del Pizarrón (15 en orden)")]
    public GameObject[] stepPanels;

    [Header("UI Opcional")]
    public GameObject skipButtonUI;

    [Header("Ajustes")]
    public float delayBetweenSteps = 1.2f;
    public KeyCode skipKey = KeyCode.Tab;

    [Header("Sonido")]
    public AudioSource boardSound;

    private int currentStep = 0;
    private bool isTransitioning = false;
    private int spacePressCount = 0;
    private float spaceTimer = 0f;

    public int CurrentStep => currentStep;
    public bool IsTutorialActive => gameObject.activeInHierarchy && currentStep < stepPanels.Length;

    void Start()
    {
        for (int i = 0; i < stepPanels.Length; i++)
        {
            if (stepPanels[i] != null)
                stepPanels[i].SetActive(i == 0);
        }

        if (skipButtonUI != null)
            skipButtonUI.SetActive(stepPanels.Length > 0);

        if (stepPanels.Length > 0)
            PlayBoardSound();
    }

    void Update()
    {
        if (!IsTutorialActive) return;

        if (Input.GetKeyDown(skipKey))
        {
            SkipTutorial();
            return;
        }

        if (isTransitioning) return;

        switch (currentStep)
        {
            case 0: // 1. Observar con el mouse
                if (Mathf.Abs(Input.GetAxis("Mouse X")) > 0.1f || Mathf.Abs(Input.GetAxis("Mouse Y")) > 0.1f)
                    AdvanceStep();
                break;

            case 1: // 2. Moverse con WASD
                if (Input.GetKeyDown(KeyCode.W) || Input.GetKeyDown(KeyCode.A) ||
                    Input.GetKeyDown(KeyCode.S) || Input.GetKeyDown(KeyCode.D))
                    AdvanceStep();
                break;

            case 2: // 3. Saltar con Espacio
                if (Input.GetKeyDown(KeyCode.Space))
                    AdvanceStep();
                break;

            case 3: // 4. Dash con Shift Izquierdo
                if (Input.GetKeyDown(KeyCode.LeftShift))
                    AdvanceStep();
                break;

            case 4: // 5. Doble salto (dos veces Espacio)
                if (Input.GetKeyDown(KeyCode.Space))
                {
                    spacePressCount++;
                    spaceTimer = 0.8f;
                    if (spacePressCount >= 2)
                    {
                        spacePressCount = 0;
                        AdvanceStep();
                    }
                }
                if (spaceTimer > 0f)
                {
                    spaceTimer -= Time.deltaTime;
                    if (spaceTimer <= 0f) spacePressCount = 0;
                }
                break;
        }
    }

    public void CompleteStep(int stepIndex)
    {
        if (isTransitioning || currentStep != stepIndex) return;
        AdvanceStep();
    }

    public void SkipTutorial()
    {
        StopAllCoroutines();
        isTransitioning = false;

        for (int i = 0; i < stepPanels.Length; i++)
        {
            if (stepPanels[i] != null)
                stepPanels[i].SetActive(false);
        }

        currentStep = stepPanels.Length;

        if (skipButtonUI != null)
            skipButtonUI.SetActive(false);
    }

    private void PlayBoardSound()
    {
        if (boardSound == null) return;

        boardSound.spatialBlend = 0f; // Fuerza sonido 2D para que se escuche en todo el nivel
        if (boardSound.clip != null)
            boardSound.PlayOneShot(boardSound.clip);
        else
            boardSound.Play();
    }

    private void AdvanceStep()
    {
        StartCoroutine(SwitchStepRoutine());
    }

    private IEnumerator SwitchStepRoutine()
    {
        isTransitioning = true;

        yield return new WaitForSeconds(delayBetweenSteps);

        if (currentStep < stepPanels.Length && stepPanels[currentStep] != null)
            stepPanels[currentStep].SetActive(false);

        currentStep++;

        if (currentStep < stepPanels.Length && stepPanels[currentStep] != null)
        {
            stepPanels[currentStep].SetActive(true);
            PlayBoardSound();
        }
        else if (skipButtonUI != null)
        {
            skipButtonUI.SetActive(false);
        }

        isTransitioning = false;
    }
}