using UnityEngine;

public class OvenFood : MonoBehaviour
{
    [Header("Ingredientes")]
    public GameObject flour, sugar, butter, eggs, chocolate, honey;

    [Header("Prefabs de Comida")]
    public GameObject muffinPrefab;
    public GameObject cookiesPrefab;
    public GameObject failCookPrefab;
    public Transform foodSpawnPoint;
    public GameObject currentBaked;

    [Header("Referencias")]
    public GameObject door;
    public Tray tray;
    public GameObject score;
    public float muffinCookedScore;
    public float cookiesCookedScore;
    public float failCookedScore;

    public bool finishCook = false;
    private bool isCooking = false;

    public void Cook()
    {
        if (finishCook) return;

        GameObject prefabToSpawn = null;

        if (flour.activeInHierarchy && sugar.activeInHierarchy && eggs.activeInHierarchy && honey.activeInHierarchy
            && !butter.activeInHierarchy && !chocolate.activeInHierarchy)
        {
            prefabToSpawn = muffinPrefab;
            if (score != null) score.GetComponent<Score>().AddPoints(muffinCookedScore);
        }
        else if (flour.activeInHierarchy && butter.activeInHierarchy && eggs.activeInHierarchy && chocolate.activeInHierarchy
            && !sugar.activeInHierarchy && !honey.activeInHierarchy)
        {
            prefabToSpawn = cookiesPrefab;
            if (score != null) score.GetComponent<Score>().AddPoints(cookiesCookedScore);
        }
        else
        {
            prefabToSpawn = failCookPrefab;
            if (score != null) score.GetComponent<Score>().RemovePoints(failCookedScore);
        }

        if (prefabToSpawn != null && foodSpawnPoint != null)
        {
            currentBaked = Instantiate(prefabToSpawn, foodSpawnPoint.position, foodSpawnPoint.rotation);
            if (tray != null)
            {
                currentBaked.transform.SetParent(tray.transform, true);
            }
        }

        if (tray != null)
        {
            tray.DeactivateAllFoodItems();
        }

        finishCook = true;
        isCooking = false;
    }

    public void InteractOven()
    {
        // Si ya hay comida horneada sin recoger o está horneando, no permite iniciar
        if (currentBaked != null || isCooking) return;

        finishCook = false;
        isCooking = true;

        if (door != null)
        {
            door.GetComponent<Oven>().InteractOven();
        }
        Invoke("Cook", 3.0f);
    }

    public void ClearBaked(GameObject grabbedObject)
    {
        if (currentBaked != null && currentBaked == grabbedObject)
        {
            currentBaked = null;
        }
    }
}