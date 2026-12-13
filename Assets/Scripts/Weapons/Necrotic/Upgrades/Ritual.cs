using UnityEngine;

[CreateAssetMenu(menuName = "Cult Dice/Weapons/Necrotic/Upgrades/Ritual", fileName = "Ritual")]
public class Ritual : WeaponUpgrade
{
    public int necrosisBonus = 3;    // extra damage, Necrosis only
    public int extraRiseStacks = 1;  // Rise gives 1 + 1 = 2 stacks

    public override int GetDamageBonus(WeaponAbility ability) { return ability is Necrosis ? necrosisBonus : 0; }
    public override int GetRiseStacksBonus() { return extraRiseStacks; }
}