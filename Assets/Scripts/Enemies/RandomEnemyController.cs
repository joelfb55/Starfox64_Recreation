using System.Collections.Generic;
using UnityEngine;

public class RandomEnemyController : MonoBehaviour
{
    [Header("Segments")]
    [SerializeField] private List<Transform> segments = new List<Transform>();
    [SerializeField] private float spacing = 3f;

    [Header("Snake size")]
    [SerializeField] private float[] shipCountWeights = { 50f, 25f, 15f, 7f, 3f };
    [SerializeField] private Transform shipPrefab;

    [Header("Movimiento")]
    [SerializeField] private float speed = 20f;
    [SerializeField] private float turnSpeed = 150f;      
    [SerializeField] private float maxDirectionStep = 45f;  
    [SerializeField] private float changesPerSecond = 1.5f; 

    [Header("Area")]
    [SerializeField] private Vector2 minBounds = new Vector2(-100f, 0f);
    [SerializeField] private Vector2 maxBounds = new Vector2(100f, 100f);
    [SerializeField] private float borderMargin = 30f;
    [SerializeField] private float borderChangesPerSecond = 8f;
    [SerializeField] private float borderSteerSpeed = 250f; 

   
    private float[] fixedZ;
    private Quaternion[] fixedRotation;

    private Vector3 headPosition;

    private float angle;
    private float targetAngle;

   
    private readonly List<Vector3> trail = new List<Vector3>();

    private void Start()
    {
        if (segments.Count == 0)
        {
            foreach (Transform child in transform)
                segments.Add(child);
        }

        if (segments.Count == 0 && shipPrefab != null)
            segments.Add(Instantiate(shipPrefab, transform.position, Quaternion.identity, transform));

        if (segments.Count == 0)
        {
            enabled = false;
            return;
        }

        ResizeSnake();

        fixedZ = new float[segments.Count];
        fixedRotation = new Quaternion[segments.Count];

        for (int i = 0; i < segments.Count; i++)
        {
            fixedZ[i] = segments[i].position.z;
            fixedRotation[i] = segments[i].rotation;

   
            foreach (Rigidbody body in segments[i].GetComponentsInChildren<Rigidbody>())
                body.isKinematic = true;
        }

        angle = targetAngle = Random.Range(0f, 360f);

        headPosition = ClampToArea(Flat(segments[0].position));


        Vector3 back = -AngleToDirection(angle);
        float length = spacing * (segments.Count - 1);
        trail.Add(headPosition);
        trail.Add(headPosition + back * (length + spacing));

        MoveShips();
    }


    private int PickShipCount()
    {
        float total = 0f;
        foreach (float w in shipCountWeights)
            total += Mathf.Max(0f, w);

        if (total <= 0f) return Mathf.Max(1, segments.Count); 

        float roll = Random.value * total;
        for (int i = 0; i < shipCountWeights.Length; i++)
        {
            roll -= Mathf.Max(0f, shipCountWeights[i]);
            if (roll <= 0f) return i + 1;
        }
        return shipCountWeights.Length;
    }

    private void ResizeSnake()
    {
        int count = PickShipCount();

  
        while (segments.Count > count)
        {
            int last = segments.Count - 1;
            Destroy(segments[last].gameObject);
            segments.RemoveAt(last);
        }


        Transform template = shipPrefab != null ? shipPrefab : segments[0];
        while (segments.Count < count)
        {
            Transform tail = segments[segments.Count - 1];
            Transform copy = Instantiate(template, tail.position, tail.rotation, transform);
            copy.name = "Ship " + (segments.Count + 1);
            segments.Add(copy);
        }
    }

    private void Update()
    {
        if (!AnyShipAlive())
        {
            Destroy(gameObject);
            enabled = false;
            return;
        }

        MoveHead(Time.deltaTime);
        MoveShips();
    }

    private void LateUpdate()
    {
        for (int i = 0; i < segments.Count; i++)
        {
            if (segments[i] == null) continue;

            Vector3 p = segments[i].position;
            p.z = fixedZ[i];
            segments[i].SetPositionAndRotation(p, fixedRotation[i]);
        }
    }

    private void MoveHead(float dt)
    {
        Vector3 pos = headPosition;
        Vector3 dir = AngleToDirection(angle);


        Vector2 push = new Vector2(
            Proximity(pos.x - minBounds.x) - Proximity(maxBounds.x - pos.x),
            Proximity(pos.y - minBounds.y) - Proximity(maxBounds.y - pos.y));

        float danger = Mathf.Clamp01(push.magnitude);
        bool approaching = push.x * dir.x < 0f || push.y * dir.y < 0f;
        float inwardAngle = Mathf.Atan2(push.y, push.x) * Mathf.Rad2Deg;

        if (!approaching) danger = 0f;


        float rate = Mathf.Lerp(changesPerSecond, borderChangesPerSecond, danger);
        if (Random.value < 1f - Mathf.Exp(-rate * dt))
        {
            float step = Random.Range(0f, maxDirectionStep);


            if (Random.value < danger)
                targetAngle = Mathf.MoveTowardsAngle(targetAngle, inwardAngle, step);
            else
                targetAngle += Random.value < 0.5f ? -step : step;
        }


        if (danger > 0f)
            targetAngle = Mathf.MoveTowardsAngle(targetAngle, inwardAngle, borderSteerSpeed * danger * dt);


        targetAngle = angle + Mathf.Clamp(Mathf.DeltaAngle(angle, targetAngle), -90f, 90f);

        angle = Mathf.MoveTowardsAngle(angle, targetAngle, turnSpeed * dt);
        dir = AngleToDirection(angle);

  
        headPosition = ClampToArea(pos + dir * speed * dt);

        if (Vector3.Distance(headPosition, trail[0]) > 0.05f)
            trail.Insert(0, headPosition);
    }

    private void MoveShips()
    {
        PlaceShip(0, headPosition);

        Vector3 previous = headPosition;
        float travelled = 0f;
        int next = 1;

        for (int i = 0; i < trail.Count && next < segments.Count; i++)
        {
            Vector3 point = trail[i];
            float length = Vector3.Distance(previous, point);

            while (next < segments.Count && length > 0f && travelled + length >= spacing * next)
            {
                float t = (spacing * next - travelled) / length;
                PlaceShip(next, Vector3.Lerp(previous, point, t));
                next++;
            }

            travelled += length;
            previous = point;


            if (next >= segments.Count && i + 1 < trail.Count)
                trail.RemoveRange(i + 1, trail.Count - i - 1);
        }
    }

    private void PlaceShip(int index, Vector3 position)
    {
        if (segments[index] == null) return;

        position.z = fixedZ[index]; 
        segments[index].position = position;
    }

    private bool AnyShipAlive()
    {
        foreach (Transform ship in segments)
        {
            if (ship != null) return true;
        }
        return false;
    }

    private float Proximity(float distance)
    {
        return 1f - Mathf.Clamp01(distance / borderMargin);
    }

    private Vector3 ClampToArea(Vector3 p)
    {
        p.x = Mathf.Clamp(p.x, minBounds.x, maxBounds.x);
        p.y = Mathf.Clamp(p.y, minBounds.y, maxBounds.y);
        return p;
    }

    private static Vector3 AngleToDirection(float degrees)
    {
        float rad = degrees * Mathf.Deg2Rad;
        return new Vector3(Mathf.Cos(rad), Mathf.Sin(rad), 0f);
    }

    private static Vector3 Flat(Vector3 p)
    {
        return new Vector3(p.x, p.y, 0f);
    }

    private void OnDrawGizmosSelected()
    {
        Vector3 center = (Vector3)(minBounds + maxBounds) * 0.5f;
        Vector3 size = maxBounds - minBounds;

        Gizmos.color = Color.red;
        Gizmos.DrawWireCube(center, size);

        Gizmos.color = Color.yellow;
        Gizmos.DrawWireCube(center, size - new Vector3(borderMargin, borderMargin, 0f) * 2f);
    }
}