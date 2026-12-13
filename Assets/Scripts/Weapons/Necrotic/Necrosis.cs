using UnityEngine;

[CreateAssetMenu(menuName = "Cult Dice/Weapons/Necrotic/Necrosis", fileName = "Necrosis")]
public class Necrosis : WeaponAbility
{
    public int bonus = 6;
    [Range(0f, 1f)] public float riseFraction = 0.5f;   // each Rise stack adds this fraction of the damage roll

    public override int GetDamageBonus() { return bonus; }

    // Consumes all Rise stacks: floor(damage * 0.5) * stacks
    public override int GetBonusAfterRoll(RollContext damageRoll, Combatant owner)
    {
        int stacks = RiseStatus.Consume();
        if (stacks <= 0) return 0;
        int perStack = Mathf.FloorToInt(damageRoll.Total * riseFraction);
        return perStack * stacks;
    }
}