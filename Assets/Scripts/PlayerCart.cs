using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class PlayerCart : MonoBehaviour
{
    [Header("Movement")]
    public float acceleration = 18f;
    public float maxSpeed = 10f;
    public float reverseSpeed = 4f;
    [Header("Speed control")]
    [Range(3f, 18f)] public float speedLimit = 12f;
    public float inputSmoothing = 6f;
    public float braking = 25f;
    public float rollingResistance = 1.5f;

    [Header("Steering")]
    public float steeringSpeed = 125f;
    public float steeringResponse = 7f;
    public float steeringAcceleration = 12f;
    public float steeringDamping = 5f;
    public float lowSpeedSteering = 0.4f;
    public float highSpeedSteering = 0.7f;

    [Header("Drifting")]
    public float lateralFriction = 7f;
    public float driftFriction = 1.2f;
    public float driftSteeringMultiplier = 1.3f;
    public float minimumDriftSpeed = 3f;

    [Header("Stamina")]
    public float maxStamina = 100f;
    public float staminaDrain = 25f;
    public float staminaRecovery = 15f;
    public float staminaRecoveryDelay = 1f;

    [Header("Cardboard Brake")]
    public float cardboardBrakeStrength = 12f;
    public float cardboardSideFriction = 10f;

    [Header("Physics")]
    public float cartMass = 25f;
    public float centerOfMassHeight = -0.4f;
    public float cargoWeight = 0f;

    [Header("Control")]
    public bool playerControlled = true;
    public bool controlsLocked;
    [HideInInspector] public bool uiDriftHeld;
    [HideInInspector] public bool uiBrakeHeld;
    public float pushStaminaDrain = 3f;
    public float groundProbeDistance = 0.2f;
    public float gripMultiplier = 1f;

    private Rigidbody rb;
    private Collider bodyCollider;
    private bool grounded;
    private bool exhausted;
    private Vector3 wallNormal;
    private float lastWallContact = -10f;
    private readonly RaycastHit[] groundHits = new RaycastHit[12];
    public Rigidbody Body => rb;
    public bool IsGrounded => grounded;
    public bool IsBraking => cardboardBrakeInput;
    public float Speed => rb == null ? 0f : Vector3.ProjectOnPlane(rb.linearVelocity, Vector3.up).magnitude;

    private float throttle;
    private float steering;
    private float currentSteering;
    private float currentYawSpeed;

    private float stamina;
    private float lastStaminaUse;

    private bool driftInput;
    private bool cardboardBrakeInput;
    private bool isDrifting;

    public float Stamina => stamina;
    public float StaminaNormalized =>
        maxStamina > 0f ? stamina / maxStamina : 0f;

    public bool IsDrifting => isDrifting;
    public float SteeringInput => steering;

    void Awake()
    {
        rb = GetComponent<Rigidbody>();

        bodyCollider = GetComponentInChildren<Collider>();
        stamina = maxStamina;
        rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        rb.solverIterations = 12;
        rb.solverVelocityIterations = 6;
        rb.maxDepenetrationVelocity = 2.5f;
        rb.maxAngularVelocity = 7f;

        rb.mass = cartMass + cargoWeight;
        rb.interpolation = RigidbodyInterpolation.Interpolate;
        rb.centerOfMass = new Vector3(0, centerOfMassHeight, 0);

        rb.angularDamping = 2f;
    }

    void Update()
    {
        if (!playerControlled || controlsLocked || FrogPauseMenu.IsPaused)
        {
            throttle = steering = 0f;
            driftInput = cardboardBrakeInput = false;
            return;
        }
        if (Input.GetKeyDown(KeyCode.Equals) || Input.GetKeyDown(KeyCode.KeypadPlus)) speedLimit = Mathf.Min(18f, speedLimit + 1f);
        if (Input.GetKeyDown(KeyCode.Minus) || Input.GetKeyDown(KeyCode.KeypadMinus)) speedLimit = Mathf.Max(3f, speedLimit - 1f);
        speedLimit = Mathf.Clamp(speedLimit + Input.GetAxis("Mouse ScrollWheel") * 5f, 3f, 18f);
        throttle = Mathf.MoveTowards(throttle, Input.GetAxisRaw("Vertical"), inputSmoothing * Time.deltaTime);
        steering = Input.GetAxisRaw("Horizontal");

        driftInput = Input.GetKey(KeyCode.Space) || uiDriftHeld;
        cardboardBrakeInput = Input.GetKey(KeyCode.LeftShift) || uiBrakeHeld;
    }

    void FixedUpdate()
    {
        rb.mass = Mathf.Max(0.01f, cartMass + cargoWeight);

        grounded = false;
        if (bodyCollider != null && Vector3.Dot(transform.up, Vector3.up) > 0.35f)
        {
            Bounds bounds = bodyCollider.bounds;
            int count = Physics.RaycastNonAlloc(bounds.center, Vector3.down, groundHits,
                bounds.extents.y + groundProbeDistance, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
                if (groundHits[i].rigidbody != rb && groundHits[i].normal.y > 0.5f)
                    grounded = true;
        }
        UpdateDrifting();
        if (grounded)
        {
            ApplyMovement();
            ApplySteering();
            ApplyFriction();
            ApplyCardboardBrake();
        }
        UpdateStamina();
    }

    void UpdateDrifting()
    {
        Vector3 velocity = Vector3.ProjectOnPlane(
            rb.linearVelocity,
            Vector3.up
        );

        isDrifting =
            grounded && !exhausted && driftInput &&
            !cardboardBrakeInput &&
            stamina > 0f &&
            velocity.magnitude >= minimumDriftSpeed;
    }

    void ApplyMovement()
    {
        float forwardSpeed = Vector3.Dot(
            rb.linearVelocity,
            transform.forward
        );

        float targetSpeed = throttle >= 0f
            ? Mathf.Min(maxSpeed, speedLimit)
            : reverseSpeed;

        if (Mathf.Abs(throttle) < 0.01f || cardboardBrakeInput)
            return;

        bool brakingNow =
            Mathf.Abs(forwardSpeed) > 0.5f &&
            Mathf.Sign(throttle) != Mathf.Sign(forwardSpeed);

        float force = brakingNow ? braking : acceleration;

        if (!brakingNow &&
            Mathf.Sign(forwardSpeed) == Mathf.Sign(throttle) &&
            Mathf.Abs(forwardSpeed) >= targetSpeed)
        {
            return;
        }

        Vector3 drive = Vector3.ProjectOnPlane(transform.forward, Vector3.up).normalized * throttle * force *
            (cartMass / Mathf.Max(1f, rb.mass)) * (stamina > 0f ? 1f : 0.35f);
        // Stop feeding acceleration into an upright wall; allow reversing and sliding along it.
        if (Time.fixedTime - lastWallContact < 0.08f && Vector3.Dot(drive, wallNormal) < 0f)
            drive = Vector3.ProjectOnPlane(drive, wallNormal);
        rb.AddForce(drive, ForceMode.Acceleration);
    }

    void OnCollisionStay(Collision collision)
    {
        if (collision.rigidbody != null && !collision.rigidbody.isKinematic) return;
        for (int i = 0; i < collision.contactCount; i++)
        {
            Vector3 normal = collision.GetContact(i).normal;
            if (Mathf.Abs(normal.y) > 0.65f) continue;
            wallNormal = Vector3.ProjectOnPlane(normal, Vector3.up).normalized;
            lastWallContact = Time.fixedTime;
        }
    }

    void ApplySteering()
    {
        float dt = Time.fixedDeltaTime;

        float forwardSpeed = Vector3.Dot(
            rb.linearVelocity,
            transform.forward
        );

        float speed = Mathf.Abs(forwardSpeed);

        float weightFactor = cartMass /
            Mathf.Max(0.01f, cartMass + cargoWeight);

        currentSteering = Mathf.MoveTowards(
            currentSteering,
            steering,
            steeringResponse * weightFactor * dt
        );

        float speedFactor = Mathf.InverseLerp(
            0f,
            Mathf.Max(0.01f, maxSpeed),
            speed
        );

        float steeringFactor = Mathf.Lerp(
            lowSpeedSteering,
            highSpeedSteering,
            speedFactor
        );

        // No strong steering when completely stationary.
        steeringFactor *= Mathf.Clamp01(speed / 0.5f);

        float direction = forwardSpeed >= 0f ? 1f : -1f;

        float driftMultiplier = isDrifting
            ? driftSteeringMultiplier
            : 1f;

        float targetYawSpeed =
            currentSteering *
            steeringSpeed *
            Mathf.Deg2Rad *
            steeringFactor *
            driftMultiplier *
            direction;

        currentYawSpeed = Mathf.MoveTowards(
            currentYawSpeed,
            targetYawSpeed,
            steeringAcceleration * dt
        );

        float actualYawSpeed = Vector3.Dot(
            rb.angularVelocity,
            Vector3.up
        );

        float yawError = currentYawSpeed - actualYawSpeed;

        float yawAcceleration =
            yawError * steeringDamping;

        rb.AddTorque(
            Vector3.up * yawAcceleration,
            ForceMode.Acceleration
        );
    }

    void ApplyFriction()
    {
        Vector3 velocity = rb.linearVelocity;

        Vector3 lateralVelocity =
            Vector3.ProjectOnPlane(transform.right, Vector3.up).normalized *
            Vector3.Dot(velocity, Vector3.ProjectOnPlane(transform.right, Vector3.up).normalized);

        float friction = isDrifting
            ? driftFriction
            : lateralFriction;
        friction *= gripMultiplier;

        rb.AddForce(
            -lateralVelocity * friction,
            ForceMode.Acceleration
        );

        if (Mathf.Abs(throttle) < 0.01f)
        {
            Vector3 horizontalVelocity =
                Vector3.ProjectOnPlane(velocity, Vector3.up);

            rb.AddForce(
                -horizontalVelocity * rollingResistance,
                ForceMode.Acceleration
            );
        }
    }

    void ApplyCardboardBrake()
    {
        if (!cardboardBrakeInput)
            return;

        Vector3 horizontalVelocity =
            Vector3.ProjectOnPlane(rb.linearVelocity, Vector3.up);

        if (horizontalVelocity.sqrMagnitude < 0.001f)
            return;

        Vector3 sidewaysVelocity = Vector3.ProjectOnPlane(transform.right, Vector3.up).normalized *
            Vector3.Dot(horizontalVelocity, Vector3.ProjectOnPlane(transform.right, Vector3.up).normalized);
        Vector3 resistance = -horizontalVelocity.normalized * cardboardBrakeStrength -
            sidewaysVelocity * cardboardSideFriction;
        // Limit each component independently; cargo still increases stopping momentum through mass.
        float maxAcceleration = horizontalVelocity.magnitude / Time.fixedDeltaTime;
        rb.AddForce(Vector3.ClampMagnitude(resistance, maxAcceleration) *
            (cartMass / Mathf.Max(1f, rb.mass)), ForceMode.Acceleration);
    }

    void UpdateStamina()
    {
        float dt = Time.fixedDeltaTime;

        if (isDrifting || (grounded && Mathf.Abs(throttle) > 0.01f && !cardboardBrakeInput))
        {
            float weightMultiplier =
                1f + cargoWeight / Mathf.Max(1f, cartMass);

            stamina -= (isDrifting ? staminaDrain : pushStaminaDrain) * weightMultiplier * dt;
            stamina = Mathf.Max(0f, stamina);

            lastStaminaUse = Time.time;
        }
        if (stamina <= 0f) exhausted = true;
        if (stamina >= maxStamina * 0.2f) exhausted = false;

        if (!isDrifting && Mathf.Abs(throttle) < 0.01f && Time.time - lastStaminaUse >= staminaRecoveryDelay)
        {
            stamina += staminaRecovery * dt;
            stamina = Mathf.Min(maxStamina, stamina);
        }
    }

    public void AddCargo(float weight)
    {
        cargoWeight = Mathf.Max(0f, cargoWeight + weight);
    }

    public void RemoveCargo(float weight)
    {
        cargoWeight = Mathf.Max(0f, cargoWeight - weight);
    }
}
