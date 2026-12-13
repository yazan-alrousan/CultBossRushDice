using UnityEngine;

/// <summary>
/// A simple test item so the shop can be tried before the real consumables exist.
/// Heals right away when bought. Create: right-click → Create → Cult Dice → Shop → Test Heal Item.
/// Delete it once your friend's consumables are in.
/// </summary>
[CreateAssetMenu(fileName = "TestHeal", menuName = "Cult Dice/Shop/Test Heal Item")]
public class TestHealItem : ShopItem
{
    public int healAmount = 15;

    public override void OnBought(Combatant player)
    {
        player.Heal(healAmount);
        Debug.Log("[Shop] " + displayName + " healed " + healAmount + ". HP now " + player.CurrentHP + "/" + player.MaxHP);
    }
}
