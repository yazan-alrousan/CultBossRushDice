using UnityEngine;

[CreateAssetMenu(menuName = "Cult Dice/Consumables/Healing Potion", fileName = "HealingPotion")]
public class HealingPotion : Consumable
{
    public int amount = 20;

    public override string OnUse(Combatant user)
    {
        int before = user.CurrentHP;
        user.Heal(amount);
        return "HEALING POTION +" + (user.CurrentHP - before) + " HP";
    }
}