// Константи для рядкових enum-полів у БД
public static class SessionStatus
{
    public const string Active = "active";
    public const string Over = "over";
}

public static class AircraftType
{
    public const string Fighter = "fighter";
    public const string UAV = "uav";
}

public static class WeaponType
{
    public const string Ground = "ground";
    public const string AA = "aa";
    public const string Cruise = "cruise";
}

public static class EnemyCategory
{
    public const string Shahed = "shahed";
    public const string Airplane = "airplane";
    public const string PVO = "pvo";
}

public static class UnitStatus
{
    public const string Active = "active";
    public const string Dead = "dead";
}

public static class EnemyStatus
{
    public const string Active = "active";
    public const string Destroyed = "destroyed";
    public const string Passed = "passed";
}

public static class WaveResult
{
    public const string Win = "win";
    public const string Loss = "loss";
    public const string Ongoing = "ongoing";
}

public static class EventType
{
    public const string Attack = "attack";
    public const string Destroy = "destroy";
    public const string DamageBase = "damage_base";
}

public static class ActorType
{
    public const string Player = "player";
    public const string Enemy = "enemy";
}
