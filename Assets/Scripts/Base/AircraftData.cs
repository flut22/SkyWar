using UnityEngine;

public enum AircraftStatus { InHangar, InPrep, Ready, OnRunway, Airborne, Returning, Rearming, Dead }
public enum WeaponLoadout { None, Ground, AirToAir, Cruise }
public enum UnitKind { Plane, BPLA }

public class AircraftData : MonoBehaviour
{
    [Header("Blueprint")]
    public int blueprintId;
    public string aircraftName;
    public UnitKind unitKind = UnitKind.Plane;
    public int maxHp = 3;
    public int speed = 10;
    public bool canScan;

    [Header("State")]
    public AircraftStatus status = AircraftStatus.InHangar;
    public WeaponLoadout weapon = WeaponLoadout.None;
    public int currentHp;
    public int ammoRemaining;
    public float fuel = 1f; // 0..1

    [Header("DB link")]
    public int dbAircraftId; // PlayerAircraft.id

    [Header("Runtime")]
    public Zone currentZone;

    void Awake() => currentHp = maxHp;
}
