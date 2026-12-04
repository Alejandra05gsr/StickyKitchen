using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

public class StartOrder : MonoBehaviour
{
    [Header("Referencias")]
    public TakeOrder playerTakeOrder;

    [Header("Órdenes de la UI")]
    public GameObject muffinOrder;
    public GameObject cookiesOrder;

    [Header("Progreso y Victoria")]
    public int ordersToWin = 3;
    public GameObject victoryScreenUI;
    private int completedOrdersCount = 0;

    public bool startMuffins;
    public bool startCookies;

    [Header("Prefabs de entrega")]
    public GameObject plate;
    public GameObject muffin;
    public GameObject cookies;

    [Header("Score")]
    public GameObject scorePoints;
    public float muffinPoints = 10;
    public float cookiesPoints = 15;

    public TextMeshProUGUI grabText;
    public TextMeshProUGUI dropText;

    public DeliverZone[] deliverZones;

    public AudioSource bellSound;

    void Update()
    {
        CheckOrder();
        //VerifyDelivery();
    }

    public void CheckOrder()
    {
        if (muffinOrder.activeInHierarchy)
        {
            startMuffins = true;
            startCookies = false;
        }
        else if (cookiesOrder.activeInHierarchy)
        {
            startCookies = true;
            startMuffins = false;
        }
        else
        {
            startMuffins = false;
            startCookies = false;
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        //if (other.CompareTag("Player"))
        //{
        //    VerifyDelivery();
        //}
    }

    public void VerifyDelivery()
    {
        if (muffin.activeInHierarchy && plate.activeInHierarchy && startMuffins)
        {
            if (scorePoints != null) scorePoints.GetComponent<Score>().AddPoints(muffinPoints);
            CompletedOrder(muffinOrder);
        }
        else if (cookies.activeInHierarchy && plate.activeInHierarchy && startCookies)
        {
            if (scorePoints != null) scorePoints.GetComponent<Score>().AddPoints(cookiesPoints);
            CompletedOrder(cookiesOrder);
        }
    }

    public void CompletedOrder(GameObject activeOrderUI)
    {
        activeOrderUI.SetActive(false);
        plate.SetActive(false);
        muffin.SetActive(false);
        cookies.SetActive(false);

        startMuffins = false;
        startCookies = false;

        completedOrdersCount++;
        bellSound.Play();
        Debug.Log("Pedidos completados: " + completedOrdersCount);

        if (completedOrdersCount >= ordersToWin)
        {
            WinGame();
            return;
        }

        if (grabText != null) grabText.gameObject.SetActive(false);
        if (dropText != null) dropText.gameObject.SetActive(false);


        // Limpiamos la mano y los letreros de Grab/Drop del jugador
        if (playerTakeOrder != null)
        {
            playerTakeOrder.ResetOrderTaking();
            Debug.Log("No es null el playerTakeOrder");
        }

        if (deliverZones != null)
        {
            foreach (DeliverZone zone in deliverZones)
            {
                if (zone != null) zone.DeliverFood();
            }
        }
    }

    public void RemoveOrder()
    {
        plate.SetActive(false);
        muffin.SetActive(false);
        cookies.SetActive(false);
    }

    private void WinGame()
    {
        SceneManager.LoadScene(3);
    }


}