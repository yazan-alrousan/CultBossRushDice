using UnityEngine;

[CreateAssetMenu(menuName = "Cult Dice/Weapons/Necrotic/Rise", fileName = "Rise")]
public class Rise : WeaponAbility
{
    public int bonus = 2;

    public override int GetDamageBonus() { return bonus; }

    // Runs after a Rise attack lands: +1 stack (unlimited)
    public override string OnHit(AttackOutcome outcome, Combatant owner, Combatant target)
    {
        int stacks = 1;
        foreach (var u in owner.WeaponUpgrades)
            if (u != null) stacks += u.GetRiseStacksBonus();   // Ritual: +1

        RiseStatus.Add(stacks);
        return "RISE x" + RiseStatus.Stacks;
    }
}

// Rise stacks on the player. Static, like BleedStatus.
public static class RiseStatus
{
    public static int Stacks;

    public static void Reset() { Stacks = 0; }
    public static void Add(int n = 1) { Stacks += n; }

    public static int Consume()
    {
        int s = Stacks;
        Stacks = 0;
        return s;
    }
}