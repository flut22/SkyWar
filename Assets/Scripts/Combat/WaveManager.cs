using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class WaveConfig
{
    public int shahedCount   = 2;
    public int airplaneCount = 1;
    public int pvoCount      = 0;
    public float spawnInterval = 1.5f;
}

public class WaveManager : MonoBehaviour
{
    public static WaveManager Instance { get; private set; }

    [Header("Spawn")]
    public Transform spawnPoint;
    public GameObject shahedPrefab;
    public GameObject airplanePrefab;
    public GameObject pvoPrefab;

    [Header("Timing")]
    public float timeBetweenWaves = 20f;
    public List<WaveConfig> waveConfigs = new();

    public int CurrentWaveId { get; private set; }

    private int _currentWaveIndex;
    private int _activeEnemies;

    // DB id типів (відповідають Seed у GameDatabase)
    const int IdShahed   = 1;
    const int IdAirplane = 2;
    const int IdPVO      = 3;

    void Awake() => Instance = this;

    void Start()
    {
        if (waveConfigs.Count == 0) GenerateConfigs(20);
        StartCoroutine(WaveLoop());
    }

    void GenerateConfigs(int count)
    {
        for (int i = 0; i < count; i++)
            waveConfigs.Add(new WaveConfig
            {
                shahedCount   = 2 + i,
                airplaneCount = i / 3,
                pvoCount      = i / 5,
                spawnInterval = Mathf.Max(0.5f, 1.5f - i * 0.05f)
            });
    }

    IEnumerator WaveLoop()
    {
        while (true)
        {
            yield return new WaitForSeconds(timeBetweenWaves);

            var cfg = waveConfigs[Mathf.Min(_currentWaveIndex, waveConfigs.Count - 1)];

            // Створюємо хвилю в БД
            var dbWave = GameDatabase.Instance.StartWave();
            CurrentWaveId = dbWave?.id ?? 0;

            yield return SpawnGroup(shahedPrefab,   cfg.shahedCount,   cfg.spawnInterval, IdShahed,   dbWave);
            yield return SpawnGroup(airplanePrefab, cfg.airplaneCount, cfg.spawnInterval, IdAirplane, dbWave);
            yield return SpawnGroup(pvoPrefab,      cfg.pvoCount,      cfg.spawnInterval, IdPVO,      dbWave);

            yield return new WaitUntil(() => _activeEnemies <= 0);

            // Завершуємо хвилю в БД
            if (dbWave != null)
                GameDatabase.Instance.CompleteWave(dbWave.id, WaveResult.Win);

            _currentWaveIndex++;
            GameManager.Instance.OnWaveComplete(_currentWaveIndex + 1);
        }
    }

    IEnumerator SpawnGroup(GameObject prefab, int count, float interval, int typeId, Wave dbWave)
    {
        if (prefab == null || count <= 0) yield break;

        var typeData = GameDatabase.Instance.GetAllEnemyTypes().Find(t => t.id == typeId);

        for (int i = 0; i < count; i++)
        {
            Vector3 pos = spawnPoint.position + Vector3.right * Random.Range(-1f, 1f);
            var go = Instantiate(prefab, pos, Quaternion.identity);

            // Створюємо рядок в БД і передаємо поведінці
            EnemyUnit dbRow = dbWave != null
                ? GameDatabase.Instance.SpawnEnemy(dbWave.id, typeId)
                : null;

            var behaviour = go.GetComponent<EnemyUnitBehaviour>();
            behaviour?.Init(dbRow, typeData);

            _activeEnemies++;
            yield return new WaitForSeconds(interval);
        }
    }

    public void EnemyRemoved() => _activeEnemies = Mathf.Max(0, _activeEnemies - 1);
}
