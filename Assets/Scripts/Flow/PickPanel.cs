using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The choose-3 pop-up. Build it as a prefab (see STEP3.md), put this on its root,
/// and drag the prefab into RunConfig → Pick Panel Prefab.
/// GameFlow spawns it on top of the current scene when it reaches a Pick step.
/// </summary>
public class PickPanel : MonoBehaviour
{
    public TMP_Text titleText;
    [Tooltip("Your 3 cards, left to right.")]
    public PickCard[] cards;
    public Button continueButton;

    [Tooltip("How see-through the cards you did NOT select are (0 = invisible, 1 = solid).")]
    [Range(0f, 1f)] public float unselectedAlpha = 0.5f;

    PickType type;
    readonly List<System.Action> pickActions = new List<System.Action>();
    readonly List<string> pickNames = new List<string>();
    int selected = -1;     // which card is currently selected (-1 = none yet)
    bool confirmed;

    /// <summary>Fill the cards for this pick type. Returns false if there's nothing to offer.</summary>
    public bool Show(PickType pickType, RunConfig config)
    {
        type = pickType;
        continueButton.gameObject.SetActive(false);
        continueButton.onClick.RemoveAllListeners();
        continueButton.onClick.AddListener(OnContinue);

        var names = pickNames;
        names.Clear();
        pickActions.Clear();
        selected = -1;
        confirmed = false;

        if (type == PickType.Weapon)
        {
            titleText.text = "CHOOSE YOUR WEAPON";
            foreach (var w in RandomPick(config.weapons, cards.Length))
            {
                var weapon = w;
                AddCard(w.displayName, "+" + w.damageBonus + " damage", w.icon, () => TakeWeapon(weapon));
                names.Add(w.displayName);
            }
        }
        else if (type == PickType.WeaponUpgrade)
        {
            titleText.text = "CHOOSE A WEAPON UPGRADE";
            var notOwned = config.weaponUpgrades.FindAll(u => u != null && !RunState.Player.WeaponUpgrades.Contains(u));
            foreach (var u in RandomPick(notOwned, cards.Length))
            {
                var upgrade = u;
                AddCard(u.displayName, u.description, u.icon, () => TakeUpgrade(upgrade));
                names.Add(u.displayName);
            }
        }
        else
        {
            titleText.text = TitleFor(type);
            foreach (var a in RandomAugments(PoolFor(type, config), cards.Length))
            {
                var aug = a;
                AddCard(a.displayName, a.description, a.icon, () => TakeAugment(aug));
                names.Add(a.displayName);
            }
        }

        // Hide card slots we didn't fill (e.g. only 2 weapons exist)
        for (int i = pickActions.Count; i < cards.Length; i++) cards[i].gameObject.SetActive(false);

        Debug.Log("[Pick] " + type + " offering: " + (names.Count > 0 ? string.Join(", ", names.ToArray()) : "NOTHING"));
        return pickActions.Count > 0;
    }

    void AddCard(string title, string description, Sprite icon, System.Action onPick)
    {
        int i = pickActions.Count;
        var card = cards[i];
        card.gameObject.SetActive(true);
        card.Fill(title, description, icon);
        pickActions.Add(onPick);
        card.button.interactable = true;
        card.button.onClick.RemoveAllListeners();
        card.button.onClick.AddListener(() => OnCardClicked(i));
    }

    // Clicking a card only SELECTS it. You can click another card to change your mind.
    // Nothing is given to the player until Continue is pressed.
    void OnCardClicked(int index)
    {
        selected = index;
        Debug.Log("[Pick] Selected " + pickNames[index] + " (not taken yet, press Continue to confirm)");
        for (int i = 0; i < cards.Length; i++)
            if (cards[i].canvasGroup != null) cards[i].canvasGroup.alpha = (i == index) ? 1f : unselectedAlpha;
        continueButton.gameObject.SetActive(true);
    }

    void OnContinue()
    {
        if (confirmed || selected < 0) return;               // ignore double clicks
        confirmed = true;
        pickActions[selected]();                              // NOW give the player the weapon / augment / upgrade
        Debug.Log("[Pick] Continue clicked");
        Destroy(gameObject);
        GameFlow.NextStep();
    }

    // ------------------------------------------------------------------
    void TakeWeapon(WeaponData w)
    {
        RunState.Player.Weapon = w;
        Debug.Log("[Pick] Took weapon " + w.displayName + " (+" + w.damageBonus + " damage)");
    }

    void TakeAugment(Augment a)
    {
        RunState.Inventory.Add(a);
        Debug.Log("[Pick] Took augment " + a.displayName + ". Player now has " + RunState.Inventory.Count + " augments.");
    }

    void TakeUpgrade(WeaponUpgrade u)
    {
        RunState.Player.WeaponUpgrades.Add(u);
        Debug.Log("[Pick] Took weapon upgrade " + u.displayName + ". Player now has " + RunState.Player.WeaponUpgrades.Count + " upgrades.");
    }

    static List<Augment> PoolFor(PickType t, RunConfig c)
    {
        if (t == PickType.BaseAugment) return c.baseAugments;

        int n = SubPickNumber(c);
        Debug.Log("[Pick] This is Sub Augment pick #" + n + ", using Sub Augments " + (n == 1 ? "1st" : n == 2 ? "2nd" : "3rd"));
        if (n == 1) return c.subAugments1st;
        if (n == 2) return c.subAugments2nd;
        return c.subAugments3rd;
    }

    /// <summary>1 for the first Sub Augment step in RunConfig → Steps, 2 for the second, and so on.</summary>
    static int SubPickNumber(RunConfig c)
    {
        int n = 0;
        foreach (var s in c.steps)
        {
            if (s.kind == StepKind.Pick && s.pick == PickType.SubAugment) n++;
            if (s == GameFlow.CurrentStep) break;
        }
        return Mathf.Max(n, 1);
    }

    static string TitleFor(PickType t)
    {
        switch (t)
        {
            case PickType.BaseAugment: return "CHOOSE A BASE AUGMENT";
            default: return "CHOOSE A SUB AUGMENT";
        }
    }

    /// <summary>Up to 'count' random augments, preferring ones the player doesn't own yet.</summary>
    static List<Augment> RandomAugments(List<Augment> pool, int count)
    {
        var notOwned = pool.FindAll(a => a != null && !RunState.Inventory.Has(a));
        var result = RandomPick(notOwned, count);
        if (result.Count < count)                              // pool running out: allow owned ones
            foreach (var a in RandomPick(pool.FindAll(a => a != null && !result.Contains(a)), count - result.Count))
                result.Add(a);
        return result;
    }

    /// <summary>Up to 'count' different random items from the list (skips empty slots).</summary>
    static List<T> RandomPick<T>(List<T> list, int count) where T : Object
    {
        var copy = list.FindAll(x => x != null);
        for (int i = copy.Count - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            T tmp = copy[i]; copy[i] = copy[j]; copy[j] = tmp;
        }
        if (copy.Count > count) copy.RemoveRange(count, copy.Count - count);
        return copy;
    }
}
