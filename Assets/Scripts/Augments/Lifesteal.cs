using UnityEngine;

[CreateAssetMenu(menuName = "Cult Dice/Enemy/Lifesteal", fileName = "Lifesteal")]
public class Lifesteal : Augment
{
    public int triggerAttacks = 3;
    public int lifestealLoops = 5;
    [Range(0f, 1f)] public float fraction = 0.6f;

    // Counter: 0-2 = attacks counted, 10+n = lifesteal active with n loops left, 100 = used up
    public override void OnAttackResolved(AttackOutcome outcome, Combatant owner)
    {
        if (outcome.Attacker != owner) return;
        int c = owner.GetCounter(this);
        if (c >= 100) return;

        if (c >= 10)
        {
            if (outcome.Hit && outcome.DamageRoll != null)
                owner.Heal(Mathf.FloorToInt(outcome.DamageRoll.Total * fraction));   // 60% of the damage roll, rounded down

            int left = c - 10 - 1;
            owner.SetCounter(this, left <= 0 ? 100 : 10 + left);
        }
        else
        {
            c++;
            owner.SetCounter(this, c >= triggerAttacks ? 10 + lifestealLoops : c);
        }
    }
}