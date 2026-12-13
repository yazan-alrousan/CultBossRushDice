using UnityEngine;

[CreateAssetMenu(menuName = "Cult Dice/Weapons/Fire/Upgrades/Engulf", fileName = "Engulf")]
public class Engulf : WeaponUpgrade
{
    public int fireboltBonus = 3;   // extra damage, Firebolt only
    public int extraBurnTurns = 2;  // Burn lasts 3 + 2 = 5 turns per hit

    public override int GetDamageBonus(WeaponAbility ability) { return ability is Firebolt ? fireboltBonus : 0; }
    public override int GetBurnTurnsBonus() { return extraBurnTurns; }
}