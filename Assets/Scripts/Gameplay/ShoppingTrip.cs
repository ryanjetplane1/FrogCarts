using UnityEngine;
using UnityEngine.SceneManagement;

public class ShoppingTrip : MonoBehaviour
{
    [System.Serializable]
    public class ShoppingGoal
    {
        public string itemName;
        public int required = 2;
        [System.NonSerialized] public int delivered;
        public ShoppingGoal(string name, int count) { itemName = name; required = count; }
    }

    public PlayerCart cart;
    public FrogController frog;
    public CartInventory inventory;
    public CheckoutZone checkout;
    public MarketBounds bounds;
    public GroceryItem[] groceries;
    public ShoppingGoal[] shoppingList = {
        new ShoppingGoal("Apples", 2), new ShoppingGoal("Bread", 2), new ShoppingGoal("Milk", 2)
    };
    public float roundDuration = 300f;
    public float pickupDistance = 1.25f;
    public float stowDistance = 2f;
    public Vector3 carryOffset = new Vector3(0, 0.16f, 0.16f);
    public int Integrity { get; private set; } = 100;
    public int Score { get; private set; }
    public float TimeRemaining { get; private set; }
    public bool Finished { get; private set; }
    public bool Won { get; private set; }
    public GroceryItem Held { get; private set; }
    public string Message { get; private set; }
    private float messageUntil;
    private readonly RaycastHit[] sightHits = new RaycastHit[16];

    void Awake() { TimeRemaining = roundDuration; }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.R))
        {
            SceneManager.LoadScene(gameObject.scene.name);
            return;
        }
        if (Finished || FrogPauseMenu.IsPaused) return;
        TimeRemaining = Mathf.Max(0f, TimeRemaining - Time.deltaTime);
        if (TimeRemaining <= 0f) Finish(false, "The supermarket closed. Try a faster shopping trip!");
        if (bounds == null && (frog.transform.position.y < -5f || cart.transform.position.y < -5f))
            Finish(false, "A little guy fell out of the supermarket.");
        if (Time.time > messageUntil) Message = "";
    }

    public GroceryItem NearestGrocery()
    {
        GroceryItem nearest = null;
        float closest = pickupDistance * pickupDistance;
        if (groceries == null || frog == null) return null;
        Vector3 eye = frog.transform.position + Vector3.up * 0.16f;
        foreach (GroceryItem item in groceries)
        {
            if (!CanPickUp(item)) continue;
            float distance = (item.transform.position - eye).sqrMagnitude;
            if (distance > closest) continue;
            closest = distance;
            nearest = item;
        }
        return nearest;
    }

    public bool CanPickUp(GroceryItem item)
    {
        if (Finished || FrogPauseMenu.IsPaused || frog == null || item == null ||
            item.Collected || item.Delivered || !item.isActiveAndEnabled ||
            frog.Mode != FrogController.TravelMode.Walking) return false;
        Vector3 eye = frog.transform.position + Vector3.up * 0.16f;
        if ((item.transform.position - eye).sqrMagnitude > pickupDistance * pickupDistance) return false;
        return ClearReach(eye, item.transform.position, item, null);
    }

    public bool CanReachCart()
    {
        if (Finished || FrogPauseMenu.IsPaused || frog == null || cart == null) return false;
        float distance = Held != null ? stowDistance : frog.interactionDistance;
        if ((frog.transform.position - cart.transform.position).sqrMagnitude > distance * distance) return false;
        return ClearReach(frog.transform.position + Vector3.up * 0.16f,
            cart.transform.position + Vector3.up * 0.35f, null, cart.Body);
    }

    public bool HasClearReach(Vector3 destination, Rigidbody ignoredBody = null)
    {
        return !Finished && !FrogPauseMenu.IsPaused && frog != null &&
            ClearReach(frog.transform.position + Vector3.up * 0.16f, destination, null, ignoredBody);
    }

    bool ClearReach(Vector3 eye, Vector3 destination, GroceryItem item, Rigidbody ignoredBody)
    {
        Vector3 delta = destination - eye;
        float length = delta.magnitude;
        if (length < 0.001f) return true;
        int count = Physics.RaycastNonAlloc(eye, delta / length, sightHits, length, ~0,
            QueryTriggerInteraction.Ignore);
        // Saturation means occlusion is uncertain. A crowded shelf must not permit reaching through it.
        if (count == sightHits.Length) return false;
        for (int i = 0; i < count; i++)
        {
            Collider hit = sightHits[i].collider;
            if (hit.attachedRigidbody == frog.Body ||
                (ignoredBody != null && hit.attachedRigidbody == ignoredBody) ||
                (item != null && hit.GetComponentInParent<GroceryItem>() == item)) continue;
            return false;
        }
        return true;
    }

    public bool TryPickUp(GroceryItem item)
    {
        if (Held != null)
        {
            Notify("Carry one grocery at a time. Load this one into the cart first.");
            return false;
        }
        if (!CanPickUp(item)) return false;
        Held = item;
        item.Attach(frog.transform, carryOffset);
        if (FrogCartAudio.Instance != null) FrogCartAudio.Instance.PickedUp();
        if (CanReachCart()) StowHeld();
        else Notify("Picked up " + item.itemName + ". Bring it to the cart.");
        return true;
    }

    public bool TryInteract()
    {
        if (Finished || FrogPauseMenu.IsPaused) return false;
        if (Held != null)
        {
            if (Vector3.Distance(frog.transform.position, cart.transform.position) <= stowDistance)
                StowHeld();
            else Notify("Carry it to the cart, then click LOAD or DROP.");
            return true;
        }
        GroceryItem nearest = NearestGrocery();
        if (nearest == null) return false;
        return TryPickUp(nearest);
    }

    public bool StowHeld()
    {
        if (Held == null) return true;
        if (!CanReachCart())
        {
            Notify("Bring it to a clear side of the cart to load it.");
            return false;
        }
        if (!inventory.Add(Held))
        {
            Notify("Cart is full! Deliver at checkout first.");
            return false;
        }
        Notify(Held.itemName + " loaded. Cargo: " + inventory.Weight.ToString("0.0") + " kg");
        if (FrogCartAudio.Instance != null) FrogCartAudio.Instance.Loaded();
        Held = null;
        return true;
    }

    public void DropHeld()
    {
        if (Held == null || Finished) return;
        Held.Drop(frog.transform.position + frog.transform.forward * 0.5f + Vector3.up * 0.5f,
            frog.Body.linearVelocity);
        Held = null;
    }

    public bool AcceptDelivery(GroceryItem item)
    {
        if (Finished || item == null || item.Delivered) return false;
        for (int i = 0; i < shoppingList.Length; i++)
        {
            ShoppingGoal goal = shoppingList[i];
            if (goal.itemName != item.itemName || goal.delivered >= goal.required) continue;
            goal.delivered++;
            Score += item.points;
            Notify("Delivered " + item.itemName + "!");
            bool complete = true;
            for (int j = 0; j < shoppingList.Length; j++)
                if (shoppingList[j].delivered < shoppingList[j].required) complete = false;
            if (complete)
            {
                Score += Mathf.FloorToInt(TimeRemaining) * 5 + Integrity * 2;
                Finish(true, "Shopping complete! A big trip for a little guy.");
            }
            return true;
        }
        // Unneeded duplicates can still be unloaded so they never block the cart.
        Notify("Unloaded extra " + item.itemName + ".");
        return true;
    }

    public void Damage(int amount)
    {
        if (Finished) return;
        Integrity = Mathf.Max(0, Integrity - amount);
        Notify("Ouch! Cart condition: " + Integrity + "%");
        if (Integrity == 0) Finish(false, "The cart broke down. Try gentler corners!");
    }

    public void Notify(string message)
    {
        Message = message;
        messageUntil = Time.time + 3f;
    }

    private void Finish(bool won, string message)
    {
        Finished = true;
        Won = won;
        Message = message;
        messageUntil = float.PositiveInfinity;
        cart.controlsLocked = true;
        cart.playerControlled = false;
        if (frog.Body != null && !frog.Body.isKinematic)
        {
            frog.Body.linearVelocity = Vector3.zero;
            frog.Body.isKinematic = true;
        }
    }
}
