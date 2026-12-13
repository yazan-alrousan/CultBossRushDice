using UnityEngine;

[CreateAssetMenu(menuName = "Cult Dice/Weapons/Kris/Upgrades/Sharpen", fileName = "Sharpen")]
public class Sharpen : WeaponUpgrade
{
    public int stabBonus = 3;        // extra damage, Stab only
    public int extraBleedTurns = 1;  // bleed lasts 2 + 1 = 3 enemy turns

    public override int GetDamageBonus(WeaponAbility ability) { return ability is Stab ? stabBonus : 0; }
    public override int GetBleedTurnsBonus() { return extraBleedTurns; }
}