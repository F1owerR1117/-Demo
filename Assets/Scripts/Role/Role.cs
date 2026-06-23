using UnityEngine;

public class Role : MonoBehaviour
{
    public CarColor color;
    public float moveSpeed = 5f;

    [HideInInspector] public bool isSeated;
    [HideInInspector] public bool hasReachedTarget;

    private SpriteRenderer spriteRenderer;
    private Car boardingCar;

    void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
    }

    void Update()
    {
        if (isSeated) return;

        if (boardingCar != null)
        {
            Vector3 carPos = boardingCar.transform.position;
            transform.position = Vector3.MoveTowards(
                transform.position, carPos, moveSpeed * Time.deltaTime);

            if (Vector3.Distance(transform.position, carPos) < 0.005f)
            {
                transform.position = carPos;
                boardingCar.AddRole(this);
                boardingCar = null;
            }
            return;
        }

        if (RoleQueue.Instance == null) return;

        int myIndex = RoleQueue.Instance.GetRoleIndex(this);
        if (myIndex == -1) return;

        Vector3 targetPos = RoleQueue.Instance.GetSlotPositionOnPath(myIndex);

        if (hasReachedTarget && Vector3.Distance(transform.position, targetPos) > 0.01f)
        {
            hasReachedTarget = false;
        }

        if (!hasReachedTarget)
        {
            transform.position = Vector3.MoveTowards(
                transform.position, targetPos, moveSpeed * Time.deltaTime);

            if (Vector3.Distance(transform.position, targetPos) < 0.005f)
            {
                transform.position = targetPos;
                hasReachedTarget = true;
            }
        }

        if (hasReachedTarget && myIndex == 0)
        {
            RoleQueue.Instance.TryMatchCarForHead(this);
        }
    }

    public void StartBoarding(Car car)
    {
        boardingCar = car;
        car.isBoarding = true;
        hasReachedTarget = false;
    }

    public void SetColor(CarColor c)
    {
        color = c;
        if (spriteRenderer != null)
            spriteRenderer.color = GetColor(c);
    }

    Color GetColor(CarColor c)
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

    public void SitDown()
    {
        isSeated = true;
        hasReachedTarget = false;
    }
}
