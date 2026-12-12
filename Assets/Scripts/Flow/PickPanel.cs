using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// The choose-3 pop-up. Goes on the root of your PickPanel prefab.
public class PickPanel : MonoBehaviour
{
    public TMP_Text titleText;
    [Tooltip("Your 3 cards, left to right.")]
    public PickCard[] cards;
    public Button continueButton;

    PickType type;
    readonly List<System.Action> pickActions = new List<System.Action>();

    public bool Show(PickType pickType, RunConfig config)
    {
        type = pickType;
        continueButton.gameObject.SetActive(false);
        continueButton.onClick.RemoveAllListeners();
        continueButton.onClick.AddListener(OnContinue);

        var names = new List<string>();
        pickActions.Clear();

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

    void OnCardClicked(int index)
    {
        pickActions[index]();
        for (int i = 0; i < cards.Length; i++)
        {
            cards[i].button.interactable = false;
            if (i != index && cards[i].canvasGroup != null) cards[i].canvasGroup.alpha = 0.3f;
        }
        continueButton.gameObject.SetActive(true);
    }

    void OnContinue()
    {
        Debug.Log("[Pick] Continue clicked");
        Destroy(gameObject);
        GameFlow.NextStep();
    }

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

    static List<Augment> PoolFor(PickType t, RunConfig c)
    {
        switch (t)
        {
            case PickType.BaseAugment: return c.baseAugments;
            case PickType.WeaponUpgrade: return c.weaponUpgrades;
            default: return c.subAugments;
        }
    }

    static string TitleFor(PickType t)
    {
        switch (t)
        {
            case PickType.BaseAugment: return "CHOOSE A BASE AUGMENT";
            case PickType.WeaponUpgrade: return "CHOOSE A WEAPON UPGRADE";
            default: return "CHOOSE A SUB AUGMENT";
        }
    }

    static List<Augment> RandomAugments(List<Augment> pool, int count)
    {
        var notOwned = pool.FindAll(a => a != null && !RunState.Inventory.Has(a));
        var result = RandomPick(notOwned, count);
        if (result.Count < count)
            foreach (var a in RandomPick(pool.FindAll(a => a != null && !result.Contains(a)), count - result.Count))
                result.Add(a);
        return result;
    }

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