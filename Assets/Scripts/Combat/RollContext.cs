using UnityEngine;

/// <summary>
/// Everything about one d20 roll. Passed through every augment before and after rolling.
/// </summary>
public class RollContext
{
    public RollType Type;
    public Combatant Roller;
    public Combatant Opponent;

    // ---- before the roll (augments may change these in BeforeRoll) ----
    public int Advantage = 0;      // +1 = roll 2 keep high, -1 = roll 2 keep low
    public int Bonus = 0;          // all flat bonuses (weapon, monster, augments)
    public float Multiplier = 1f;  // damage only: crit x2, or augments
    public int CritThreshold = 20;   // natural roll needed to crit (attack rolls only). Augments may lower it.
    public int FlatAfterMultiplier;      // flat change applied AFTER the multiplier (e.g. Gambler's crit penalty)
    public string FlatAfterLabel;        // name shown for it in the damage message
    public int DieA, DieB;   // both dice when rolling with advantage/disadvantage, otherwise 0
    // ---- the roll ----
    public int Natural;            // what the d20 showed
    public int RerollCount;

    /// <summary>Natural 20 on an ATTACK roll. Naturals mean nothing on other rolls.</summary>
    public bool IsCrit { get { return Type == RollType.Attack && Natural >= CritThreshold; } }
    /// <summary>Natural 1 on an ATTACK roll.</summary>
    public bool IsCritFail { get { return Type == RollType.Attack && Natural == 1; } }

    /// <summary>Final number: d20 + bonuses (times the multiplier for damage).</summary>
    public int Total
    {
        get
        {
            if (Type == RollType.Damage)
                return Mathf.Max(0, Mathf.RoundToInt((Natural + Bonus) * Multiplier) + FlatAfterMultiplier);
            return Natural + Bonus;
        }
    }

    /// <summary>Roll the d20 again (keeps Advantage). Use from AfterRoll.</summary>
    public void Reroll()
    {
        Natural = DiceRoller.Roll(DiceRoller.D20, Advantage);
        RerollCount++;
    }
}
