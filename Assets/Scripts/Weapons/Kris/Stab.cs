using UnityEngine;

[CreateAssetMenu(menuName = "Cult Dice/Weapons/Kris/Stab", fileName = "Stab")]
public class Stab : WeaponAbility
{
    public int bonus = 6;

    public override int GetDamageBonus() { return bonus; }
}