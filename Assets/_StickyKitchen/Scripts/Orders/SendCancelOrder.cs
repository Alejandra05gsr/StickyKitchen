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
        // Si toca JARABE (tag "Interactuable" o "Syrup") y NO está atascado
        if ((other.CompareTag("Syrup")) && !isStuck)
        {
            Invoke("SendOrder", 1.5f);

            syrupCount++;

            foreach (GameObject obj in objectMove)
            {
                if (obj != null) obj.GetComponent<ObjectMove>()?.StartMoving();
            }


            if (syrupCount > maxSyrupCount)
            {
                isStuck = true;
                buttonStuckSound.Play();
                stuckVisual.StartStuckBlink();
            }
            else
            {
                buttonSound.Play();
                stuckVisual.MaterialTurnOn();
                Invoke("BellSound", 0.5f);
            }


        }

        // Si toca AGUA (tag "Water") mientras está atascado (o encendido), se restablece
        if (other.CompareTag("Water") && (isStuck))
        {
            ResetButton();
        }


    }



    public void SendOrder()
    {
        stuckVisual.MaterialTurnOff();
        startOrder.GetComponent<StartOrder>().VerifyDelivery();
    }


    public void ResetButton()
    {
        syrupCount = 0;
        isStuck = false;
        stuckVisual.MaterialTurnOff();
        Debug.Log("Botón limpiado con agua y restablecido");
    }
}
