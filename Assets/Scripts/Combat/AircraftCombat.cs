using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class AircraftCombat : MonoBehaviour
{
    [Header("Settings")]
    public float moveSpeed = 3f;
    public float attackRange = 1.5f;
    public float attackCooldown = 1.5f;
    public Transform waypointEnd;
    public Transform waypointStart;

    private AircraftData _data;
    private float _attackTimer;
    private bool _returning;

    void Awake() => _data = GetComponent<AircraftData>();

    void Update()
    {
        if (_data.currentHp <= 0) return;

        _attackTimer -= Time.deltaTime;

        EnemyUnitBehaviour nearest = FindNearestEnemy();

        if (nearest != null && _attackTimer <= 0f)
        {
            TryAttack(nearest);
            _attackTimer = attackCooldown;
        }
        else
        {
            Patrol();
        }
    }

    void Patrol()
    {
        Transform target = _returning ? waypointStart : waypointEnd;
        transform.position = Vector3.MoveTowards(transform.position, target.position, moveSpeed * Time.deltaTime);

        if (Vector3.Distance(transform.position, target.position) < 0.1f)
        {
            if (_returning)
            {
                ReturnToBase();
            }
            else
            {
                _returning = true;
            }
        }
    }

    void TryAttack(EnemyUnitBehaviour enemy)
    {
        if (enemy.TypeData == null) return;
        WeaponLoadout needed = enemy.TypeData.counter_weapon switch
        {
            "ground" => WeaponLoadout.Ground,
            "aa"     => WeaponLoadout.AirToAir,
            "cruise" => WeaponLoadout.Cruise,
            _        => WeaponLoadout.None
        };

        if (_data.weapon != needed) return;
        if (_data.ammoRemaining <= 0) return;

        _data.ammoRemaining--;

        // Списуємо набої в БД через loadout
        var db = GameDatabase.Instance;
        if (db != null && _data.dbAircraftId != 0)
        {
            var loadouts = db.GetLoadout(_data.dbAircraftId);
            if (loadouts.Count > 0)
            {
                loadouts[0].ammo_remaining = _data.ammoRemaining;
                db.UpdateLoadout(loadouts[0]);
            }
        }

        db?.LogEvent(db.CurrentSession?.id ?? 0, WaveManager.Instance?.CurrentWaveId ?? 0,
            EventType.Attack, ActorType.Player, _data.dbAircraftId, enemy.DbRow?.id ?? 0, 1);

        StartCoroutine(ShootEffect(enemy.transform));
        enemy.TakeDamage(1);
    }

    IEnumerator ShootEffect(Transform target)
    {
        Vector3 start = transform.position;
        float t = 0f;
        while (t < 0.15f && target != null)
        {
            Debug.DrawLine(start, target.position, Color.yellow);
            t += Time.deltaTime;
            yield return null;
        }
    }

    EnemyUnitBehaviour FindNearestEnemy()
    {
        var all = FindObjectsByType<EnemyUnitBehaviour>(FindObjectsSortMode.None);
        EnemyUnitBehaviour nearest = null;
        float minDist = attackRange;
        foreach (var e in all)
        {
            if (e.IsDead) continue;
            float d = Vector3.Distance(transform.position, e.transform.position);
            if (d < minDist) { minDist = d; nearest = e; }
        }
        return nearest;
    }

    void ReturnToBase()
    {
        _data.status = AircraftStatus.Returning;
        // Знайти AircraftController на базі по blueprintId
        AircraftController[] all = FindObjectsByType<AircraftController>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (var ac in all)
        {
            if (ac.data.blueprintId == _data.blueprintId)
            {
                ac.ReturnToBase();
                break;
            }
        }
        Destroy(gameObject);
    }
}
