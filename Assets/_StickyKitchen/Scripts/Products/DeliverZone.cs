using UnityEngine;

public class DeliverZone : MonoBehaviour
{
    [Header("Tutorial")]
    public TutorialBoard tutorial;

    public Transform deliverZone;
    public GameObject prefabPlate;
    public GameObject prefabMuffin;
    public GameObject prefabCookies;
    public AudioSource putPlate;

    public void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Plate") && prefabPlate != null && !prefabPlate.activeInHierarchy)
        {
            prefabPlate.SetActive(true);
            if (putPlate != null) putPlate.Play();
            Destroy(other.gameObject);
        }

        if ((other.CompareTag("Muffin"))
            && prefabMuffin != null && !prefabMuffin.activeInHierarchy)
        {
            prefabMuffin.SetActive(true);
            Destroy(other.gameObject);
        }
        else if ((other.CompareTag("Cookies"))
            && prefabCookies != null && !prefabCookies.activeInHierarchy)
        {
            prefabCookies.SetActive(true);
            Destroy(other.gameObject);
        }
    }

    public void DeliverFood()
    {
        if (prefabMuffin != null) prefabMuffin.SetActive(false);
        if (prefabCookies != null) prefabCookies.SetActive(false);
        if (prefabPlate != null) prefabPlate.SetActive(false);

        tutorial?.CompleteStep(14); // Completa paso 14 (Emplatar y entregar orden)
    }
}