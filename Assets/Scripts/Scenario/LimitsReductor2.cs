using UnityEngine;

public class LimitsReductor2 : MonoBehaviour
{
    [SerializeField] private float xMovLimitLow;
    [SerializeField] private float xMovLimitHigh;
    [SerializeField] private float yMovLimitLow;
    [SerializeField] private float yMovLimitHigh;

    private void OnTriggerEnter(Collider other)
    {
        if (other.TryGetComponent(out ShipMovementController ship)) ship.ChangeLimits(xMovLimitLow, xMovLimitHigh, yMovLimitLow, yMovLimitHigh);
    }
}
