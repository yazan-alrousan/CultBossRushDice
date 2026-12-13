using System.Collections;
using UnityEngine;
using UnityEngine.UI;

// Lets BattleManager wait for the dice animation before showing a result.
public static class DiceAnimation
{
    public static bool Playing;
}

[System.Serializable]
public class DiceClip
{
    public Sprite[] frames;
}

// Idle dice at its home spot. On a roll: plays the clip for that number while
// moving to the middle, then glides home and returns to idle.
public class DiceRollAnimator : MonoBehaviour
{
    public BattleManager battle;
    public Image dice;                 // the dice's Image (on this object)
    public RectTransform centerMarker; // empty object in the middle of the screen

    [Header("Idle (loops)")]
    public Sprite[] idleFrames;
    public float idleFps = 12f;

    [Header("Roll clips: one per number")]
    public int firstNumber = 1;        // which number Element 0 is for
    public DiceClip[] rollClips;
    public float rollFps = 24f;

    [Header("Movement")]
    public float moveTime = 0.35f;     // time to reach the middle
    public float centerScale = 1.6f;   // size multiplier in the middle
    public float holdTime = 0.4f;      // pause on the result
    public float returnTime = 0.45f;   // time to glide home

    RectTransform rt;
    Vector3 homePos, homeScale;
    bool rolling, homeSaved;
    int idleIndex;
    float idleTimer;
    Coroutine routine;

    void Awake() { rt = (RectTransform)transform; }

    void Start()
    {
        if (battle != null) battle.DiceRolled += OnDiceRolled;
    }

    void OnDestroy()
    {
        if (battle != null) battle.DiceRolled -= OnDiceRolled;
        DiceAnimation.Playing = false;
    }

    void SaveHome()
    {
        if (homeSaved) return;
        homePos = rt.position;
        homeScale = rt.localScale;
        homeSaved = true;
    }

    void Update()
    {
        SaveHome();
        if (rolling || idleFrames == null || idleFrames.Length == 0) return;

        idleTimer += Time.unscaledDeltaTime;
        float step = 1f / Mathf.Max(1f, idleFps);
        while (idleTimer >= step)
        {
            idleTimer -= step;
            idleIndex = (idleIndex + 1) % idleFrames.Length;
        }
        if (dice != null) dice.sprite = idleFrames[idleIndex];
    }

    void OnDiceRolled(int natural)
    {
        SaveHome();
        DiceAnimation.Playing = true;               // set now so BattleManager waits
        if (routine != null) StopCoroutine(routine);
        routine = StartCoroutine(Play(natural));
    }

    Sprite[] ClipFor(int natural)
    {
        if (rollClips == null || rollClips.Length == 0) return null;
        int i = Mathf.Clamp(natural - firstNumber, 0, rollClips.Length - 1);
        return rollClips[i].frames;
    }

    IEnumerator Play(int natural)
    {
        rolling = true;
        Sprite[] frames = ClipFor(natural);
        Vector3 from = rt.position;
        Vector3 fromScale = rt.localScale;
        Vector3 target = centerMarker != null ? centerMarker.position : from;

        bool hasClip = frames != null && frames.Length > 0;
        float clipTime = hasClip ? frames.Length / Mathf.Max(1f, rollFps) : 0f;
        float total = Mathf.Max(clipTime, moveTime);

        // Roll clip plays while the dice travels to the middle
        float t = 0f;
        int last = -1;
        while (t < total)
        {
            t += Time.unscaledDeltaTime;
            if (hasClip && dice != null)
            {
                int i = Mathf.Min((int)(t * rollFps), frames.Length - 1);
                if (i != last) { dice.sprite = frames[i]; last = i; }
            }
            float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / Mathf.Max(0.01f, moveTime)));
            rt.position = Vector3.Lerp(from, target, k);
            rt.localScale = Vector3.Lerp(fromScale, homeScale * centerScale, k);
            yield return null;
        }

        // Hold on the result, then let the game show it
        yield return new WaitForSecondsRealtime(holdTime);
        DiceAnimation.Playing = false;

        // Glide back home
        Vector3 backFrom = rt.position;
        Vector3 backScale = rt.localScale;
        t = 0f;
        while (t < returnTime)
        {
            t += Time.unscaledDeltaTime;
            float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / Mathf.Max(0.01f, returnTime)));
            rt.position = Vector3.Lerp(backFrom, homePos, k);
            rt.localScale = Vector3.Lerp(backScale, homeScale, k);
            yield return null;
        }
        rt.position = homePos;
        rt.localScale = homeScale;

        idleIndex = 0;
        idleTimer = 0f;
        rolling = false;
        routine = null;
    }
}