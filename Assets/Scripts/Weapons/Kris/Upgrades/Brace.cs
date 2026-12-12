using UnityEngine;

[CreateAssetMenu(menuName = "Cult Dice/Weapons/Kris/Upgrades/Brace", fileName = "Brace")]
public class Brace : WeaponUpgrade
{
    // Skipping your turn guarantees a block against the enemy's next attack.
    public override string OnSkip(Combatant owner)
    {
        owner.BraceActive = true;   // doesn't stack: skipping twice still blocks one attack
        return "BRACE";
    }
}