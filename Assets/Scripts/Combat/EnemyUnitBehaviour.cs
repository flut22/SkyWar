using System.Collections;
using UnityEngine;

// Unity-компонент ворога. DbRow — його рядок в таблиці enemy_unit.
public class EnemyUnitBehaviour : MonoBehaviour
{
    [Header("Тип (заповнюється WaveManager)")]
    public EnemyUnitType TypeData;

    // Рядок у БД — єдине джерело hp/status
    public EnemyUnit DbRow { get; private set; }

    public bool IsDead => DbRow == null || DbRow.current_hp <= 0;

    public void Init(EnemyUnit dbRow, EnemyUnitType typeData)
    {
        DbRow = dbRow;
        TypeData = typeData;
    }

    public void TakeDamage(int dmg)
    {
        if (DbRow == null || IsDead) return;

        DbRow.current_hp -= dmg;

        var db = GameDatabase.Instance;
        if (DbRow.current_hp <= 0)
        {
            DbRow.status = EnemyStatus.Destroyed;
            db?.UpdateEnemyUnit(DbRow);
            db?.LogEvent(
                GameDatabase.Instance.CurrentSession.id, DbRow.wave_id,
                EventType.Destroy, ActorType.Enemy, DbRow.id, 0, 0);
            StartCoroutine(Die());
        }
        else
        {
            db?.UpdateEnemyUnit(DbRow);
        }
    }

    public void ReachBase()
    {
        if (DbRow == null || DbRow.reached_base) return;

        DbRow.reached_base = true;
        DbRow.status = EnemyStatus.Passed;
        GameDatabase.Instance?.UpdateEnemyUnit(DbRow);

        // Урон базі через GameManager (який пише в GameSession)
        GameManager.Instance.DamageBase(TypeData?.damage_to_base ?? 1);

        GameDatabase.Instance?.LogEvent(
            GameDatabase.Instance.CurrentSession.id, DbRow.wave_id,
            EventType.DamageBase, ActorType.Enemy, DbRow.id, 0, TypeData?.damage_to_base ?? 1);

        WaveManager.Instance?.EnemyRemoved();
        Destroy(gameObject);
    }

    IEnumerator Die()
    {
        var sr = GetComponent<SpriteRenderer>();
        if (sr != null)
        {
            Color c = sr.color;
            float t = 0f;
            while (t < 0.4f)
            {
                sr.color = new Color(c.r, c.g, c.b, Mathf.Lerp(1f, 0f, t / 0.4f));
                t += Time.deltaTime;
                yield return null;
            }
        }
        GameManager.Instance.OnEnemyDestroyed(this);
        Destroy(gameObject);
    }
}
