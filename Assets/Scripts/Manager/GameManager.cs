using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    [Header("Scene References")]
    public Transform levelsParent;
    public Transform rolesParent;
    public ParkingSpot[] parkingSpots;
    public RoleQueue roleQueue;
    public Camera mainCamera;

    [Header("Level Config")]
    public string[] levelScenes = new string[] { "Level1", "Level2", "Level3" };

    [Header("Prefabs")]
    public GameObject sedanPrefab;
    public GameObject minivanPrefab;
    public GameObject busPrefab;
    public GameObject rolePrefab;

    [Header("Game State")]
    public bool IsGaming;

    [HideInInspector] public List<Car> activeCars = new List<Car>();
    private bool isInputLocked;
    private bool isDragging;
    private Car dragCar;
    private Vector3 dragOriginalPos;

    void Awake()
    {
        Instance = this;
    }

    void Start()
    {
        if (mainCamera == null) mainCamera = Camera.main;

        string sceneName = SceneManager.GetActiveScene().name;
        int sceneIndex = System.Array.IndexOf(levelScenes, sceneName);
        int level = sceneIndex >= 0 ? sceneIndex : 0;

        StartLevel(level);
    }

    public void RetryLevel()
    {
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    // ==================== Level Management ====================

    public void StartLevel(int level)
    {
        IsGaming = false;
        isInputLocked = false;

        if (roleQueue != null)
            roleQueue.ClearQueue();

        activeCars.Clear();
        ReparentCarsBack();
        CollectExistingCars();
        ResetParkingSpots();

        if (roleQueue != null)
            SpawnRolesIntoQueue();

        IsGaming = true;
    }

    void ReparentCarsBack()
    {
        if (parkingSpots == null) return;
        foreach (var spot in parkingSpots)
        {
            if (spot == null || spot.parkedCar == null) continue;
            Car car = spot.parkedCar;
            spot.parkedCar = null;
            car.currentSpot = null;
            car.transform.SetParent(levelsParent);
        }
    }

    void CollectExistingCars()
    {
        if (levelsParent == null) return;
        foreach (Transform child in levelsParent)
        {
            Car car = child.GetComponent<Car>();
            if (car != null)
            {
                SetLayerRecursive(child.gameObject, LayerMask.NameToLayer("Car"));
                car.state = CarState.Idle;
                car.seatedCount = 0;
                car.isFull = false;
                car.isAnimating = false;
                car.currentSpot = null;
                activeCars.Add(car);
                car.OnCarDeparted += OnCarDeparted;
            }
        }
    }

    void ResetParkingSpots()
    {
        if (parkingSpots == null) return;
        for (int i = 0; i < parkingSpots.Length; i++)
        {
            if (parkingSpots[i] == null) continue;
            parkingSpots[i].spotIndex = i;
            parkingSpots[i].parkedCar = null;
        }
    }

    // ==================== Input ====================

    void Update()
    {
        if (!IsGaming || isInputLocked) return;

        if (isDragging)
        {
            HandleDrag();
            return;
        }
        HandleInput();
    }

    void HandleInput()
    {
        if (Input.GetMouseButtonDown(0))
        {
            Vector2 worldPos = mainCamera.ScreenToWorldPoint(Input.mousePosition);
            Collider2D[] allCols = Physics2D.OverlapPointAll(worldPos);
            foreach (var col in allCols)
            {
                if (col.gameObject.layer != LayerMask.NameToLayer("Car")) continue;
                Car car = col.GetComponent<Car>();
                if (car != null && car.state == CarState.Idle && car.currentSpot == null)
                {
                    StartDrag(car);
                    return;
                }
            }
        }
    }

    // ==================== Drag System ====================

    public void CancelDrag()
    {
        if (!isDragging) return;
        isDragging = false;
        dragCar = null;
        isInputLocked = false;
    }

    void StartDrag(Car car)
    {
        dragCar = car;
        dragOriginalPos = car.transform.position;
        isDragging = true;
        car.state = CarState.Dragging;
    }

    void HandleDrag()
    {
        if (dragCar == null) { isDragging = false; return; }

        Vector2 worldPos = mainCamera.ScreenToWorldPoint(Input.mousePosition);
        Vector2 moveDir = dragCar.GetMoveDirection();

        float projection = Vector2.Dot(worldPos - (Vector2)dragOriginalPos, moveDir);
        projection = Mathf.Max(projection, 0);

        Vector3 newPos = dragOriginalPos + (Vector3)(moveDir * projection);
        dragCar.transform.position = newPos;

        // 拖动中检测碰撞
        BoxCollider2D carBox = dragCar.GetComponent<BoxCollider2D>();
        if (carBox != null)
        {
            ContactFilter2D filter = new ContactFilter2D();
            filter.useLayerMask = true;
            filter.layerMask = LayerMask.GetMask("Car");
            filter.useTriggers = false;
            Collider2D[] results = new Collider2D[10];
            int count = Physics2D.OverlapBox(
                (Vector2)newPos + carBox.offset, carBox.size,
                dragCar.transform.eulerAngles.z, filter, results);

            for (int i = 0; i < count; i++)
            {
                if (results[i].gameObject == dragCar.gameObject) continue;
                Car other = results[i].GetComponent<Car>();
                if (other != null && other.currentSpot == null)
                {
                    dragCar.transform.position = dragOriginalPos;
                    dragCar.state = CarState.Idle;
                    isDragging = false;
                    dragCar = null;
                    return;
                }
            }
        }

        if (Input.GetMouseButtonUp(0))
            EndDrag();
    }

    void EndDrag()
    {
        if (dragCar == null) { isDragging = false; return; }

        Car car = dragCar;
        Vector3 originalPos = dragOriginalPos;
        isDragging = false;
        dragCar = null;

        car.transform.position = originalPos;
        isInputLocked = true;

        car.state = CarState.MovingOut;
        StartCoroutine(DriveToSpot(car, originalPos));
    }

    // ==================== Car Movement ====================

    IEnumerator DriveToSpot(Car car, Vector3 originalPos)
    {
        Vector2 dir = car.GetMoveDirection();
        float speed = 8f;
        ParkingSpot targetSpot = null;

        BoxCollider2D carBox = car.GetComponent<BoxCollider2D>();
        Vector2 checkSize = carBox != null ? carBox.size * 0.9f : new Vector2(0.8f, 0.4f);

        bool blocked = false;
        float maxDistance = 20f;
        float moved = 0f;
        float startAngle = car.transform.eulerAngles.z;

        while (moved < maxDistance)
        {
            if (car == null || car.currentSpot != null)
            {
                isInputLocked = false;
                yield break;
            }

            float step = speed * Time.deltaTime;
            Vector3 nextPos = car.transform.position + (Vector3)(dir * step);

            ContactFilter2D filter = new ContactFilter2D();
            filter.useLayerMask = true;
            filter.layerMask = LayerMask.GetMask("Car");
            filter.useTriggers = false;
            Collider2D[] results = new Collider2D[5];

            if (moved > 0.1f)
            {
                int count = Physics2D.OverlapBox(
                    (Vector2)nextPos + carBox.offset, checkSize,
                    startAngle, filter, results);

                for (int i = 0; i < count; i++)
                {
                    if (results[i].gameObject == car.gameObject) continue;
                    Car other = results[i].GetComponent<Car>();
                    if (other != null)
                    {
                        blocked = true;
                        break;
                    }
                }
            }

            if (blocked) break;

            car.transform.position = nextPos;
            moved += step;

            ParkingSpot spot = GetEmptyParkingSpot();
            if (spot != null)
            {
                float distToSpot = Mathf.Abs(car.transform.position.y - spot.transform.position.y);
                if (distToSpot <= 0.3f)
                {
                    targetSpot = spot;
                    break;
                }
            }

            yield return null;
        }

        if (blocked)
        {
            Vector3 startPos = car.transform.position;
            float t = 0f;
            while (t < 1f)
            {
                t += Time.deltaTime * 6f;
                car.transform.position = Vector3.Lerp(startPos, originalPos, t);
                yield return null;
            }
            car.transform.position = originalPos;
            car.state = CarState.Idle;
            isInputLocked = false;
        }
        else if (targetSpot != null)
        {
            car.transform.position = targetSpot.transform.position;
            car.transform.rotation = Quaternion.Euler(0, 0, -90);
            targetSpot.ParkCar(car);
            car.state = CarState.Idle;
            isInputLocked = false;
            CheckFailCondition();
        }
        else
        {
            Vector3 startPos = car.transform.position;
            float t = 0f;
            while (t < 1f)
            {
                t += Time.deltaTime * 6f;
                car.transform.position = Vector3.Lerp(startPos, originalPos, t);
                yield return null;
            }
            car.transform.position = originalPos;
            car.state = CarState.Idle;
            isInputLocked = false;
        }
    }

    // ==================== Game Logic ====================

    public void RegisterActiveCar(Car car)
    {
        if (!activeCars.Contains(car))
        {
            activeCars.Add(car);
            car.OnCarDeparted += OnCarDeparted;
        }
    }

    void OnCarDeparted(Car car)
    {
        activeCars.Remove(car);
        car.OnCarDeparted -= OnCarDeparted;
        CheckWinCondition();
        CheckFailCondition();
    }

    public void CheckWinCondition()
    {
        if (activeCars.Count == 0 && roleQueue != null && roleQueue.Roles.Count == 0)
        {
            IsGaming = false;
            UIManager.Instance?.ShowSuccess();
        }
    }

    public void CheckFailCondition()
    {
        if (!IsGaming) return;
        if (roleQueue == null || roleQueue.allRoles == null || roleQueue.allRoles.Count == 0) return;

        Role headRole = roleQueue.allRoles[0];
        if (headRole == null) return;

        bool allSpotsFull = true;
        bool hasMatchingCar = false;

        foreach (var spot in parkingSpots)
        {
            if (spot == null) continue;
            if (spot.state == ParkingState.Locked) continue;

            if (spot.state == ParkingState.Empty || spot.parkedCar == null)
            {
                allSpotsFull = false;
            }
            else
            {
                Car car = spot.parkedCar;
                if (car.isFull || car.isAnimating)
                {
                    allSpotsFull = false;
                }
                else if (car.carColor == headRole.color)
                {
                    hasMatchingCar = true;
                }
            }
        }

        if (allSpotsFull && !hasMatchingCar)
        {
            IsGaming = false;
            UIManager.Instance?.ShowFail();
        }
    }

    public Car FindMatchingCar(CarColor color)
    {
        if (parkingSpots == null) return null;
        foreach (var spot in parkingSpots)
        {
            if (spot == null || spot.state != ParkingState.InUse || spot.parkedCar == null) continue;
            Car car = spot.parkedCar;
            if (car.carColor == color && !car.isFull && !car.isAnimating && !car.isBoarding) return car;
        }
        return null;
    }

    public bool HasEmptyParkingSpot()
    {
        if (parkingSpots == null) return false;
        foreach (var spot in parkingSpots)
            if (spot != null && spot.state == ParkingState.Empty) return true;
        return false;
    }

    public ParkingSpot GetEmptyParkingSpot()
    {
        if (parkingSpots == null) return null;
        foreach (var spot in parkingSpots)
            if (spot != null && spot.state == ParkingState.Empty) return spot;
        return null;
    }

    public List<CarColor> GetAllSeatColors()
    {
        List<CarColor> colors = new List<CarColor>();
        foreach (var car in activeCars)
        {
            if (car == null) continue;
            int cap = GameConfig.GetCarCapacity(car.carType);
            for (int i = 0; i < cap; i++) colors.Add(car.carColor);
        }
        return colors;
    }

    public void TriggerGameOver()
    {
        IsGaming = false;
        UIManager.Instance?.ShowFail();
    }

    public void ShuffleCarColors()
    {
        List<Car> idleCars = new List<Car>();
        foreach (var car in activeCars)
            if (car != null && !car.isFull && car.currentSpot == null) idleCars.Add(car);

        List<CarColor> colors = new List<CarColor>();
        foreach (var car in idleCars) colors.Add(car.carColor);

        for (int i = colors.Count - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            CarColor t = colors[i]; colors[i] = colors[j]; colors[j] = t;
        }
        for (int i = 0; i < idleCars.Count; i++)
            idleCars[i].SetColor(colors[i]);
    }

    public Role CreateRole(CarColor color)
    {
        GameObject roleGO;
        if (rolePrefab != null)
            roleGO = Instantiate(rolePrefab, rolesParent != null ? rolesParent : transform);
        else
        {
            roleGO = new GameObject("Role");
            var sr = roleGO.AddComponent<SpriteRenderer>();
            sr.sortingOrder = 10;
            roleGO.transform.localScale = new Vector3(0.3f, 0.3f, 1f);
            roleGO.layer = LayerMask.NameToLayer("Role");
        }

        SetLayerRecursive(roleGO, LayerMask.NameToLayer("Role"));
        Role role = roleGO.GetComponent<Role>();
        if (role == null) role = roleGO.AddComponent<Role>();
        role.SetColor(color);
        return role;
    }

    void SpawnRolesIntoQueue()
    {
        List<CarColor> seatColors = GetAllSeatColors();
        foreach (var color in seatColors)
        {
            Role role = CreateRole(color);
            roleQueue.AddToQueue(role);
        }
    }

    void SetLayerRecursive(GameObject go, int layer)
    {
        go.layer = layer;
        foreach (Transform child in go.transform)
            SetLayerRecursive(child.gameObject, layer);
    }
}
