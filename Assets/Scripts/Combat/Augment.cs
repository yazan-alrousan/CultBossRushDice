using UnityEngine;

/// <summary>
/// BASE CLASS FOR EVERY AUGMENT.
/// Each augment in Scripts/Augments is a class that inherits from this and overrides
/// only the hooks it needs. Every hook is empty by default, so an augment that
/// overrides nothing simply does nothing.
///
/// The combat system calls these hooks automatically for every augment in BOTH
/// fighters' inventories. Use ctx.Roller == owner to affect only your own rolls,
/// or ctx.Roller != owner to affect the opponent's (curses, boss rules).
///
/// IMPORTANT: an augment asset is shared. Never store run or fight state in its fields.
/// For "once per fight" effects use owner.GetCounter(this) / owner.SetCounter(this, n).
/// </summary>
public abstract class Augment : ScriptableObject
{
    [Header("Shown on the augment card")]
    public string displayName = "New Augment";
    [TextArea] public string description;
    public Sprite icon;

    /// <summary>Flat bonus to a roll type or Max HP, e.g. +2 to Attack rolls.</summary>
    public virtual int GetBonus(BonusType type, Combatant owner) { return 0; }

// Called after a hit's damage is rolled, but BEFORE it is applied.

// Does this augment give the owner a manual mitigation roll when they are hit?
    public virtual bool OffersMitigation(Combatant owner) { return false; }

    // Called when the owner is attacked. Return true to force that attack to miss.
    public virtual bool ConsumeGuaranteedDodge(Combatant owner) { return false; }

    // Each returns true if the status was active, and uses it up.
    public virtual bool ConsumeEnemySkip(Combatant owner) { return false; }      // the enemy loses its next attack
    public virtual bool ConsumeGuaranteedHit(Combatant owner) { return false; }  // the owner's next attack auto-hits, no defense
    public virtual bool ConsumeOwnerSkip(Combatant owner) { return false; }      // the owner loses their next attack turn

    // Called right after the owner's mitigation roll, BEFORE damage is applied.
    public virtual void OnMitigationRolled(AttackOutcome outcome, Combatant owner) { }

    /// <summary>Before the d20 is rolled: change ctx.Advantage, ctx.Bonus or ctx.Multiplier.</summary>
    public virtual void BeforeRoll(RollContext ctx, Combatant owner) { }

    /// <summary>After the d20 is rolled: read ctx.Natural / ctx.Total, call ctx.Reroll(), change ctx.Bonus.</summary>
    public virtual void AfterRoll(RollContext ctx, Combatant owner) { }

    /// <summary>After an attack is fully resolved (hit or blocked, damage dealt).</summary>
    public virtual void OnAttackResolved(AttackOutcome outcome, Combatant owner) { }

    /// <summary>Start of every fight.</summary>
    public virtual void OnFightStart(Combatant owner) { }

    /// <summary>End of every fight.</summary>
    public virtual void OnFightEnd(Combatant owner, bool ownerWon) { }

    // Called when the owner reaches 0 HP. Return true if the augment saved them.
    public virtual bool OnDeath(Combatant owner) { return false; }

    /// <summary>The moment the augment enters the inventory (e.g. "heal 10 when picked").</summary>
    public virtual void OnAdded(Combatant owner) { }

    /// <summary>The moment the augment leaves the inventory.</summary>
    public virtual void OnRemoved(Combatant owner) { }

    public virtual int GetCritShift(Combatant owner) { return 0; }                 // negative = easier to crit
    public virtual string GetCritNote(Combatant owner) { return null; }           // extra info for the crit log
}
