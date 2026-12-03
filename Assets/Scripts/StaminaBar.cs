using UnityEngine;
using UnityEngine.UI;

public class StaminaBar : MonoBehaviour
{
    public PlayerCart cart;
    public Image fillImage;

    public float smoothSpeed = 8f;

    void Update()
    {
        if (cart == null || fillImage == null)
            return;

        float target = cart.StaminaNormalized;

        fillImage.fillAmount = Mathf.Lerp(
            fillImage.fillAmount,
            target,
            1f - Mathf.Exp(-smoothSpeed * Time.deltaTime)
        );
    }
}