using UnityEngine;

// Рух ворога по точках маршруту — після останньої точки викликає ReachBase()
[RequireComponent(typeof(EnemyUnitBehaviour))]
public class EnemyFlight : MonoBehaviour
{
    public float speed = 3f;

    static Transform[] _waypoints;

    EnemyUnitBehaviour _behaviour;
    int _waypointIndex;

    void Awake()
    {
        _behaviour = GetComponent<EnemyUnitBehaviour>();

        // Знаходимо всі waypoints у сцені один раз
        if (_waypoints == null || _waypoints.Length == 0)
            RefreshWaypoints();
    }

    void Update()
    {
        if (_behaviour.IsDead) return;
        if (_waypoints == null || _waypoints.Length == 0) return;

        var target = _waypoints[_waypointIndex].position;
        transform.position = Vector3.MoveTowards(transform.position, target, speed * Time.deltaTime);

        // Дивимось у напрямку руху
        var dir = (target - transform.position);
        if (dir.x < -0.1f) transform.localScale = new Vector3(-Mathf.Abs(transform.localScale.x), transform.localScale.y, 1);
        else if (dir.x > 0.1f) transform.localScale = new Vector3(Mathf.Abs(transform.localScale.x), transform.localScale.y, 1);

        if (Vector3.Distance(transform.position, target) < 0.05f)
        {
            _waypointIndex++;
            if (_waypointIndex >= _waypoints.Length)
                _behaviour.ReachBase();
        }
    }

    static void RefreshWaypoints()
    {
        var objs = GameObject.FindGameObjectsWithTag("EnemyWaypoint");
        System.Array.Sort(objs, (a, b) => string.Compare(a.name, b.name));
        _waypoints = new Transform[objs.Length];
        for (int i = 0; i < objs.Length; i++)
            _waypoints[i] = objs[i].transform;
    }

    // Скидаємо кеш при завантаженні нової сцени
    void OnDestroy()
    {
        _waypoints = null;
    }
}
