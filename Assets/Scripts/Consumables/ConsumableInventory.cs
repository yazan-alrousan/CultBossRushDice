using System;
using System.Collections.Generic;

// The player's consumables for the whole run, plus the active persisting effect.
public static class ConsumableInventory
{
    public const int MaxSlots = 3;

    public static readonly List<Consumable> Items = new List<Consumable>();
    public static Consumable Active;        // the persisting effect, if any
    public static int LoopsLeft;
    public static bool UsedThisLoop;

    public static event Action Changed;     // the UI listens to this

    public static bool Add(Consumable c)
    {
        if (c == null || Items.Count >= MaxSlots) return false;
        Items.Add(c);
        if (Changed != null) Changed();
        return true;
    }

    public static void Clear()              // call when a new run starts
    {
        Items.Clear();
        Active = null; LoopsLeft = 0; UsedThisLoop = false;
        if (Changed != null) Changed();
    }

    // Returns the message to show, or null if nothing was used.
    public static string Use(int index, Combatant user)
    {
        if (UsedThisLoop || index < 0 || index >= Items.Count) return null;

        var c = Items[index];
        Items.RemoveAt(index);
        UsedThisLoop = true;

        if (c.Loops > 0) { Active = c; LoopsLeft = c.Loops; }   // overwrites any other persisting effect

        string msg = c.OnUse(user);
        if (Changed != null) Changed();
        return msg;
    }

    // Called once per turn loop (after the enemy's attack)
    public static void EndLoop()
    {
        UsedThisLoop = false;
        if (Active != null && --LoopsLeft <= 0) { Active = null; LoopsLeft = 0; }
        if (Changed != null) Changed();
    }

    // Fight start/end: effects and the use limit reset; the items stay.
    public static void ResetFight(Combatant player)
    {
        Active = null; LoopsLeft = 0; UsedThisLoop = false;
        if (player != null) { player.NextDefenseBonus = 0; player.SpeedAttacks = 0; }
        if (Changed != null) Changed();
    }

    // ---- hooks called by CombatResolver.Roll (player rolls only) ----
    public static void BeforeRoll(RollContext ctx)
    {
        if (Active != null && ctx.Roller == RunState.Player) Active.BeforeRoll(ctx);
    }

    public static void AfterDie(RollContext ctx)
    {
        if (Active != null && ctx.Roller == RunState.Player) Active.AfterDie(ctx);
    }

    public static int CritShift { get { return Active != null ? Active.GetCritShift() : 0; } }
}