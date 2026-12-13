using System.Collections.Generic;
using UnityEngine;
/// <summary>
/// THE RULES OF COMBAT. No UI, no waiting, no MonoBehaviour.
///
/// Every roll is a plain d20. Every roll goes through Roll(), which checks both
/// fighters' inventories and lets each augment act before and after the die is rolled.
/// No augments = nothing happens = plain d20 + bonuses.
///
/// Rules:
///  - Initiative: d20 + initiative bonus each. Higher goes first. Ties reroll.
///  - Attack: d20 + attack bonus.
///  - Defense: player rolls d20 + defense bonus; enemies use a fixed defense number.
///  - Hit only if attack is HIGHER than defense. Equal = blocked.
///  - Natural 20 on an attack: always hits, damage x crit multiplier (2).
///  - Natural 1 on an attack: always misses.
///  - Naturals on defense, initiative and damage mean nothing special.
///  - Damage: d20 + damage bonus (weapon + monster + augments), x crit / augment multipliers.
/// </summary>
public class CombatResolver
{
    readonly BalanceSettings balance;

    public CombatResolver(BalanceSettings balance)
    {
        this.balance = balance != null ? balance : BalanceSettings.CreateDefault();
    }

    public BalanceSettings Balance { get { return balance; } }

    // ------------------------------------------------------------------
    // THE FUNNEL: every roll in the game goes through here
    // ------------------------------------------------------------------
    public RollContext Roll(RollType type, Combatant roller, Combatant opponent, int bonus, float multiplier = 1f)
    {
        var ctx = new RollContext
        {
            Type = type,
            Roller = roller,
            Opponent = opponent,
            Bonus = bonus,
            Multiplier = multiplier
        };

        var augments = CollectAugments(roller, opponent);

        // 1. augments act before the roll (advantage, extra bonus, multipliers)
        foreach (var pair in augments)
        {
            int bonusBefore = ctx.Bonus, advBefore = ctx.Advantage;
            pair.Key.BeforeRoll(ctx, pair.Value);
            FightLog.NoteEffect(pair.Key, ctx.Bonus - bonusBefore, ctx.Advantage - advBefore, 0);
        }

        ConsumableInventory.BeforeRoll(ctx);

        // 2. roll the d20 (hidden karmic dice help the player after a cold streak)
        bool karmic = KarmicDice.Enabled && roller != null && roller.IsPlayer;

        if (ctx.Advantage != 0)
        {
            ctx.DieA = karmic ? KarmicDice.Die() : DiceRoller.Roll(DiceRoller.D20, 0);
            ctx.DieB = karmic ? KarmicDice.Die() : DiceRoller.Roll(DiceRoller.D20, 0);
            ctx.Natural = ctx.Advantage > 0 ? Mathf.Max(ctx.DieA, ctx.DieB) : Mathf.Min(ctx.DieA, ctx.DieB);
        }
        else
        {
            ctx.Natural = karmic ? KarmicDice.Die() : DiceRoller.Roll(DiceRoller.D20, 0);
        }

        if (karmic) KarmicDice.Record(ctx.Natural);

        ConsumableInventory.AfterDie(ctx);

        // 3. augments act after the roll (rerolls, reacting to the number)
        foreach (var pair in augments)
        {
            int rerollsBefore = ctx.RerollCount;
            pair.Key.AfterRoll(ctx, pair.Value);
            FightLog.NoteEffect(pair.Key, 0, 0, ctx.RerollCount - rerollsBefore);
        }

        FightLog.Roll(ctx);
        CombatEvents.RaiseRollMade(ctx);
        return ctx;
    }

    // ------------------------------------------------------------------
    // Step 1: initiative
    // ------------------------------------------------------------------
    public RollContext RollInitiative(Combatant roller, Combatant opponent)
    {
        return Roll(RollType.Initiative, roller, opponent, roller.GetBonus(BonusType.Initiative));
    }

    /// <summary>1 = a goes first, -1 = b goes first, 0 = tie.</summary>
    public int CompareInitiative(RollContext a, RollContext b)
    {
        if (a.Total == b.Total) return 0;
        return a.Total > b.Total ? 1 : -1;
    }

    // ------------------------------------------------------------------
    // Step 2: attack roll
    // ------------------------------------------------------------------
    public RollContext RollAttack(Combatant attacker, Combatant defender)
    {
        return Roll(RollType.Attack, attacker, defender, attacker.GetBonus(BonusType.Attack));
    }

    // ------------------------------------------------------------------
    // Step 3: defense roll (returns null for fixed-defense fighters, i.e. enemies)
    // ------------------------------------------------------------------
    public RollContext RollDefense(Combatant defender, Combatant attacker)
    {
        if (defender.UsesFixedDefense) return null;
        return Roll(RollType.Defense, defender, attacker, defender.GetBonus(BonusType.Defense));
    }

    // ------------------------------------------------------------------
    // Step 4: did it hit? (rules only, no dice)
    // ------------------------------------------------------------------
    public AttackOutcome ResolveHit(Combatant attacker, Combatant defender, RollContext attack, RollContext defense)
    {
        var o = new AttackOutcome
        {
            Attacker = attacker,
            Defender = defender,
            AttackRoll = attack,
            DefenseRoll = defense,
            DefenseValue = defense != null ? defense.Total : defender.FixedDefense
        };

        if (attack.IsCrit) { o.Hit = true; o.Crit = true; return o; }          // natural 20
        if (attack.IsCritFail) { o.Hit = false; o.CritFail = true; return o; } // natural 1

        o.Hit = attack.Total > o.DefenseValue;   // must be HIGHER; equal is blocked
        return o;
    }

    // ------------------------------------------------------------------
    // Step 5: damage roll (only after a hit)
    // ------------------------------------------------------------------
    public RollContext RollDamage(AttackOutcome outcome)
    {
        float mult = outcome.Crit ? balance.critDamageMultiplier : 1f;
        var dmg = Roll(RollType.Damage, outcome.Attacker, outcome.Defender,
                       outcome.Attacker.GetBonus(BonusType.Damage), mult);
        outcome.DamageRoll = dmg;
        return dmg;
    }

    // Mitigation: a plain d20 (no bonuses), subtracted in full from the incoming damage.
    public RollContext RollMitigation(AttackOutcome outcome)
    {
        var roll = Roll(RollType.Mitigation, outcome.Defender, outcome.Attacker, 0);
        outcome.MitigationRoll = roll;

        int incoming = outcome.DamageRoll != null ? outcome.DamageRoll.Total : 0;
        outcome.Mitigation = Mathf.Clamp(roll.Natural, 0, incoming);   // 8 -> 8, never negative

        foreach (var pair in CollectAugments(outcome.Attacker, outcome.Defender))
            pair.Key.OnMitigationRolled(outcome, pair.Value);          // heals happen here, before damage

        return roll;
    }

    // ------------------------------------------------------------------
    // Step 6: apply damage, let augments react, announce it
    // ------------------------------------------------------------------
    public void ApplyOutcome(AttackOutcome outcome)
    {
        if (outcome.Hit && outcome.DamageRoll != null)
        {
            outcome.DamageDealt = Mathf.Max(0, outcome.DamageRoll.Total - outcome.Mitigation);
            outcome.Defender.TakeDamage(outcome.DamageDealt);
        }

        foreach (var pair in CollectAugments(outcome.Attacker, outcome.Defender))
            pair.Key.OnAttackResolved(outcome, pair.Value);

        CombatEvents.RaiseAttackResolved(outcome);
        FightLog.Outcome(outcome);
    }

    /// <summary>A whole attack in one call (enemy turns, auto-battle, testing).</summary>
    public AttackOutcome FullAttack(Combatant attacker, Combatant defender)
    {
        var atk = RollAttack(attacker, defender);
        var def = RollDefense(defender, attacker);
        var o = ResolveHit(attacker, defender, atk, def);
        if (o.Hit) RollDamage(o);
        ApplyOutcome(o);
        return o;
    }

    // ------------------------------------------------------------------
    /// <summary>Every augment from both inventories, paired with its owner.</summary>
    static List<KeyValuePair<Augment, Combatant>> CollectAugments(Combatant a, Combatant b)
    {
        var list = new List<KeyValuePair<Augment, Combatant>>();
        if (a != null) foreach (var aug in a.Inventory.All()) list.Add(new KeyValuePair<Augment, Combatant>(aug, a));
        if (b != null) foreach (var aug in b.Inventory.All()) list.Add(new KeyValuePair<Augment, Combatant>(aug, b));
        return list;
    }
}