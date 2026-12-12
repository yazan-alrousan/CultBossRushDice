public static class CombatNotes
{
    public static string Pending;
    public static bool FinesseTriggered;   // set by Finesse, shown on the player's damage message
    public static bool CrippleTriggered;   // set by Cripple, shown on the enemy's attack message
    public static bool ParalyzeSelf;   // set when the player's defense roll is a natural 1
}
