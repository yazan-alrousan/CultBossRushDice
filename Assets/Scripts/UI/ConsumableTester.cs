using UnityEngine;

public class ConsumableTester : MonoBehaviour
{
    public Consumable[] give;   // max 3

    void Start()
    {
        ConsumableInventory.Clear();
        foreach (var c in give) ConsumableInventory.Add(c);
    }
}