using Assets.Data.Items;
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Assets.Scripts.UI.Banking
{
    public sealed class BankPanel : MonoBehaviour
    {
        [SerializeField, Tooltip("The BankSlot prefab")]
        private BankSlot slotPrefab;

        [SerializeField, Tooltip("Container of the BankSlot prefab")]
        private Transform slotContainer;

        // Which slot on screen belongs to which item, to update/remove it later:
        private readonly Dictionary<ItemData, BankSlot> slots = new Dictionary<ItemData, BankSlot>();

        private Bank bank;

        private void Awake()
        {
            bank = Bank.Instance;
            bank.ItemChanged += OnItemChanged; // Start listening to the event (in Bank.cs)

            foreach (KeyValuePair<ItemData, int> entry in bank.Items)
            {
                CreateSlot(entry.Key, entry.Value);
            }
        }

        private void OnDestroy()
        {
            if (bank != null) bank.ItemChanged -= OnItemChanged; // Stop listening
        }

        private void OnItemChanged(ItemData item, int quantity)
        {
            bool hasSlot = slots.TryGetValue(item, out BankSlot slot);

            if (quantity <= 0)
            {
                if (hasSlot)
                {
                    Destroy(slot.gameObject);
                    slots.Remove(item);
                }
            }
            else if (hasSlot)
            {
                slot.SetQuantity(quantity); // Update an existing item slot
            }
            else
            {
                CreateSlot(item, quantity); // Add a new slot if it's the first of this item type
            }
        }

        private void CreateSlot(ItemData item, int quantity)
        {
            BankSlot slot = Instantiate(slotPrefab, slotContainer);
            slot.Setup(item, quantity);
            slots[item] = slot;
        }
    }
}