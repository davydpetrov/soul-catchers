using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public class PlayerCollision : MonoBehaviour
{
    [SerializeField] private string obstacleTag = "Obstacle";
    [SerializeField] private bool hasGhostlyShield;
    [SerializeField] private float shieldInvulnerabilitySeconds = 1.25f;

    private float invulnerableUntil;
    private GameObject shieldRig;
    private Transform shieldOrbit;
    private LaneMovement laneMovement;
    private readonly Collider[] hitBuffer = new Collider[16];

    public bool HasGhostlyShield => hasGhostlyShield;

    private void Awake()
    {
        laneMovement = GetComponent<LaneMovement>();
    }

    private void Update()
    {
        if (shieldOrbit != null && shieldRig != null && shieldRig.activeSelf)
        {
            shieldOrbit.Rotate(Vector3.up, 135f * Time.deltaTime, Space.Self);
        }

        CheckObstacleOverlap();
    }

    private void CheckObstacleOverlap()
    {
        if (GameManager.Instance != null && !GameManager.Instance.IsRunning)
        {
            return;
        }

        if (Time.time < invulnerableUntil)
        {
            return;
        }

        if (laneMovement == null) laneMovement = GetComponent<LaneMovement>();
        bool sliding = laneMovement != null && laneMovement.IsSliding;
        bool jumpingOrLandingGrace = laneMovement != null && laneMovement.HasJumpClearance;

        // Instant airborne + landing-grace foot clearance (+0.62m) so jumping over 0.42m low obstacles NEVER triggers a false Game Over!
        // Standing topY = 1.85m hits the raised 1.70..2.24m HighBeam arch squarely, while sliding topY = 0.68m clears by >1.0m with zero hat clip!
        float bottomY = jumpingOrLandingGrace ? 0.62f : (sliding ? 0.08f : 0.14f);
        float topY = sliding ? 0.68f : 1.85f;
        float height = Mathf.Max(0.25f, topY - bottomY);

        Vector3 center = transform.position + new Vector3(0f, bottomY + height * 0.5f, 0f);
        Vector3 halfExtents = new Vector3(0.22f, height * 0.5f, 0.18f);

        int count = Physics.OverlapBoxNonAlloc(center, halfExtents, hitBuffer, Quaternion.identity, ~0, QueryTriggerInteraction.Collide);
        for (int i = 0; i < count; i++)
        {
            Collider col = hitBuffer[i];
            if (col == null || col.gameObject == gameObject) continue;

            if (col.CompareTag(obstacleTag) || (col.transform.parent != null && col.transform.parent.CompareTag(obstacleTag)))
            {
                GameObject obstacleObj = col.CompareTag(obstacleTag) ? col.gameObject : col.transform.parent.gameObject;
                HandleObstacleHit(obstacleObj);
                return;
            }
        }
    }

    private void HandleObstacleHit(GameObject obstacleObj)
    {
        if (GameManager.Instance != null && GameManager.Instance.IsSpeedBoostActive)
        {
            SpawnSmashRubble(obstacleObj);
            obstacleObj.SetActive(false);
            GameManager.Instance.PlayRockBashSmash();
            return;
        }

        if (hasGhostlyShield)
        {
            hasGhostlyShield = false;
            EnsureShieldVisual(false);
            invulnerableUntil = Time.time + shieldInvulnerabilitySeconds;
            SpawnSmashRubble(obstacleObj);
            obstacleObj.SetActive(false);
            if (GameManager.Instance != null)
            {
                GameManager.Instance.ShowToast("ПРИМАРНИЙ ЩИТ ПОГЛИНУВ УДАР!", 1.8f);
                GameManager.Instance.PlayRockBashSmash();
                GameManager.Instance.PlayShieldBreakSfx();
            }
            return;
        }

        // Determine contextual crash animation based on what obstacle we hit!
        string obsName = obstacleObj.name;
        CrashKind crashKind;
        if (obsName.Contains("HighBeam"))
        {
            crashKind = CrashKind.HeadBonkBackward;
        }
        else if (obsName.Contains("Crypt") || obsName.Contains("Tall") || obsName.Contains("Obelisk") || obsName.Contains("Tree") || obsName.Contains("pine"))
        {
            crashKind = CrashKind.BodySlamBackward;
        }
        else
        {
            crashKind = CrashKind.TrippedForward;
        }

        if (GameManager.Instance != null)
        {
            GameManager.Instance.TriggerGameOver(crashKind);
        }
    }

    public void GrantGhostlyShield()
    {
        hasGhostlyShield = true;
        EnsureShieldVisual(true);
    }

    private void EnsureShieldVisual(bool visible)
    {
        if (shieldRig == null && visible)
        {
            shieldRig = new GameObject("GhostlyShield_OrbitRig");
            shieldRig.transform.SetParent(transform, false);
            shieldRig.transform.localPosition = new Vector3(0f, 1.0f, 0f);

            GameObject orbitHolder = new GameObject("OrbitingGuardians");
            orbitHolder.transform.SetParent(shieldRig.transform, false);
            shieldOrbit = orbitHolder.transform;

            GameObject soulTemplate = Resources.Load<GameObject>("PromoFix/SoulPickup");
            for (int i = 0; i < 3; i++)
            {
                float angle = i * (Mathf.PI * 2f / 3f);
                GameObject wisp;
                if (soulTemplate != null)
                {
                    wisp = Instantiate(soulTemplate, shieldOrbit);
                    if (wisp.TryGetComponent<SoulCollectible>(out var sc)) Destroy(sc);
                    if (wisp.TryGetComponent<Collider>(out var col)) Destroy(col);
                    foreach (Light l in wisp.GetComponentsInChildren<Light>()) Destroy(l);
                    wisp.transform.localScale = Vector3.one * 0.38f;
                }
                else
                {
                    wisp = new GameObject($"Wisp_{i}");
                    wisp.transform.SetParent(shieldOrbit, false);
                }

                wisp.name = $"GuardianSpirit_{i}";
                wisp.transform.localPosition = new Vector3(Mathf.Cos(angle) * 0.82f, 0f, Mathf.Sin(angle) * 0.82f);
                wisp.transform.localRotation = Quaternion.Euler(0f, -angle * Mathf.Rad2Deg, 0f);
            }
        }

        if (shieldRig != null)
        {
            shieldRig.SetActive(visible);
        }
    }

    private static void SpawnSmashRubble(GameObject obstacleObj)
    {
        if (obstacleObj == null) return;

        Material chunkMat = null;
        Renderer firstRenderer = obstacleObj.GetComponentInChildren<Renderer>();
        if (firstRenderer != null) chunkMat = firstRenderer.sharedMaterial;

        Vector3 origin = obstacleObj.transform.position + Vector3.up * 0.65f;
        for (int i = 0; i < 7; i++)
        {
            GameObject chunk = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(chunk.GetComponent<Collider>());
            chunk.name = "SmashRubbleChunk";
            chunk.transform.position = origin + Random.insideUnitSphere * 0.35f;
            chunk.transform.rotation = Random.rotation;
            chunk.transform.localScale = new Vector3(
                Random.Range(0.14f, 0.30f),
                Random.Range(0.12f, 0.26f),
                Random.Range(0.14f, 0.30f));

            if (chunkMat != null)
            {
                chunk.GetComponent<Renderer>().sharedMaterial = chunkMat;
            }

            SmashRubbleChunk mover = chunk.AddComponent<SmashRubbleChunk>();
            mover.Initialize(new Vector3(
                Random.Range(-4.8f, 4.8f),
                Random.Range(3.5f, 7.2f),
                Random.Range(4.0f, 9.5f)));
        }
    }
}

public class SmashRubbleChunk : MonoBehaviour
{
    private Vector3 velocity;
    private Vector3 angularVelocity;
    private float life;

    public void Initialize(Vector3 initialVelocity)
    {
        velocity = initialVelocity;
        angularVelocity = new Vector3(
            Random.Range(-540f, 540f),
            Random.Range(-540f, 540f),
            Random.Range(-540f, 540f));
    }

    private void Update()
    {
        float dt = Time.deltaTime;
        life += dt;
        if (life >= 0.62f)
        {
            Destroy(gameObject);
            return;
        }

        velocity.y -= 22f * dt;
        transform.position += velocity * dt;
        transform.Rotate(angularVelocity * dt, Space.Self);
        transform.localScale *= (1f - 1.1f * dt);
    }
}
