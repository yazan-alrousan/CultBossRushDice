using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The shop pop-up. Build it as a prefab (see STEP5.md), put this on its root,
/// and drag the prefab into RunConfig → Shop Panel Prefab.
/// GameFlow spawns it on top of the current scene when it reaches a Shop step.
/// Each item can be bought once per shop. Leave goes to the next step.
/// </summary>
public class ShopPanel : MonoBehaviour
{
    public TMP_Text titleText;
    [Tooltip("Shows the player's gold, e.g. \"Gold: 25\".")]
    public TMP_Text goldText;
    [Tooltip("Optional: shows the player's HP, e.g. \"HP: 31/50\".")]
    public TMP_Text hpText;
    [Tooltip("Your item slots, left to right. The shop shows up to this many items.")]
    public ShopSlot[] slots;
    public Button leaveButton;

    readonly List<ShopItem> shown = new List<ShopItem>();
    readonly List<bool> sold = new List<bool>();
    bool leaving;

    /// <summary>Fill the slots. Returns false if there's nothing to sell.</summary>
    public bool Show(string title, List<ShopItem> stock)
    {
        if (titleText != null) titleText.text = title;
        leaveButton.onClick.RemoveAllListeners();
        leaveButton.onClick.AddListener(OnLeave);

        // Random items from the stock, no duplicates, up to the number of slots
        var copy = stock.FindAll(x => x != null);
        for (int i = copy.Count - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            var tmp = copy[i]; copy[i] = copy[j]; copy[j] = tmp;
        }

        shown.Clear();
        sold.Clear();
        for (int i = 0; i < slots.Length; i++)
        {
            if (i < copy.Count)
            {
                int index = i;
                shown.Add(copy[i]);
                sold.Add(false);
                slots[i].gameObject.SetActive(true);
                slots[i].Fill(copy[i]);
                slots[i].buyButton.onClick.RemoveAllListeners();
                slots[i].buyButton.onClick.AddListener(() => OnBuy(index));
            }
            else slots[i].gameObject.SetActive(false);
        }

        var names = new List<string>();
        foreach (var it in shown) names.Add(it.displayName + " (" + it.price + "g)");
        Debug.Log("[Shop] Open. Gold " + RunState.Gold + ". Selling: " + (names.Count > 0 ? string.Join(", ", names.ToArray()) : "NOTHING"));

        Refresh();
        return shown.Count > 0;
    }

    void OnBuy(int index)
    {
        var item = shown[index];
        if (sold[index]) return;
        if (!RunState.TrySpendGold(item.price))
        {
            Debug.Log("[Shop] Can't afford " + item.displayName + " (" + item.price + "g, you have " + RunState.Gold + "g)");
            return;
        }
        sold[index] = true;
        slots[index].MarkSold();
        Debug.Log("[Shop] Bought " + item.displayName + " for " + item.price + "g. Gold left " + RunState.Gold);
        item.OnBought(RunState.Player);
        Refresh();
    }

    /// <summary>Update gold / HP text and grey out what the player can't afford.</summary>
    void Refresh()
    {
        if (goldText != null) goldText.text = "Gold: " + RunState.Gold;
        if (hpText != null && RunState.Player != null) hpText.text = "HP: " + RunState.Player.CurrentHP + "/" + RunState.Player.MaxHP;
        for (int i = 0; i < shown.Count; i++)
            if (!sold[i]) slots[i].buyButton.interactable = RunState.Gold >= shown[i].price;
    }

    void OnLeave()
    {
        if (leaving) return;
        leaving = true;
        Debug.Log("[Shop] Leave clicked");
        Destroy(gameObject);
        GameFlow.NextStep();
    }
}
