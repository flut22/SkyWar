using System;
using SQLite;

[Table("game_session")]
public class GameSession
{
    [PrimaryKey, AutoIncrement] public int id { get; set; }
    public int base_hp { get; set; } = 3;
    public int wave_number { get; set; }
    public int score { get; set; }
    public int store_points { get; set; }
    public string status { get; set; } = "active"; // active/over
    public DateTime started_at { get; set; }
    public DateTime? ended_at { get; set; }
}

[Table("aircraft_blueprint")]
public class AircraftBlueprint
{
    [PrimaryKey, AutoIncrement] public int id { get; set; }
    [NotNull] public string name { get; set; }
    public string type { get; set; } // fighter/uav
    public int max_hp { get; set; }
    public int max_slots { get; set; }
    public bool can_scan { get; set; }
    public int speed { get; set; }
    public string description { get; set; }
}

[Table("player_aircraft")]
public class PlayerAircraft
{
    [PrimaryKey, AutoIncrement] public int id { get; set; }
    [Indexed] public int session_id { get; set; }
    public int blueprint_id { get; set; }
    public int slot_index { get; set; }
    public int current_hp { get; set; }
    public string status { get; set; } = "active"; // active/dead
    public DateTime deployed_at { get; set; }
}

[Table("weapon_blueprint")]
public class WeaponBlueprint
{
    [PrimaryKey, AutoIncrement] public int id { get; set; }
    [NotNull] public string name { get; set; }
    public string type { get; set; } // ground/aa/cruise
    public string target_type { get; set; } // pvo/airplane/shahed
    public int damage { get; set; }
    public int ammo_count { get; set; }
}

[Table("aircraft_loadout")]
public class AircraftLoadout
{
    [PrimaryKey, AutoIncrement] public int id { get; set; }
    [Indexed] public int player_aircraft_id { get; set; }
    public int weapon_id { get; set; }
    public int weapon_slot { get; set; }
    public int ammo_remaining { get; set; }
}

[Table("enemy_unit_type")]
public class EnemyUnitType
{
    [PrimaryKey, AutoIncrement] public int id { get; set; }
    [NotNull] public string name { get; set; }
    public string category { get; set; } // shahed/airplane/pvo
    public int max_hp { get; set; }
    public int damage_to_base { get; set; }
    public int damage_to_aircraft { get; set; }
    public string counter_weapon { get; set; }
    public bool visible_without_uav { get; set; }
}

[Table("wave")]
public class Wave
{
    [PrimaryKey, AutoIncrement] public int id { get; set; }
    [Indexed] public int session_id { get; set; }
    public int wave_number { get; set; }
    public DateTime started_at { get; set; }
    public DateTime? completed_at { get; set; }
    public string result { get; set; } = "ongoing"; // win/loss/ongoing
}

[Table("enemy_unit")]
public class EnemyUnit
{
    [PrimaryKey, AutoIncrement] public int id { get; set; }
    [Indexed] public int wave_id { get; set; }
    public int unit_type_id { get; set; }
    public int current_hp { get; set; }
    public string status { get; set; } = "active"; // active/destroyed/passed
    public bool is_revealed { get; set; }
    public bool reached_base { get; set; }
}

[Table("combat_event")]
public class CombatEvent
{
    [PrimaryKey, AutoIncrement] public long id { get; set; }
    [Indexed] public int session_id { get; set; }
    [Indexed] public int wave_id { get; set; }
    public string event_type { get; set; } // attack/destroy/damage_base
    public string actor_type { get; set; } // player/enemy
    public int actor_id { get; set; }
    public int target_id { get; set; }
    public int damage_dealt { get; set; }
    public DateTime occurred_at { get; set; }
}
