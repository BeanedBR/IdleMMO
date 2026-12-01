using Assets.Data.Items;
using TMPro;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.UI;

namespace Assets.Scripts.UI.Banking
{
    public class BankSlot : MonoBehaviour
    {
        [SerializeField] private Image iconImage;
        [SerializeField] private TMP_Text nameText;
        [SerializeField] private TMP_Text quanitityText;

        // Called by BankPanel after creating the item slot:
        public void Setup(ItemData item, int quantity)
        {
            nameText.text = item.DisplayName;
            iconImage.sprite = item.DisplayImage;
            SetQuantity(quantity);
        }

        public void SetQuantity(int quantity)
        {
            quanitityText.text = quantity.ToString("N0");
        }
    }
}