using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(PlayerCart))]
public class CartInventory : MonoBehaviour
{
    public int capacity = 8;
    public float maximumWeight = 24f;
    public Vector3 cargoOrigin = new Vector3(0, 0.5f, -0.12f);
    [SerializeField] private List<GroceryItem> items = new List<GroceryItem>();
    public IReadOnlyList<GroceryItem> Items => items;
    public float Weight { get; private set; }
    private PlayerCart cart;

    void Awake() { cart = GetComponent<PlayerCart>(); }

    public bool Add(GroceryItem item)
    {
        if (item == null || item.Delivered || items.Contains(item) || items.Count >= capacity ||
            Weight + item.weight > maximumWeight) return false;
        int slot = items.Count;
        item.Attach(transform, cargoOrigin + new Vector3((slot % 2 - 0.5f) * 0.24f,
            (slot / 4) * 0.2f, (slot / 2 % 2) * 0.25f));
        items.Add(item);
        Weight += item.weight;
        cart.AddCargo(item.weight);
        return true;
    }

    public void DeliverAll(ShoppingTrip trip)
    {
        int deliveredCount = 0;
        for (int i = items.Count - 1; i >= 0; i--)
        {
            GroceryItem item = items[i];
            if (!trip.AcceptDelivery(item)) continue;
            Weight = Mathf.Max(0f, Weight - item.weight);
            cart.RemoveCargo(item.weight);
            items.RemoveAt(i);
            item.Deliver();
            deliveredCount++;
        }
        if (deliveredCount > 0 && FrogCartAudio.Instance != null) FrogCartAudio.Instance.Delivered();
    }
}
