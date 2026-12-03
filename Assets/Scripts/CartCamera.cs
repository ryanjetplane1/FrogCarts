using UnityEngine;

[RequireComponent(typeof(Camera))]
public class CartCamera : MonoBehaviour
{
    [Header("Target")]
    public Transform target;
    public Rigidbody targetRigidbody;

    [Header("Camera Position")]
    public float distance = 5f;
    public float height = 2f;
    public float targetHeight = 1f;
    public float followSmoothTime = 0.15f;
    public float rotationSmoothTime = 0.2f;

    [Header("Walking View")]
    public float walkingDistance = 1.8f;
    public float walkingHeight = 0.45f;
    public float walkingTargetHeight = 0.16f;
    public float targetSmoothTime = 0.08f;

    [Header("Speed Effects")]
    public float maxSpeed = 15f;
    public float speedZoom = 2f;
    public float normalFOV = 65f;
    public float maxFOV = 80f;
    public float lookAheadDistance = 1.5f;

    [Header("Drifting")]
    public float driftLookAmount = 0.8f;
    public float driftCameraTilt = 4f;

    [Header("Automatic Follow")]
    public float mouseSensitivity = 0.1f;
    public float minPitch = 10f;
    public float maxPitch = 65f;
    public float autoCenterDelay = 2f;
    public float autoCenterSpeed = 2f;
    [Tooltip("Hold the right mouse button for a small look-around offset.")]
    public float maximumPanYaw = 25f;
    public float maximumPanPitch = 9f;

    [Header("Collision")]
    public LayerMask collisionLayers = ~0;
    public float collisionRadius = 0.3f;
    public float collisionPadding = 0.2f;
    public float collisionSmoothTime = 0.05f;

    private readonly RaycastHit[] cameraHits = new RaycastHit[32];
    private Transform ignoredCart;
    private Transform ignoredFrog;
    private FrogHandleHang ignoredRagdoll;
    private Quaternion followRotation;
    private Vector3 smoothPivot;
    private bool pivotInitialized;
    private float modeBlend;
    private float followYaw;
    private float panYaw;
    private float panPitch;
    private float panYawVelocity;
    private float panPitchVelocity;
    private float lastPanTime;
    private PlayerCart activeCart;
    private float impactShake;
    public void AddImpact(float amount) { impactShake = Mathf.Max(impactShake, amount); }
    private Camera cam;

    public void SetTarget(Transform next, Rigidbody body)
    {
        target = next;
        targetRigidbody = body;
        activeCart = body != null ? body.GetComponent<PlayerCart>() : null;
        positionVelocity = Vector3.zero;
    }

    public void IgnorePlayer(Transform cart, Transform frog)
    {
        ignoredCart = cart;
        ignoredFrog = frog;
        ignoredRagdoll = frog != null ? frog.GetComponent<FrogHandleHang>() : null;
    }

    private Vector3 positionVelocity;
    private float currentYaw;
    private float currentPitch = 20f;
    private float yawVelocity;
    private float pitchVelocity;

    private float currentDistance;
    private float distanceVelocity;

    private float currentRoll;
    private float rollVelocity;


    private bool initialized;

    void OnEnable()
    {
        cam = GetComponent<Camera>();
        initialized = pivotInitialized = false;
        panYaw = panPitch = panYawVelocity = panPitchVelocity = 0f;
        yawVelocity = pitchVelocity = distanceVelocity = rollVelocity = 0f;
        currentRoll = impactShake = 0f;
        positionVelocity = Vector3.zero;
        followRotation = transform.rotation;
    }

    void Start()
    {
        cam = GetComponent<Camera>();
        followRotation = transform.rotation;

        if (target != null && targetRigidbody == null)
            targetRigidbody = target.GetComponent<Rigidbody>();

        activeCart = targetRigidbody != null ? targetRigidbody.GetComponent<PlayerCart>() : null;
        modeBlend = activeCart != null ? 1f : 0f;
        currentDistance = Mathf.Lerp(walkingDistance, distance, modeBlend);
        cam.nearClipPlane = 0.05f;

        if (target != null)
        {
            currentYaw = followYaw = target.eulerAngles.y;
            initialized = true;
        }
    }

    void LateUpdate()
    {
        if (target == null)
            return;

        if (!initialized)
        {
            currentYaw = followYaw = target.eulerAngles.y;
            currentDistance = activeCart != null ? distance : walkingDistance;
            initialized = true;
        }

        float dt = Time.deltaTime;

        if (dt <= 0f)
            return;

        Vector3 velocity = Vector3.zero;

        if (targetRigidbody != null)
            velocity = targetRigidbody.linearVelocity;

        Vector3 horizontalVelocity = Vector3.ProjectOnPlane(
            velocity,
            Vector3.up
        );

        float speed = horizontalVelocity.magnitude;
        float speedFactor = Mathf.Clamp01(speed / Mathf.Max(0.01f, maxSpeed));

        modeBlend = Mathf.MoveTowards(modeBlend, activeCart != null ? 1f : 0f, dt * 3.5f);
        HandleRotation(dt, horizontalVelocity, speed);
        HandlePosition(dt, horizontalVelocity, speedFactor);
        HandleFOV(dt, speedFactor);
        HandleDriftTilt(dt, velocity, speedFactor);
        impactShake = Mathf.MoveTowards(impactShake, 0f, dt * 0.3f);
        transform.position += transform.right * (Mathf.Sin(Time.time * 53f) * impactShake) +
            Vector3.up * (Mathf.Sin(Time.time * 67f) * impactShake * 0.5f);
    }

    void HandleRotation(float dt, Vector3 velocity, float speed)
    {
        float speedFactor = Mathf.Clamp01(speed / Mathf.Max(0.01f, maxSpeed));
        if (Input.GetMouseButton(1))
        {
            panYaw = Mathf.Clamp(panYaw + Input.GetAxis("Mouse X") * mouseSensitivity * 4f, -maximumPanYaw, maximumPanYaw);
            panPitch = Mathf.Clamp(panPitch - Input.GetAxis("Mouse Y") * mouseSensitivity * 4f, -maximumPanPitch, maximumPanPitch);
            lastPanTime = Time.time;
            panYawVelocity = panPitchVelocity = 0f;
        }
        else if (Time.time - lastPanTime > autoCenterDelay)
        {
            panYaw = Mathf.SmoothDamp(panYaw, 0f, ref panYawVelocity, 0.45f);
            panPitch = Mathf.SmoothDamp(panPitch, 0f, ref panPitchVelocity, 0.45f);
        }
        float targetYaw = followYaw;
        // Walking keeps a steady heading so camera-relative strafing cannot chase its own rotation.
        // While pushing/riding, steer the view using the cart's heading and the player's steering.
        if (activeCart != null)
        {
            Vector3 forward = Vector3.ProjectOnPlane(target.forward, Vector3.up);
            if (forward.sqrMagnitude > 0.3f && Vector3.Dot(target.up, Vector3.up) > 0.3f)
                targetYaw = Mathf.Atan2(forward.x, forward.z) * Mathf.Rad2Deg;
            if (speed > 2f && Vector3.Dot(velocity, forward) > 0f)
            {
                float velocityYaw = Mathf.Atan2(velocity.x, velocity.z) * Mathf.Rad2Deg;
                targetYaw = Mathf.LerpAngle(targetYaw, velocityYaw, speedFactor * driftLookAmount * 0.4f);
            }
            targetYaw += activeCart.SteeringInput * Mathf.Lerp(3f, 9f, speedFactor);
        }
        followYaw = Mathf.SmoothDampAngle(followYaw, targetYaw, ref yawVelocity,
            rotationSmoothTime / Mathf.Max(0.01f, autoCenterSpeed));
        currentYaw = followYaw + panYaw;
        currentPitch = Mathf.SmoothDampAngle(currentPitch, Mathf.Lerp(20f, 16f, speedFactor) + panPitch,
            ref pitchVelocity, rotationSmoothTime);
        currentPitch = Mathf.Clamp(currentPitch, minPitch, maxPitch);
    }

    void HandlePosition(float dt, Vector3 velocity, float speedFactor)
    {
        Vector3 pivot = target.position + Vector3.up * Mathf.Lerp(walkingTargetHeight, targetHeight, modeBlend);

        // Look ahead based on movement.
        Vector3 lookAhead = Vector3.ClampMagnitude(
            velocity * 0.15f,
            lookAheadDistance
        );

        pivot += lookAhead;
        if (!pivotInitialized || Vector3.SqrMagnitude(pivot - smoothPivot) > 64f)
        {
            smoothPivot = pivot;
            positionVelocity = Vector3.zero;
            pivotInitialized = true;
        }
        else smoothPivot = Vector3.SmoothDamp(smoothPivot, pivot, ref positionVelocity, targetSmoothTime);
        pivot = smoothPivot;

        float desiredDistance = Mathf.Lerp(walkingDistance, distance, modeBlend) +
            speedZoom * speedFactor * Mathf.Lerp(0.12f, 1f, modeBlend);

        Quaternion rotation = Quaternion.Euler(
            currentPitch,
            currentYaw,
            0f
        );

        Vector3 direction = rotation * Vector3.back;

        // Cast along the actual camera offset, including height. Ignore both player bodies.
        Vector3 desiredOffset = direction * desiredDistance + Vector3.up * Mathf.Lerp(walkingHeight, height, modeBlend);
        Vector3 castDirection = desiredOffset.normalized;
        float safeDistance = desiredOffset.magnitude;
        int hitCount = Physics.SphereCastNonAlloc(pivot, collisionRadius, castDirection,
            cameraHits, safeDistance, collisionLayers, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < hitCount; i++)
        {
            Transform hitTransform = cameraHits[i].transform;
            if (hitTransform.IsChildOf(target) ||
                (ignoredCart != null && hitTransform.IsChildOf(ignoredCart)) ||
                (ignoredFrog != null && hitTransform.IsChildOf(ignoredFrog)) ||
                (ignoredRagdoll != null && ignoredRagdoll.Owns(hitTransform))) continue;
            safeDistance = Mathf.Min(safeDistance, Mathf.Max(0.1f, cameraHits[i].distance - collisionPadding));
        }
        // Retract immediately; smoothing inward can leave the lens inside a wall.
        if (safeDistance < currentDistance) currentDistance = safeDistance;
        else currentDistance = Mathf.SmoothDamp(currentDistance, safeDistance,
            ref distanceVelocity, followSmoothTime);
        transform.position = pivot + castDirection * currentDistance;

        Vector3 lookDirection = pivot - transform.position;

        if (lookDirection.sqrMagnitude > 0.001f)
        {
            Quaternion desiredRotation = Quaternion.LookRotation(
                lookDirection.normalized,
                Vector3.up
            );

            followRotation = Quaternion.Slerp(
                followRotation,
                desiredRotation,
                1f - Mathf.Exp(-12f * dt)
            );
            transform.rotation = followRotation;
        }
    }

    void HandleFOV(float dt, float speedFactor)
    {
        float desiredFOV = Mathf.Lerp(
            normalFOV,
            maxFOV,
            speedFactor
        );

        cam.fieldOfView = Mathf.Lerp(
            cam.fieldOfView,
            desiredFOV,
            1f - Mathf.Exp(-3f * dt)
        );
    }

    void HandleDriftTilt(float dt, Vector3 velocity, float speedFactor)
    {
        float sidewaysSpeed = Vector3.Dot(
            velocity,
            target.right
        );

        float targetRoll = Mathf.Clamp(
            -sidewaysSpeed * driftCameraTilt * 0.15f,
            -driftCameraTilt,
            driftCameraTilt
        );

        currentRoll = Mathf.SmoothDamp(
            currentRoll,
            targetRoll,
            ref rollVelocity,
            0.2f
        );

        transform.rotation *= Quaternion.Euler(
            0f,
            0f,
            currentRoll
        );
    }
}