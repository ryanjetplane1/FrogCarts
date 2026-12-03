using UnityEngine;

[RequireComponent(typeof(Rigidbody), typeof(CapsuleCollider))]
public class FrogController : MonoBehaviour
{
    public PlayerCart cart;
    public CartCamera followCamera;
    public ShoppingTrip trip;
    public Transform visual;
    public float walkSpeed = 2.8f;
    public float jumpSpeed = 4.8f;
    [Header("Walking feel")]
    public float inputSmoothTime = 0.12f;
    public float movementAcceleration = 22f;
    public float sprintMultiplier = 1.5f;
    public float jumpBuffer = 0.12f;
    public float coyoteTime = 0.1f;
    public float interactionDistance = 1.8f;
    public Vector3 rideOffset = new Vector3(0, 0.65f, 0);
    public Vector3 pushOffset = new Vector3(0, 0.25f, -0.85f);

    public enum TravelMode { Walking, Pushing, Riding }
    public TravelMode Mode { get; private set; }
    public Rigidbody Body { get; private set; }
    public bool Grounded { get; private set; }

    private CapsuleCollider capsule;
    private Vector2 movement;
    private Vector2 rawMovement;
    private Vector2 movementVelocity;
    private bool sprinting;
    private float jumpPressedAt = -10f;
    private float lastGroundedAt = -10f;
    private float landingSquash;
    private bool wasGrounded;
    private Vector3 visualVelocity;
    private Vector3 lean;
    private Vector3 lastCartVelocity;
    private readonly RaycastHit[] groundHits = new RaycastHit[16];
    private readonly Collider[] exitHits = new Collider[16];
    private readonly RaycastHit[] exitPathHits = new RaycastHit[16];
    private float crashCooldown;

    void Awake()
    {
        Body = GetComponent<Rigidbody>();
        capsule = GetComponent<CapsuleCollider>();
        Body.constraints = RigidbodyConstraints.FreezeRotation;
        Body.interpolation = RigidbodyInterpolation.Interpolate;
        Body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
    }

    void Start()
    {
        cart.playerControlled = false;
        followCamera.IgnorePlayer(cart.transform, transform);
        followCamera.SetTarget(transform, Body);
        lastCartVelocity = cart.Body.linearVelocity;
    }

    void Update()
    {
        if ((trip != null && trip.Finished) || FrogPauseMenu.IsPaused) return;
        rawMovement = Vector2.ClampMagnitude(new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical")), 1f);
        movement = Vector2.SmoothDamp(movement, rawMovement, ref movementVelocity, inputSmoothTime);
        sprinting = Input.GetKey(KeyCode.LeftShift);
        landingSquash = Mathf.MoveTowards(landingSquash, 0f, Time.deltaTime * 5f);
        if (Input.GetKeyDown(KeyCode.Space)) RequestJump();
        if (Input.GetKeyDown(KeyCode.E))
        {
            if (Mode != TravelMode.Walking) TryExitCart();
            else if (!trip.TryInteract()) TryUseCart(TravelMode.Pushing);
        }
        if (Input.GetKeyDown(KeyCode.F))
        {
            if (Mode == TravelMode.Walking) TryUseCart(TravelMode.Riding);
            else if (Mode == TravelMode.Pushing) SetMode(TravelMode.Riding);
            else TryExitCart();
        }
        if (Input.GetKeyDown(KeyCode.Q) && Mode == TravelMode.Walking) trip.DropHeld();
        if (Input.GetKeyDown(KeyCode.T) && Vector3.Distance(transform.position, cart.transform.position) < 2.5f)
            RecoverCart();
    }

    void FixedUpdate()
    {
        if (Mode != TravelMode.Walking || (trip != null && trip.Finished)) return;
        Grounded = false;
        int count = Physics.RaycastNonAlloc(transform.position + Vector3.up * 0.1f, Vector3.down,
            groundHits, 0.28f, ~0, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < count; i++)
            if (groundHits[i].rigidbody != Body && groundHits[i].normal.y > 0.55f) Grounded = true;

        if (Body.linearVelocity.y > 0.2f) Grounded = false;
        if (Grounded)
        {
            lastGroundedAt = Time.time;
            if (!wasGrounded) landingSquash = 1f;
        }
        wasGrounded = Grounded;
        Vector3 forward = Vector3.ProjectOnPlane(followCamera.transform.forward, Vector3.up).normalized;
        Vector3 right = Vector3.Cross(Vector3.up, forward);
        Vector3 desired = Vector3.ClampMagnitude(forward * movement.y + right * movement.x, 1f) * walkSpeed * (sprinting ? sprintMultiplier : 1f);
        if (trip.bounds != null) desired = trip.bounds.LimitWalking(Body.position, desired);
        Vector3 horizontal = Vector3.ProjectOnPlane(Body.linearVelocity, Vector3.up);
        Body.AddForce(Vector3.ClampMagnitude((desired - horizontal) / Time.fixedDeltaTime,
            Grounded ? movementAcceleration : 6f), ForceMode.Acceleration);
        if (desired.sqrMagnitude > 0.01f)
            Body.MoveRotation(Quaternion.Slerp(Body.rotation, Quaternion.LookRotation(desired),
                12f * Time.fixedDeltaTime));
        if (Time.time - jumpPressedAt <= jumpBuffer && Time.time - lastGroundedAt <= coyoteTime)
        {
            Body.linearVelocity = new Vector3(Body.linearVelocity.x, jumpSpeed, Body.linearVelocity.z);
            jumpPressedAt = lastGroundedAt = -10f;
        }
    }

    void LateUpdate()
    {
        if (FrogPauseMenu.IsPaused || Time.deltaTime <= 0f) return;
        if (cart == null || cart.Body == null) return;
        Vector3 velocity = cart.Body.linearVelocity;
        Vector3 acceleration = (velocity - lastCartVelocity) / Mathf.Max(0.001f, Time.deltaTime);
        lastCartVelocity = velocity;
        if (Mode != TravelMode.Walking)
        {
            Vector3 offset = Mode == TravelMode.Riding ? rideOffset : pushOffset;
            transform.SetPositionAndRotation(cart.transform.TransformPoint(offset),
                Quaternion.Euler(0, cart.transform.eulerAngles.y, 0));
        }
        if (visual == null) return;
        Vector3 localAcceleration = cart.transform.InverseTransformDirection(acceleration);
        Vector3 targetLean = Mode == TravelMode.Walking ? Vector3.zero :
            new Vector3(-localAcceleration.z * 1.1f, 0, localAcceleration.x * 1.8f);
        targetLean = Vector3.ClampMagnitude(targetLean, 28f);
        lean = Vector3.SmoothDamp(lean, targetLean, ref visualVelocity, 0.16f);
        float hop = Mode == TravelMode.Walking && Grounded ?
            Mathf.Abs(Mathf.Sin(Time.time * 14f)) * Mathf.Clamp01(Body.linearVelocity.magnitude) * 0.045f : 0f;
        visual.localPosition = Vector3.up * hop;
        visual.localRotation = Quaternion.Euler(lean);
        float squash = Mode == TravelMode.Walking ? landingSquash : 0f;
        Vector3 squashScale = new Vector3(1f + squash * 0.12f, 1f - squash * 0.18f, 1f + squash * 0.08f);
        visual.localScale = Vector3.Lerp(visual.localScale, squashScale, 1f - Mathf.Exp(-16f * Time.deltaTime));
    }

    public bool TryUseCart(TravelMode mode)
    {
        if (trip.Finished || !trip.CanReachCart() || Vector3.Distance(transform.position, cart.transform.position) > interactionDistance) return false;
        if (Vector3.Dot(cart.transform.up, Vector3.up) < 0.45f)
        {
            trip.Notify("The cart tipped! Click RIGHT CART nearby.");
            return false;
        }
        if (!trip.StowHeld()) return false;
        SetMode(mode);
        return true;
    }

    void SetMode(TravelMode mode)
    {
        Mode = mode;
        capsule.enabled = false;
        if (!Body.isKinematic) Body.linearVelocity = Vector3.zero;
        Body.isKinematic = true;
        cart.playerControlled = true;
        followCamera.SetTarget(cart.transform, cart.Body);
    }

    public bool TryExitCart()
    {
        Vector3 center = cart.transform.position;
        for (int i = 0; i < 4; i++)
        {
            Vector3 direction = Quaternion.Euler(0, cart.transform.eulerAngles.y + i * 90f, 0) * Vector3.right;
            Vector3 candidate = center + direction * 1.3f;
            if (trip.bounds != null && !trip.bounds.Contains(candidate, capsule.radius + 0.1f)) continue;
            int pathCount = Physics.SphereCastNonAlloc(center + Vector3.up * 0.3f, capsule.radius,
                direction, exitPathHits, 1.3f, LayerMask.GetMask(FrogCartLayers.World), QueryTriggerInteraction.Ignore);
            bool pathBlocked = false;
            for (int path = 0; path < pathCount; path++)
                if (exitPathHits[path].normal.y < 0.6f) pathBlocked = true;
            if (pathBlocked) continue;
            if (!Physics.Raycast(candidate + Vector3.up * 3f, Vector3.down, out RaycastHit ground,
                6f, ~0, QueryTriggerInteraction.Ignore) || ground.rigidbody == cart.Body || ground.normal.y < 0.6f) continue;
            candidate = ground.point + Vector3.up * 0.03f;
            int count = Physics.OverlapCapsuleNonAlloc(candidate + Vector3.up * 0.15f,
                candidate + Vector3.up * 0.36f, 0.14f, exitHits, ~0, QueryTriggerInteraction.Ignore);
            bool blocked = false;
            for (int j = 0; j < count; j++) if (exitHits[j].attachedRigidbody != Body) blocked = true;
            if (blocked) continue;
            FrogHandleHang ragdoll = GetComponent<FrogHandleHang>();
            if (ragdoll != null) ragdoll.ReleaseGrip();
            Mode = TravelMode.Walking;
            transform.position = candidate;
            Body.position = candidate;
            Body.isKinematic = false;
            capsule.enabled = true;
            Body.linearVelocity = Vector3.ClampMagnitude(cart.Body.linearVelocity, 4f);
            cart.playerControlled = false;
            followCamera.SetTarget(transform, Body);
            return true;
        }
        trip.Notify("Exit blocked. Move the cart into an open aisle.");
        return false;
    }

    public void OnCartCrash(float speed)
    {
        if (Mode == TravelMode.Walking || speed < 7f || Time.time < crashCooldown || trip.Finished) return;
        crashCooldown = Time.time + 1.5f;
        trip.Damage(Mathf.RoundToInt(speed * 2f));
        GetComponent<FrogRigAnimation>().ReactToImpact();
        if (speed > 10f && TryExitCart()) Body.AddForce(Vector3.up * 3f, ForceMode.VelocityChange);
    }

    public void RequestJump()
    {
        if (Mode == TravelMode.Walking && !FrogPauseMenu.IsPaused && !trip.Finished)
            jumpPressedAt = Time.time;
    }

    public void RecoverCart()
    {
        if (cart.Speed > 1.5f || Vector3.Dot(cart.transform.up, Vector3.up) > 0.6f) return;
        if (Mode != TravelMode.Walking && !TryExitCart()) return;
        Quaternion rotation = Quaternion.Euler(0, cart.transform.eulerAngles.y, 0);
        cart.Body.position += Vector3.up * 0.8f;
        cart.Body.rotation = rotation;
        cart.Body.linearVelocity = cart.Body.angularVelocity = Vector3.zero;
        trip.Damage(5);
        trip.Notify("Cart recovered. Careful, little guy!");
    }
}
