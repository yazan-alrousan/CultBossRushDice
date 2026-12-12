using UnityEngine;
using System.Collections;

/// <summary>
/// Put this on the BattleSim object in TutorialFight (next to BattleManager).
/// Then in BattleManager's events:
///   On Victory () → drag BattleSim → FightEnd → Won()
///   On Defeat ()  → drag BattleSim → FightEnd → Lost()
/// </summary>
public class FightEnd : MonoBehaviour
{
    [Tooltip("Seconds to leave VICTORY / YOU DIED on screen before moving on.")]
    public float delay = 2f;

    bool done;

    public void Won() { if (!done) StartCoroutine(After(GameFlow.FightWon)); }
    public void Lost() { if (!done) StartCoroutine(After(GameFlow.FightLost)); }

    IEnumerator After(System.Action action)
    {
        done = true;
        yield return new WaitForSeconds(delay);
        action();
    }
}
