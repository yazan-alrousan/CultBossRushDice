using UnityEngine;

[CreateAssetMenu(menuName = "Cult Dice/Consumables/Even Steven", fileName = "EvenSteven")]
public class EvenSteven : Consumable
{
    public int loops = 5;

    public override int Loops { get { return loops; } }
    public override string OnUse(Combatant user) { return "EVEN STEVEN"; }

    // Odd dice round UP to the next even number (19 becomes 20)
    public override void AfterDie(RollContext ctx)
    {
        if (ctx.Natural % 2 != 0) ctx.Natural++;
    }
}