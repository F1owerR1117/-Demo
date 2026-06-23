using UnityEngine;

public class ExitZone : MonoBehaviour
{
    public Vector2 zoneSize = new Vector2(18f, 2f);
    public Vector2 zoneOffset = Vector2.zero;
    public Color gizmoColor = new Color(0f, 1f, 0f, 0.3f);

    private Bounds zoneBounds;

    void Awake()
    {
        UpdateBounds();
    }

    void OnValidate()
    {
        UpdateBounds();
    }

    void UpdateBounds()
    {
        Vector3 center = transform.position + (Vector3)zoneOffset;
        zoneBounds = new Bounds(center, new Vector3(zoneSize.x, zoneSize.y, 100f));
    }

    void Update()
    {
        if (GameManager.Instance == null || !GameManager.Instance.IsGaming) return;

        foreach (var car in GameManager.Instance.activeCars)
        {
            if (car == null || car.isFull || car.isAnimating) continue;
            if (car.currentSpot != null) continue;

            if (!zoneBounds.Contains(car.transform.position))
            {
                ParkingSpot spot = GameManager.Instance.GetEmptyParkingSpot();
                if (spot != null)
                {
                    GameManager.Instance.CancelDrag();
                    car.transform.position = spot.transform.position;
                    car.transform.rotation = Quaternion.Euler(0, 0, -90);
                    spot.ParkCar(car);
                    GameManager.Instance.CheckFailCondition();
                }
            }
        }
    }

    void OnDrawGizmos()
    {
        UpdateBounds();
        Gizmos.color = gizmoColor;
        Gizmos.DrawCube(zoneBounds.center, zoneBounds.size);

        Gizmos.color = new Color(gizmoColor.r, gizmoColor.g, gizmoColor.b, 1f);
        Gizmos.DrawWireCube(zoneBounds.center, zoneBounds.size);
    }
}
