using UnityEngine;

public class Button : MonoBehaviour
{
    public GameObject[] objectMove;
    public int syrupCount = 0;
    public int maxSyrupCount = 3;
    public float activeDuration = 1.0f;

    public bool isStuck = false;
    private StuckInteractuable stuckVisual;

    public AudioSource buttonSound;
    public AudioSource buttonStuckSound;

    public AudioSource leverSound;
    public AudioSource leverStuckSound;

    void Start()
    {
        stuckVisual = GetComponent<StuckInteractuable>();
        syrupCount = 0;
        isStuck = false;
    }

    public void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Syrup") && !isStuck)
        {
            syrupCount++;

            foreach (GameObject obj in objectMove)
            {
                if (obj != null) obj.GetComponent<ObjectMove>()?.StartMoving();
            }

            if (syrupCount >= maxSyrupCount)
            {
                isStuck = true;
                CancelInvoke(nameof(TurnOffIfNotStuck));

                if (CompareTag("Button"))
                {
                    if (buttonStuckSound != null) buttonStuckSound.Play();
                }
                else
                {
                    if (leverStuckSound != null) leverStuckSound.Play();
                }

                if (stuckVisual != null) stuckVisual.StartStuckBlink();
            }
            else
            {
                if (CompareTag("Button"))
                {
                    if (buttonSound != null) buttonSound.Play();
                }
                else
                {
                    if (leverSound != null) leverSound.Play();
                }

                if (stuckVisual != null) stuckVisual.MaterialTurnOn();
                CancelInvoke(nameof(TurnOffIfNotStuck));
                Invoke(nameof(TurnOffIfNotStuck), activeDuration);
            }
        }

        if (other.CompareTag("Water") && isStuck)
        {
            ResetButton();
        }
    }

    private void TurnOffIfNotStuck()
    {
        if (!isStuck && stuckVisual != null)
        {
            stuckVisual.MaterialTurnOff();
        }
    }

    public void ResetButton()
    {
        CancelInvoke(nameof(TurnOffIfNotStuck));
        syrupCount = 0;
        isStuck = false;
        if (stuckVisual != null) stuckVisual.MaterialTurnOff();
    }
}