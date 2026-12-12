using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(menuName = "Cult Dice/Augments/Vanish", fileName = "Vanish")]
public class Vanish : DefenseAugment
{
    public int minDifference = 10;   // defense total must beat the attack total by this much
    public int attackBonus = 5;      // +5 on your next attack roll
    public int cooldownAttacks = 2;  // enemy attacks that can't trigger Vanish after it triggers

    // Counter layout (state lives on the owner, never in this shared asset):
    //   bit 1 = advantage waiting for your next defense roll
    //   bit 2 = +attackBonus waiting for your next attack roll
    //   bit 4 = the defense roll of the attack being resolved used Vanish's advantage
    //   value / 8 = cooldown (enemy attacks left before Vanish can trigger again)
    const int DefenseAdvantage = 1;
    const int AttackBuff = 2;
    const int AdvantageUsed = 4;
    const int FlagMask = 7;

    int Flags(Combatant o) { return o.GetCounter(this) & FlagMask; }
    int Cooldown(Combatant o) { return o.GetCounter(this) >> 3; }
    void Set(Combatant o, int flags, int cooldown) { o.SetCounter(this, (cooldown << 3) | flags); }

    public override void OnAttackResolved(AttackOutcome outcome, Combatant owner)
    {
        if (outcome.Defender != owner) return;   // only when WE were attacked

        int flags = Flags(owner);
        int cooldown = Cooldown(owner);

        bool usedAdvantage = (flags & AdvantageUsed) != 0;
        flags &= ~AdvantageUsed;          // consumed by this attack
        flags &= ~DefenseAdvantage;       // unused advantage expires (e.g. this attack skipped your defense roll)

        // Every enemy attack counts down the cooldown
        bool onCooldown = cooldown > 0;
        if (onCooldown) cooldown--;

        // Can't trigger: a dodge made with Vanish's own advantage, or while on cooldown
        if (usedAdvantage || onCooldown) { Set(owner, flags, cooldown); return; }

        if (outcome.Hit || outcome.CritFail || outcome.DefenseRoll == null || outcome.AttackRoll == null)
        {
            Set(owner, flags, cooldown);
            return;
        }

        int difference = outcome.DefenseRoll.Total - outcome.AttackRoll.Total;
        if (difference < minDifference) { Set(owner, flags, cooldown); return; }

        // Triggered: advantage + attack buff, and the cooldown starts
        Set(owner, flags | DefenseAdvantage | AttackBuff, cooldownAttacks);
        CombatNotes.Pending = "VANISH";   // only shown when it actually triggered
    }

    public override void BeforeRoll(RollContext ctx, Combatant owner)
    {
        if (ctx.Roller != owner) return;

        int flags = Flags(owner);
        int cooldown = Cooldown(owner);

        if (ctx.Type == RollType.Defense && (flags & DefenseAdvantage) != 0)
        {
            ctx.Advantage = Mathf.Clamp(ctx.Advantage + 1, -1, 1);
            Set(owner, (flags & ~DefenseAdvantage) | AdvantageUsed, cooldown);   // remember it was used
        }
        else if (ctx.Type == RollType.Attack && (flags & AttackBuff) != 0)
        {
            ctx.Bonus += attackBonus;
            CombatNotes.AttackSources.Add(new KeyValuePair<string, int>("VANISH", attackBonus));
            Set(owner, flags & ~AttackBuff, cooldown);
        }
    }
}