using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Shoot : MonoBehaviour
{
    public enum FluidType { Water, Syrup }

    [Header("UI & Aim Settings")]
    [SerializeField] private GameObject crosshairUI;

    [Header("Raycast Settings")]
    [SerializeField] private float raycastDistance = 100f;
    [SerializeField] private LayerMask layerMask;
    [SerializeField] private Transform gunTransform;
    [SerializeField] private Transform cameraTransform;
    [SerializeField] private Transform bulletSpawnPoint; 

    [Header("Projectile Prefabs (Balas Voladoras)")]
    [SerializeField] private GameObject waterProjectilePrefab; 
    [SerializeField] private GameObject syrupProjectilePrefab; 

    [Header("Fluid Mesh Prefabs (Mallas/Charcos)")]
    [SerializeField] private GameObject waterPrefab; 
    [SerializeField] private GameObject syrupPrefab; 
    [SerializeField] private GameObject waterShader;
    [SerializeField] private GameObject syrupShader;

    [Header("Water Ammo")]
    private int currentWaterAmmo;
    [SerializeField] private int maxWaterAmmo = 10;
    private float currentWaterShader;
    [SerializeField] public float maxWaterShader = 1f;
    public GameObject prefabInteractuableWater;

    [Header("Syrup Ammo")]
    private int currentSyrupAmmo;
    [SerializeField] private int maxSyrupAmmo = 10;
    private float currentSyrupShader;
    [SerializeField] public float maxSyrupShader = 1f;
    public GameObject prefabInteractuableSyrup;
    

    [Header("Shader Range Adjustments")]
    [SerializeField] private float minFillValue = -1f;
    [SerializeField] private float maxFillValue = 1f;

    [Header("State")]
    [SerializeField] private FluidType currentFluid = FluidType.Water;
    private bool isAiming = false;

    [Header("Particulas por impacto")]
    [SerializeField] private FluidImpactEmitter fluidImpactEmitter;

    // Propiedades públicas para UI u otros componentes
    public int CurrentWaterAmmo => currentWaterAmmo;
    public int CurrentSyrupAmmo => currentSyrupAmmo;
    public FluidType CurrentFluid => currentFluid;

    public AudioSource shootWaterSound;
    public AudioSource shootSyrupSound;

    private AudioSource shooting;

    private void Start()
    {
        ReloadAllAmmo();
        if (crosshairUI != null)
        {
            crosshairUI.SetActive(false);
        }
    }

    private void Update()
    {
        HandleInput();
    }

    private void HandleInput()
    {
        // Verificar si se mantiene presionado el clic derecho (1)
        isAiming = Input.GetMouseButton(1);

        // Controlar la visibilidad de la cruz según el estado de apuntado
        if (crosshairUI != null)
        {
            crosshairUI.SetActive(isAiming);
        }

        // Solo permite disparar con clic izquierdo (0) SI se está apuntando con clic derecho
        if (isAiming && Input.GetMouseButtonDown(0))
        {
            TryShoot();
        }

        if (Input.GetKeyDown(KeyCode.E))
        {
            ToggleFluidType();
        }
    }

    private void TryShoot()
    {
        if (!HasAmmoForCurrentFluid())
        {
            Debug.Log("Sin munición para " + currentFluid);
            return;
        }

        if (CheckRaycast(out RaycastHit hit))
        {
            // Interacciones directas por Raycast
            if (currentFluid == FluidType.Syrup && hit.collider.CompareTag("Interactuable"))
            {
                hit.collider.gameObject.GetComponent<InteractableDoors>()?.InteractFurniture();
                hit.collider.gameObject.GetComponent<Oven>()?.InteractOven();
            }

            if (currentFluid == FluidType.Syrup && hit.collider.CompareTag("Oven"))
            {
                hit.collider.gameObject.GetComponent<Oven>()?.InteractOven();
            }

            if (currentFluid == FluidType.Water)
            {
                if (hit.collider.CompareTag("Syrup"))
                {
                    hit.collider.gameObject.GetComponent<FluidArea>()?.DisapearFluid();
                }

                //if (hit.collider.CompareTag("FailCook"))
                //{
                //    Destroy(hit.collider.gameObject);
                //}
                //else if (hit.collider.transform.root.CompareTag("FailCook"))
                //{
                //    Destroy(hit.collider.transform.root.gameObject);
                //}

                // Si le disparamos agua directamente a un botón, lo restablece al instante
                hit.collider.gameObject.GetComponent<Button>()?.ResetButton();
            }

            GameObject projectileToInstantiate = (currentFluid == FluidType.Water) ? waterProjectilePrefab : syrupProjectilePrefab;
            GameObject meshToInstantiate = (currentFluid == FluidType.Water) ? waterPrefab : syrupPrefab;
            GameObject interactuableToInstantiate = (currentFluid == FluidType.Water) ? prefabInteractuableWater : prefabInteractuableSyrup;

            if (interactuableToInstantiate != null)
            {
                GameObject triggerPulse = Instantiate(interactuableToInstantiate, hit.point, Quaternion.identity);
                Destroy(triggerPulse, 0.15f);
            }

            SpawnFluidMeshInstantly(meshToInstantiate, hit);

            if (fluidImpactEmitter != null)
            {
                Vector3 shotOrigin = bulletSpawnPoint != null ? bulletSpawnPoint.position : (cameraTransform != null ? cameraTransform.position : transform.position);
                fluidImpactEmitter.Emit(currentFluid, hit, shotOrigin);
            }
            else
            {
                Debug.LogWarning("Asigna Fluid Impact Emitter en Shoot.", this);
            }

            //Instanciar la bala solo como efecto estético
            if (projectileToInstantiate != null)
            {
                CreateVisualFXProjectile(projectileToInstantiate, hit.point);
            }

            ConsumeAmmo();
        }
    }

    private void SpawnFluidMeshInstantly(GameObject meshPrefab, RaycastHit hit)
    {
        if (meshPrefab == null) return;

        Collider[] hitColliders = Physics.OverlapSphere(hit.point, 0.35f);
        foreach (var col in hitColliders)
        {
            if (currentFluid == FluidType.Water)
            {
                // El agua limpia el jarabe que toque
                if (col.CompareTag("Syrup") || col.GetComponent<FluidArea>()?.areaType == FluidArea.FluidAreaType.Syrup)
                {
                    col.GetComponent<FluidArea>()?.DisapearFluid();
                }
            }
            else if (currentFluid == FluidType.Syrup)
            {
                // Si ya hay un charco de jarabe justo en ese punto, no encimamos otro
                if (col.GetComponent<FluidArea>()?.areaType == FluidArea.FluidAreaType.Syrup)
                {
                    return;
                }
            }
        }

        Vector3 spawnPosition = hit.point + hit.normal * 0.02f;
        Vector3 forward = Vector3.ProjectOnPlane(cameraTransform != null ? cameraTransform.forward : transform.forward, hit.normal).normalized;
        if (forward == Vector3.zero)
        {
            forward = Vector3.Cross(hit.normal, Vector3.up);
        }

        Quaternion rotation = Quaternion.LookRotation(forward, hit.normal);

        GameObject spawnedFluid = Instantiate(meshPrefab, spawnPosition, rotation);
        SetLayerRecursively(spawnedFluid, LayerMask.NameToLayer("Ignore Raycast"));
        foreach (Renderer meshRenderer in spawnedFluid.GetComponentsInChildren<Renderer>()) meshRenderer.enabled = false;

        if (hit.collider != null && (hit.collider.CompareTag("Interactuable") || hit.collider.CompareTag("Oven")))
        {
            spawnedFluid.transform.SetParent(hit.collider.transform, true);
        }
    }

    // Método simple para lanzar la bala como puro adorno visual (opcional)
    private void CreateVisualFXProjectile(GameObject projectilePrefab, Vector3 targetPoint)
    {
        Vector3 spawnPosition = bulletSpawnPoint != null ? bulletSpawnPoint.position :
                               (gunTransform != null ? gunTransform.position : transform.position);

        GameObject projectile = Instantiate(projectilePrefab, spawnPosition, Quaternion.identity);
        // Un script simple en el proyectil visual que solo lo mueva rápido al punto y se destruya
        projectile.transform.LookAt(targetPoint);
        Destroy(projectile, 0.2f); // Se borra a los 0.2 segundos
    }
    private bool CheckRaycast(out RaycastHit hit)
    {
        Ray ray = Camera.main != null ?
            Camera.main.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f)) :
            new Ray(cameraTransform != null ? cameraTransform.position : transform.position,
                    cameraTransform != null ? cameraTransform.forward : transform.forward);

        int playerLayer = LayerMask.NameToLayer("Player");
        int ignoreLayer = LayerMask.NameToLayer("Ignore Raycast");
        LayerMask finalMask = layerMask & ~(1 << playerLayer) & ~(1 << ignoreLayer);

        // QueryTriggerInteraction.Ignore hace que el rayo atraviese cualquier Collider marcado como Is Trigger
        bool hasHit = Physics.Raycast(ray, out hit, raycastDistance, finalMask, QueryTriggerInteraction.Ignore);

        // Si por alguna razón el charco tiene un Collider normal (no trigger), seguimos buscando detrás de él
        if (hasHit && (hit.collider.GetComponent<FluidArea>() != null || hit.collider.GetComponentInParent<FluidArea>() != null))
        {
            RaycastHit[] allHits = Physics.RaycastAll(ray, raycastDistance, finalMask, QueryTriggerInteraction.Ignore);
            System.Array.Sort(allHits, (a, b) => a.distance.CompareTo(b.distance));

            hasHit = false;
            foreach (RaycastHit h in allHits)
            {
                if (h.collider.GetComponent<FluidArea>() == null && h.collider.GetComponentInParent<FluidArea>() == null)
                {
                    hit = h;
                    hasHit = true;
                    break;
                }
            }
        }

        return hasHit;
    }

    private void CreateFluid(GameObject projectilePrefab, GameObject meshPrefab, RaycastHit hit)
    {
        if (projectilePrefab == null) return;

        Vector3 spawnPosition = bulletSpawnPoint != null ? bulletSpawnPoint.position :
                               (gunTransform != null ? gunTransform.position : transform.position);

        GameObject projectile = Instantiate(projectilePrefab, spawnPosition, Quaternion.identity);

        Projectile projectileScript = projectile.GetComponent<Projectile>();
        if (projectileScript == null)
        {
            projectileScript = projectile.AddComponent<Projectile>();
        }

        // Le pasamos hit.collider.transform como el objeto impactado
        projectileScript.SetupProjectile(hit.point, hit.normal, gunTransform, meshPrefab, currentFluid, hit.collider.transform);
    }

    private bool HasAmmoForCurrentFluid()
    {
        return currentFluid switch
        {
            FluidType.Water => currentWaterAmmo > 0,
            FluidType.Syrup => currentSyrupAmmo > 0,
            _ => false
        };
    }

    private void ConsumeAmmo()
    {
        if (currentFluid == FluidType.Water)
        {
            currentWaterAmmo -= 1;
            float pct = (float)currentWaterAmmo / maxWaterAmmo;
            currentWaterShader = Mathf.Lerp(minFillValue, maxFillValue, pct);
        }
        else if (currentFluid == FluidType.Syrup)
        {
            currentSyrupAmmo -= 1;
            float pct = (float)currentSyrupAmmo / maxSyrupAmmo;
            currentSyrupShader = Mathf.Lerp(minFillValue, maxFillValue, pct);
        }

        UpdateShaders();
    }

    public void ToggleFluidType()
    {
        currentFluid = (currentFluid == FluidType.Water) ? FluidType.Syrup : FluidType.Water;
        if (shootWaterSound != null && shootSyrupSound != null)
        {
            shooting = (currentFluid == FluidType.Water) ? shootWaterSound : shootSyrupSound;
        }

        Debug.Log("Fluido cambiado a: " + currentFluid);
    }

    public void ReloadAllAmmo()
    {
        currentWaterAmmo = maxWaterAmmo;
        currentSyrupAmmo = maxSyrupAmmo;

        currentWaterShader = maxFillValue;
        currentSyrupShader = maxFillValue;

        UpdateShaders();
    }

    //public void OnTriggerEnter(Collider other)
    //{
    //    if (other.CompareTag("WaterAmmo"))
    //    {
    //        currentWaterAmmo = maxWaterAmmo;
    //        currentWaterShader = maxFillValue;
    //        UpdateShaders();
    //    }
    //    else if (other.CompareTag("SyrupAmmo"))
    //    {
    //        currentSyrupAmmo = maxSyrupAmmo;
    //        currentSyrupShader = maxFillValue;
    //        UpdateShaders();
    //    }
    //}

    public void UpdateAmmoWater()
    {
        currentWaterAmmo = maxWaterAmmo;
        currentWaterShader = maxFillValue;
        UpdateShaders();
    }
    public void UpdateAmmoSyrup()
    {
        currentSyrupAmmo = maxSyrupAmmo;
        currentSyrupShader = maxFillValue;
        UpdateShaders();
    }


    void UpdateShaders()
    {
        if (waterShader != null) waterShader.GetComponent<Renderer>().material.SetFloat("_Fill", currentWaterShader);
        if (syrupShader != null) syrupShader.GetComponent<Renderer>().material.SetFloat("_Fill", currentSyrupShader);
    }

    private void SetLayerRecursively(GameObject obj, int newLayer)
    {
        if (newLayer < 0) return;
        obj.layer = newLayer;
        foreach (Transform child in obj.transform)
        {
            SetLayerRecursively(child.gameObject, newLayer);
        }
    }


}