using System.Collections.Generic;
using UnityEngine;

// Mouse interaction shares the same reach/occlusion rules as keyboard pickup.
// Right mouse is reserved for camera panning; UI clicks never pass through into the world.
[DefaultExecutionOrder(20)]
public class FrogInteraction : MonoBehaviour
{
    public ShoppingTrip trip;
    public CartCamera followCamera;
    public ShoppingHUD hud;
    public float pointerDistance = 80f;
    public string HoverLabel { get; private set; }
    public bool CanInteract { get; private set; }
    public Object HoverTarget { get; private set; }

    readonly RaycastHit[] pointerHits = new RaycastHit[32];
    readonly List<Renderer> highlighted = new List<Renderer>(8);
    readonly List<MaterialPropertyBlock> originals = new List<MaterialPropertyBlock>(8);
    MaterialPropertyBlock tint;
    static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
    Camera view;
    GroceryItem grocery;
    PlayerCart cart;
    ShopperPatrol shopper;
    CheckoutZone checkout;
    GameObject highlightedObject;

    void OnEnable()
    {
        if (tint == null) tint = new MaterialPropertyBlock();
        view = followCamera != null ? followCamera.GetComponent<Camera>() : Camera.main;
    }

    void Update()
    {
        if (trip == null || trip.frog == null || trip.Finished || FrogPauseMenu.IsPaused ||
            (hud != null && hud.BlocksPointer(Input.mousePosition)))
        { ClearHover(); return; }
        if (view == null) view = followCamera != null ? followCamera.GetComponent<Camera>() : Camera.main;
        if (view == null) return;
        ReadPointer();
        if (!Input.GetMouseButtonDown(0) || Input.GetMouseButton(1)) return;
        if (!CanInteract)
        {
            if (HoverTarget != null) trip.Notify("Move closer to interact.");
            return;
        }
        if (grocery != null) trip.TryPickUp(grocery);
        else if (cart != null)
        {
            if (trip.frog.Mode != FrogController.TravelMode.Walking) trip.frog.TryExitCart();
            else if (trip.Held != null) trip.StowHeld();
            else trip.frog.TryUseCart(FrogController.TravelMode.Pushing);
        }
        else if (shopper != null) shopper.Greet();
        else if (checkout != null) Deliver();
    }

    void ReadPointer()
    {
        grocery = null; cart = null; shopper = null; checkout = null;
        HoverTarget = null; HoverLabel = null; CanInteract = false;
        int count = Physics.RaycastNonAlloc(view.ScreenPointToRay(Input.mousePosition), pointerHits,
            pointerDistance, ~0, QueryTriggerInteraction.Collide);
        if (count == pointerHits.Length) { ClearHover(); return; }
        Collider physical = null;
        CheckoutZone zone = null;
        float nearest = float.PositiveInfinity, zoneDistance = float.PositiveInfinity;
        for (int i = 0; i < count; i++)
        {
            Collider hit = pointerHits[i].collider;
            if (hit.transform.IsChildOf(trip.frog.transform) ||
                hit.gameObject.layer == LayerMask.NameToLayer(FrogCartLayers.Carried)) continue;
            if (hit.isTrigger)
            {
                CheckoutZone candidate = hit.GetComponent<CheckoutZone>();
                if (candidate != null && pointerHits[i].distance < zoneDistance)
                { zone = candidate; zoneDistance = pointerHits[i].distance; }
                continue;
            }
            if (pointerHits[i].distance < nearest) { nearest = pointerHits[i].distance; physical = hit; }
        }
        GameObject visual = null;
        if (physical != null)
        {
            grocery = physical.GetComponentInParent<GroceryItem>();
            cart = physical.GetComponentInParent<PlayerCart>();
            shopper = physical.GetComponentInParent<ShopperPatrol>();
        }
        if (grocery != null && !grocery.Collected && !grocery.Delivered)
        {
            HoverTarget = grocery;
            CanInteract = trip.Held == null && trip.CanPickUp(grocery);
            HoverLabel = CanInteract ? "Click to pick up " + grocery.itemName :
                trip.Held != null ? "Load your held grocery first" : grocery.itemName + " · move closer";
            visual = grocery.gameObject;
        }
        else if (cart == trip.cart)
        {
            HoverTarget = cart;
            CanInteract = trip.frog.Mode != FrogController.TravelMode.Walking || trip.CanReachCart();
            HoverLabel = !CanInteract ? "Shopping cart · move closer" :
                trip.frog.Mode != FrogController.TravelMode.Walking ? "Click to leave the cart" :
                trip.Held != null ? "Click to load the cart" : "Click to push cart · RIDE button to climb aboard";
            visual = cart.gameObject;
        }
        else if (shopper != null)
        {
            HoverTarget = shopper;
            CanInteract = shopper.CanGreet && trip.HasClearReach(physical.bounds.center, physical.attachedRigidbody);
            HoverLabel = CanInteract ? "Click: say hello to " + shopper.InteractionName : shopper.InteractionName + " · move closer";
            visual = shopper.gameObject;
        }
        else if (zone != null && zoneDistance <= nearest + 0.05f)
        {
            checkout = zone;
            HoverTarget = zone;
            Vector3 nearestPoint = zone.GetComponent<Collider>().ClosestPoint(trip.frog.transform.position);
            CanInteract = Vector3.SqrMagnitude(nearestPoint - trip.frog.transform.position) < 9f &&
                trip.HasClearReach(nearestPoint, trip.cart.Body);
            HoverLabel = CanInteract ? "Checkout · park in green and click to deliver" : "Checkout · move closer";
        }
        SetHighlight(CanInteract ? visual : null);
    }

    void Deliver()
    {
        Collider zone = checkout.GetComponent<Collider>();
        if (!zone.bounds.Contains(trip.cart.transform.position + Vector3.up * 0.3f))
        { trip.Notify("Bring the cart into the green checkout zone."); return; }
        if (trip.cart.Speed > 1.2f)
        { trip.Notify("Brake and stop before delivering."); return; }
        if (trip.inventory.Items.Count == 0)
        { trip.Notify("Load groceries into the cart before checkout."); return; }
        trip.inventory.DeliverAll(trip);
    }

    void SetHighlight(GameObject target)
    {
        if (highlightedObject == target) return;
        RestoreHighlight();
        highlightedObject = target;
        if (target == null) return;
        target.GetComponentsInChildren(false, highlighted);
        for (int i = highlighted.Count - 1; i >= 0; i--)
            if (!(highlighted[i] is MeshRenderer) && !(highlighted[i] is SkinnedMeshRenderer)) highlighted.RemoveAt(i);
        for (int i = 0; i < highlighted.Count; i++)
        {
            if (i >= originals.Count) originals.Add(new MaterialPropertyBlock());
            originals[i].Clear();
            highlighted[i].GetPropertyBlock(originals[i]);
            tint.Clear();
            highlighted[i].GetPropertyBlock(tint);
            tint.SetColor(BaseColor, new Color(1.12f, 1.12f, 0.72f, 1f));
            highlighted[i].SetPropertyBlock(tint);
        }
    }

    void RestoreHighlight()
    {
        for (int i = 0; i < highlighted.Count; i++)
            if (highlighted[i] != null) highlighted[i].SetPropertyBlock(originals[i]);
        highlighted.Clear(); highlightedObject = null;
    }
    void ClearHover()
    {
        grocery = null; cart = null; shopper = null; checkout = null;
        HoverTarget = null; HoverLabel = null; CanInteract = false;
        RestoreHighlight();
    }
    void OnDisable() { ClearHover(); }
}
