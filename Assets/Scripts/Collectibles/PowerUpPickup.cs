using UnityEngine;

public enum PowerUpType
{
    SoulMagnet,
    SpeedBoost,
    GhostlyShield
}

public class PowerUpPickup : MonoBehaviour
{
    [SerializeField] private PowerUpType powerUpType = PowerUpType.SoulMagnet;
    [SerializeField] private float bobAmplitude = 0.22f;
    [SerializeField] private float rotateSpeed = 125f;

    private Vector3 baseLocalPos;
    private bool basePosInitialized;
    private bool collected;

    public void Configure(PowerUpType type)
    {
        powerUpType = type;
    }

    public void SetBaseLocalPosition(Vector3 localPos)
    {
        transform.localPosition = localPos;
        baseLocalPos = localPos;
        basePosInitialized = true;
    }

    private void Start()
    {
        if (!basePosInitialized)
        {
            baseLocalPos = transform.localPosition;
            basePosInitialized = true;
        }
    }

    private void OnEnable()
    {
        collected = false;
    }

    private void Update()
    {
        if (collected) return;

        if (!basePosInitialized)
        {
            baseLocalPos = transform.localPosition;
            basePosInitialized = true;
        }

        float offsetY = Mathf.Sin(Time.time * 3.5f + baseLocalPos.z) * bobAmplitude;
        transform.localPosition = baseLocalPos + Vector3.up * offsetY;
        transform.Rotate(Vector3.up, rotateSpeed * Time.deltaTime, Space.World);
    }

    private void OnTriggerEnter(Collider other)
    {
        if (collected) return;
        if (GameManager.Instance != null && !GameManager.Instance.IsRunning) return;

        if (!other.CompareTag("Player") && other.GetComponent<LaneMovement>() == null)
        {
            return;
        }

        collected = true;

        if (GameManager.Instance != null)
        {
            switch (powerUpType)
            {
                case PowerUpType.SoulMagnet:
                    GameManager.Instance.ActivateSoulMagnet();
                    break;
                case PowerUpType.SpeedBoost:
                    GameManager.Instance.ActivateSpeedBoost();
                    break;
                case PowerUpType.GhostlyShield:
                    GameManager.Instance.ActivateGhostlyShield();
                    break;
            }
        }

        Destroy(gameObject);
    }
}
