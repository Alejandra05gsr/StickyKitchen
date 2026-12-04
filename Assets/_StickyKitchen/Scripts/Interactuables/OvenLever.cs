using UnityEngine;

public class OvenLever : MonoBehaviour
{
    public GameObject[] objectMove;
    public int syrupCount = 0;
    public int maxSyrupCount = 3;

    public bool isStuck = false;
    private StuckInteractuable stuckVisual;
    private OvenFood ovenFood;

    public AudioSource leverSound;
    public AudioSource leverStuckSound;

    void Start()
    {
        stuckVisual = GetComponent<StuckInteractuable>();
        ovenFood = GetComponent<OvenFood>();
        syrupCount = 0;
        isStuck = false;
    }

    public void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Syrup") && !isStuck)
        {
            // Si aún hay un postre en el horno sin recoger, no acciona la palanca
            if (ovenFood != null && ovenFood.currentBaked != null) return;

            foreach (GameObject obj in objectMove)
            {
                if (obj != null) obj.GetComponent<ObjectMove>()?.StartMoving();
            }

            if (ovenFood != null) ovenFood.InteractOven();
            syrupCount++;

            if (syrupCount >= maxSyrupCount)
            {
                isStuck = true;
                if (leverStuckSound != null) leverStuckSound.Play();
                stuckVisual.StartStuckBlink();
            }
            else
            {
                if (leverSound != null) leverSound.Play();
                stuckVisual.MaterialTurnOn();
            }
        }

        if (other.CompareTag("Water") && isStuck)
        {
            ResetButton();
        }
    }

    public void ResetButton()
    {
        syrupCount = 0;
        isStuck = false;
        stuckVisual.MaterialTurnOff();
    }
}