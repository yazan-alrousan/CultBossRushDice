using UnityEngine;

/// <summary>
/// Everything that carries over between scenes during ONE run:
/// the player (HP, weapon, inventory of augments), gold, and the next enemy.
/// Static, so it survives scene loads with no setup. Call StartNewRun() from the main menu.
/// </summary>
public static class RunState
{
    public static Combatant Player { get; private set; }
    public static int Gold { get; private set; }
    public static int FightsWon { get; private set; }

    /// <summary>The map sets this before loading the combat scene.</summary>
    public static CombatantData NextEnemy;

    public static bool HasRun { get { return Player != null; } }

    /// <summary>Shortcut to the player's augment inventory.</summary>
    public static Inventory Inventory { get { return Player != null ? Player.Inventory : null; } }

    public static event System.Action<int> GoldChanged;

    public static void StartNewRun(CombatantData playerData, WeaponData startingWeapon = null)
    {
        Player = new Combatant(playerData, true);
        if (startingWeapon != null) Player.Weapon = startingWeapon;
        Gold = 0;
        FightsWon = 0;
        NextEnemy = null;
        if (GoldChanged != null) GoldChanged(Gold);
    }

    public static void AddGold(int amount)
    {
        Gold = Mathf.Max(0, Gold + amount);
        if (GoldChanged != null) GoldChanged(Gold);
    }

    /// <summary>False (and nothing spent) if the player can't afford it.</summary>
    public static bool TrySpendGold(int amount)
    {
        if (amount > Gold) return false;
        AddGold(-amount);
        return true;
    }

    public static void RecordWin() { FightsWon++; }

    public static void EndRun() { Player = null; NextEnemy = null; }
}
