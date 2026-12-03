using UnityEngine;

[RequireComponent(typeof(BoxCollider))]
public class SlipperyFloor : MonoBehaviour
{
    private PlayerCart affected;
    private float lastContact;
    void OnTriggerStay(Collider other)
    {
        PlayerCart cart = other.GetComponentInParent<PlayerCart>();
        if (cart == null) return;
        affected = cart;
        affected.gripMultiplier = 0.12f;
        lastContact = Time.fixedTime;
    }
    void FixedUpdate()
    {
        if (affected != null && Time.fixedTime - lastContact > Time.fixedDeltaTime * 3f) ResetGrip();
    }
    void OnDisable() { ResetGrip(); }
    private void ResetGrip()
    {
        if (affected != null) affected.gripMultiplier = 1f;
        affected = null;
    }
}
