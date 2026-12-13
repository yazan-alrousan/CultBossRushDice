using UnityEngine;
using UnityEngine.UI;
using TMPro;

// Three consumable slots. Clicking one uses it.
public class ConsumableBar : MonoBehaviour
{
    public BattleManager battle;
    public Button[] slots;          // size 3
    public Image[] icons;           // size 3, one child Image per slot (optional)
    public TMP_Text[] labels;       // size 3, one child text per slot (optional)
    public TMP_Text activeLog;      // shows the active persisting effect (optional)

    void Awake()
    {
        for (int i = 0; i < slots.Length; i++)
        {
            int index = i;
            if (slots[i] != null) slots[i].onClick.AddListener(() => battle.UseConsumable(index));
        }
    }

    void OnEnable() { ConsumableInventory.Changed += Refresh; Refresh(); }
    void OnDisable() { ConsumableInventory.Changed -= Refresh; }

    void Refresh()
    {
        for (int i = 0; i < slots.Length; i++)
        {
            bool has = i < ConsumableInventory.Items.Count;
            var c = has ? ConsumableInventory.Items[i] : null;

            if (slots[i] != null) slots[i].interactable = has && !ConsumableInventory.UsedThisLoop;
            if (icons != null && i < icons.Length && icons[i] != null)
            {
                icons[i].sprite = c != null ? c.icon : null;
                icons[i].enabled = c != null && c.icon != null;
            }
            if (labels != null && i < labels.Length && labels[i] != null)
                labels[i].text = c != null ? c.displayName.ToUpper() : "";
        }

        if (activeLog != null)
            activeLog.text = ConsumableInventory.Active != null
                ? ConsumableInventory.Active.displayName.ToUpper() + ": " + ConsumableInventory.LoopsLeft
                : "";
    }
}