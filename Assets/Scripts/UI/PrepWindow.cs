using UnityEngine;
using UnityEngine.UI;

public class PrepWindow : MonoBehaviour
{
    public static PrepWindow Instance { get; private set; }

    [Header("UI")]
    public GameObject panel;
    public Button groundBtn;
    public Button airToAirBtn;
    public Button cruiseBtn;
    public Slider fuelSlider;
    public Button confirmBtn;
    public Image groundHighlight;
    public Image aaHighlight;
    public Image cruiseHighlight;

    private AircraftController _target;
    private WeaponLoadout _selectedWeapon = WeaponLoadout.None;

    void Awake()
    {
        Instance = this;
        panel.SetActive(false);
    }

    void Start()
    {
        groundBtn.onClick.AddListener(() => SelectWeapon(WeaponLoadout.Ground));
        airToAirBtn.onClick.AddListener(() => SelectWeapon(WeaponLoadout.AirToAir));
        cruiseBtn.onClick.AddListener(() => SelectWeapon(WeaponLoadout.Cruise));
        confirmBtn.onClick.AddListener(Confirm);
    }

    public void Open(AircraftController aircraft)
    {
        _target = aircraft;
        _selectedWeapon = WeaponLoadout.None;
        fuelSlider.value = aircraft.data.fuel;
        UpdateHighlights();
        panel.SetActive(true);
    }

    void SelectWeapon(WeaponLoadout w)
    {
        _selectedWeapon = w;
        UpdateHighlights();
    }

    void UpdateHighlights()
    {
        groundHighlight.enabled  = _selectedWeapon == WeaponLoadout.Ground;
        aaHighlight.enabled      = _selectedWeapon == WeaponLoadout.AirToAir;
        cruiseHighlight.enabled  = _selectedWeapon == WeaponLoadout.Cruise;
        confirmBtn.interactable  = _selectedWeapon != WeaponLoadout.None;
    }

    void Confirm()
    {
        if (_target == null) return;
        _target.data.weapon = _selectedWeapon;
        _target.data.fuel   = fuelSlider.value;
        _target.data.status = AircraftStatus.Ready;

        // Записуємо вибір зброї в БД
        var db = GameDatabase.Instance;
        if (db != null && _target.data.dbAircraftId != 0)
        {
            int weaponId = _selectedWeapon switch
            {
                WeaponLoadout.Ground   => 3,
                WeaponLoadout.AirToAir => 1,
                WeaponLoadout.Cruise   => 4,
                _ => 1
            };
            // Видаляємо старе озброєння і ставимо нове
            db.ClearLoadout(_target.data.dbAircraftId);
            db.EquipWeapon(_target.data.dbAircraftId, weaponId, 1);
            _target.SyncToDb();
        }

        panel.SetActive(false);
        _target = null;
    }
}
