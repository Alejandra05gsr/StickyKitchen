using UnityEngine;

public class SendCancelOrder : MonoBehaviour
{
    public GameObject[] objectMove;
    public int syrupCount = 0;
    public int maxSyrupCount = 3;

    public bool isStuck = false;
    private StuckInteractuable stuckVisual;
    public GameObject startOrder;

    public AudioSource buttonSound;
    public AudioSource buttonStuckSound;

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
            Invoke(nameof(SendOrder), 1.5f);
            syrupCount++;

            foreach (GameObject obj in objectMove)
            {
                if (obj != null) obj.GetComponent<ObjectMove>()?.StartMoving();
            }

            if (syrupCount >= maxSyrupCount)
            {
                isStuck = true;
                if (buttonStuckSound != null) buttonStuckSound.Play();
                if (stuckVisual != null) stuckVisual.StartStuckBlink();
            }
            else
            {
                if (buttonSound != null) buttonSound.Play();
                if (stuckVisual != null) stuckVisual.MaterialTurnOn();
                Invoke("BellSound", 0.5f);
            }
        }

        if (other.CompareTag("Water") && isStuck)
        {
            ResetButton();
        }
    }

    public void SendOrder()
    {
        if (!isStuck && stuckVisual != null)
        {
            stuckVisual.MaterialTurnOff();
        }

        if (startOrder != null)
        {
            startOrder.GetComponent<StartOrder>()?.VerifyDelivery();
        }
    }

    public void ResetButton()
    {
        syrupCount = 0;
        isStuck = false;
        if (stuckVisual != null) stuckVisual.MaterialTurnOff();
    }
}