using UnityEngine;

// Hidden "karmic dice": after a streak of low rolls, the player's dice quietly improve.
// Never shown anywhere. Only the player's rolls use it.
public static class KarmicDice
{
    public static bool Enabled = true;

    const int BadRoll = 7;        // a kept natural of 7 or less counts as a bad roll
    const int HelpAfter = 2;      // after 2 bad rolls in a row, each die is rolled twice, keeping the higher
    const int StrongHelpAfter = 4; // after 4 in a row, each die is rolled three times, keeping the highest

    static int badStreak;

    public static void Reset() { badStreak = 0; }

    // One die, nudged if the player is on a cold streak
    public static int Die()
    {
        int d = DiceRoller.Roll(DiceRoller.D20, 0);
        if (badStreak >= HelpAfter)       d = Mathf.Max(d, DiceRoller.Roll(DiceRoller.D20, 0));
        if (badStreak >= StrongHelpAfter) d = Mathf.Max(d, DiceRoller.Roll(DiceRoller.D20, 0));
        return d;
    }

    // Call once per roll with the die that was kept
    public static void Record(int kept)
    {
        if (kept <= BadRoll) badStreak++;
        else badStreak = 0;
    }
}