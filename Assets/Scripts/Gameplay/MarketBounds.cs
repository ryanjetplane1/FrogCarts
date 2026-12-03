using UnityEngine;

[DefaultExecutionOrder(250)]
public class MarketBounds : MonoBehaviour
{
    public ShoppingTrip trip;
    public Vector2 halfSize = new Vector2(30.55f, 30.55f);
    public float floorHeight = 0.03f;
    public float maximumHeight = 8f;
    private Vector3 safeFrogPosition;
    private Vector3 safeCartPosition;
    private Quaternion safeCartRotation;

    void OnEnable() { ResetSafePositions(); }
    void Start() { ResetSafePositions(); }
    void ResetSafePositions()
    {
        if (trip == null || trip.frog == null || trip.cart == null) return;
        safeFrogPosition = trip.frog.transform.position;
        safeCartPosition = trip.cart.transform.position;
        safeCartRotation = Quaternion.Euler(0, trip.cart.transform.eulerAngles.y, 0);
    }

    public bool Contains(Vector3 position, float margin = 0f)
    {
        return Mathf.Abs(position.x) <= halfSize.x - margin && Mathf.Abs(position.z) <= halfSize.y - margin;
    }

    public Vector3 LimitWalking(Vector3 position, Vector3 movement)
    {
        if (Mathf.Abs(position.x) > halfSize.x - 0.2f && movement.x * position.x > 0f) movement.x = 0f;
        if (Mathf.Abs(position.z) > halfSize.y - 0.2f && movement.z * position.z > 0f) movement.z = 0f;
        return movement;
    }

    void FixedUpdate()
    {
        if (trip == null || trip.Finished) return;
        Rigidbody cart = trip.cart.Body;
        if (cart != null)
        {
            if (!Contains(cart.position) || cart.position.y < -2f || cart.position.y > maximumHeight)
                RecoverCart();
            else if (Contains(cart.position, 1.5f) && trip.cart.IsGrounded &&
                Vector3.Dot(cart.transform.up, Vector3.up) > 0.7f)
            {
                safeCartPosition = cart.position + Vector3.up * 0.03f;
                safeCartRotation = Quaternion.Euler(0, cart.rotation.eulerAngles.y, 0);
            }
        }
        if (trip.frog.Mode != FrogController.TravelMode.Walking) return;
        Rigidbody frog = trip.frog.Body;
        if (frog == null) return;
        if (!Contains(frog.position, 0.1f) || frog.position.y < -2f || frog.position.y > maximumHeight)
        {
            Vector3 point = Contains(safeFrogPosition, 0.3f) ? safeFrogPosition : new Vector3(0.9f, floorHeight, -13f);
            frog.position = point;
            frog.transform.position = point;
            frog.linearVelocity = frog.angularVelocity = Vector3.zero;
            trip.Notify("Back inside the supermarket, little guy.");
        }
        else if (Contains(frog.position, 0.5f) && trip.frog.Grounded)
            safeFrogPosition = frog.position + Vector3.up * 0.03f;
    }

    public void RecoverCart()
    {
        FrogHandleHang ragdoll = trip.frog.GetComponent<FrogHandleHang>();
        if (ragdoll != null) ragdoll.ReleaseGrip();
        Rigidbody body = trip.cart.Body;
        Vector3 point = Contains(safeCartPosition, 1f) ? safeCartPosition : new Vector3(0, 0.12f, -12);
        body.position = point;
        body.transform.position = point;
        body.rotation = safeCartRotation;
        body.linearVelocity = body.angularVelocity = Vector3.zero;
        trip.Notify("Cart returned to a safe aisle.");
    }
}
