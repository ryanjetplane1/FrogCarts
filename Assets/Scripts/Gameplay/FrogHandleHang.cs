using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.Scripting.APIUpdating;

// Predictable hanging animation: no extra physics bodies or joints are created.
[MovedFrom(true, null, "Assembly-CSharp", "FrogHandleRagdoll")]
[DefaultExecutionOrder(100)]
[AddComponentMenu("Frog Cart/Scripted Handle Hang")]
public class FrogHandleHang : MonoBehaviour
{
    public float startSpeed = 3.4f;
    public float recoverSpeed = 1.8f;
    public float recoveryDelay = 0.3f;
    public Vector3 handleCenter = new Vector3(0f, 0.776000023f, -0.514999986f);
    [FormerlySerializedAs("handleHalfWidth")]
    [Min(0.04f), Tooltip("Total distance between both hands on the handle, in metres.")]
    public float handSpacing = 0.2f;
    [Header("Hanging animation")]
    public float swingSmoothTime = 0.26f;
    public float maximumSwing = 32f;
    public float trailingLean = 1.4f;
    public bool IsActive { get; private set; }
    public float HandAnchorError { get; private set; }
    public int GripCount => IsActive ? 2 : 0;
    public Vector3 BodyPosition => torso != null ? torso.position : transform.position;
    public bool RigReady => rig != null && bones != null && body != null && torso != null;
    public string RigStatus => "rig=" + (rig != null) + " bones=" + (bones != null ? bones.Length : 0) +
        " body=" + (body != null) + " torso=" + (torso != null);
    public float LastUpdateTime { get; private set; }

    class Arm
    {
        public Transform upper, lower, wrist;
        public Transform[] fingers;
        public float firstLength, secondLength;
    }

    FrogController frog;
    Animation rig;
    Transform body, torso, leftLeg, rightLeg, leftShin, rightShin, leftFoot, rightFoot, leftEnd, rightEnd;
    Transform[] bones;
    Vector3[] positions;
    Quaternion[] rotations;
    Vector3[] scales;
    Arm left, right;
    Vector3 lastVelocity;
    Vector2 swing, swingVelocity;
    Quaternion bodyOrientation;
    float slowSince = -1f;
    float nextRigRetry;

    void OnEnable() { Initialize(); }
    void Start() { Initialize(); }
    void Initialize()
    {
        frog = GetComponent<FrogController>();
        FrogRigAnimation animation = GetComponent<FrogRigAnimation>();
        rig = animation != null ? animation.rig : null;
        if (rig == null) rig = GetComponentInChildren<Animation>();
        if (rig == null || RigReady) return;
        // The FBX Animation component can sit beside the armature instead of
        // above it. Search the visual hierarchy, then work only on the bones.
        Transform skeletonRoot = rig.transform;
        if (frog != null && frog.visual != null)
            foreach (Transform candidate in frog.visual.GetComponentsInChildren<Transform>(true))
                if (candidate.name == "Body" && candidate.parent != null)
                { skeletonRoot = candidate.parent; break; }
        bones = skeletonRoot.GetComponentsInChildren<Transform>(true);
        positions = new Vector3[bones.Length];
        rotations = new Quaternion[bones.Length];
        scales = new Vector3[bones.Length];
        body = Bone("Body"); torso = Bone("Torso");
        leftLeg = Bone("UpperLeg.L"); rightLeg = Bone("UpperLeg.R");
        leftShin = Bone("LowerLeg.L"); rightShin = Bone("LowerLeg.R");
        leftFoot = Bone("Foot.L"); rightFoot = Bone("Foot.R");
        leftEnd = Bone("LowerLeg.L_end"); rightEnd = Bone("LowerLeg.R_end");
        left = MakeArm(".L"); right = MakeArm(".R");
    }

    Transform Bone(string name)
    {
        foreach (Transform candidate in bones) if (candidate.name == name) return candidate;
        return null;
    }
    Arm MakeArm(string side)
    {
        return new Arm {
            upper = Bone("UpperArm" + side), lower = Bone("LowerArm" + side), wrist = Bone("Middle1" + side),
            fingers = new[] { Bone("Pinky1" + side), Bone("Middle1" + side), Bone("Index1" + side), Bone("Thumb1" + side) }
        };
    }

    void LateUpdate()
    {
        LastUpdateTime = Time.time;
        if (!RigReady && Time.time >= nextRigRetry)
        {
            nextRigRetry = Time.time + 1f;
            Initialize();
        }
        if (frog == null || frog.cart == null || frog.cart.Body == null || rig == null || bones == null ||
            FrogPauseMenu.IsPaused || Time.deltaTime <= 0f) return;
        Vector3 velocity = frog.cart.Body.linearVelocity;
        Vector3 acceleration = (velocity - lastVelocity) / Mathf.Max(0.001f, Time.deltaTime);
        lastVelocity = velocity;
        bool pushing = frog.Mode == FrogController.TravelMode.Pushing && !frog.trip.Finished;
        if (!IsActive)
        {
            if (!pushing || frog.cart.Speed < startSpeed || body == null || torso == null) return;
            BeginHang();
        }
        if (!pushing) { ReleaseGrip(); return; }
        if (frog.cart.Speed < recoverSpeed)
        {
            if (slowSince < 0f) slowSince = Time.time;
            if (Time.time - slowSince >= recoveryDelay) { ReleaseGrip(); return; }
        }
        else slowSince = -1f;
        RestorePose();
        Vector3 localAcceleration = frog.cart.transform.InverseTransformDirection(acceleration);
        Vector2 targetSwing = new Vector2(
            Mathf.Clamp(frog.cart.Speed * trailingLean - localAcceleration.z * 0.8f, -maximumSwing, maximumSwing),
            Mathf.Clamp(-localAcceleration.x * 1.2f - frog.cart.Body.angularVelocity.y * 4f, -maximumSwing * 0.7f, maximumSwing * 0.7f));
        swing = Vector2.SmoothDamp(swing, targetSwing, ref swingVelocity, swingSmoothTime);
        Quaternion heading = Quaternion.Euler(0, frog.cart.transform.eulerAngles.y, 0);
        body.rotation = heading * Quaternion.Euler(swing.x, 0, swing.y) * bodyOrientation;
        Vector3 center = frog.cart.transform.TransformPoint(handleCenter);
        Vector3 shoulder = (left.upper.position + right.upper.position) * 0.5f;
        Vector3 shoulderTarget = center - Vector3.up * 0.065f - heading * Vector3.forward * 0.035f;
        body.position += shoulderTarget - shoulder;
        float kick = Mathf.Sin(Time.time * 5f) * Mathf.Clamp(frog.cart.Speed, 0, 12) * 0.4f;
        if (leftLeg != null) leftLeg.localRotation *= Quaternion.Euler(20f + kick, 0, -6f);
        if (rightLeg != null) rightLeg.localRotation *= Quaternion.Euler(20f - kick, 0, 6f);
        if (leftShin != null) leftShin.localRotation *= Quaternion.Euler(-24f, 0, 0);
        if (rightShin != null) rightShin.localRotation *= Quaternion.Euler(-24f, 0, 0);
        if (leftFoot != null && leftEnd != null) leftFoot.position = leftEnd.position;
        if (rightFoot != null && rightEnd != null) rightFoot.position = rightEnd.position;
        Vector3 a = frog.cart.transform.TransformPoint(handleCenter - Vector3.right * (handSpacing * 0.5f));
        Vector3 b = frog.cart.transform.TransformPoint(handleCenter + Vector3.right * (handSpacing * 0.5f));
        // Preserve anatomical sides even if the imported rig's left/right axes are mirrored.
        if (Vector3.Dot(left.upper.position - right.upper.position, frog.cart.transform.right) > 0f)
        { Vector3 swap = a; a = b; b = swap; }
        LockArm(left, a, -(heading * Vector3.right));
        LockArm(right, b, heading * Vector3.right);
        HandAnchorError = Mathf.Max(Vector3.Distance(left.wrist.position, a), Vector3.Distance(right.wrist.position, b));
    }

    void BeginHang()
    {
        for (int i = 0; i < bones.Length; i++)
        {
            positions[i] = bones[i].localPosition;
            rotations[i] = bones[i].localRotation;
            scales[i] = bones[i].localScale;
        }
        CacheLengths(left); CacheLengths(right);
        bodyOrientation = Quaternion.Inverse(Quaternion.Euler(0, frog.cart.transform.eulerAngles.y, 0)) * body.rotation;
        rig.Stop(); rig.enabled = false;
        swing = swingVelocity = Vector2.zero;
        slowSince = -1f;
        IsActive = true;
    }
    static void CacheLengths(Arm arm)
    {
        arm.firstLength = Vector3.Distance(arm.upper.position, arm.lower.position);
        arm.secondLength = Vector3.Distance(arm.lower.position, arm.wrist.position);
    }
    static void LockArm(Arm arm, Vector3 target, Vector3 pole)
    {
        Vector3 start = arm.upper.position;
        Vector3 delta = target - start;
        float distance = Mathf.Max(0.001f, delta.magnitude);
        float stretch = Mathf.Max(1f, distance / Mathf.Max(0.001f, arm.firstLength + arm.secondLength) * 1.005f);
        float first = arm.firstLength * stretch, second = arm.secondLength * stretch;
        Vector3 direction = delta / distance;
        Vector3 bend = Vector3.ProjectOnPlane(pole + Vector3.down * 0.3f, direction).normalized;
        float cosine = Mathf.Clamp((first * first + distance * distance - second * second) / (2f * first * distance), -1f, 1f);
        Vector3 elbow = start + direction * (first * cosine) + bend * (first * Mathf.Sqrt(1f - cosine * cosine));
        arm.upper.rotation = Quaternion.FromToRotation(arm.lower.position - start, elbow - start) * arm.upper.rotation;
        arm.lower.position = elbow;
        arm.lower.rotation = Quaternion.FromToRotation(arm.wrist.position - elbow, target - elbow) * arm.lower.rotation;
        Vector3 correction = target - arm.wrist.position;
        foreach (Transform finger in arm.fingers) if (finger != null) finger.position += correction;
    }
    void RestorePose()
    {
        for (int i = 0; i < bones.Length; i++)
        {
            if (bones[i] == null) continue;
            bones[i].localPosition = positions[i]; bones[i].localRotation = rotations[i]; bones[i].localScale = scales[i];
        }
    }
    public bool Owns(Transform target) => target.IsChildOf(transform);
    public void ReleaseGrip()
    {
        if (!IsActive) return;
        IsActive = false;
        RestorePose();
        if (rig != null) rig.enabled = true;
    }
    void OnDisable() { ReleaseGrip(); }
}
