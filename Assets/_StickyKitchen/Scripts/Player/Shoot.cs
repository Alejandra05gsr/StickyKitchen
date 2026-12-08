using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Shoot : MonoBehaviour
{
    public enum FluidType { Water, Syrup }

    public GameObject EquippedSyrup;
    public GameObject EquippedWater;

    [Header("Tutorial")]
    public TutorialBoard tutorial;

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
    [SerializeField] private FluidType currentFluid = FluidType.Syrup;
    private bool isAiming = false;

    [Header("Particulas por impacto")]
    [SerializeField] private FluidImpactEmitter fluidImpactEmitter;

    public int CurrentWaterAmmo => currentWaterAmmo;
    public int CurrentSyrupAmmo => currentSyrupAmmo;
    public FluidType CurrentFluid => currentFluid;
    public FluidImpactEmitter ImpactEmitter => fluidImpactEmitter;

    public AudioSource shootWaterSound;
    public AudioSource shootSyrupSound;

    private AudioSource shooting;
    private Transform shotOwner;

    private void Start()
    {
        PlayerController player = GetComponentInParent<PlayerController>();
        shotOwner = player != null ? player.transform : transform;
        if (fluidImpactEmitter == null)
            fluidImpactEmitter = FindFirstObjectByType<FluidImpactEmitter>();

        ReloadAllAmmo();
        UpdateEquippedFluidState(); // <-- Inicializa audio y objetos equipados al arrancar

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
        bool allowShoot = tutorial == null || !tutorial.IsTutorialActive || tutorial.CurrentStep >= 8;
        bool allowSwitchFluid = tutorial == null || !tutorial.IsTutorialActive || tutorial.CurrentStep >= 9;

        if (tutorial != null && tutorial.IsTutorialActive && tutorial.CurrentStep == 8 && currentFluid != FluidType.Syrup)
        {
            currentFluid = FluidType.Syrup;
            UpdateEquippedFluidState();
        }

        isAiming = Input.GetMouseButton(1);

        if (crosshairUI != null)
        {
            crosshairUI.SetActive(isAiming && allowShoot);
        }

        if (allowShoot && isAiming && Input.GetMouseButtonDown(0))
        {
            TryShoot();
        }

        if (allowSwitchFluid && Input.GetKeyDown(KeyCode.E))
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

        if (CheckRaycast(out RaycastHit hit, out SyrupControl control))
        {
            bool allowOvenActivation = tutorial == null || !tutorial.IsTutorialActive || tutorial.CurrentStep >= 12;

            if (currentFluid == FluidType.Syrup)
            {
                // Paso 8: Disparar jarabe a cualquier superficie (piso, pared, mostrador)
                tutorial?.CompleteStep(8);

                if (hit.collider.CompareTag("Interactuable"))
                {
                    hit.collider.GetComponentInParent<InteractableDoors>()?.InteractFurniture();
                }

                if (control is OvenLever)
                {
                    if (allowOvenActivation && control.ReceiveShot(currentFluid))
                        tutorial?.CompleteStep(12);
                }
                else if (control != null)
                {
                    control.ReceiveShot(currentFluid);
                }
                else if (allowOvenActivation)
                {
                    Oven oven = hit.collider.GetComponentInParent<Oven>();
                    if (oven != null)
                    {
                        OvenLever lever = FindOvenLever(oven);
                        if (lever == null || lever.ReceiveShot(currentFluid))
                        {
                            if (lever == null) oven.InteractOven();
                            tutorial?.CompleteStep(12);
                        }
                    }
                }
            }

            if (currentFluid == FluidType.Water)
            {
                // Paso 9: Disparar agua (limpia el jarabe que disparaste o cualquier superficie)
                tutorial?.CompleteStep(9);

                if (control != null)
                    control.ReceiveShot(currentFluid);

                if (hit.collider.CompareTag("FailCook") || hit.collider.transform.root.CompareTag("FailCook"))
                {
                    tutorial?.CompleteStep(13);
                }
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

            if (projectileToInstantiate != null)
            {
                CreateVisualFXProjectile(projectileToInstantiate, hit.point);
            }

            PlayShootSound();
            ConsumeAmmo();
        }
    }


    private void PlayShootSound()
    {
        AudioSource activeSource = (currentFluid == FluidType.Water) ? shootWaterSound : shootSyrupSound;
        if (activeSource == null) return;

        if (activeSource.clip != null)
        {
            activeSource.PlayOneShot(activeSource.clip);
        }
        else
        {
            activeSource.Play();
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
                if (col.CompareTag("Syrup") || col.GetComponent<FluidArea>()?.areaType == FluidArea.FluidAreaType.Syrup)
                {
                    col.GetComponent<FluidArea>()?.DisapearFluid();
                }

                if (col.CompareTag("FailCook") || col.transform.root.CompareTag("FailCook"))
                {
                    tutorial?.CompleteStep(13);
                }
            }
            else if (currentFluid == FluidType.Syrup)
            {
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

    private void CreateVisualFXProjectile(GameObject projectilePrefab, Vector3 targetPoint)
    {
        Vector3 spawnPosition = bulletSpawnPoint != null ? bulletSpawnPoint.position :
                               (gunTransform != null ? gunTransform.position : transform.position);

        GameObject projectile = Instantiate(projectilePrefab, spawnPosition, Quaternion.identity);
        projectile.transform.LookAt(targetPoint);
        Destroy(projectile, 0.2f);
    }

    private static OvenLever FindOvenLever(Oven oven)
    {
        if (oven.materialLever != null)
        {
            OvenLever assigned = oven.materialLever.GetComponentInChildren<OvenLever>();
            if (assigned != null) return assigned;
        }

        foreach (OvenLever candidate in FindObjectsByType<OvenLever>(FindObjectsSortMode.None))
        {
            if (candidate.Door == oven) return candidate;
        }

        return null;
    }

    private bool CheckRaycast(out RaycastHit hit, out SyrupControl control)
    {
        Ray ray = Camera.main != null ?
            Camera.main.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f)) :
            new Ray(cameraTransform != null ? cameraTransform.position : transform.position,
                    cameraTransform != null ? cameraTransform.forward : transform.forward);

        int excluded = LayerMask.GetMask("Player", "Ignore Raycast");
        int targetLayers = layerMask.value & ~excluded;
        // Button and Palanca prefabs also put their control colliders on Default and Interactuable.
        int castLayers = (targetLayers | LayerMask.GetMask("Default", "Interactuable")) & ~excluded;

        RaycastHit[] hits = Physics.RaycastAll(ray, raycastDistance, castLayers, QueryTriggerInteraction.Collide);
        System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));

        foreach (RaycastHit candidate in hits)
        {
            Collider collider = candidate.collider;
            if (collider.transform.IsChildOf(shotOwner)) continue;
            control = collider.GetComponentInParent<SyrupControl>();

            if (control == null && (collider.isTrigger || (targetLayers & (1 << collider.gameObject.layer)) == 0))
                continue;
            if (collider.GetComponentInParent<FluidArea>() != null)
                continue;

            hit = candidate;
            return true;
        }

        hit = default;
        control = null;
        return false;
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
        UpdateEquippedFluidState();
        Debug.Log("Fluido cambiado a: " + currentFluid);
    }

    private void UpdateEquippedFluidState()
    {
        shooting = (currentFluid == FluidType.Water) ? shootWaterSound : shootSyrupSound;

        if (EquippedWater != null) EquippedWater.SetActive(currentFluid == FluidType.Water);
        if (EquippedSyrup != null) EquippedSyrup.SetActive(currentFluid == FluidType.Syrup);
    }

    public void ReloadAllAmmo()
    {
        currentWaterAmmo = maxWaterAmmo;
        currentSyrupAmmo = maxSyrupAmmo;

        currentWaterShader = maxFillValue;
        currentSyrupShader = maxFillValue;

        UpdateShaders();
    }

    public void UpdateAmmoWater()
    {
        currentWaterAmmo = maxWaterAmmo;
        currentWaterShader = maxFillValue;
        UpdateShaders();
        tutorial?.CompleteStep(10);
    }

    public void UpdateAmmoSyrup()
    {
        currentSyrupAmmo = maxSyrupAmmo;
        currentSyrupShader = maxFillValue;
        UpdateShaders();
        tutorial?.CompleteStep(10);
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