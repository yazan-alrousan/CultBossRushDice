using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// One item slot in the shop. Put this on each slot object in your ShopPanel prefab
/// and drag its parts into the slots. The shop fills in the text and icon.
/// </summary>
public class ShopSlot : MonoBehaviour
{
    public Button buyButton;
    public TMP_Text nameText;
    public TMP_Text descriptionText;
    public TMP_Text priceText;
    [Tooltip("Optional: the item's icon.")]
    public Image icon;
    [Tooltip("Optional: used to fade the slot once it's sold.")]
    public CanvasGroup canvasGroup;

    public void Fill(ShopItem item)
    {
        nameText.text = item.displayName;
        descriptionText.text = item.description;
        priceText.text = item.price + " gold";
        if (icon != null)
        {
            icon.sprite = item.icon;
            icon.enabled = item.icon != null;
        }
        if (canvasGroup != null) canvasGroup.alpha = 1f;
    }

    public void MarkSold()
    {
        priceText.text = "SOLD";
        buyButton.interactable = false;
        if (canvasGroup != null) canvasGroup.alpha = 0.4f;
    }
}
