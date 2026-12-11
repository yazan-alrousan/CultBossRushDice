// Lets augments ask BattleManager for extra player attack turns.
public static class ExtraTurns
{
    public static int Player;              // extra attack turns still owed to the player
    public static string Announcement;     // message BattleManager shows once, then clears

    public static void Reset() { Player = 0; Announcement = null; }
}