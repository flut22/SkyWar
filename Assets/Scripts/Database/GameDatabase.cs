using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using SQLite;
using UnityEngine;

public class GameDatabase : MonoBehaviour
{
    public static GameDatabase Instance { get; private set; }

    private SQLiteConnection _db;
    public GameSession CurrentSession { get; private set; }

    void Awake()
    {
        if (Instance != null) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);
        Open();
    }

    void OnDestroy() => _db?.Close();

    // ── Ініціалізація ────────────────────────────────────────

    void Open()
    {
        string path = Path.Combine(Application.persistentDataPath, "skywar.db");
        _db = new SQLiteConnection(path);
        CreateTables();
        SeedBlueprints();
        Debug.Log($"[DB] opened: {path}");
    }

    void CreateTables()
    {
        _db.CreateTable<GameSession>();
        _db.CreateTable<AircraftBlueprint>();
        _db.CreateTable<PlayerAircraft>();
        _db.CreateTable<WeaponBlueprint>();
        _db.CreateTable<AircraftLoadout>();
        _db.CreateTable<EnemyUnitType>();
        _db.CreateTable<Wave>();
        _db.CreateTable<EnemyUnit>();
        _db.CreateTable<CombatEvent>();
    }

    // Стартові довідники (якщо ще порожні)
    void SeedBlueprints()
    {
        if (_db.Table<AircraftBlueprint>().Count() > 0) return;

        _db.InsertAll(new[]
        {
            new AircraftBlueprint { name = "F-16",    type = AircraftType.Fighter, max_hp = 3, max_slots = 3, can_scan = false, speed = 10 },
            new AircraftBlueprint { name = "МиГ-29",  type = AircraftType.Fighter, max_hp = 3, max_slots = 2, can_scan = false, speed = 12 },
            new AircraftBlueprint { name = "БПЛА",    type = AircraftType.UAV,     max_hp = 1, max_slots = 1, can_scan = true,  speed = 5  },
        });

        _db.InsertAll(new[]
        {
            new WeaponBlueprint { name = "ЗРК Patriot",   type = WeaponType.AA,     target_type = "airplane", damage = 2, ammo_count = 6 },
            new WeaponBlueprint { name = "Starstreak",     type = WeaponType.AA,     target_type = "shahed",   damage = 1, ammo_count = 8 },
            new WeaponBlueprint { name = "HIMARS",         type = WeaponType.Ground, target_type = "pvo",      damage = 3, ammo_count = 4 },
            new WeaponBlueprint { name = "Cruise missile", type = WeaponType.Cruise, target_type = "airplane", damage = 4, ammo_count = 2 },
        });

        _db.InsertAll(new[]
        {
            new EnemyUnitType { name = "Шахед",   category = EnemyCategory.Shahed,   max_hp = 1, damage_to_base = 1, damage_to_aircraft = 0, counter_weapon = "aa",     visible_without_uav = true  },
            new EnemyUnitType { name = "Самолет", category = EnemyCategory.Airplane, max_hp = 3, damage_to_base = 1, damage_to_aircraft = 2, counter_weapon = "aa",     visible_without_uav = false },
            new EnemyUnitType { name = "ПВО",     category = EnemyCategory.PVO,      max_hp = 4, damage_to_base = 0, damage_to_aircraft = 3, counter_weapon = "ground", visible_without_uav = false },
        });
    }

    // ── Сесія ────────────────────────────────────────────────

    public GameSession StartSession()
    {
        CurrentSession = new GameSession { base_hp = 3, wave_number = 1, started_at = DateTime.UtcNow };
        _db.Insert(CurrentSession);
        return CurrentSession;
    }

    public void EndSession()
    {
        if (CurrentSession == null) return;
        CurrentSession.status = SessionStatus.Over;
        CurrentSession.ended_at = DateTime.UtcNow;
        _db.Update(CurrentSession);
    }

    // ── Самолёти гравця ──────────────────────────────────────

    public PlayerAircraft DeployAircraft(int blueprintId, int slotIndex)
    {
        if (CurrentSession == null) return null;
        var bp = _db.Find<AircraftBlueprint>(blueprintId);
        if (bp == null) return null;

        var aircraft = new PlayerAircraft
        {
            session_id = CurrentSession.id,
            blueprint_id = blueprintId,
            slot_index = slotIndex,
            current_hp = bp.max_hp,
            deployed_at = DateTime.UtcNow
        };
        _db.Insert(aircraft);
        return aircraft;
    }

    public bool EquipWeapon(int playerAircraftId, int weaponId, int weaponSlot)
    {
        var aircraft = _db.Find<PlayerAircraft>(playerAircraftId);
        var bp = aircraft != null ? _db.Find<AircraftBlueprint>(aircraft.blueprint_id) : null;
        if (bp == null) return false;

        int slotCount = _db.Table<AircraftLoadout>()
            .Count(l => l.player_aircraft_id == playerAircraftId);
        if (slotCount >= bp.max_slots) return false;

        var weapon = _db.Find<WeaponBlueprint>(weaponId);
        if (weapon == null) return false;

        _db.Insert(new AircraftLoadout
        {
            player_aircraft_id = playerAircraftId,
            weapon_id = weaponId,
            weapon_slot = weaponSlot,
            ammo_remaining = weapon.ammo_count
        });
        return true;
    }

    // ── БПЛА-розвідка ────────────────────────────────────────

    public void RevealEnemies(int waveId)
    {
        bool hasScanner = _db.Table<PlayerAircraft>()
            .Where(a => a.session_id == CurrentSession.id && a.status == UnitStatus.Active)
            .Any(a => _db.Find<AircraftBlueprint>(a.blueprint_id)?.can_scan == true);

        if (!hasScanner) return;

        var enemies = _db.Table<EnemyUnit>().Where(u => u.wave_id == waveId).ToList();
        foreach (var e in enemies) { e.is_revealed = true; _db.Update(e); }
    }

    // ── Хвилі ────────────────────────────────────────────────

    public Wave StartWave()
    {
        var wave = new Wave
        {
            session_id = CurrentSession.id,
            wave_number = CurrentSession.wave_number,
            started_at = DateTime.UtcNow
        };
        _db.Insert(wave);
        return wave;
    }

    public void CompleteWave(int waveId, string result)
    {
        var wave = _db.Find<Wave>(waveId);
        if (wave == null) return;
        wave.result = result;
        wave.completed_at = DateTime.UtcNow;
        _db.Update(wave);

        if (result == WaveResult.Win)
        {
            CurrentSession.wave_number++;
            _db.Update(CurrentSession);
        }
    }

    public EnemyUnit SpawnEnemy(int waveId, int unitTypeId)
    {
        var type = _db.Find<EnemyUnitType>(unitTypeId);
        if (type == null) return null;

        var unit = new EnemyUnit
        {
            wave_id = waveId,
            unit_type_id = unitTypeId,
            current_hp = type.max_hp,
            is_revealed = type.visible_without_uav
        };
        _db.Insert(unit);
        return unit;
    }

    // ── Урон базі ────────────────────────────────────────────

    public void EnemyReachesBase(int enemyUnitId)
    {
        if (CurrentSession == null) return;
        var unit = _db.Find<EnemyUnit>(enemyUnitId);
        if (unit == null || unit.reached_base) return;

        var type = _db.Find<EnemyUnitType>(unit.unit_type_id);

        // ПВО б'є базу тільки якщо немає ground-зброї у гравця
        if (type?.category == EnemyCategory.PVO)
        {
            bool hasGroundWeapon = _db.Table<PlayerAircraft>()
                .Where(a => a.session_id == CurrentSession.id && a.status == UnitStatus.Active)
                .Any(a => _db.Table<AircraftLoadout>()
                    .Any(l => l.player_aircraft_id == a.id &&
                        _db.Find<WeaponBlueprint>(l.weapon_id)?.type == WeaponType.Ground));
            if (hasGroundWeapon) return;
        }

        unit.reached_base = true;
        unit.status = EnemyStatus.Passed;
        _db.Update(unit);

        CurrentSession.base_hp -= type?.damage_to_base ?? 1;
        _db.Update(CurrentSession);

        LogEvent(CurrentSession.id, unit.wave_id, EventType.DamageBase,
            ActorType.Enemy, enemyUnitId, 0, type?.damage_to_base ?? 1);

        if (CurrentSession.base_hp <= 0) EndSession();
    }

    // ── Бойовий лог ──────────────────────────────────────────

    public void LogEvent(int sessionId, int waveId, string eventType,
        string actorType, int actorId, int targetId, int damage)
    {
        _db.Insert(new CombatEvent
        {
            session_id = sessionId,
            wave_id = waveId,
            event_type = eventType,
            actor_type = actorType,
            actor_id = actorId,
            target_id = targetId,
            damage_dealt = damage,
            occurred_at = DateTime.UtcNow
        });
    }

    // ── Update методи ────────────────────────────────────────

    public void UpdateSession() { if (CurrentSession != null) _db.Update(CurrentSession); }

    public void UpdatePlayerAircraft(PlayerAircraft a) => _db.Update(a);

    public void UpdateEnemyUnit(EnemyUnit u) => _db.Update(u);

    public void UpdateLoadout(AircraftLoadout l) => _db.Update(l);

    public void UpdateWave(Wave w) => _db.Update(w);

    public void ClearLoadout(int playerAircraftId) =>
        _db.Execute("DELETE FROM aircraft_loadout WHERE player_aircraft_id = ?", playerAircraftId);

    public PlayerAircraft GetPlayerAircraft(int id) => _db.Find<PlayerAircraft>(id);
    public EnemyUnit GetEnemyUnit(int id) => _db.Find<EnemyUnit>(id);
    public Wave GetWave(int id) => _db.Find<Wave>(id);

    // ── Запити ───────────────────────────────────────────────

    public List<AircraftBlueprint> GetAllBlueprints() => _db.Table<AircraftBlueprint>().ToList();
    public List<WeaponBlueprint> GetAllWeapons() => _db.Table<WeaponBlueprint>().ToList();
    public List<EnemyUnitType> GetAllEnemyTypes() => _db.Table<EnemyUnitType>().ToList();

    public List<PlayerAircraft> GetActiveAircrafts() =>
        _db.Table<PlayerAircraft>()
           .Where(a => a.session_id == CurrentSession.id && a.status == UnitStatus.Active)
           .ToList();

    public List<EnemyUnit> GetActiveEnemies(int waveId) =>
        _db.Table<EnemyUnit>()
           .Where(u => u.wave_id == waveId && u.status == EnemyStatus.Active)
           .ToList();

    public List<AircraftLoadout> GetLoadout(int playerAircraftId) =>
        _db.Table<AircraftLoadout>()
           .Where(l => l.player_aircraft_id == playerAircraftId)
           .ToList();

    public List<CombatEvent> GetSessionLog(int sessionId) =>
        _db.Table<CombatEvent>()
           .Where(e => e.session_id == sessionId)
           .ToList();

    public List<GameSession> GetTopScores(int limit = 10) =>
        _db.Table<GameSession>()
           .Where(s => s.status == SessionStatus.Over)
           .OrderByDescending(s => s.score)
           .Take(limit)
           .ToList();
}
