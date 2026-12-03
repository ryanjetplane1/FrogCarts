using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>Updates the authored screen-space Canvas; no immediate-mode GUI is used.</summary>
public class ShoppingHUD : MonoBehaviour
{
    public ShoppingTrip trip;
    public FrogInteraction interaction;
    [Header("Kenney interface art")]
    public Texture2D panelTexture;
    public Texture2D buttonTexture;
    public Texture2D buttonHoverTexture;
    public Texture2D staminaTexture;
    public Texture2D conditionIcon;
    public Texture2D[] groceryIcons;
    public Texture2D cursorTexture;
    public Texture2D interactCursorTexture;
    [Header("Screen-space Canvas")]
    public Canvas canvas;
    public RectTransform[] pointerBlockingPanels;
    public Image[] goalIcons;
    public TextMeshProUGUI[] goalLabels;
    public TextMeshProUGUI timerLabel;
    public TextMeshProUGUI conditionLabel;
    public TextMeshProUGUI cartLabel;
    public TextMeshProUGUI cargoLabel;
    public TextMeshProUGUI scoreLabel;
    public TextMeshProUGUI controlsLabel;
    public TextMeshProUGUI staminaLabel;
    public Image staminaFill;
    public TextMeshProUGUI promptLabel;
    public GameObject promptPanel;
    public GameObject finishPanel;
    public TextMeshProUGUI finishTitle;
    public TextMeshProUGUI finishMessage;
    public TextMeshProUGUI finishScore;
    public Button restartButton;
    private FrogHandleHang handleHang;
    private Texture2D appliedCursor;
    private float nextRefresh;

    void Awake()
    {
        if (trip != null && trip.frog != null) handleHang = trip.frog.GetComponent<FrogHandleHang>();
        if (restartButton != null)
        {
            restartButton.onClick.RemoveListener(RestartTrip);
            restartButton.onClick.AddListener(RestartTrip);
        }
        if (finishPanel != null) finishPanel.SetActive(false);
        if (canvas == null) Debug.LogError("Frog Cart UI Canvas is missing. Use Frog Cart > Prepare Scene.", this);
        RefreshUI();
    }

    void Update()
    {
        if (trip == null || trip.frog == null) return;
        if (Time.unscaledTime >= nextRefresh)
        {
            nextRefresh = Time.unscaledTime + 0.1f;
            RefreshUI();
        }
        bool interactive = interaction != null ? interaction.CanInteract && !BlocksPointer(Input.mousePosition) :
            !trip.Finished && trip.frog.Mode == FrogController.TravelMode.Walking &&
            (trip.Held != null || trip.NearestGrocery() != null ||
             Vector3.Distance(trip.frog.transform.position, trip.cart.transform.position) < 1.8f);
        if (trip.Finished) interactive = IsPointerOver(restartButton != null ? restartButton.GetComponent<RectTransform>() : null, Input.mousePosition);
        Texture2D desired = interactive ? interactCursorTexture : cursorTexture;
        if (desired == null || desired == appliedCursor) return;
        appliedCursor = desired;
        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.None;
        Cursor.SetCursor(desired, new Vector2(2, 2), CursorMode.Auto);
    }

    void RefreshUI()
    {
        if (trip == null || trip.frog == null) return;
        int goalCount = trip.shoppingList != null ? trip.shoppingList.Length : 0;
        for (int i = 0; i < goalLabels.Length; i++)
        {
            bool active = i < goalCount;
            if (goalLabels[i] != null) goalLabels[i].gameObject.SetActive(active);
            if (goalIcons != null && i < goalIcons.Length && goalIcons[i] != null) goalIcons[i].gameObject.SetActive(active);
            if (!active) continue;
            ShoppingTrip.ShoppingGoal goal = trip.shoppingList[i];
            goalLabels[i].text = goal.itemName + "   " + goal.delivered + " / " + goal.required;
        }
        if (timerLabel != null)
        {
            int seconds = Mathf.CeilToInt(trip.TimeRemaining);
            timerLabel.text = "CLOSING IN   " + (seconds / 60).ToString("00") + ":" + (seconds % 60).ToString("00");
        }
        if (conditionLabel != null) conditionLabel.text = "STORE CONDITION   " + trip.Integrity + "%";
        if (cartLabel != null) cartLabel.text = trip.frog.Mode + "    " + trip.cart.Speed.ToString("0.0") + " / " + trip.cart.speedLimit.ToString("0") + " m/s";
        if (cargoLabel != null) cargoLabel.text = "CARGO   " + trip.inventory.Weight.ToString("0.0") + " / " + trip.inventory.maximumWeight.ToString("0") + " kg";
        if (scoreLabel != null) scoreLabel.text = "SCORE   " + trip.Score;
        if (staminaLabel != null)
        {
            string action = handleHang != null && handleHang.IsActive ? "HOLD ON!" :
                trip.cart.IsDrifting ? "DRIFTING!" : string.Empty;
            staminaLabel.text = "STAMINA   " + Mathf.RoundToInt(trip.cart.StaminaNormalized * 100f) + "%   " + action;
        }
        if (staminaFill != null) staminaFill.fillAmount = trip.cart.StaminaNormalized;
        if (controlsLabel != null) controlsLabel.text = "WASD move  •  click actions & groceries";
        string message = trip.Message;
        if (string.IsNullOrEmpty(message) && interaction != null) message = interaction.HoverLabel;
        if (string.IsNullOrEmpty(message))
        {
            if (trip.Held != null) message = "Bring " + trip.Held.itemName + " to the cart, then click LOAD.";
            else if (trip.frog.Mode == FrogController.TravelMode.Walking)
            {
                GroceryItem item = trip.NearestGrocery();
                if (item != null) message = "Click " + item.itemName + " or PICK UP.";
                else if (Vector3.Distance(trip.frog.transform.position, trip.cart.transform.position) < 1.8f)
                    message = "Click PUSH or RIDE.";
            }
        }
        if (promptPanel != null) promptPanel.SetActive(!string.IsNullOrEmpty(message) && !trip.Finished && !FrogPauseMenu.IsPaused);
        if (promptLabel != null) promptLabel.text = message ?? string.Empty;
        if (finishPanel != null) finishPanel.SetActive(trip.Finished);
        if (trip.Finished)
        {
            if (finishTitle != null) finishTitle.text = trip.Won ? "LITTLE GUY. BIG SHOPPING TRIP." : "TRY AGAIN, LITTLE GUY.";
            if (finishMessage != null) finishMessage.text = trip.Message;
            if (finishScore != null) finishScore.text = "FINAL SCORE   " + trip.Score;
        }
    }

    public bool BlocksPointer(Vector2 screenPosition)
    {
        if (FrogPauseMenu.IsPaused) return true;
        foreach (RectTransform rect in pointerBlockingPanels)
            if (IsPointerOver(rect, screenPosition)) return true;
        return trip != null && trip.Finished && IsPointerOver(finishPanel != null ? finishPanel.GetComponent<RectTransform>() : null, screenPosition);
    }

    static bool IsPointerOver(RectTransform rect, Vector2 point)
    {
        return rect != null && rect.gameObject.activeInHierarchy &&
            RectTransformUtility.RectangleContainsScreenPoint(rect, point, null);
    }

    void RestartTrip()
    {
        if (trip == null) return;
        SceneManager.LoadScene(trip.gameObject.scene.name);
    }

    void OnDisable()
    {
        Cursor.SetCursor(null, Vector2.zero, CursorMode.Auto);
        appliedCursor = null;
    }
}
