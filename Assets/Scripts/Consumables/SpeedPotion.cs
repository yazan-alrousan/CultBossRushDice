using UnityEngine;

[CreateAssetMenu(menuName = "Cult Dice/Consumables/Speed Potion", fileName = "SpeedPotion")]
public class SpeedPotion : Consumable
{
    public int extraAttacks = 1;

    public override string OnUse(Combatant user)
    {
        user.SpeedAttacks += extraAttacks;   // added at the start of your next attack turn
        return "SPEED POTION +" + extraAttacks + " ATTACK";
    }
}