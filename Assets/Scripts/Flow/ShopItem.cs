using UnityEngine;

/// <summary>
/// Anything the shop can sell. The base for your friend's consumables:
/// make their consumable class inherit from ShopItem instead of ScriptableObject
/// and override OnBought to say what happens (heal now, add to a bag, etc).
/// </summary>
public abstract class ShopItem : ScriptableObject
{
    public string displayName = "Item";
    [TextArea] public string description;
    public Sprite icon;
    [Tooltip("Gold cost.")]
    public int price = 10;

    /// <summary>Called once when the player buys this. The gold is already paid.</summary>
    public abstract void OnBought(Combatant player);
}
