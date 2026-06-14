using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(AircraftData))]
public class AircraftController : MonoBehaviour
{
    public AircraftData data;

    private Camera _cam;
    private Vector3 _dragOffset;
    private Vector3 _originPos;
    private Zone _originZone;
    private bool _isDragging;
    private WeaponSelectUI _weaponUI;

    void Awake()
    {
        data = GetComponent<AircraftData>();
        _cam = Camera.main;
        _weaponUI = GetComponent<WeaponSelectUI>();
    }

    // ── Drag ────────────────────────────────────────────────

    void Update()
    {
        var mouse = Mouse.current;
        if (mouse == null) return;
        if (mouse.leftButton.wasPressedThisFrame) TryBeginDrag();
        if (mouse.leftButton.isPressed && _isDragging) OnDrag();
        if (mouse.leftButton.wasReleasedThisFrame && _isDragging) EndDrag();
    }

    void TryBeginDrag()
    {
        if (!IsDraggable()) return;
        var worldPos = MouseWorldPos();
        var hits = Physics2D.OverlapPointAll(worldPos);
        bool found = false;
        foreach (var h in hits)
            if (h.gameObject == gameObject) { found = true; break; }
        if (!found) return;

        _originPos  = transform.position;
        _originZone = data.currentZone;
        _dragOffset = transform.position - MouseWorldPos();
        _isDragging = true;
        _weaponUI?.HideButtons();
        GetComponent<SpriteRenderer>().sortingOrder = 10;
    }

    void OnDrag()
    {
        transform.position = MouseWorldPos() + _dragOffset;
    }

    void EndDrag()
    {
        _isDragging = false;
        GetComponent<SpriteRenderer>().sortingOrder = 0;

        // Шукаємо найближчу snap-точку з тегом DropPoint
        Transform snap = FindNearestDropPoint(1.5f);
        if (snap != null)
        {
            transform.position = snap.position;
            bool isRefill = snap.CompareTag("RefillPoint");
            if (isRefill)
            {
                data.status = AircraftStatus.Rearming;
                _weaponUI?.ShowButtons();
            }
            else
            {
                data.status = AircraftStatus.InHangar;
                _weaponUI?.HideButtons();
            }
            Debug.Log($"✈ {gameObject.name} → {snap.name} | Статус: {data.status}");
            return;
        }

        Zone targetZone = FindZoneUnder();
        if (targetZone != null && IsValidDrop(targetZone))
            MoveToZone(targetZone);
        else
        {
            transform.position = _originPos;
            if (_originZone != null && _originZone.zoneType == ZoneType.PrepArea)
                _weaponUI?.ShowButtons();
        }
    }

    Transform FindNearestDropPoint(float radius)
    {
        var points = new System.Collections.Generic.List<GameObject>();
        points.AddRange(GameObject.FindGameObjectsWithTag("DropPoint"));
        points.AddRange(GameObject.FindGameObjectsWithTag("RefillPoint"));
        Transform nearest = null;
        float minDist = radius;
        foreach (var p in points)
        {
            float d = Vector2.Distance(transform.position, p.transform.position);
            if (d < minDist) { minDist = d; nearest = p.transform; }
        }
        return nearest;
    }

    // ── Зони ────────────────────────────────────────────────

    Zone FindZoneUnder()
    {
        Collider2D hit = Physics2D.OverlapPoint(transform.position, 1 << 6); // Layer 6 = Zone
        return hit != null ? hit.GetComponent<Zone>() : null;
    }

    bool IsValidDrop(Zone target)
    {
        if (target.IsOccupied) return false;
        return (data.status == AircraftStatus.InHangar  && target.zoneType == ZoneType.PrepArea)
            || (data.status == AircraftStatus.Ready     && target.zoneType == ZoneType.Runway)
            || (data.status == AircraftStatus.OnRunway  && target.zoneType == ZoneType.RearmStation)
            || (data.status == AircraftStatus.Returning && target.zoneType == ZoneType.Runway);
    }

    void MoveToZone(Zone target)
    {
        _originZone?.Vacate();
        target.TryOccupy(this);
        data.currentZone = target;
        transform.position = target.transform.position;

        switch (target.zoneType)
        {
            case ZoneType.PrepArea:
                SetStatus(AircraftStatus.InPrep);
                _weaponUI?.ShowButtons();
                break;

            case ZoneType.Runway when data.status == AircraftStatus.Ready:
                StartCoroutine(TakeOff());
                break;

            case ZoneType.Runway when data.status == AircraftStatus.Returning:
                StartCoroutine(Land());
                break;

            case ZoneType.RearmStation:
                SetStatus(AircraftStatus.Rearming);
                RearmStation.Instance.StartRearm(this);
                break;
        }
    }

    // ── Зліт ─────────────────────────────────────────────────

    IEnumerator TakeOff()
    {
        SetStatus(AircraftStatus.OnRunway);
        Vector3 start = transform.position;
        Vector3 end = start + Vector3.up * 6f;
        float t = 0f;
        while (t < 1f)
        {
            transform.position = Vector3.Lerp(start, end, t);
            t += Time.deltaTime * 1.5f;
            yield return null;
        }
        SetStatus(AircraftStatus.Airborne);
        data.currentZone?.Vacate();
        data.currentZone = null;
        gameObject.SetActive(false);
        GameManager.Instance.SendToTablet(data);
    }

    // ── Посадка ──────────────────────────────────────────────

    IEnumerator Land()
    {
        Zone runway = data.currentZone;
        transform.position = runway.transform.position + Vector3.up * 6f;
        gameObject.SetActive(true);
        Vector3 start = transform.position;
        Vector3 end = runway.transform.position;
        float t = 0f;
        while (t < 1f)
        {
            transform.position = Vector3.Lerp(start, end, t);
            t += Time.deltaTime * 1.5f;
            yield return null;
        }
        transform.position = end;
        SetStatus(AircraftStatus.OnRunway);
    }

    // ── Повернення ───────────────────────────────────────────

    public void ReturnToBase()
    {
        SetStatus(AircraftStatus.Returning);
        gameObject.SetActive(true);
        GameManager.Instance.AddToReturnQueue(this);
    }

    // ── Статус → БД ──────────────────────────────────────────

    void SetStatus(AircraftStatus newStatus)
    {
        data.status = newStatus;
        SyncToDb();
    }

    public void SyncToDb()
    {
        if (data.dbAircraftId == 0) return;
        var db = GameDatabase.Instance;
        var row = db?.GetPlayerAircraft(data.dbAircraftId);
        if (row == null) return;

        row.status     = data.status == AircraftStatus.Dead ? UnitStatus.Dead : UnitStatus.Active;
        row.current_hp = data.currentHp;
        db.UpdatePlayerAircraft(row);
    }

    // ── Helpers ───────────────────────────────────────────────

    bool IsDraggable() =>
        data.status == AircraftStatus.InHangar  ||
        data.status == AircraftStatus.Ready     ||
        data.status == AircraftStatus.OnRunway  ||
        data.status == AircraftStatus.Returning;

    Vector3 MouseWorldPos()
    {
        var screenPos = Mouse.current.position.ReadValue();
        return _cam.ScreenToWorldPoint(new Vector3(screenPos.x, screenPos.y, -_cam.transform.position.z));
    }
}
