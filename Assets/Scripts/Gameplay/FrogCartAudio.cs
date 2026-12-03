using UnityEngine;

/// <summary>Small, shared sound palette made from the imported Kenney impact pack.</summary>
[RequireComponent(typeof(AudioSource))]
public class FrogCartAudio : MonoBehaviour
{
    public ShoppingTrip trip;
    public AudioClip pickup;
    public AudioClip loadCart;
    public AudioClip checkout;
    public AudioClip cartCrash;
    public AudioClip footstep;
    public AudioClip cartRattle;
    public AudioClip click;
    AudioSource source;
    float nextStep;
    float nextRattle;
    float nextCrash;
    public static FrogCartAudio Instance { get; private set; }

    void Awake()
    {
        Instance = this;
        source = GetComponent<AudioSource>();
        source.playOnAwake = false;
        source.spatialBlend = 0f;
        source.ignoreListenerPause = true;
        source.volume = 0.7f;
    }

    void OnDisable() { if (Instance == this) Instance = null; }

    void Update()
    {
        if (trip == null || trip.Finished || FrogPauseMenu.IsPaused) return;
        FrogController frog = trip.frog;
        if (frog != null && frog.Mode == FrogController.TravelMode.Walking && frog.Grounded &&
            frog.Body.linearVelocity.sqrMagnitude > 0.2f && Time.time >= nextStep)
        {
            Play(footstep, 0.12f);
            nextStep = Time.time + Mathf.Lerp(0.42f, 0.25f,
                Mathf.Clamp01(frog.Body.linearVelocity.magnitude / 4f));
        }
        if (trip.cart != null && trip.cart.IsGrounded && trip.cart.Speed > 1.4f && Time.time >= nextRattle)
        {
            Play(cartRattle, Mathf.Lerp(0.045f, 0.1f, Mathf.Clamp01(trip.cart.Speed / 12f)));
            nextRattle = Time.time + 0.8f;
        }
    }

    void Play(AudioClip clip, float volume)
    {
        if (clip != null && source != null) source.PlayOneShot(clip, volume);
    }

    public void PickedUp() { Play(pickup, 0.36f); }
    public void Loaded() { Play(loadCart, 0.42f); }
    public void Delivered() { Play(checkout, 0.72f); }
    public void Crashed(float speed)
    {
        if (Time.time < nextCrash || speed < 3f) return;
        nextCrash = Time.time + 0.35f;
        Play(cartCrash, Mathf.Clamp01(speed / 12f) * 0.6f);
    }
    public static void PlayClick() { if (Instance != null) Instance.Play(Instance.click, 0.28f); }
}
