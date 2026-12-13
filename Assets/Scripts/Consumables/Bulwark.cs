using UnityEngine;

[CreateAssetMenu(menuName = "Cult Dice/Consumables/Bulwark", fileName = "Bulwark")]
public class Bulwark : Consumable
{
    public int bonus = 10;

    public override string OnUse(Combatant user)
    {
        user.NextDefenseBonus = bonus;   // cleared by the next defense roll
        return "BULWARK +" + bonus + " DEFENSE";
    }
}