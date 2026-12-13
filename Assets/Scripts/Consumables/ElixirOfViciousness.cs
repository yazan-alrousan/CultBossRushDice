using UnityEngine;

[CreateAssetMenu(menuName = "Cult Dice/Consumables/Elixir of Viciousness", fileName = "ElixirOfViciousness")]
public class ElixirOfViciousness : Consumable
{
    public int loops = 3;
    public int critReduction = 3;

    public override int Loops { get { return loops; } }
    public override string OnUse(Combatant user) { return "ELIXIR OF VICIOUSNESS -" + critReduction + " CRIT"; }
    public override int GetCritShift() { return -critReduction; }

    // Stacks with Critter, Gambler and anything else that lowers the threshold
    public override void BeforeRoll(RollContext ctx)
    {
        if (ctx.Type == RollType.Attack)
            ctx.CritThreshold = Mathf.Max(2, ctx.CritThreshold - critReduction);
    }
}