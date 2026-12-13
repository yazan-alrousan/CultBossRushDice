using UnityEngine;

[CreateAssetMenu(menuName = "Cult Dice/Weapons/Necrotic/Upgrades/Offering", fileName = "Offering")]
public class Offering : WeaponUpgrade
{
    public int selfDamage = 10;
    public int attacksNextTurn = 2;   // total attacks on your next turn

    public override string OnSkip(Combatant owner)
    {
        owner.TakeDamage(selfDamage);
        owner.OfferingAttacks = attacksNextTurn - 1;   // your normal attack is the first of the two
        return "OFFERING -" + selfDamage + " HP";
    }
}