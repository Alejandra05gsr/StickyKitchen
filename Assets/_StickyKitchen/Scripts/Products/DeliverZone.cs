using UnityEngine;

public class DeliverZone : MonoBehaviour
{
    public Transform deliverZone;
    public GameObject prefabPlate;
    public GameObject prefabFood;
    public AudioSource putPlate;

    public void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Plate") && prefabPlate != null && !prefabPlate.activeInHierarchy)
        {
            prefabPlate.SetActive(true);
            if (putPlate != null) putPlate.Play();
            Destroy(other.gameObject);
        }

        if ((other.CompareTag("Food") || other.CompareTag("Muffin") || other.CompareTag("Cookies"))
            && prefabFood != null && !prefabFood.activeInHierarchy)
        {
            prefabFood.SetActive(true);
            Destroy(other.gameObject);
        }
    }

    public void DeliverFood()
    {
        if (prefabFood != null) prefabFood.SetActive(false);
        if (prefabPlate != null) prefabPlate.SetActive(false);
    }
}