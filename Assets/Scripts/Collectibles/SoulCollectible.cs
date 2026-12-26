using UnityEngine;

public class SoulCollectible : MonoBehaviour
{
    [SerializeField] private int soulValue = 1;
    [SerializeField] private float bobAmplitude = 0.18f;
    [SerializeField] private float bobFrequency = 3.4f;
    [SerializeField] private float rotateSpeed = 100f;
    [SerializeField] private float pullSpeed = 24f;
    [SerializeField] private float collectDistance = 0.85f;
    [SerializeField] private float magnetPullRadius = 17f;
    [SerializeField] private bool destroyOnCollect = true;

    private Vector3 baseLocalPos;
    private bool basePosInitialized;
    private Transform pullTarget;
    private LaneMovement cachedPlayer;
    private bool isPulling;
    private bool collected;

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
        isPulling = false;
        pullTarget = null;
    }

    private void Update()
    {
        if (collected) return;

        if (!basePosInitialized)
        {
            baseLocalPos = transform.localPosition;
            basePosInitialized = true;
        }

        // Soul Magnet pulls souls across all 3 lanes straight into the Watchman's lantern
        if (!isPulling && GameManager.Instance != null && GameManager.Instance.IsRunning && GameManager.Instance.IsMagnetActive)
        {
            if (cachedPlayer == null) cachedPlayer = FindAnyObjectByType<LaneMovement>();

            if (cachedPlayer != null && Vector3.Distance(transform.position, cachedPlayer.transform.position) <= magnetPullRadius)
            {
                isPulling = true;
                pullTarget = cachedPlayer.transform;
            }
        }

        if (isPulling && pullTarget != null)
        {
            Vector3 targetPos = pullTarget.position + Vector3.up * 1.15f;
            transform.position = Vector3.MoveTowards(transform.position, targetPos, pullSpeed * Time.deltaTime);
            transform.localScale = Vector3.Lerp(transform.localScale, Vector3.one * 0.18f, 12f * Time.deltaTime);

            if (Vector3.Distance(transform.position, targetPos) <= collectDistance)
            {
                FinishCollect();
            }
            return;
        }

        float offsetY = Mathf.Sin(Time.time * bobFrequency + baseLocalPos.z * 0.4f + baseLocalPos.x) * bobAmplitude;
        transform.localPosition = baseLocalPos + Vector3.up * offsetY;
        transform.Rotate(Vector3.up, rotateSpeed * Time.deltaTime, Space.World);
    }

    private void OnTriggerEnter(Collider other)
    {
        if (collected || isPulling) return;

        if (GameManager.Instance != null && !GameManager.Instance.IsRunning) return;

        if (!other.CompareTag("Player") && other.GetComponent<LaneMovement>() == null)
        {
            return;
        }

        isPulling = true;
        pullTarget = other.transform;
    }

    private void FinishCollect()
    {
        if (collected) return;
        collected = true;

        if (GameManager.Instance != null)
        {
            GameManager.Instance.AddSoul(soulValue);
        }

        if (destroyOnCollect) Destroy(gameObject);
        else gameObject.SetActive(false);
    }
}
