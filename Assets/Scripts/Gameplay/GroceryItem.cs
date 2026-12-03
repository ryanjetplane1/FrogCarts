using UnityEngine;

[DefaultExecutionOrder(200)]
[RequireComponent(typeof(Collider))]
public class GroceryItem : MonoBehaviour
{
    public string itemName = "Apples";
    public float weight = 2f;
    public int points = 100;
    public bool Collected { get; private set; }
    public bool Delivered { get; private set; }
    public Transform CarryTarget => carryTarget;
    public Vector3 CarryOffset => carryOffset;
    private Rigidbody body;
    private Collider itemCollider;
    private Vector3 spawnPosition;
    private Quaternion spawnRotation;
    private Transform carryTarget;
    private Vector3 carryOffset;

    void Awake()
    {
        body = GetComponent<Rigidbody>();
        itemCollider = GetComponent<Collider>();
        spawnPosition = transform.position;
        spawnRotation = transform.rotation;
    }

    public void Attach(Transform target, Vector3 offset)
    {
        Collected = true;
        FrogCartLayers.Assign(gameObject, FrogCartLayers.Carried);
        carryTarget = target;
        carryOffset = offset;
        if (body != null)
        {
            if (!body.isKinematic) body.linearVelocity = body.angularVelocity = Vector3.zero;
            body.isKinematic = true;
            body.detectCollisions = false;
            body.interpolation = RigidbodyInterpolation.None;
        }
        itemCollider.enabled = false;
        // A nested Rigidbody can retain its old world pose as its parent moves.
        // Follow an explicit anchor instead, in both physics and the final render pose.
        transform.SetParent(null, true);
        transform.SetPositionAndRotation(target.TransformPoint(offset), target.rotation);
        if (body != null)
        {
            body.position = transform.position;
            body.rotation = transform.rotation;
        }
    }

    public void Drop(Vector3 position, Vector3 velocity)
    {
        Collected = false;
        FrogCartLayers.Assign(gameObject, FrogCartLayers.Grocery);
        carryTarget = null;
        transform.SetParent(null);
        transform.position = position;
        itemCollider.enabled = true;
        if (body != null)
        {
            body.position = position;
            body.isKinematic = false;
            body.detectCollisions = true;
            body.interpolation = RigidbodyInterpolation.Interpolate;
            body.linearVelocity = velocity;
        }
    }

    public void Deliver()
    {
        Delivered = true;
        carryTarget = null;
        gameObject.SetActive(false);
    }

    void FixedUpdate()
    {
        if (Collected)
        {
            if (carryTarget != null && body != null)
            {
                body.MovePosition(carryTarget.TransformPoint(carryOffset));
                body.MoveRotation(carryTarget.rotation);
            }
            return;
        }
        if (transform.position.y >= -3f) return;
        transform.SetPositionAndRotation(spawnPosition, spawnRotation);
        if (body != null)
        {
            body.position = spawnPosition;
            body.rotation = spawnRotation;
            body.linearVelocity = body.angularVelocity = Vector3.zero;
        }
    }

    void LateUpdate()
    {
        if (Collected && carryTarget != null)
            transform.SetPositionAndRotation(carryTarget.TransformPoint(carryOffset), carryTarget.rotation);
    }
}
