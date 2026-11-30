using TMPro;
using UnityEngine;

public class GrabProduct : MonoBehaviour
{
    public Transform playerGrabTransform;
    public GameObject productGrabbed;
    private GameObject nearbyProduct;

    [Header("Textos de UI")]
    public TextMeshProUGUI grabText;
    public TextMeshProUGUI dropText;
    public GameObject takeOrderText;

    private int idGrabbedProduct;
    private bool isNearOven = false;

    [Header("Referencias del Sistema")]
    public OrderManager orderManager;
    public Tray tray;

    [Header("Sonidos al agarrar")]
    public AudioSource grabPlate, grabFlour, grabEggs, grabSugar, grabButter, grabChocolate, grabHoney, grabMuffin, grabCookies;

    void Update()
    {
        // Si el objeto en mano o el cercano fue apagado al entregarlo, limpiamos todo
        if (productGrabbed != null && !productGrabbed.activeInHierarchy)
        {
            ClearHand();
        }

        if (nearbyProduct != null && !nearbyProduct.activeInHierarchy)
        {
            nearbyProduct = null;
            if (grabText != null) grabText.gameObject.SetActive(false);
        }

        if (Input.GetKeyDown(KeyCode.F))
        {
            if (productGrabbed == null && nearbyProduct != null)
            {
                Grab(nearbyProduct);
            }
            else if (productGrabbed != null)
            {
                if (isNearOven && IsIngredient(productGrabbed))
                {
                    DeliverProduct();
                }
                else
                {
                    Drop();
                }
            }
        }
    }

    public void ClearHand()
    {
        productGrabbed = null;
        nearbyProduct = null;
        if (grabText != null) grabText.gameObject.SetActive(false);
        if (dropText != null) dropText.gameObject.SetActive(false);
    }

    private bool IsIngredient(GameObject obj)
    {
        switch (obj.tag)
        {
            case "Flour":
            case "Butter":
            case "Eggs":
            case "Honey":
            case "Chocolate":
            case "Sugar":
                return true;
            default:
                return false;
        }
    }

    private int GetIngredientIndexByTag(string productTag)
    {
        switch (productTag)
        {
            case "Flour": return 0;
            case "Butter": return 1;
            case "Eggs": return 2;
            case "Honey": return 3;
            case "Chocolate": return 4;
            case "Sugar": return 5;
            default: return -1;
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Bowl"))
        {
            isNearOven = true;
            return;
        }

        if (other.gameObject.layer == 11 && productGrabbed == null && other.gameObject.activeInHierarchy)
        {
            nearbyProduct = other.gameObject;
            ShowGrabText();
        }
    }

    private void OnTriggerStay(Collider other)
    {
        if (other.CompareTag("Bowl"))
        {
            isNearOven = true;
        }

        if (other.gameObject.layer == 11 && productGrabbed == null && nearbyProduct == null && other.gameObject.activeInHierarchy)
        {
            nearbyProduct = other.gameObject;
            ShowGrabText();
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("Bowl"))
        {
            isNearOven = false;
        }

        if (other.gameObject == nearbyProduct)
        {
            nearbyProduct = null;
            if (grabText != null) grabText.gameObject.SetActive(false);
        }
    }

    private void ShowGrabText()
    {
        if (takeOrderText != null) takeOrderText.SetActive(false);
        if (dropText != null) dropText.gameObject.SetActive(false);
        if (grabText != null) grabText.gameObject.SetActive(true);
    }

    private void Grab(GameObject targetProduct)
    {
        productGrabbed = targetProduct;

        Product prodScript = productGrabbed.GetComponent<Product>();
        if (prodScript != null)
        {
            idGrabbedProduct = prodScript.idProduct;
        }

        Rigidbody rb = productGrabbed.GetComponent<Rigidbody>();
        if (rb != null) rb.isKinematic = true;

        Collider[] colliders = productGrabbed.GetComponentsInChildren<Collider>();
        foreach (Collider col in colliders) col.enabled = false;

        productGrabbed.transform.position = playerGrabTransform.position;
        productGrabbed.transform.rotation = playerGrabTransform.rotation;
        productGrabbed.transform.SetParent(playerGrabTransform);

        GrabSound(productGrabbed);

        nearbyProduct = null;
        if (grabText != null) grabText.gameObject.SetActive(false);
        if (takeOrderText != null) takeOrderText.SetActive(false);
        if (dropText != null) dropText.gameObject.SetActive(true);
    }

    public void Drop()
    {
        if (productGrabbed == null) return;

        productGrabbed.transform.SetParent(null);

        Collider[] colliders = productGrabbed.GetComponentsInChildren<Collider>();
        foreach (Collider col in colliders) col.enabled = true;

        Rigidbody rb = productGrabbed.GetComponent<Rigidbody>();
        if (rb != null) rb.isKinematic = false;

        productGrabbed = null;
        if (dropText != null) dropText.gameObject.SetActive(false);
    }

    public void DeliverProduct()
    {
        if (productGrabbed == null) return;

        int index = GetIngredientIndexByTag(productGrabbed.tag);

        if (index != -1)
        {
            if (orderManager != null && orderManager.GetCurrentOrder() != null)
            {
                orderManager.GetCurrentOrder().TryDeliverIngredient(index);
            }

            if (tray != null)
            {
                tray.ActivateFoodItem(index);
            }

            Destroy(productGrabbed);
            productGrabbed = null;
            if (dropText != null) dropText.gameObject.SetActive(false);
        }
    }

    public void GrabSound(GameObject productGrabbing)
    {
        switch (productGrabbing.tag)
        {
            case "Plate":
                if (grabPlate != null) grabPlate.Play();
                break;
            case "Flour":
                if (grabFlour != null) grabFlour.Play();
                break;
            case "Eggs":
                if (grabEggs != null) grabEggs.Play();
                break;
            case "Sugar":
                if (grabSugar != null) grabSugar.Play();
                break;
            case "Butter":
                if (grabButter != null) grabButter.Play();
                break;
            case "Chocolate":
                if (grabChocolate != null) grabChocolate.Play();
                break;
            case "Honey":
                if (grabHoney != null) grabHoney.Play();
                break;
            case "Muffin":
                if (grabMuffin != null) grabMuffin.Play();
                break;
            case "Cookies":
                if (grabCookies != null) grabCookies.Play();
                break;
        }
    }
}