using UnityEngine;

// Human-sized shoppers follow simple reserved aisle routes. No runtime navmesh or per-frame searches.
[RequireComponent(typeof(Rigidbody), typeof(CapsuleCollider))]
public class ShopperPatrol : MonoBehaviour
{
    public ShoppingTrip trip;
    public string displayName = "Shopper";
    public Transform visual;
    public Animation animationRig;
    public Vector3[] waypoints;
    public float moveSpeed = 0.9f;
    public float turnSpeed = 110f;
    public float waitAtCorner = 1.8f;
    public float avoidanceDistance = 0.8f;
    public bool stationary;
    public string InteractionName => displayName;
    public bool CanGreet => trip != null && trip.frog != null && !trip.Finished &&
        Vector3.Distance(transform.position, trip.frog.transform.position) <= 3f;

    Rigidbody body;
    CapsuleCollider capsule;
    readonly RaycastHit[] obstacles = new RaycastHit[12];
    int obstacleMask;
    int waypoint;
    int routeDirection = 1;
    float waitUntil;
    float blockedFor;
    float greetingUntil;
    bool moving;
    string idleClip, walkClip, greetingClip, currentClip;

    void Awake()
    {
        body = GetComponent<Rigidbody>();
        capsule = GetComponent<CapsuleCollider>();
        body.isKinematic = true;
        body.useGravity = false;
        body.interpolation = RigidbodyInterpolation.Interpolate;
        body.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
        obstacleMask = LayerMask.GetMask(FrogCartLayers.World, FrogCartLayers.Cart, FrogCartLayers.Frog);
    }

    void OnEnable()
    {
        currentClip = null;
        if (animationRig == null) animationRig = GetComponentInChildren<Animation>();
        if (animationRig == null) return;
        animationRig.enabled = true;
        animationRig.playAutomatically = false;
        animationRig.cullingType = AnimationCullingType.BasedOnRenderers;
        foreach (AnimationState state in animationRig)
        {
            string name = state.name.ToLowerInvariant();
            if (name.Contains("|idle|") || name == "idle") idleClip = state.name;
            if (name.Contains("|walk|") || name == "walk") walkClip = state.name;
            if (name.Contains("emote-yes")) greetingClip = state.name;
            state.wrapMode = WrapMode.Loop;
        }
        if (greetingClip != null) animationRig[greetingClip].wrapMode = WrapMode.Once;
        if (walkClip != null) animationRig[walkClip].speed = Mathf.Clamp(moveSpeed / 1.1f, 0.6f, 1.4f);
    }

    void FixedUpdate()
    {
        moving = false;
        if (FrogPauseMenu.IsPaused || (trip != null && trip.Finished)) return;
        if (Time.time < greetingUntil)
        {
            Face(trip.frog.transform.position - body.position);
            return;
        }
        if (stationary || waypoints == null || waypoints.Length < 2 || Time.time < waitUntil) return;
        Vector3 delta = waypoints[waypoint] - body.position;
        delta.y = 0f;
        if (delta.sqrMagnitude < 0.08f)
        {
            waypoint = (waypoint + routeDirection + waypoints.Length) % waypoints.Length;
            waitUntil = Time.time + waitAtCorner;
            return;
        }
        Vector3 direction = delta.normalized;
        float radius = capsule.radius;
        Vector3 bottom = body.position + Vector3.up * (radius + 0.06f);
        Vector3 top = body.position + Vector3.up * Mathf.Max(radius + 0.06f, capsule.height - radius);
        int hits = Physics.CapsuleCastNonAlloc(bottom, top, radius, direction, obstacles,
            avoidanceDistance, obstacleMask, QueryTriggerInteraction.Ignore);
        bool blocked = false;
        for (int i = 0; i < hits; i++)
        {
            if (obstacles[i].rigidbody == body || obstacles[i].normal.y > 0.7f) continue;
            blocked = true;
        }
        if (blocked)
        {
            blockedFor += Time.fixedDeltaTime;
            if (blockedFor > 2f)
            {
                routeDirection = -routeDirection;
                waypoint = (waypoint + routeDirection + waypoints.Length) % waypoints.Length;
                waitUntil = Time.time + 0.8f;
                blockedFor = 0f;
            }
            return;
        }
        blockedFor = 0f;
        Face(direction);
        body.MovePosition(body.position + direction * Mathf.Min(moveSpeed * Time.fixedDeltaTime, delta.magnitude));
        moving = true;
    }

    void Face(Vector3 direction)
    {
        direction.y = 0f;
        if (direction.sqrMagnitude < 0.0001f) return;
        body.MoveRotation(Quaternion.RotateTowards(body.rotation, Quaternion.LookRotation(direction), turnSpeed * Time.fixedDeltaTime));
    }

    void Update()
    {
        if (animationRig == null || FrogPauseMenu.IsPaused) return;
        string desired = Time.time < greetingUntil ? greetingClip ?? idleClip : moving ? walkClip ?? idleClip : idleClip;
        if (desired == null || (desired == currentClip && animationRig.IsPlaying(desired))) return;
        currentClip = desired;
        animationRig.CrossFade(desired, 0.18f);
    }

    public void Greet()
    {
        if (!CanGreet)
        {
            if (trip != null) trip.Notify("Move closer to say hello.");
            return;
        }
        greetingUntil = Time.time + 2.6f;
        waitUntil = greetingUntil + 0.8f;
        trip.Notify(displayName + ": Watch your step, little shopper!");
    }
}
