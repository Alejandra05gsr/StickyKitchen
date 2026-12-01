using UnityEngine;

//Mueve palanca y llama la funcion de cocinar del horno
public class OvenLever : MonoBehaviour
{
    public GameObject[] objectMove;
    public int syrupCount = 0;
    public int maxSyrupCount = 3;

    public bool isStuck = false;
    private StuckInteractuable stuckVisual;

    void Start()
    {
        stuckVisual = GetComponent<StuckInteractuable>();
        syrupCount = 0;
        isStuck = false;
    }

    public void OnTriggerEnter(Collider other)
    {
        if ((other.CompareTag("Syrup")) && !isStuck)
        {
            foreach (GameObject obj in objectMove)
            {
                if (obj != null) obj.GetComponent<ObjectMove>()?.StartMoving();
            }

            GetComponent<OvenFood>()?.InteractOven();
            syrupCount++;

            if (syrupCount >= maxSyrupCount)
            {
                isStuck = true;
                stuckVisual.StartStuckBlink();
            }
            else
            {
                stuckVisual.MaterialTurnOn();
            }

        }

        if (other.CompareTag("Water") && (isStuck))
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