using TMPro;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class StoreItemRow : MonoBehaviour
{
    [SerializeField] private ItemData item;
    [SerializeField] private UnityEngine.UI.Button purchaseButton;
    [SerializeField] private UnityEngine.UI.Image itemIcon;
    [SerializeField] private TMP_Text itemNameText;
    [SerializeField] private TMP_Text priceText;

    private void OnEnable()
    {
        if (purchaseButton != null) purchaseButton.onClick.AddListener(Purchase);
        VillagePlayerData.Changed += Refresh;
        Refresh();
    }

    private void OnDisable()
    {
        if (purchaseButton != null) purchaseButton.onClick.RemoveListener(Purchase);
        VillagePlayerData.Changed -= Refresh;
    }

    public void Purchase()
    {
        if (!isActiveAndEnabled) return;
        VillagePlayerData.TryPurchase(item);
        Refresh();
    }

    private void Refresh()
    {
        bool hasItem = item != null;
        if (itemNameText != null) itemNameText.text = hasItem ? item.itemName : "";
        if (priceText != null) priceText.text = hasItem ? item.PurchasePrice.ToString() : "";
        if (itemIcon != null)
        {
            itemIcon.sprite = hasItem ? item.icon : null;
            itemIcon.enabled = hasItem && item.icon != null;
        }
        if (purchaseButton != null)
        {
            purchaseButton.interactable = hasItem && item.PurchasePrice > 0 &&
                VillagePlayerData.HeartPoints >= item.PurchasePrice &&
                VillagePlayerData.Quantity(item.Id) < int.MaxValue;
        }
    }
}
