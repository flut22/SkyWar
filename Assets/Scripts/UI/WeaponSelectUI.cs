using UnityEngine;
using UnityEngine.UI;

public class WeaponSelectUI : MonoBehaviour
{
    [Header("Кнопки зброї")]
    public GameObject airToAirButton;
    public GameObject groundButton;
    public GameObject cruiseButton;
    public GameObject refuelButton;

    [Header("Інші елементи")]
    public GameObject bgObject;
    public GameObject litakObject;
    public GameObject bplaObject;

    [Header("Кольори")]
    public Color selectedColor   = Color.white;
    public Color deselectedColor = new Color(1f, 1f, 1f, 0.45f);

    public bool IsVisible { get; private set; }

    AircraftData _data;
    GameObject[] _allObjects;

    void Awake()
    {
        _data = GetComponent<AircraftData>();
        _allObjects = new[] { airToAirButton, groundButton, cruiseButton, refuelButton, bgObject, litakObject, bplaObject };
    }

    void Start() => HideButtons();

    // ── Show / Hide ───────────────────────────────────────────

    public void ShowButtons()
    {
        bool isBPLA = _data.unitKind == UnitKind.BPLA;

        // БПЛА з повним паливом — GUI не потрібен
        if (isBPLA && _data.fuel >= 1f)
        {
            Debug.Log($"✈ {gameObject.name} | БПЛА заправлений — GUI не відкривається");
            return;
        }

        SetActive(bgObject, true);
        SetActive(litakObject, !isBPLA);
        SetActive(bplaObject, isBPLA);
        SetActive(airToAirButton, !isBPLA);
        SetActive(groundButton, !isBPLA);
        SetActive(cruiseButton, !isBPLA);
        SetActive(refuelButton, _data.fuel < 1f);

        IsVisible = true;
        UpdateHighlights();
    }

    public void HideButtons()
    {
        foreach (var o in _allObjects)
            SetActive(o, false);
        IsVisible = false;
    }

    // ── Вибір зброї ──────────────────────────────────────────

    public void SelectAirToAir() => SelectWeapon(WeaponLoadout.AirToAir, "AirToAir");
    public void SelectGround()   => SelectWeapon(WeaponLoadout.Ground,   "Ground");
    public void SelectCruise()   => SelectWeapon(WeaponLoadout.Cruise,   "Cruise");

    void SelectWeapon(WeaponLoadout w, string label)
    {
        _data.weapon = w;
        _data.status = AircraftStatus.Ready;
        Debug.Log($"✈ {gameObject.name} | Зброя: {label} | Статус: Ready");
        // Якщо пальне не повне — залишаємо кнопку заправки
        if (_data.fuel < 1f)
        {
            SetActive(airToAirButton, false);
            SetActive(groundButton, false);
            SetActive(cruiseButton, false);
        }
        else
        {
            HideButtons();
        }
    }

    public void SelectRefuel()
    {
        _data.fuel = 1f;
        _data.status = AircraftStatus.Ready;
        Debug.Log($"✈ {gameObject.name} | Заправлено | Статус: Ready");
        // Якщо зброя вже вибрана — закрити все, інакше показати кнопки зброї
        if (_data.weapon != WeaponLoadout.None)
            HideButtons();
        else
            ShowButtons();
    }

    // Ховає тільки кнопки зброї — залишає фон і картинку
    void HideWeaponButtons()
    {
        SetActive(airToAirButton, false);
        SetActive(groundButton, false);
        SetActive(cruiseButton, false);
        SetActive(refuelButton, false);
        SetActive(bgObject, false);
        SetActive(litakObject, false);
        SetActive(bplaObject, false);
    }

    void UpdateHighlights()
    {
        SetColor(airToAirButton, _data.weapon == WeaponLoadout.AirToAir);
        SetColor(groundButton,   _data.weapon == WeaponLoadout.Ground);
        SetColor(cruiseButton,   _data.weapon == WeaponLoadout.Cruise);
    }

    void SetActive(GameObject go, bool active)
    {
        if (go != null) go.SetActive(active);
    }

    void SetColor(GameObject btn, bool selected)
    {
        if (btn == null) return;
        var img = btn.GetComponent<Image>() ?? btn.GetComponentInChildren<Image>();
        if (img != null)
            img.color = selected ? selectedColor : deselectedColor;
    }
}
