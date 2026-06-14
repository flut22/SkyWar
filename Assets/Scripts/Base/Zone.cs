using UnityEngine;

public enum ZoneType { Hangar, PrepArea, Runway, RearmStation }

public class Zone : MonoBehaviour
{
    public ZoneType zoneType;
    public bool IsOccupied { get; private set; }

    private AircraftController _occupant;

    public bool TryOccupy(AircraftController aircraft)
    {
        if (IsOccupied) return false;
        IsOccupied = true;
        _occupant = aircraft;
        return true;
    }

    public void Vacate()
    {
        IsOccupied = false;
        _occupant = null;
    }

    public AircraftController GetOccupant() => _occupant;
}
