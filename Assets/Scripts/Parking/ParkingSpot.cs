using UnityEngine;

public class ParkingSpot : MonoBehaviour
{
    public int spotIndex;
    public ParkingState state = ParkingState.Empty;

    [HideInInspector] public Car parkedCar;

    private SpriteRenderer bgRenderer;
    private GameObject lockIcon;

    void Awake()
    {
        bgRenderer = GetComponent<SpriteRenderer>();
        lockIcon = transform.Find("LockIcon")?.gameObject;
    }

    public void Init(int index, ParkingState initialState)
    {
        spotIndex = index;
        state = initialState;
        parkedCar = null;
        UpdateVisual();
    }

    public bool IsAvailable()
    {
        return state == ParkingState.Empty;
    }

    public void ParkCar(Car car)
    {
        if (state != ParkingState.Empty) return;

        state = ParkingState.InUse;
        parkedCar = car;
        car.currentSpot = this;

        car.transform.SetParent(transform);
        car.transform.localPosition = Vector3.zero;
        car.transform.localRotation = Quaternion.identity;

        if (car.GetComponent<BoxCollider2D>() != null)
            car.GetComponent<BoxCollider2D>().enabled = true;
    }

    public void Release()
    {
        state = ParkingState.Empty;
        parkedCar = null;
        UpdateVisual();
    }

    public void Unlock()
    {
        if (state == ParkingState.Locked)
        {
            state = ParkingState.Empty;
            UpdateVisual();
        }
    }

    public void UpdateVisual()
    {
        if (bgRenderer != null)
        {
            switch (state)
            {
                case ParkingState.Empty:
                    bgRenderer.color = new Color(0.3f, 0.3f, 0.3f, 0.4f);
                    break;
                case ParkingState.InUse:
                    bgRenderer.color = new Color(0.2f, 0.5f, 0.2f, 0.4f);
                    break;
                case ParkingState.Locked:
                    bgRenderer.color = new Color(0.5f, 0.2f, 0.2f, 0.4f);
                    break;
            }
        }

        if (lockIcon != null)
            lockIcon.SetActive(state == ParkingState.Locked);
    }
}
