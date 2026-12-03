using UnityEngine;

[RequireComponent(typeof(BoxCollider))]
public class CheckoutZone : MonoBehaviour
{
    public ShoppingTrip trip;
    private void OnTriggerStay(Collider other)
    {
        if (trip == null || trip.Finished) return;
        CartInventory inventory = other.GetComponentInParent<CartInventory>();
        if (inventory == null || inventory != trip.inventory) return;
        if (trip.cart.Speed > 1.2f)
        {
            trip.Notify("Brake and stop in the green checkout zone to deliver.");
            return;
        }
        inventory.DeliverAll(trip);
    }
}
