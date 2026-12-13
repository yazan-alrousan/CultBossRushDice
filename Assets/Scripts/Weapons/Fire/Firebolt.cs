using UnityEngine;

[CreateAssetMenu(menuName = "Cult Dice/Weapons/Fire/Firebolt", fileName = "Firebolt")]
public class Firebolt : WeaponAbility
{
    public int bonus = 6;

    public override int GetDamageBonus() { return bonus; }

    // Runs after the hit's damage is applied
    public override string OnHit(AttackOutcome outcome, Combatant owner, Combatant target)
    {
        if (!outcome.Crit || !BurnStatus.Active) return null;

        int combust = BurnStatus.Combust();    // remaining turns * 2 damage * 2, and the burn is consumed
        target.TakeDamage(combust);
        return "COMBUST " + combust;
    }
}