using System.Collections.Generic;
using UnityEngine;

public class TakeOrder : MonoBehaviour
{
    [Header("Textos de UI")]
    public GameObject takeOrder;
    public GameObject grabText;
    public GameObject dropText;

    [Header("Órdenes del Canvas")]
    public GameObject muffinCanvasUI;
    public GameObject cookiesCanvasUI;

    private string currentOrderTag = "";
    private SelectOrder currentOrderSelected;
    private List<SelectOrder> nearbyOrders = new List<SelectOrder>();

    public bool canTakeOrder = true;

    void Update()
    {
        if (canTakeOrder && nearbyOrders.Count > 0)
        {
            SelectClosestOrder();
        }

        if (canTakeOrder && currentOrderSelected != null && Input.GetKeyDown(KeyCode.Q))
        {
            TakingOrder();
        }
    }

    void SelectClosestOrder()
    {
        SelectOrder closest = null;
        float minDistance = Mathf.Infinity;

        foreach (SelectOrder order in nearbyOrders)
        {
            float distance = Vector3.Distance(transform.position, order.transform.position);
            if (distance < minDistance)
            {
                minDistance = distance;
                closest = order;
            }
        }

        if (closest != currentOrderSelected)
        {
            if (currentOrderSelected != null)
            {
                currentOrderSelected.Highlight(false);
            }

            currentOrderSelected = closest;
            currentOrderTag = currentOrderSelected.tag;
            currentOrderSelected.Highlight(true);
            AppearText();
        }
    }

    public void TakingOrder()
    {
        if (!takeOrder.activeInHierarchy) return;

        if (currentOrderTag == "OrderMuffin")
        {
            muffinCanvasUI.SetActive(true);
        }
        else if (currentOrderTag == "OrderCookies")
        {
            cookiesCanvasUI.SetActive(true);
        }

        canTakeOrder = false;

        nearbyOrders.Remove(currentOrderSelected);
        currentOrderSelected.HideOrder();

        foreach (SelectOrder order in nearbyOrders)
        {
            order.Highlight(false);
        }

        currentOrderSelected = null;
        currentOrderTag = "";
        takeOrder.SetActive(false);
    }

    public void AppearText()
    {
        // Si traemos un objeto en la mano (dropText activo), no mostramos el aviso de orden
        if (dropText != null && dropText.activeInHierarchy)
        {
            takeOrder.SetActive(false);
            return;
        }

        // Apagamos grabText para que nunca se encime con takeOrder
        if (grabText != null) grabText.SetActive(false);
        takeOrder.SetActive(true);
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("OrderMuffin") || other.CompareTag("OrderCookies"))
        {
            SelectOrder orderScript = other.GetComponent<SelectOrder>();
            if (orderScript != null && !nearbyOrders.Contains(orderScript))
            {
                nearbyOrders.Add(orderScript);
            }
        }
    }

    // Revisa si soltaste un objeto frente a la orden para volver a mostrar el letrero
    private void OnTriggerStay(Collider other)
    {
        if (canTakeOrder && currentOrderSelected != null && !takeOrder.activeInHierarchy)
        {
            if (dropText == null || !dropText.activeInHierarchy)
            {
                if (grabText == null || !grabText.activeInHierarchy)
                {
                    takeOrder.SetActive(true);
                }
            }
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("OrderMuffin") || other.CompareTag("OrderCookies"))
        {
            SelectOrder orderScript = other.GetComponent<SelectOrder>();
            if (orderScript != null)
            {
                orderScript.Highlight(false);
                nearbyOrders.Remove(orderScript);

                if (currentOrderSelected == orderScript)
                {
                    currentOrderSelected = null;
                    currentOrderTag = "";
                }

                if (nearbyOrders.Count == 0)
                {
                    takeOrder.SetActive(false);
                }
            }
        }
    }

    public void ResetOrderTaking()
    {
        Debug.Log("CanTakeOrder");
        canTakeOrder = true;
        currentOrderSelected = null;
        currentOrderTag = "";
        if (grabText != null) grabText.SetActive(false);
        if (dropText != null) dropText.SetActive(false);
    }
}