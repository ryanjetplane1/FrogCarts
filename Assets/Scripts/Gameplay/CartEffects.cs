using UnityEngine;

[RequireComponent(typeof(PlayerCart))]
public class CartEffects : MonoBehaviour
{
    public TrailRenderer leftSkid, rightSkid;
    public ParticleSystem dust;
    public CartCamera followCamera;
    private PlayerCart cart;

    void Awake() { cart = GetComponent<PlayerCart>(); }
    void Update()
    {
        bool drifting = cart.IsDrifting && cart.IsGrounded && !FrogPauseMenu.IsPaused;
        if (leftSkid != null) leftSkid.emitting = drifting;
        if (rightSkid != null) rightSkid.emitting = drifting;
        if (dust != null)
        {
            ParticleSystem.EmissionModule emission = dust.emission;
            emission.rateOverTime = drifting ? Mathf.Min(22f, cart.Speed * 2f) : 0f;
        }
    }
    void OnCollisionEnter(Collision collision)
    {
        float impact = collision.relativeVelocity.magnitude;
        if (impact < 4f) return;
        if (dust != null) dust.Emit(Mathf.Min(24, Mathf.RoundToInt(impact * 1.5f)));
        if (followCamera != null) followCamera.AddImpact(Mathf.InverseLerp(4, 14, impact) * 0.08f);
    }
}
