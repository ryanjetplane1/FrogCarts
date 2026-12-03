using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>Clickable actions for the current frog/cart state.</summary>
public class FrogCartActionBar : MonoBehaviour
{
    public ShoppingTrip trip;
    public Button interactButton;
    public Button rideButton;
    public Button dropButton;
    public Button jumpDriftButton;
    public Button brakeButton;
    public TextMeshProUGUI interactLabel;
    public TextMeshProUGUI rideLabel;
    public TextMeshProUGUI dropLabel;
    public TextMeshProUGUI jumpDriftLabel;

    void Awake()
    {
        interactButton.onClick.AddListener(Interact);
        rideButton.onClick.AddListener(RideOrLeave);
        dropButton.onClick.AddListener(DropOrRecover);
        jumpDriftButton.onClick.AddListener(Jump);
    }

    void Update()
    {
        if (trip == null || trip.frog == null || trip.Finished) return;
        bool walking = trip.frog.Mode == FrogController.TravelMode.Walking;
        bool nearCart = Vector3.SqrMagnitude(trip.frog.transform.position - trip.cart.transform.position) < 5.3f;
        bool tipped = Vector3.Dot(trip.cart.transform.up, Vector3.up) < 0.6f;
        bool canPickUp = walking && trip.Held == null && trip.NearestGrocery() != null;
        interactButton.interactable = !FrogPauseMenu.IsPaused && walking &&
            (trip.Held != null || canPickUp || nearCart);
        interactLabel.text = trip.Held != null ? "LOAD" : canPickUp ? "PICK UP" : nearCart ? "PUSH" : "INTERACT";
        rideButton.interactable = !FrogPauseMenu.IsPaused && (!walking || nearCart);
        rideLabel.text = walking ? "RIDE" : "LEAVE CART";
        dropButton.interactable = !FrogPauseMenu.IsPaused && walking &&
            (trip.Held != null || (tipped && nearCart));
        dropLabel.text = trip.Held != null ? "DROP" : "RIGHT CART";
        jumpDriftLabel.text = walking ? "JUMP" : "HOLD TO DRIFT";
        brakeButton.interactable = !FrogPauseMenu.IsPaused && !walking;
        Tint(interactButton); Tint(rideButton); Tint(dropButton); Tint(jumpDriftButton); Tint(brakeButton);
    }

    void Interact()
    {
        if (trip == null || FrogPauseMenu.IsPaused) return;
        if (!trip.TryInteract()) trip.frog.TryUseCart(FrogController.TravelMode.Pushing);
        FrogCartAudio.PlayClick();
    }

    void RideOrLeave()
    {
        if (trip == null || FrogPauseMenu.IsPaused) return;
        if (trip.frog.Mode == FrogController.TravelMode.Riding) trip.frog.TryExitCart();
        else trip.frog.TryUseCart(FrogController.TravelMode.Riding);
        FrogCartAudio.PlayClick();
    }

    void DropOrRecover()
    {
        if (trip == null || FrogPauseMenu.IsPaused) return;
        if (trip.Held != null) trip.DropHeld();
        else trip.frog.RecoverCart();
        FrogCartAudio.PlayClick();
    }

    void Jump()
    {
        if (trip != null && !FrogPauseMenu.IsPaused) trip.frog.RequestJump();
    }

    static void Tint(Button button)
    {
        if (button.targetGraphic != null)
            button.targetGraphic.color = button.interactable ? Color.white : new Color(1f, 1f, 1f, 0.45f);
    }
}

/// <summary>Maintains cart drift/brake while a Canvas button is held.</summary>
public class FrogCartHoldButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
{
    public PlayerCart cart;
    public bool brake;

    public void OnPointerDown(PointerEventData eventData) { SetHeld(true); }
    public void OnPointerUp(PointerEventData eventData) { SetHeld(false); }
    public void OnPointerExit(PointerEventData eventData) { SetHeld(false); }
    void OnDisable() { SetHeld(false); }

    void SetHeld(bool value)
    {
        if (cart == null) return;
        if (brake) cart.uiBrakeHeld = value;
        else cart.uiDriftHeld = value;
    }
}
