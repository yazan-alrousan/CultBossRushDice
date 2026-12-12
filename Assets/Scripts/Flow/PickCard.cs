using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// One card in the choose-3 panel. Put this on each card object in your PickPanel prefab.
public class PickCard : MonoBehaviour
{
    public Button button;
    public TMP_Text nameText;
    public TMP_Text descriptionText;
    [Tooltip("Optional: the card's icon picture.")]
    public Image icon;
    [Tooltip("Optional: a CanvasGroup on the card, used to fade the cards you didn't pick.")]
    public CanvasGroup canvasGroup;

    public void Fill(string title, string description, Sprite sprite)
    {
        nameText.text = title;
        descriptionText.text = description;
        if (icon != null)
        {
            icon.sprite = sprite;
            icon.enabled = sprite != null;
        }
    }
}