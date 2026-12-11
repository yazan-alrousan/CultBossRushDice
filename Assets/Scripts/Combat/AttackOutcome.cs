/// <summary>The full result of one attack, from attack roll to damage.</summary>
public class AttackOutcome
{
    public Combatant Attacker;
    public Combatant Defender;

    public RollContext AttackRoll;
    public RollContext DefenseRoll;   // null when the defender has a fixed defense (enemies)
    public int DefenseValue;          // the number the attack had to be HIGHER than

    public bool Hit;
    public bool Crit;                 // natural 20 on the attack: auto hit, damage x2
    public bool CritFail;             // natural 1 on the attack: auto miss

    public RollContext DamageRoll;    // null if blocked
    public int DamageDealt;
}
