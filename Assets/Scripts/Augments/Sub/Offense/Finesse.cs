using UnityEngine;

[CreateAssetMenu(menuName = "Cult Dice/Augments/Finesse", fileName = "Finesse")]
public class Finesse : OffenseAugment
{
    public int rerollThreshold = 6;   // reroll if the damage die shows this or less

    public override void AfterRoll(RollContext ctx, Combatant owner)
    {
        if (ctx.Roller != owner) return;               // hooks run for both fighters
        if (ctx.Type != RollType.Damage) return;       // damage rolls only, not attack
        if (ctx.Natural > rerollThreshold) return;

        int first = ctx.Natural;
        ctx.Reroll();                                  // rolls a new d20 into ctx.Natural
        if (ctx.Natural < first) ctx.Natural = first;  // keep the higher of the two
        CombatNotes.FinesseTriggered = true;   // new
    }
}