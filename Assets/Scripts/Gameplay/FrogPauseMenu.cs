using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

/// <summary>Pause and cart speed controls for the authored Canvas pause panel.</summary>
public class FrogPauseMenu : MonoBehaviour
{
    public ShoppingTrip trip;
    public ShoppingHUD art;
    public GameObject pausePanel;
    public Slider speedLimitSlider;
    public TextMeshProUGUI speedLimitLabel;
    public Button resumeButton;
    public Button restartButton;
    public static bool IsPaused { get; private set; }

    void Awake()
    {
        if (resumeButton != null)
        {
            resumeButton.onClick.RemoveListener(Resume);
            resumeButton.onClick.AddListener(Resume);
        }
        if (restartButton != null)
        {
            restartButton.onClick.RemoveListener(Restart);
            restartButton.onClick.AddListener(Restart);
        }
        if (speedLimitSlider != null && trip != null && trip.cart != null)
        {
            speedLimitSlider.minValue = 3f;
            speedLimitSlider.maxValue = 18f;
            speedLimitSlider.SetValueWithoutNotify(trip.cart.speedLimit);
            speedLimitSlider.onValueChanged.RemoveListener(SetCartSpeedLimit);
            speedLimitSlider.onValueChanged.AddListener(SetCartSpeedLimit);
        }
        if (pausePanel != null) pausePanel.SetActive(false);
    }

    void OnEnable() { SetPaused(false); }
    void OnDisable() { SetPaused(false); }

    void Update()
    {
        if (trip != null && !trip.Finished && Input.GetKeyDown(KeyCode.Escape)) SetPaused(!IsPaused);
        if (speedLimitLabel != null && trip != null && trip.cart != null)
            speedLimitLabel.text = "CART SPEED LIMIT   " + trip.cart.speedLimit.ToString("0.0") + " m/s";
    }

    public void TogglePause() { FrogCartAudio.PlayClick(); SetPaused(!IsPaused); }

    public void SetPaused(bool value)
    {
        IsPaused = value;
        Time.timeScale = value ? 0f : 1f;
        AudioListener.pause = value;
        if (pausePanel != null && pausePanel.activeSelf != value) pausePanel.SetActive(value);
        if (speedLimitSlider != null && trip != null && trip.cart != null)
            speedLimitSlider.SetValueWithoutNotify(trip.cart.speedLimit);
    }

    void SetCartSpeedLimit(float speed)
    {
        if (trip != null && trip.cart != null) trip.cart.speedLimit = speed;
    }

    void Resume() { FrogCartAudio.PlayClick(); SetPaused(false); }

    void Restart()
    {
        if (trip == null) return;
        FrogCartAudio.PlayClick();
        SetPaused(false);
        SceneManager.LoadScene(trip.gameObject.scene.name);
    }
}
