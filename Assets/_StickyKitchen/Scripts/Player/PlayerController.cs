using UnityEngine;
using System.Collections;

[RequireComponent(typeof(CharacterController))]
public class PlayerController : MonoBehaviour
{
    private CharacterController controller;
    private Camera camComponent;
    private Shoot shooter;
    private readonly RaycastHit[] cameraHits = new RaycastHit[32];

    [Header("Tutorial")]
    public TutorialBoard tutorial;

    [Header("Movement")]
    public float moveSpeed = 16f;

    [Header("Jump & Gravity")]
    public float jumpHeight = 3.5f;
    public float gravity = -38f;
    public int maxJumps = 2;
    private int jumpsRemaining;
    private Vector3 velocity;

    [Header("Dash")]
    public float dashSpeed = 35f;
    public float dashDuration = 0.18f;
    public float dashCooldown = 1f;
    private bool isDashing;
    private bool canDash = true;

    [Header("Orbital Camera (Normal)")]
    public Transform playerCamera;
    public float mouseSensitivity = 2.5f;
    public float cameraDistance = 4.5f;
    public float targetHeightOffset = 1.6f;
    public float shoulderOffset = 0.85f;
    public float normalFOV = 75f;

    [Header("Aim Down Sights (Clic Derecho)")]
    public float aimDistance = 2.0f;
    public float aimShoulderOffset = 1.1f;
    public float aimFOV = 50f;
    public float aimSensitivity = 1.2f;
    public float aimTransitionSpeed = 12f;

    [Header("Camera Limits & Wall Collision")]
    [Range(-60f, 0f)]
    public float minVerticalAngle = -25f;
    [Range(10f, 80f)]
    public float maxVerticalAngle = 50f;
    public LayerMask cameraCollisionLayers;
    public float cameraCollisionRadius = 0.25f;

    [Header("Camera Smoothing")]
    public float wallRecoverSpeed = 8f;     // Qué tan suave vuelve a alejarse al salir de la pared

    private float yaw = 0f;
    private float pitch = 20f;
    private float currentDistance;
    private float smoothedWallDistance;
    private float currentShoulderOffset;
    private float currentFOV;

    private Transform currentPlatform;
    private Vector3 lastPlatformPosition;

    void Start()
    {
        controller = GetComponent<CharacterController>();
        shooter = GetComponentInChildren<Shoot>(true);
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
        jumpsRemaining = maxJumps;

        currentDistance = cameraDistance;
        smoothedWallDistance = cameraDistance;
        currentShoulderOffset = shoulderOffset;
        currentFOV = normalFOV;

        if (playerCamera != null)
        {
            camComponent = playerCamera.GetComponent<Camera>();
            if (camComponent != null)
                camComponent.nearClipPlane = Mathf.Min(camComponent.nearClipPlane, 0.08f);
            playerCamera.SetParent(null);
        }
    }

    void Update()
    {
        HandleMovingPlatforms();

        bool allowDash = tutorial == null || !tutorial.IsTutorialActive || tutorial.CurrentStep >= 3;

        if (allowDash && Input.GetKeyDown(KeyCode.LeftShift) && canDash && !isDashing)
        {
            StartCoroutine(PerformDash());
        }

        if (!isDashing)
        {
            MoveAndJump();
        }
    }

    void LateUpdate()
    {
        OrbitCamera();
    }

    void HandleMovingPlatforms()
    {
        if (!controller.isGrounded)
        {
            currentPlatform = null;
            return;
        }

        if (currentPlatform != null)
        {
            Vector3 platformDelta = currentPlatform.position - lastPlatformPosition;
            controller.Move(platformDelta);
            lastPlatformPosition = currentPlatform.position;
        }
    }

    void MoveAndJump()
    {
        bool allowMove = tutorial == null || !tutorial.IsTutorialActive || tutorial.CurrentStep >= 1;
        bool allowJump = tutorial == null || !tutorial.IsTutorialActive || tutorial.CurrentStep >= 2;
        bool allowDoubleJump = tutorial == null || !tutorial.IsTutorialActive || tutorial.CurrentStep >= 4;

        int allowedJumpsThisStep = allowDoubleJump ? maxJumps : (allowJump ? 1 : 0);

        if (controller.isGrounded && velocity.y < 0)
        {
            velocity.y = -4f;
            jumpsRemaining = allowedJumpsThisStep;
        }

        Vector3 moveDir = Vector3.zero;
        if (allowMove)
        {
            float horizontal = Input.GetAxisRaw("Horizontal");
            float vertical = Input.GetAxisRaw("Vertical");
            moveDir = (transform.forward * vertical + transform.right * horizontal).normalized;
        }

        controller.Move(moveDir * (moveSpeed * FluidSpeedMultiplier()) * Time.deltaTime);

        if (allowJump && Input.GetKeyDown(KeyCode.Space) && jumpsRemaining > 0)
        {
            velocity.y = Mathf.Sqrt(jumpHeight * -2f * gravity);
            jumpsRemaining--;
            currentPlatform = null;
        }

        velocity.y += gravity * Time.deltaTime;
        controller.Move(velocity * Time.deltaTime);
    }

    private IEnumerator PerformDash()
    {
        canDash = false;
        isDashing = true;

        float horizontal = Input.GetAxisRaw("Horizontal");
        float vertical = Input.GetAxisRaw("Vertical");
        Vector3 dashDir = (transform.forward * vertical + transform.right * horizontal).normalized;
        if (dashDir == Vector3.zero) dashDir = transform.forward;

        float startTime = Time.time;
        while (Time.time < startTime + dashDuration)
        {
            controller.Move(dashDir * (dashSpeed * FluidSpeedMultiplier()) * Time.deltaTime);
            yield return null;
        }

        isDashing = false;
        yield return new WaitForSeconds(dashCooldown);
        canDash = true;
    }

    private float FluidSpeedMultiplier()
    {
        FluidImpactEmitter emitter = shooter != null ? shooter.ImpactEmitter : null;
        if (emitter == null) return 1f;

        Bounds body = controller.bounds;
        Vector3 feet = new Vector3(body.center.x, body.min.y + 0.08f, body.center.z);
        return emitter.GetMovementMultiplier(feet, Mathf.Min(body.extents.x, body.extents.z));
    }

    void OrbitCamera()
    {
        if (playerCamera == null) return;

        bool isAiming = Input.GetMouseButton(1);

        float targetDist = isAiming ? aimDistance : cameraDistance;
        float targetShoulder = isAiming ? aimShoulderOffset : shoulderOffset;
        float targetFOV = isAiming ? aimFOV : normalFOV;
        float activeSensitivity = isAiming ? aimSensitivity : mouseSensitivity;

        currentDistance = Mathf.Lerp(currentDistance, targetDist, aimTransitionSpeed * Time.deltaTime);
        currentShoulderOffset = Mathf.Lerp(currentShoulderOffset, targetShoulder, aimTransitionSpeed * Time.deltaTime);
        currentFOV = Mathf.Lerp(currentFOV, targetFOV, aimTransitionSpeed * Time.deltaTime);

        if (camComponent != null)
        {
            camComponent.fieldOfView = currentFOV;
        }

        yaw += Input.GetAxis("Mouse X") * activeSensitivity;
        pitch -= Input.GetAxis("Mouse Y") * activeSensitivity;
        pitch = Mathf.Clamp(pitch, minVerticalAngle, maxVerticalAngle);

        transform.rotation = Quaternion.Euler(0f, yaw, 0f);

        Quaternion rotation = Quaternion.Euler(pitch, yaw, 0f);
        Vector3 pivotOrigin = transform.position + Vector3.up * targetHeightOffset;
        Vector3 bodyCenter = controller.bounds.center;
        Vector3 cameraRight = rotation * Vector3.right;
        Vector3 cameraBack = -(rotation * Vector3.forward);

        int obstacleLayers = (cameraCollisionLayers.value |
            LayerMask.GetMask("Default", "Level", "Furniture", "Floor", "Wall", "Ground", "Pilares")) &
            ~LayerMask.GetMask("Player", "Ignore Raycast", "Liquid", "Water", "Syrup", "Gun");

        float radius = Mathf.Max(0.01f, cameraCollisionRadius);
        if (camComponent != null)
        {
            float near = camComponent.nearClipPlane;
            float halfHeight = near * Mathf.Tan(currentFOV * 0.5f * Mathf.Deg2Rad);
            radius = Mathf.Max(radius, Mathf.Sqrt(near * near + halfHeight * halfHeight *
                (1f + camComponent.aspect * camComponent.aspect)));
        }

        Vector3 rise = pivotOrigin - bodyCenter;
        pivotOrigin = bodyCenter + rise.normalized *
            ClearCameraDistance(bodyCenter, rise.normalized, rise.magnitude, radius, obstacleLayers);

        float shoulderSide = Mathf.Sign(currentShoulderOffset);
        float clearShoulder = ClearCameraDistance(pivotOrigin, cameraRight * shoulderSide,
            Mathf.Abs(currentShoulderOffset), radius, obstacleLayers);
        Vector3 shoulder = pivotOrigin + cameraRight * (shoulderSide * clearShoulder);

        float safeDistance = ClearCameraDistance(shoulder, cameraBack, currentDistance, radius, obstacleLayers);
        float recoveredDistance = Mathf.Lerp(smoothedWallDistance, currentDistance, wallRecoverSpeed * Time.deltaTime);
        smoothedWallDistance = Mathf.Min(safeDistance, recoveredDistance);

        playerCamera.SetPositionAndRotation(shoulder + cameraBack * smoothedWallDistance, rotation);
    }

    private float ClearCameraDistance(Vector3 origin, Vector3 direction, float distance, float radius, int layers)
    {
        if (distance <= 0f) return 0f;

        int count = Physics.SphereCastNonAlloc(origin, radius, direction, cameraHits,
            distance, layers, QueryTriggerInteraction.Ignore);
        float safeDistance = distance;
        for (int i = 0; i < count; i++)
        {
            if (!cameraHits[i].transform.IsChildOf(transform))
                safeDistance = Mathf.Min(safeDistance, Mathf.Max(0f, cameraHits[i].distance - 0.02f));
        }

        // Sphere casts can miss a wall when their starting sphere already overlaps it.
        count = Physics.RaycastNonAlloc(origin, direction, cameraHits, distance + radius, layers, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < count; i++)
        {
            if (!cameraHits[i].transform.IsChildOf(transform))
                safeDistance = Mathf.Min(safeDistance, Mathf.Max(0f, cameraHits[i].distance - radius - 0.02f));
        }

        return safeDistance;
    }

    private void OnControllerColliderHit(ControllerColliderHit hit)
    {
        if (hit.normal.y > 0.5f && hit.gameObject.CompareTag("MovingPlatform"))
        {
            if (currentPlatform != hit.transform)
            {
                currentPlatform = hit.transform;
                lastPlatformPosition = currentPlatform.position;
            }
        }
        else if (hit.normal.y > 0.5f)
        {
            currentPlatform = null;
        }
    }
}