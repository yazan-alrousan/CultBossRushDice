using UnityEngine;

/// <summary>
/// The raw dice. The only place that makes dice numbers.
/// Knows nothing about bonuses, combat or augments.
/// </summary>
public static class DiceRoller
{
    public const int D20 = 20;

    /// <summary>Roll one die (default d20). Returns 1..sides.</summary>
    public static int Roll(int sides = D20)
    {
        return Random.Range(1, Mathf.Max(1, sides) + 1);
    }

    /// <summary>
    /// Roll with advantage / disadvantage (for augments).
    /// advantage > 0: roll extra dice, keep the highest. advantage < 0: keep the lowest. 0: normal roll.
    /// </summary>
    public static int Roll(int sides, int advantage)
    {
        int count = 1 + Mathf.Abs(advantage);
        int best = Roll(sides);
        for (int i = 1; i < count; i++)
        {
            int r = Roll(sides);
            if (advantage > 0 && r > best) best = r;
            if (advantage < 0 && r < best) best = r;
        }
        return best;
    }
}
