using System.Collections;
using UnityEngine;
using UnityEngine.UI;

// Slides up when the player has Risktaker AND it is the first roll of a turn.
public class AdvantagePrompt : MonoBehaviour
{
    public BattleManager battle;
    public Button button;
    public float shownY = 120f;      // anchoredPosition.y when visible
    public float hiddenY = -150f;    // below the screen edge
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
        battle.RollStarted += SlideDown;
        if (button != null) button.onClick.AddListener(OnClicked);
    }

    void OnDestroy()
    {
        if (battle == null) return;
        battle.RollPrompted -= OnRollPrompted;
        battle.RollStarted -= SlideDown;
    }

    void OnRollPrompted(bool firstRollOfTurn)
    {
        if (firstRollOfTurn && CanShow()) SlideTo(shownY);
        else SlideTo(hiddenY);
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

    void OnClicked()
    {
        foreach (var a in RunState.Inventory.Augments)
        {
            var risk = a as Risktaker;
            if (risk != null) risk.Activate(RunState.Player);
        }
        SlideTo(hiddenY);
    }
    
    void SlideDown() { SlideTo(hiddenY); }
    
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