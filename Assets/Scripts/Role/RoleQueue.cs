using System.Collections.Generic;
using UnityEngine;

public class RoleQueue : MonoBehaviour
{
    public static RoleQueue Instance { get; private set; }

    [Header("轨道配置")]
    public List<Transform> waypoints = new List<Transform>();
    public float roleSpacing = 0.4f;
    public int maxVisibleRoles = 8;

    [Header("角色管理")]
    public List<Role> allRoles = new List<Role>();

    public List<Role> Roles => allRoles;

    void Awake()
    {
        Instance = this;
    }

    public Vector3 GetSlotPositionOnPath(int index)
    {
        if (waypoints == null || waypoints.Count == 0) return Vector3.zero;
        if (waypoints.Count == 1) return waypoints[0].position;

        float targetDistance = index * roleSpacing;
        float accumulatedDistance = 0f;

        for (int i = 0; i < waypoints.Count - 1; i++)
        {
            Vector3 start = waypoints[i].position;
            Vector3 end = waypoints[i + 1].position;
            float segmentLength = Vector3.Distance(start, end);

            if (segmentLength < 0.005f) continue;

            if (accumulatedDistance + segmentLength >= targetDistance)
            {
                float t = (targetDistance - accumulatedDistance) / segmentLength;
                return Vector3.Lerp(start, end, t);
            }
            accumulatedDistance += segmentLength;
        }

        int lastIdx = Mathf.Max(0, waypoints.Count - 1);
        return waypoints[lastIdx].position;
    }

    public void AddToQueue(Role newRole)
    {
        if (newRole == null) return;

        int index = allRoles.Count;
        allRoles.Add(newRole);

        if (index < maxVisibleRoles)
        {
            newRole.transform.position = GetSlotPositionOnPath(index);
            newRole.hasReachedTarget = true;
            newRole.gameObject.SetActive(true);
        }
        else
        {
            newRole.transform.position = GetSlotPositionOnPath(maxVisibleRoles);
            newRole.hasReachedTarget = true;
            newRole.gameObject.SetActive(false);
        }
    }

    public void RefreshVisibility()
    {
        for (int i = 0; i < allRoles.Count; i++)
        {
            Role role = allRoles[i];

            if (i < maxVisibleRoles)
            {
                if (!role.gameObject.activeSelf)
                {
                    role.gameObject.SetActive(true);
                    role.transform.position = GetSlotPositionOnPath(i);
                    role.hasReachedTarget = true;
                }
            }
            else
            {
                if (role.gameObject.activeSelf)
                {
                    role.gameObject.SetActive(false);
                }
                role.transform.position = GetSlotPositionOnPath(maxVisibleRoles);
                role.hasReachedTarget = true;
            }
        }
    }

    public Role PopRole()
    {
        if (allRoles.Count == 0) return null;

        Role headRole = allRoles[0];
        allRoles.RemoveAt(0);

        RefreshVisibility();
        return headRole;
    }

    public int GetRoleIndex(Role role)
    {
        return allRoles.IndexOf(role);
    }

    public void ClearQueue()
    {
        for (int i = allRoles.Count - 1; i >= 0; i--)
        {
            if (allRoles[i] != null)
                Destroy(allRoles[i].gameObject);
        }
        allRoles.Clear();
    }

    public void TryMatchCarForHead(Role headRole)
    {
        if (GameManager.Instance == null) return;

        Car car = GameManager.Instance.FindMatchingCar(headRole.color);
        if (car != null)
        {
            Role role = PopRole();
            if (role != null)
                role.StartBoarding(car);
        }
    }

    private void OnDrawGizmos()
    {
        if (waypoints == null || waypoints.Count < 2) return;

        Gizmos.color = Color.yellow;
        for (int i = 0; i < waypoints.Count - 1; i++)
        {
            if (waypoints[i] != null && waypoints[i + 1] != null)
                Gizmos.DrawLine(waypoints[i].position, waypoints[i + 1].position);
        }

        Gizmos.color = Color.cyan;
        for (int i = 0; i < maxVisibleRoles; i++)
        {
            Gizmos.DrawWireSphere(GetSlotPositionOnPath(i), 0.15f);
        }
    }
}
