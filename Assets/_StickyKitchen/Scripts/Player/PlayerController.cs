using UnityEngine;
using System.Collections;

[RequireComponent(typeof(CharacterController))]
public class PlayerController : MonoBehaviour
{
    private CharacterController controller;
    private Camera camComponent;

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
    public float aimDistance = 2.0f;          // Qué tanto se acerca la cámara al apuntar
    public float aimShoulderOffset = 1.1f;    // Qué tanto se carga al hombro al apuntar
    public float aimFOV = 50f;                // Zoom de la lente (menor número = más zoom)
    public float aimSensitivity = 1.2f;       // Sensibilidad más baja para apuntar con precisión
    public float aimTransitionSpeed = 12f;    // Qué tan rápido entra y sale del zoom

    [Header("Camera Limits & Wall Collision")]
    [Range(-60f, 0f)]
    public float minVerticalAngle = -25f;
    [Range(10f, 80f)]
    public float maxVerticalAngle = 50f;
    public LayerMask cameraCollisionLayers;   // Capas de paredes y suelo (NO incluir Player)
    public float cameraCollisionRadius = 0.25f;

    private float yaw = 0f;
    private float pitch = 20f;
    private float currentDistance;
    private float currentShoulderOffset;
    private float currentFOV;

    // Plataformas móviles
    private Transform currentPlatform;
    private Vector3 lastPlatformPosition;

    void Start()
    {
        controller = GetComponent<CharacterController>();
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
        jumpsRemaining = maxJumps;

        currentDistance = cameraDistance;
        currentShoulderOffset = shoulderOffset;
        currentFOV = normalFOV;

        if (playerCamera != null)
        {
            camComponent = playerCamera.GetComponent<Camera>();
            playerCamera.SetParent(null);
        }
    }

    void Update()
    {
        HandleMovingPlatforms();

        if (Input.GetKeyDown(KeyCode.LeftShift) && canDash && !isDashing)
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
        if (controller.isGrounded && velocity.y < 0)
        {
            velocity.y = -4f;
            jumpsRemaining = maxJumps;
        }

        float horizontal = Input.GetAxisRaw("Horizontal");
        float vertical = Input.GetAxisRaw("Vertical");
        Vector3 moveDir = (transform.forward * vertical + transform.right * horizontal).normalized;

        controller.Move(moveDir * moveSpeed * Time.deltaTime);

        if (Input.GetKeyDown(KeyCode.Space) && jumpsRemaining > 0)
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
            controller.Move(dashDir * dashSpeed * Time.deltaTime);
            yield return null;
        }

        isDashing = false;
        yield return new WaitForSeconds(dashCooldown);
        canDash = true;
    }

    void OrbitCamera()
    {
        if (playerCamera == null) return;

        // 1. Detectar si el jugador mantiene presionado el clic derecho (botón 1)
        bool isAiming = Input.GetMouseButton(1);

        // 2. Definir valores objetivo según si apunta o no
        float targetDist = isAiming ? aimDistance : cameraDistance;
        float targetShoulder = isAiming ? aimShoulderOffset : shoulderOffset;
        float targetFOV = isAiming ? aimFOV : normalFOV;
        float activeSensitivity = isAiming ? aimSensitivity : mouseSensitivity;

        // 3. Transición suave (Lerp)
        currentDistance = Mathf.Lerp(currentDistance, targetDist, aimTransitionSpeed * Time.deltaTime);
        currentShoulderOffset = Mathf.Lerp(currentShoulderOffset, targetShoulder, aimTransitionSpeed * Time.deltaTime);
        currentFOV = Mathf.Lerp(currentFOV, targetFOV, aimTransitionSpeed * Time.deltaTime);

        if (camComponent != null)
        {
            camComponent.fieldOfView = currentFOV;
        }

        // 4. Rotación con el mouse
        yaw += Input.GetAxis("Mouse X") * activeSensitivity;
        pitch -= Input.GetAxis("Mouse Y") * activeSensitivity;
        pitch = Mathf.Clamp(pitch, minVerticalAngle, maxVerticalAngle);

        transform.rotation = Quaternion.Euler(0f, yaw, 0f);

        // 5. Calcular posición deseada sobre el hombro
        Quaternion rotation = Quaternion.Euler(pitch, yaw, 0f);
        Vector3 pivotOrigin = transform.position + (Vector3.up * targetHeightOffset);
        Vector3 rightOffset = rotation * Vector3.right * currentShoulderOffset;
        Vector3 targetCenter = pivotOrigin + rightOffset;

        Vector3 directionToCamera = -(rotation * Vector3.forward);
        float finalDistance = currentDistance;

        // 6. Evitar que la cámara atraviese paredes o el suelo
        // Lanzamos una esfera desde el centro del jugador hacia donde quiere ir la cámara
        Vector3 rayStart = pivotOrigin;
        Vector3 idealCameraPos = targetCenter + (directionToCamera * currentDistance);
        Vector3 rayVector = idealCameraPos - rayStart;
        float rayLength = rayVector.magnitude;

        if (Physics.SphereCast(rayStart, cameraCollisionRadius, rayVector.normalized, out RaycastHit hit, rayLength, cameraCollisionLayers))
        {
            // Si hay pared en el camino, colocamos la cámara justo antes del impacto
            playerCamera.position = rayStart + (rayVector.normalized * Mathf.Max(hit.distance - 0.1f, 0.3f));
        }
        else
        {
            playerCamera.position = idealCameraPos;
        }

        playerCamera.LookAt(targetCenter);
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