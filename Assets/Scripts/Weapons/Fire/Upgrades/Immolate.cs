using UnityEngine;

[CreateAssetMenu(menuName = "Cult Dice/Weapons/Fire/Upgrades/Immolate", fileName = "Immolate")]
public class Immolate : WeaponUpgrade
{
    // Skipping your turn guarantees a critical hit on your next attack.
    public override string OnSkip(Combatant owner)
    {
        owner.ImmolateActive = true;   // doesn't stack: skipping twice still guarantees one crit
        return "IMMOLATE";
    }
}