using UnityEngine;

public abstract class Consumable : ScriptableObject
{
    public string displayName;
    [TextArea] public string description;
    public Sprite icon;
    public int goldCost = 10;            // used by the shop later

    // 0 = instant. More than 0 = persists for this many turn loops.
    public virtual int Loops { get { return 0; } }

    // Runs when consumed. Return the message to show.
    public abstract string OnUse(Combatant user);

    // Only used by persisting consumables:
    public virtual int GetCritShift() { return 0; }                // for the crit log
    public virtual void BeforeRoll(RollContext ctx) { }            // before the die (bonuses, crit threshold)
    public virtual void AfterDie(RollContext ctx) { }              // right after the die (forced parity)
}