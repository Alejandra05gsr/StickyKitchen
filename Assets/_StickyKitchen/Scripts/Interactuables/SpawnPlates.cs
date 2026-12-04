using UnityEngine;

public class SpawnPlates : MonoBehaviour
{
    public GameObject plates;
    public Transform spawnPoint;

    public int syrupCount = 0;
    public int maxSyrupCount = 3;

    public bool isStuck = false;
    private StuckInteractuable stuckVisual;

    public AudioSource buttonSound;
    public AudioSource buttonStuckSound;

    void Start()
    {
        stuckVisual = GetComponent<StuckInteractuable>();
        syrupCount = 0;
        isStuck = false;
    }

    public void SpawningPlates()
    {
        if (plates != null && spawnPoint != null)
        {
            ButtonActive();
            Instantiate(plates, spawnPoint.position, spawnPoint.rotation);
            if (syrupCount >= maxSyrupCount)
            {
                Invoke("DesactiveButton", 0.5f);
            }

        }
    }

    public void OnTriggerEnter(Collider other)
    {
        if ((other.CompareTag("Syrup")) && !isStuck)
        {

            SpawningPlates();
            syrupCount++;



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
            }
        }

        if (other.CompareTag("Water") && (isStuck))
        {
            buttonSound.Play();
            ResetButton();
        }


    }

    public void ButtonActive()
    {
        stuckVisual.MaterialTurnOn();
    }

    public void DesactiveButton()
    {
        stuckVisual.MaterialTurnOff();
    }


    public void ResetButton()
    {
        syrupCount = 0;
        isStuck = false;
        stuckVisual.MaterialTurnOff();
    }
}