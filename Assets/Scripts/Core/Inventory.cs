using System;
using System.Collections.Generic;

/// <summary>
/// A fighter's augments. The player's inventory is RunState.Player.Inventory.
/// Enemies have one too (their Starting Augments go in it, e.g. boss rules).
///
/// The combat system reads this on EVERY roll: if there are augments, their
/// effects apply; if it's empty, the roll is just a plain d20.
/// </summary>
public class Inventory
{
    public Combatant Owner { get; private set; }

    readonly List<Augment> augments = new List<Augment>();       // for the whole run
    readonly List<Augment> fightOnly = new List<Augment>();      // removed when the fight ends (e.g. potion buffs)

    /// <summary>Fired whenever something is added or removed (refresh the inventory UI here).</summary>
    public event Action<Inventory> Changed;

    public Inventory(Combatant owner) { Owner = owner; }

    /// <summary>The permanent augments, for showing in the UI.</summary>
    public IReadOnlyList<Augment> Augments { get { return augments; } }

    /// <summary>Every active augment (permanent + this fight only). Combat uses this.</summary>
    public IEnumerable<Augment> All()
    {
        foreach (var a in augments) if (a != null) yield return a;
        foreach (var a in fightOnly) if (a != null) yield return a;
    }

    public int Count { get { return augments.Count; } }

    /// <summary>Add an augment for the rest of the run (an augment card was picked).</summary>
    public void Add(Augment augment)
    {
        if (augment == null) return;
        augments.Add(augment);
        augment.OnAdded(Owner);
        Owner.ClampHP();
        RaiseChanged();
    }

    /// <summary>Add an augment that only lasts until the current fight ends.</summary>
    public void AddForThisFight(Augment augment)
    {
        if (augment == null) return;
        fightOnly.Add(augment);
        augment.OnAdded(Owner);
        RaiseChanged();
    }

    public bool Remove(Augment augment)
    {
        bool removed = augments.Remove(augment) || fightOnly.Remove(augment);
        if (removed)
        {
            augment.OnRemoved(Owner);
            Owner.ClampHP();
            RaiseChanged();
        }
        return removed;
    }

    /// <summary>True if this exact augment is owned.</summary>
    public bool Has(Augment augment) { return augments.Contains(augment) || fightOnly.Contains(augment); }

    /// <summary>True if any augment of this class is owned, e.g. Has&lt;RerollOnes&gt;().</summary>
    public bool Has<T>() where T : Augment
    {
        foreach (var a in All()) if (a is T) return true;
        return false;
    }

    /// <summary>How many copies of this augment are owned (stacking).</summary>
    public int CountOf(Augment augment)
    {
        int n = 0;
        foreach (var a in augments) if (a == augment) n++;
        return n;
    }

    /// <summary>Called by Combatant at the end of a fight.</summary>
    public void ClearFightOnly()
    {
        if (fightOnly.Count == 0) return;
        foreach (var a in fightOnly) if (a != null) a.OnRemoved(Owner);
        fightOnly.Clear();
        RaiseChanged();
    }

    void RaiseChanged() { if (Changed != null) Changed(this); }
}
