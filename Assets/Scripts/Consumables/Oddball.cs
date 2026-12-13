using UnityEngine;

[CreateAssetMenu(menuName = "Cult Dice/Consumables/Oddball", fileName = "Oddball")]
public class Oddball : Consumable
{
    public int loops = 5;
    public int maxRoll = 21;   // a 20 rounds up to 21. Set to 20 and a 20 drops to 19 instead.

    public override int Loops { get { return loops; } }
    public override string OnUse(Combatant user) { return "ODDBALL"; }

    // Even dice round UP to the next odd number
    public override void AfterDie(RollContext ctx)
    {
        if (ctx.Natural % 2 != 0) return;
        ctx.Natural++;
        if (ctx.Natural > maxRoll) ctx.Natural -= 2;
    }
}