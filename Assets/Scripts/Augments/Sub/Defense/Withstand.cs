using UnityEngine;
using System.Collections.Generic;

[CreateAssetMenu(menuName = "Cult Dice/Augments/Withstand", fileName = "Withstand")]
public class Withstand : DefenseAugment
{
    public int evenBonus = 5;   // +5 to the next attack AND its damage roll
    public int oddHeal = 10;

    // Counter: 0 = no buff
    //          1 = buff waiting for the next attack roll
    //          2 = the attack was rolled; its damage roll gets the buff only if it hits
    const int None = 0, WaitingForAttack = 1, AttackRolled = 2;

    [Range(0f, 1f)] public float hpThreshold = 0.5f;   // only offered at or below this fraction of max HP

    public override bool OffersMitigation(Combatant owner)
    {
        return owner.CurrentHP <= owner.MaxHP * hpThreshold;   // 50 max HP: offered at 25 or less
    }
    public override void OnMitigationRolled(AttackOutcome outcome, Combatant owner)
    {
        if (outcome.Defender != owner) return;   // only when WE were hit

        if (outcome.MitigationRoll.Natural % 2 == 0)
        {
            owner.SetCounter(this, WaitingForAttack);
            CombatNotes.Pending = "EVEN ROLL +" + evenBonus + " ATK&DMG";
        }
        else
        {
            owner.Heal(oddHeal);   // happens now, before the damage is applied
            CombatNotes.Pending = "ODD ROLL +" + oddHeal + " HP";
        }
    }

    public override void BeforeRoll(RollContext ctx, Combatant owner)
    {
        if (ctx.Roller != owner) return;
        int state = owner.GetCounter(this);

        if (ctx.Type == RollType.Attack && state == WaitingForAttack)
        {
            ctx.Bonus += evenBonus;
            CombatNotes.AttackSources.Add(new KeyValuePair<string, int>("WITHSTAND", evenBonus));
            owner.SetCounter(this, AttackRolled);
        }
        else if (ctx.Type == RollType.Damage && state == AttackRolled)
        {
            ctx.Bonus += evenBonus;
            owner.SetCounter(this, None);
        }
    }

    // The attack and damage buffs are entwined: when the attack resolves,
    // any unused damage buff is discarded (this is what happens on a miss).
    public override void OnAttackResolved(AttackOutcome outcome, Combatant owner)
    {
        if (outcome.Attacker != owner) return;
        if (owner.GetCounter(this) == AttackRolled) owner.SetCounter(this, None);
    }
}