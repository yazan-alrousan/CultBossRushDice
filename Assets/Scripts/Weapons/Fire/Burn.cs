using UnityEngine;

[CreateAssetMenu(menuName = "Cult Dice/Weapons/Fire/Burn", fileName = "Burn")]
public class Burn : WeaponAbility
{
    public int bonus = 2;

    public override int GetDamageBonus() { return bonus; }

    public override string OnHit(AttackOutcome outcome, Combatant owner, Combatant target)
    {
        int turns = BurnStatus.TurnsPerApply;
        foreach (var u in owner.WeaponUpgrades)
            if (u != null) turns += u.GetBurnTurnsBonus();   // Engulf: +2

        BurnStatus.Add(turns);
        return "BURN";
    }
}

// Burn status on the enemy. Static, like BleedStatus. One enemy per fight.
public static class BurnStatus
{
    public const int DamagePerTurn = 2;
    public const int TurnsPerApply = 3;   // 3 turns x 2 = 6 total
    public const int MaxTurns = 10;

    public static int TurnsLeft;

    public static bool Active { get { return TurnsLeft > 0; } }

    public static void Reset() { TurnsLeft = 0; }

    public static void Add(int turns) { TurnsLeft = System.Math.Min(TurnsLeft + turns, MaxTurns); }
    // Start of an enemy turn. Returns the burn damage, or 0.
    public static int StartOfTurn()
    {
        if (!Active) return 0;
        TurnsLeft--;
        return DamagePerTurn;
    }

    // Firebolt crit: double the remaining burn damage at once, and the burn ends.
    public static int Combust()
    {
        int damage = TurnsLeft * DamagePerTurn * 2;   // 8 turns -> 8 x 2 x 2 = 32
        TurnsLeft = 0;
        return damage;
    }
}