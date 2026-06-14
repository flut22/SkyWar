using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    [Header("UI — Base HP")]
    public List<GameObject> heartIcons = new();

    [Header("UI — Score")]
    public TMP_Text storePointsText;
    public TMP_Text scorePointsText;

    [Header("Score per second")]
    public int scorePerSecond = 1;
    public int storePerSecond = 1;

    [Header("Combat")]
    public GameObject combatAircraftPrefab;
    public Transform tabletSpawnPoint;

    [Header("Return queue UI")]
    public Transform returnQueuePanel;
    public GameObject returnIconPrefab;

    // Зручні властивості — читають прямо з БД
    GameSession Session => GameDatabase.Instance.CurrentSession;
    public int BaseHp    => Session?.base_hp    ?? 0;
    public int Score     => Session?.score      ?? 0;
    public int StorePoints => Session?.store_points ?? 0;

    private readonly List<AircraftController> _returnQueue = new();
    private readonly Dictionary<AircraftController, GameObject> _returnIcons = new();

    void Awake()
    {
        if (Instance != null) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    void Start()
    {
        GameDatabase.Instance.StartSession();
        InvokeRepeating(nameof(TickScore), 1f, 1f);
        RefreshUI();
    }

    // ── Очки ────────────────────────────────────────────────

    void TickScore()
    {
        if (Session == null) return;
        Session.score        += scorePerSecond;
        Session.store_points += storePerSecond;
        GameDatabase.Instance.UpdateSession();
        RefreshUI();
    }

    public void AddScore(int value)
    {
        if (Session == null) return;
        Session.score        += value * 2;
        Session.store_points += value;
        GameDatabase.Instance.UpdateSession();
        RefreshUI();
    }

    public bool SpendStorePoints(int amount)
    {
        if (Session == null || Session.store_points < amount) return false;
        Session.store_points -= amount;
        GameDatabase.Instance.UpdateSession();
        RefreshUI();
        return true;
    }

    // ── База ─────────────────────────────────────────────────

    public void DamageBase(int dmg)
    {
        if (Session == null) return;
        Session.base_hp = Mathf.Max(0, Session.base_hp - dmg);
        GameDatabase.Instance.UpdateSession();
        RefreshUI();
        if (Session.base_hp <= 0) GameOver();
    }

    void GameOver()
    {
        GameDatabase.Instance.EndSession();
        SceneManager.LoadScene("GameOver");
    }

    // ── Планшет ──────────────────────────────────────────────

    public void SendToTablet(AircraftData data)
    {
        if (combatAircraftPrefab == null || tabletSpawnPoint == null) return;
        var go = Instantiate(combatAircraftPrefab, tabletSpawnPoint.position, Quaternion.identity);
        var cd = go.GetComponent<AircraftData>();
        if (cd == null) return;
        cd.blueprintId   = data.blueprintId;
        cd.dbAircraftId  = data.dbAircraftId;
        cd.aircraftName  = data.aircraftName;
        cd.weapon        = data.weapon;
        cd.currentHp     = data.currentHp;
        cd.ammoRemaining = data.ammoRemaining;
        cd.fuel          = data.fuel;
        cd.canScan       = data.canScan;
        cd.status        = AircraftStatus.Airborne;

        if (data.canScan && WaveManager.Instance != null)
            GameDatabase.Instance.RevealEnemies(WaveManager.Instance.CurrentWaveId);
    }

    // ── Ворог знищений ───────────────────────────────────────

    public void OnEnemyDestroyed(EnemyUnitBehaviour enemy)
    {
        // Статус вже записаний в БД самим EnemyUnitBehaviour
        int value = enemy.DbRow.unit_type_id switch
        {
            2 => 20, // airplane
            3 => 30, // pvo
            _ => 10  // shahed
        };
        AddScore(value);
        WaveManager.Instance?.EnemyRemoved();
    }

    // ── Хвиля завершена ──────────────────────────────────────

    public void OnWaveComplete(int waveNumber)
    {
        if (Session == null) return;
        Session.wave_number = waveNumber;
        GameDatabase.Instance.UpdateSession();
    }

    // ── Черга повернення ─────────────────────────────────────

    public void AddToReturnQueue(AircraftController aircraft)
    {
        if (_returnQueue.Contains(aircraft)) return;
        _returnQueue.Add(aircraft);

        if (returnQueuePanel != null && returnIconPrefab != null)
        {
            var icon = Instantiate(returnIconPrefab, returnQueuePanel);
            _returnIcons[aircraft] = icon;
            icon.GetComponent<UnityEngine.UI.Button>()
                ?.onClick.AddListener(() => LandAircraft(aircraft));
        }
    }

    void LandAircraft(AircraftController aircraft)
    {
        _returnQueue.Remove(aircraft);
        if (_returnIcons.TryGetValue(aircraft, out var icon))
        {
            Destroy(icon);
            _returnIcons.Remove(aircraft);
        }
        aircraft.gameObject.SetActive(true);
    }

    // ── UI ───────────────────────────────────────────────────

    void RefreshUI()
    {
        for (int i = 0; i < heartIcons.Count; i++)
            heartIcons[i].SetActive(i < BaseHp);

        if (storePointsText) storePointsText.text = StorePoints.ToString();
        if (scorePointsText)  scorePointsText.text  = Score.ToString();
    }
}
