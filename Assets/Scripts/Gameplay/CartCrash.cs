using UnityEngine;

[RequireComponent(typeof(PlayerCart))]
public class CartCrash : MonoBehaviour
{
    public FrogController frog;
    void OnCollisionEnter(Collision collision)
    {
        if (frog != null) frog.OnCartCrash(collision.relativeVelocity.magnitude);
        if (FrogCartAudio.Instance != null) FrogCartAudio.Instance.Crashed(collision.relativeVelocity.magnitude);
    }
}
