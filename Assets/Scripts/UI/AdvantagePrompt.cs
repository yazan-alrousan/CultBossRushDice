using System.Collections;
using UnityEngine;
using UnityEngine.UI;

// Slides up on the first roll of a round when the player has Risktaker.
// The roll button stays locked until ADVANTAGE or -3 is chosen.
public class AdvantagePrompt : MonoBehaviour
{
    public BattleManager battle;
    public Button advantageButton;   // "ADVANTAGE"
    public Button penaltyButton;     // "-3"
    public float shownY = 120f;
    public float hiddenY = -150f;
    public float slideTime = 0.25f;

    RectTransform rt;
    Coroutine slide;

    void Awake()
    {
        rt = (RectTransform)transform;
        rt.anchoredPosition = new Vector2(rt.anchoredPosition.x, hiddenY);
    }

    void Start()
    {
        battle.RollPrompted += OnRollPrompted;
        battle.RollStarted += OnRollStarted;
        if (advantageButton != null) advantageButton.onClick.AddListener(() => Choose(true));
        if (penaltyButton != null) penaltyButton.onClick.AddListener(() => Choose(false));
    }

    void OnDestroy()
    {
        if (battle == null) return;
        battle.RollPrompted -= OnRollPrompted;
        battle.RollStarted -= OnRollStarted;
    }

    void OnRollPrompted(bool firstRollOfTurn)
    {
        bool show = firstRollOfTurn && CanShow();
        battle.SetRollBlocked(show);          // can't roll until a choice is made
        SlideTo(show ? shownY : hiddenY);
    }

    void OnRollStarted()
    {
        battle.SetRollBlocked(false);
        SlideTo(hiddenY);
    }

    bool CanShow()
    {
        if (!RunState.HasRun) return false;
        foreach (var a in RunState.Inventory.Augments)
        {
            var risk = a as Risktaker;
            if (risk != null && risk.IsFirstRollOfRound(RunState.Player)) return true;
        }
        return false;
    }

    void Choose(bool advantage)
    {
        foreach (var a in RunState.Inventory.Augments)
        {
            var risk = a as Risktaker;
            if (risk != null) risk.Activate(RunState.Player, advantage);
        }
        battle.SetRollBlocked(false);
        SlideTo(hiddenY);
    }

    void SlideTo(float y)
    {
        if (slide != null) StopCoroutine(slide);
        slide = StartCoroutine(Slide(y));
    }

    IEnumerator Slide(float targetY)
    {
        float startY = rt.anchoredPosition.y;
        for (float t = 0; t < slideTime; t += Time.deltaTime)
        {
            float y = Mathf.Lerp(startY, targetY, Mathf.SmoothStep(0f, 1f, t / slideTime));
            rt.anchoredPosition = new Vector2(rt.anchoredPosition.x, y);
            yield return null;
        }
        rt.anchoredPosition = new Vector2(rt.anchoredPosition.x, targetY);
    }
}