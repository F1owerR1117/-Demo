using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Car : MonoBehaviour
{
    public CarColor carColor;
    public CarType carType;

    [HideInInspector] public int seatedCount;
    [HideInInspector] public bool isFull;
    [HideInInspector] public bool isAnimating;
    [HideInInspector] public bool isBoarding;
    [HideInInspector] public ParkingSpot currentSpot;
    [HideInInspector] public CarState state = CarState.Idle;

    private int capacity;
    public int Capacity => capacity;
    private SpriteRenderer spriteRenderer;
    private BoxCollider2D boxCollider;

    public Transform seatParent;
    private List<Transform> seats = new List<Transform>();
    private TextMesh capacityText;

    public event Action<Car> OnCarDeparted;

    void Awake()
    {
        Transform visual = transform.Find("Visual");
        spriteRenderer = visual != null ? visual.GetComponent<SpriteRenderer>() : GetComponentInChildren<SpriteRenderer>();
        boxCollider = GetComponent<BoxCollider2D>();

        seatParent = transform.Find("Seats");
        if (seatParent == null)
        {
            var seatsGO = new GameObject("Seats");
            seatsGO.transform.SetParent(transform);
            seatParent = seatsGO.transform;
        }

        Transform textTr = transform.Find("Text");
        if (textTr != null)
            capacityText = textTr.GetComponent<TextMesh>();

        if (capacityText == null)
        {
            GameObject textObj = textTr != null ? textTr.gameObject : new GameObject("Text");
            textObj.transform.SetParent(transform);
            textObj.transform.localPosition = boxCollider != null ? (Vector3)boxCollider.offset : Vector3.zero;
            textObj.transform.localScale = Vector3.one * 0.12f;

            capacityText = textObj.AddComponent<TextMesh>();
            capacityText.fontSize = 48;
            capacityText.characterSize = 1f;
            capacityText.anchor = TextAnchor.MiddleCenter;
            capacityText.alignment = TextAlignment.Center;
            capacityText.color = Color.black;

            MeshRenderer mr = textObj.GetComponent<MeshRenderer>();
            if (mr != null) mr.sortingOrder = 10;
        }
    }

    void Update()
    {
        if (capacityText == null) return;

        if (currentSpot != null)
            capacityText.text = seatedCount + "/" + capacity;
        else
            capacityText.text = capacity.ToString();
    }

    void LateUpdate()
    {
        if (capacityText != null)
            capacityText.transform.rotation = Quaternion.identity;
    }

    void Start()
    {
        if (seats.Count == 0)
            Setup(carColor, carType);
    }

    public void Setup(CarColor color, CarType type)
    {
        carColor = color;
        carType = type;
        capacity = GameConfig.GetCarCapacity(type);
        seatedCount = 0;
        isFull = false;
        isAnimating = false;
        currentSpot = null;
        name = $"Car_{color}_{type}";

        foreach (Transform child in seatParent)
            Destroy(child.gameObject);
        seats.Clear();

        for (int i = 0; i < capacity; i++)
        {
            var seatGO = new GameObject($"Seat_{i}");
            seatGO.transform.SetParent(seatParent);
            seatGO.transform.localPosition = new Vector3(0, -0.35f * i, 0);
            seats.Add(seatGO.transform);
        }

        UpdateVisual();
    }

    void UpdateVisual()
    {
        if (spriteRenderer != null)
            spriteRenderer.color = GetColor(carColor);
    }

    public Color GetColor(CarColor c)
    {
        switch (c)
        {
            case CarColor.Blue: return new Color(0.2f, 0.4f, 0.9f);
            case CarColor.Green: return new Color(0.2f, 0.8f, 0.3f);
            case CarColor.Red: return new Color(0.9f, 0.2f, 0.2f);
            case CarColor.White: return new Color(0.95f, 0.95f, 0.95f);
            case CarColor.Yellow: return new Color(0.95f, 0.9f, 0.2f);
            case CarColor.Pink: return new Color(0.95f, 0.5f, 0.7f);
            case CarColor.Purple: return new Color(0.6f, 0.3f, 0.8f);
            case CarColor.Brown: return new Color(0.6f, 0.35f, 0.15f);
            default: return Color.gray;
        }
    }

    public void SetColor(CarColor color)
    {
        carColor = color;
        UpdateVisual();
    }

    public Vector2 GetMoveDirection()
    {
        float angle = transform.eulerAngles.z * Mathf.Deg2Rad;
        return new Vector2(Mathf.Sin(angle), -Mathf.Cos(angle));
    }

    public bool AddRole(Role role)
    {
        if (isFull || isAnimating) return false;
        if (seatedCount >= capacity) return false;

        isBoarding = false;
        role.transform.SetParent(seats[seatedCount]);
        role.transform.localPosition = Vector3.zero;
        role.transform.localScale = Vector3.one * 0.4f;
        role.gameObject.SetActive(false);
        role.SitDown();
        seatedCount++;

        if (seatedCount >= capacity)
        {
            isFull = true;
            StartCoroutine(DepartCoroutine());
        }
        return true;
    }

    IEnumerator DepartCoroutine()
    {
        isAnimating = true;
        if (boxCollider != null) boxCollider.enabled = false;

        yield return new WaitForSeconds(0.5f);

        foreach (Transform seat in seatParent)
        {
            foreach (Transform child in seat)
            {
                if (child != null) Destroy(child.gameObject);
            }
        }

        OnCarDeparted?.Invoke(this);
        if (currentSpot != null)
            currentSpot.Release();
        Destroy(gameObject);
    }
}
