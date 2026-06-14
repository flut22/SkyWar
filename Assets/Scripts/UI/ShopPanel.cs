using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

[System.Serializable]
public class ShopItem
{
    public string aircraftName;
    public int blueprintId;
    public int price;
    public GameObject prefab;
    public Sprite icon;
}

public class ShopPanel : MonoBehaviour
{
    public static ShopPanel Instance { get; private set; }

    [Header("UI")]
    public GameObject panel;
    public Transform itemContainer;
    public GameObject shopItemPrefab; // prefab з Image + TMP_Text ціни + Button

    [Header("Hangars")]
    public List<Zone> hangars = new();

    [Header("Items")]
    public List<ShopItem> shopItems = new();

    void Awake()
    {
        Instance = this;
        panel.SetActive(false);
    }

    void Start() => BuildUI();

    void BuildUI()
    {
        foreach (Transform c in itemContainer) Destroy(c.gameObject);

        foreach (var item in shopItems)
        {
            var go = Instantiate(shopItemPrefab, itemContainer);
            go.GetComponentInChildren<TMP_Text>().text = $"{item.aircraftName}\n{item.price}pts";
            var img = go.GetComponent<Image>();
            if (img && item.icon) img.sprite = item.icon;

            var btn = go.GetComponent<Button>();
            var captured = item;
            btn.onClick.AddListener(() => TryBuy(captured));
        }
    }

    void TryBuy(ShopItem item)
    {
        if (!GameManager.Instance.SpendStorePoints(item.price))
        {
            Debug.Log("Недостатньо очок");
            return;
        }

        Zone freeHangar = hangars.Find(h => !h.IsOccupied);
        if (freeHangar == null)
        {
            Debug.Log("Всі ангари зайняті");
            return;
        }

        // Запис в БД → отримуємо id рядка
        var dbAircraft = GameDatabase.Instance?.DeployAircraft(
            item.blueprintId, hangars.IndexOf(freeHangar) + 1);

        var go = Instantiate(item.prefab, freeHangar.transform.position, Quaternion.identity);
        var ctrl = go.GetComponent<AircraftController>();
        if (ctrl != null)
        {
            ctrl.data.blueprintId   = item.blueprintId;
            ctrl.data.dbAircraftId  = dbAircraft?.id ?? 0; // зв'язок з БД
            ctrl.data.aircraftName  = item.aircraftName;
            ctrl.data.status        = AircraftStatus.InHangar;
            ctrl.data.currentZone   = freeHangar;
            freeHangar.TryOccupy(ctrl);
        }
    }

    public void Toggle() => panel.SetActive(!panel.activeSelf);
}
