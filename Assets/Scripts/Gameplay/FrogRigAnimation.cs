using UnityEngine;
using UnityEngine.Serialization;

// Supplied skeletal clips run beneath the controller's procedural spring lean.
[DefaultExecutionOrder(150)]
public class FrogRigAnimation : MonoBehaviour
{
    public FrogController frog;
    public Animation rig;
    [FormerlySerializedAs("handleRagdoll")]
    public FrogHandleHang handleHang;
    private string idle, walk, run, jump, duck, hit, current;
    private float reactUntil;
    private Transform upperLeft, lowerLeft, handLeft, upperRight, lowerRight, handRight, head;

    public void ReactToImpact() { reactUntil = Time.time + 0.4f; }

    void OnEnable()
    {
        if (handleHang == null) handleHang = GetComponent<FrogHandleHang>();
        if (rig == null) rig = GetComponentInChildren<Animation>();
        if (rig == null) return;
        rig.enabled = true;
        rig.cullingType = AnimationCullingType.AlwaysAnimate;
        current = null;
        foreach (AnimationState state in rig)
        {
            string clip = state.name.ToLowerInvariant();
            if (clip.EndsWith("idle") && !clip.EndsWith("jump_idle")) idle = state.name;
            if (clip.EndsWith("walk")) walk = state.name;
            if (clip.EndsWith("run")) run = state.name;
            if (clip.EndsWith("jump_idle")) jump = state.name;
            if (clip.EndsWith("duck")) duck = state.name;
            if (clip.EndsWith("hitreact")) hit = state.name;
            state.wrapMode = WrapMode.Loop;
        }
        rig.playAutomatically = false;
        rig.Stop();
        if (idle != null)
        {
            rig.Play(idle);
            rig.Sample();
            current = idle;
        }
        FrogCartSceneSetup.FitFrogVisual(frog);
        foreach (Transform bone in rig.GetComponentsInChildren<Transform>())
        {
            switch (bone.name)
            {
                case "UpperArm.L": upperLeft = bone; break;
                case "LowerArm.L": lowerLeft = bone; break;
                case "Middle1.L": handLeft = bone; break;
                case "UpperArm.R": upperRight = bone; break;
                case "LowerArm.R": lowerRight = bone; break;
                case "Middle1.R": handRight = bone; break;
                case "Head": head = bone; break;
            }
        }
    }

    void Update()
    {
        if (rig == null || frog == null || frog.Body == null ||
            (handleHang != null && handleHang.IsActive)) return;
        string desired = idle;
        if (frog.Mode == FrogController.TravelMode.Pushing && frog.cart.Speed > 0.2f) desired = run ?? walk ?? idle;
        else if (frog.Mode == FrogController.TravelMode.Walking)
        {
            if (!frog.Grounded) desired = jump ?? idle;
            else if (frog.Body.linearVelocity.sqrMagnitude > 0.1f) desired = walk ?? run ?? idle;
        }
        if (frog.Mode == FrogController.TravelMode.Riding) desired = duck ?? idle;
        if (Time.time < reactUntil && hit != null) desired = hit;
        if (desired == null || (desired == current && rig.IsPlaying(desired))) return;
        current = desired;
        rig.CrossFade(current, 0.12f);
        if (current == duck)
        {
            rig[current].time = rig[current].length * 0.4f;
            rig[current].speed = 0f;
        }
        else rig[current].speed = 1f;
    }
    void LateUpdate()
    {
        if (FrogPauseMenu.IsPaused || Time.deltaTime <= 0f) return;
        if (frog == null || rig == null || (handleHang != null && handleHang.IsActive)) return;
        if (head != null && frog.Mode != FrogController.TravelMode.Walking)
            head.rotation *= Quaternion.Euler(0, frog.cart.SteeringInput * 8f, 0);
        if (frog.trip == null || frog.trip.Held == null || frog.Mode != FrogController.TravelMode.Walking) return;
        GroceryItem held = frog.trip.Held;
        Vector3 center = held.CarryTarget.TransformPoint(held.CarryOffset) - frog.transform.forward * 0.07f;
        Reach(upperLeft, lowerLeft, handLeft, center - frog.transform.right * 0.07f, -frog.transform.right);
        Reach(upperRight, lowerRight, handRight, center + frog.transform.right * 0.07f, frog.transform.right);
    }

    static void Reach(Transform upper, Transform lower, Transform wrist, Vector3 target, Vector3 pole)
    {
        if (upper == null || lower == null || wrist == null) return;
        Vector3 shoulder = upper.position;
        float first = Vector3.Distance(shoulder, lower.position);
        float second = Vector3.Distance(lower.position, wrist.position);
        Vector3 delta = target - shoulder;
        if (first < 0.0001f || second < 0.0001f || delta.sqrMagnitude < 0.0001f) return;
        float distance = Mathf.Clamp(delta.magnitude, Mathf.Abs(first - second) + 0.001f, first + second - 0.001f);
        Vector3 direction = delta.normalized;
        Vector3 bend = Vector3.ProjectOnPlane(pole + Vector3.down * 0.4f, direction).normalized;
        float cosine = Mathf.Clamp((first * first + distance * distance - second * second) / (2f * first * distance), -1f, 1f);
        Vector3 elbow = shoulder + direction * (first * cosine) + bend * (first * Mathf.Sqrt(1f - cosine * cosine));
        upper.rotation = Quaternion.FromToRotation(lower.position - shoulder, elbow - shoulder) * upper.rotation;
        lower.rotation = Quaternion.FromToRotation(wrist.position - lower.position, target - lower.position) * lower.rotation;
    }
}
