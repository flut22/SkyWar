using UnityEngine;
using UnityEngine.UI;

// Додається на кожну кнопку зброї/заправки.
// Автоматично знаходить активний WeaponSelectUI і викликає потрібний метод.
public class WeaponButton : MonoBehaviour
{
    public enum Action { AirToAir, Ground, Cruise, Refuel }
    public Action action;

    void Start()
    {
        GetComponent<Button>().onClick.AddListener(OnClick);
    }

    void OnClick()
    {
        // Шукаємо активний WeaponSelectUI (той літак що зараз на рефілі)
        var ui = FindActiveWeaponUI();
        if (ui == null) { Debug.LogWarning("WeaponSelectUI не знайдено!"); return; }

        switch (action)
        {
            case Action.AirToAir: ui.SelectAirToAir(); break;
            case Action.Ground:   ui.SelectGround();   break;
            case Action.Cruise:   ui.SelectCruise();   break;
            case Action.Refuel:   ui.SelectRefuel();   break;
        }
    }

    WeaponSelectUI FindActiveWeaponUI()
    {
        foreach (var ui in FindObjectsByType<WeaponSelectUI>(FindObjectsSortMode.None))
            if (ui.IsVisible) return ui;
        return null;
    }
}
