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
            Instantiate(plates, spawnPoint.position, spawnPoint.rotation);
        }
    }

    public void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Syrup") && !isStuck)
        {
            SpawningPlates();
            syrupCount++;

            if (syrupCount >= maxSyrupCount)
            {
                isStuck = true;
                CancelInvoke(nameof(DesactiveButton));
                if (buttonStuckSound != null) buttonStuckSound.Play();
                if (stuckVisual != null) stuckVisual.StartStuckBlink();
            }
            else
            {
                if (buttonSound != null) buttonSound.Play();
                if (stuckVisual != null) stuckVisual.MaterialTurnOn();
                CancelInvoke(nameof(DesactiveButton));
                Invoke(nameof(DesactiveButton), 0.5f);
            }
        }

        if (other.CompareTag("Water") && isStuck)
        {
            if (buttonSound != null) buttonSound.Play();
            ResetButton();
        }
    }

    public void DesactiveButton()
    {
        if (!isStuck && stuckVisual != null)
        {
            stuckVisual.MaterialTurnOff();
        }
    }

    public void ResetButton()
    {
        CancelInvoke(nameof(DesactiveButton));
        syrupCount = 0;
        isStuck = false;
        if (stuckVisual != null) stuckVisual.MaterialTurnOff();
    }
}