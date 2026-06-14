using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class RearmStation : MonoBehaviour
{
    public static RearmStation Instance { get; private set; }

    public float rearmDuration = 5f;
    public GameObject progressBarPrefab; // префаб з Image (filled)

    void Awake() => Instance = this;

    public void StartRearm(AircraftController aircraft)
    {
        StartCoroutine(RearmRoutine(aircraft));
    }

    IEnumerator RearmRoutine(AircraftController aircraft)
    {
        // Прогрес-бар над літаком
        GameObject bar = null;
        Image fill = null;
        if (progressBarPrefab != null)
        {
            bar = Instantiate(progressBarPrefab, aircraft.transform);
            bar.transform.localPosition = Vector3.up * 0.8f;
            fill = bar.GetComponentInChildren<Image>();
        }

        float t = 0f;
        var data = aircraft.data;
        int maxAmmo = data.weapon switch
        {
            WeaponLoadout.Ground   => 4,
            WeaponLoadout.AirToAir => 8,
            WeaponLoadout.Cruise   => 2,
            _ => 6
        };

        while (t < rearmDuration)
        {
            t += Time.deltaTime;
            if (fill) fill.fillAmount = t / rearmDuration;
            yield return null;
        }

        data.ammoRemaining = maxAmmo;
        data.fuel = 1f;
        data.status = AircraftStatus.Ready;

        if (bar) Destroy(bar);
        aircraft.data.currentZone?.Vacate();
        aircraft.data.currentZone = null;
    }
}
