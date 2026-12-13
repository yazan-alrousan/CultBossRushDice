using UnityEngine;

public class HandAnimations : MonoBehaviour
{
    public BattleManager battle;
    public Animator handAnimator;

    void Start()
    {
        if (battle != null) battle.RollStarted += OnRollStarted;
    }

    void OnDestroy()
    {
        if (battle != null) battle.RollStarted -= OnRollStarted;
    }

    void OnRollStarted()
    {
        if (handAnimator != null) handAnimator.SetTrigger("Roll");
    }
}