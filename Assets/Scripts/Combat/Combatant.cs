using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// A fighter during a run (the player or an enemy), built from a CombatantData asset.
/// Holds current HP, the weapon and the Inventory of augments.
/// Plain C# class (not on a GameObject), so the player can live in RunState between scenes.
/// </summary>
public class Combatant
{
    public CombatantData Data { get; private set; }
    public string Name { get { return Data != null ? Data.displayName : "???"; } }
    public bool IsPlayer { get; private set; }

    public int AbilityDamageBonus;   // set by BattleManager only while the player's damage roll is made
    public int NextDefenseBonus;     // Brace: bonus to the next defense roll, cleared by BattleManager/Bulwark Consumable
    public List<WeaponUpgrade> WeaponUpgrades = new List<WeaponUpgrade>();
    public int OfferingAttacks;   // Offering: extra attacks owed on the next player turn
    public int SpeedAttacks;       // Speed Potion: extra attacks owed on the next attack turn
    public bool BraceActive;   // Brace: the next enemy attack is automatically blocked
    public bool ImmolateActive;   // Immolate: the next attack is a guaranteed critical hit
    public WeaponData Weapon;
    public Inventory Inventory { get; private set; }

    public int CurrentHP { get; private set; }
    public int MaxHP { get { return Mathf.Max(1, (Data != null ? Data.maxHP : 1) + GetAugmentBonus(BonusType.MaxHP)); } }
    public bool IsDead { get { return CurrentHP <= 0; } }

    public bool UsesFixedDefense { get { return Data != null && Data.usesFixedDefense; } }

    /// <summary>For fixed-defense fighters: the number attacks must be HIGHER than.</summary>
    public int FixedDefense { get { return (Data != null ? Data.fixedDefense : 0) + GetBonus(BonusType.Defense); } }

    readonly Dictionary<Augment, int> counters = new Dictionary<Augment, int>();

    /// <summary>(who, change). Negative change = damage.</summary>
    public event Action<Combatant, int> HPChanged;

    public Combatant(CombatantData data, bool isPlayer)
    {
        Data = data;
        IsPlayer = isPlayer;
        Weapon = data != null ? data.weapon : null;
        if (Weapon != null && Weapon.startingUpgrades != null) WeaponUpgrades.AddRange(Weapon.startingUpgrades);
        Inventory = new Inventory(this);
        CurrentHP = MaxHP;
        if (data != null) foreach (var a in data.startingAugments) Inventory.Add(a);
        CurrentHP = MaxHP;
    }

    // ---------- bonuses ----------
    /// <summary>Total flat bonus for a roll type: monster data + weapon (damage) + augments.</summary>
    public int GetBonus(BonusType type)
    {
        int total = Data != null ? Data.GetBaseBonus(type) : 0;
        if (type == BonusType.Defense) total += NextDefenseBonus;
        if (type == BonusType.Damage && Weapon != null) total += Weapon.damageBonus;
        if (type == BonusType.Damage) total += AbilityDamageBonus;
        total += GetAugmentBonus(type);
        return total;
    }

    int GetAugmentBonus(BonusType type)
    {
        int total = 0;
        foreach (var a in Inventory.All()) total += a.GetBonus(type, this);
        return total;
    }

    // ---------- HP ----------
    public void TakeDamage(int amount)
    {
        if (amount <= 0) return;
        int before = CurrentHP;
        CurrentHP = Mathf.Max(0, CurrentHP - amount);
        if (HPChanged != null) HPChanged(this, CurrentHP - before);
    }

    public void Heal(int amount)
    {
        if (amount <= 0) return;
        int before = CurrentHP;
        CurrentHP = Mathf.Min(MaxHP, CurrentHP + amount);
        if (HPChanged != null) HPChanged(this, CurrentHP - before);
    }

    public void HealToFull() { Heal(MaxHP); }

    /// <summary>Bring a dead fighter back with exactly this much HP.</summary>
    public void Revive(int hp)
    {
        int before = CurrentHP;
        CurrentHP = Mathf.Clamp(hp, 1, MaxHP);
        if (HPChanged != null) HPChanged(this, CurrentHP - before);
    }

    /// <summary>Ask the inventory whether any augment cheats death. True = saved.</summary>
    public bool TryRevive()
    {
        foreach (var a in new List<Augment>(Inventory.All()))
            if (a.OnDeath(this)) return true;
        return false;
    }

    public void ClampHP() { CurrentHP = Mathf.Clamp(CurrentHP, 0, MaxHP); }

    // ---------- per-fight memory for augments ----------
    public int GetCounter(Augment a) { int v; return counters.TryGetValue(a, out v) ? v : 0; }
    public void SetCounter(Augment a, int value) { counters[a] = value; }

    // ---------- fight lifecycle ----------
    public void BeginFight()
    {
        ImmolateActive = false;
        counters.Clear();
        foreach (var a in new List<Augment>(Inventory.All())) a.OnFightStart(this);
        OfferingAttacks = 0;
    }

    public void EndFight(bool won)
    {
        foreach (var a in new List<Augment>(Inventory.All())) a.OnFightEnd(this, won);
        Inventory.ClearFightOnly();
        counters.Clear();
        ClampHP();
    }
}
