using UnityEngine;

[CreateAssetMenu(menuName = "Cult Dice/Augments/Indomitable", fileName = "Indomitable")]
public class Indomitable : OffenseAugment
{
    public int reviveHP = 1;
    public int attackTurns = 2;   // total attacks in a row after rising

    // Counter: 0 = unused this fight, 1 = used. Core clears counters at fight start and end,
    // so this is once per fight/encounter, not once per run.
    public override bool OnDeath(Combatant owner)
    {
        if (owner.GetCounter(this) != 0) return false;
        owner.SetCounter(this, 1);

        owner.Revive(reviveHP);

        // The turn that follows the revive is already attack #1, so owe attackTurns - 1 more.
        ExtraTurns.Player = attackTurns - 1;
        ExtraTurns.Announcement = "INDOMITABLE! YOU RISE WITH " + reviveHP + " HP. " + attackTurns + " ATTACKS!";
        return true;
    }

    public override void OnFightStart(Combatant owner) { ExtraTurns.Reset(); }
    public override void OnFightEnd(Combatant owner, bool won) { ExtraTurns.Reset(); }
}