using System.Collections.Generic;
using UnityEngine;

public class TrackSpawner : MonoBehaviour
{
    [Header("Lanes & Rows (Tile_01 spans Z = 0..30)")]
    [SerializeField] private float[] lanePositionsX = { -2f, 0f, 2f };
    [SerializeField] private float[] rowPositionsLocalZ = { 5f, 15f, 25f };

    [Header("Prefabs (auto-loaded from Resources/PromoFix)")]
    [SerializeField] private GameObject[] obstaclePrefabs;
    [SerializeField] private GameObject soulPrefab;
    [SerializeField] private GameObject[] powerUpPrefabs;
    [SerializeField] private GameObject lampPostPrefab;
    [SerializeField] private GameObject rightSide30mPrefab;
    [SerializeField] private GameObject leftSide30mPrefab;

    [Header("Spawn Rules")]
    [Range(0f, 1f)] [SerializeField] private float obstacleChance = 0.85f;
    [Range(0f, 1f)] [SerializeField] private float soulChainChance = 0.92f;
    [Range(0f, 1f)] [SerializeField] private float powerUpChance = 0.22f;
    [SerializeField] private int minChainSouls = 5;
    [SerializeField] private int maxChainSouls = 11;
    [SerializeField] private float soulChainSpacingZ = 1.95f;
    [SerializeField] private float floorSoulHeightY = 0.78f;

    private static Material darkenedCobbleMat;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStaticMat()
    {
        darkenedCobbleMat = null;
    }

    private enum SlotKind
    {
        Empty,
        JumpableLow,
        SlideArch,
        TallBlocker,
        PowerUp
    }

    private struct PlacedHazard
    {
        public int lane;
        public float z;
        public float halfDepthZ;
        public float topY;
        public SlotKind kind;
    }

    private readonly List<PlacedHazard> placedHazards = new List<PlacedHazard>();
    private Transform spawnContainer;
    private bool tilePrepared;

    private void Awake()
    {
        EnsurePrefabsLoaded();
        PrepareTileOnce();

        float playerZ = 30f;
        LaneMovement player = FindAnyObjectByType<LaneMovement>();
        if (player != null) playerZ = player.transform.position.z;

        bool allowObstacles = transform.position.z >= playerZ + 20f;
        Respawn(allowObstacles);
    }

    private void EnsurePrefabsLoaded()
    {
        if (obstaclePrefabs == null || obstaclePrefabs.Length == 0)
        {
            obstaclePrefabs = Resources.LoadAll<GameObject>("PromoFix/Obstacles");
        }

        if (soulPrefab == null)
        {
            soulPrefab = Resources.Load<GameObject>("PromoFix/SoulPickup");
        }

        if (powerUpPrefabs == null || powerUpPrefabs.Length == 0)
        {
            powerUpPrefabs = Resources.LoadAll<GameObject>("PromoFix/PowerUps");
        }

        if (lampPostPrefab == null)
        {
            lampPostPrefab = Resources.Load<GameObject>("PromoFix/LampPost");
        }

        if (rightSide30mPrefab == null)
        {
            rightSide30mPrefab = Resources.Load<GameObject>("PromoFix/Decor/CemeterySide30m_Right");
        }

        if (leftSide30mPrefab == null)
        {
            leftSide30mPrefab = Resources.Load<GameObject>("PromoFix/Decor/CemeterySide30m_Left");
        }
    }

    private void PrepareTileOnce()
    {
        if (tilePrepared) return;
        tilePrepared = true;

        // 1. Clean 100% of static lane objects — INCLUDING the rogue "pine" tree that was nested INSIDE "Roads"!
        string[] lanes = { "Lane_1", "Lane_2", "Lane_3" };
        for (int i = 0; i < lanes.Length; i++)
        {
            Transform lane = transform.Find(lanes[i]);
            if (lane == null) continue;

            foreach (Transform child in lane)
            {
                if (!child.name.StartsWith("Roads"))
                {
                    child.gameObject.SetActive(false);
                }
                else
                {
                    // Inside "Roads": keep ONLY actual "road" cobblestone pieces (kills rogue "pine" at Z=27!)
                    foreach (Transform roadPiece in child)
                    {
                        if (!roadPiece.name.StartsWith("road", System.StringComparison.OrdinalIgnoreCase))
                        {
                            roadPiece.gameObject.SetActive(false);
                        }
                    }

                    DarkenRoadRubble(child);
                }
            }
        }

        Transform rootCrypt = transform.Find("Crypt");
        if (rootCrypt != null) rootCrypt.gameObject.SetActive(false);

        Transform rootObstacles = transform.Find("Obstacles");
        if (rootObstacles != null) rootObstacles.gameObject.SetActive(false);

        // Disable any remaining non-Ground colliders on the base tile so nothing can physically push or gloss CharacterController
        foreach (Collider col in GetComponentsInChildren<Collider>(true))
        {
            if (col.gameObject.name != "Ground")
            {
                col.enabled = false;
            }
        }

        foreach (Transform t in GetComponentsInChildren<Transform>(true))
        {
            if (t != transform && t.CompareTag("Obstacle"))
            {
                t.tag = "Untagged";
            }
        }

        // 2. Dark cemetery earth foundation
        if (transform.Find("CemeteryGroundSkirt") == null)
        {
            GameObject skirt = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Destroy(skirt.GetComponent<Collider>());
            skirt.name = "CemeteryGroundSkirt";
            skirt.transform.SetParent(transform, false);
            skirt.transform.localPosition = new Vector3(0f, -0.04f, 15f);
            skirt.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            skirt.transform.localScale = new Vector3(75f, 30.2f, 1f);

            Shader lit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            Material earthMat = new Material(lit);
            earthMat.color = new Color(0.05f, 0.07f, 0.12f, 1f);
            earthMat.SetColor("_BaseColor", new Color(0.05f, 0.07f, 0.12f, 1f));
            earthMat.SetFloat("_Smoothness", 0.06f);
            skirt.GetComponent<Renderer>().material = earthMat;
        }

        // 3. Seamless 30m straight iron fences + cemetery trees/crypts along both borders
        if (transform.Find("CemeteryBorderRoot") == null)
        {
            GameObject borderRoot = new GameObject("CemeteryBorderRoot");
            borderRoot.transform.SetParent(transform, false);

            if (rightSide30mPrefab != null)
            {
                GameObject rightSide = Instantiate(rightSide30mPrefab, borderRoot.transform);
                rightSide.transform.localPosition = new Vector3(3.45f, 0f, 0f);
                rightSide.transform.localRotation = Quaternion.identity;
            }

            if (leftSide30mPrefab != null)
            {
                GameObject leftSide = Instantiate(leftSide30mPrefab, borderRoot.transform);
                leftSide.transform.localPosition = new Vector3(-3.45f, 0f, 0f);
                leftSide.transform.localRotation = Quaternion.identity;
            }
        }

        // 4. Grounded streetlamps
        if (lampPostPrefab != null && transform.Find("TileLamp_0") == null)
        {
            for (int i = 0; i < 2; i++)
            {
                float side = (i == 0) ? -3.35f : 3.35f;
                float zPos = (i == 0) ? 8.5f : 21.5f;
                GameObject lamp = Instantiate(lampPostPrefab, transform);
                lamp.name = $"TileLamp_{i}";
                lamp.transform.localPosition = new Vector3(side, 0f, zPos);
                lamp.transform.localRotation = Quaternion.Euler(0f, side < 0f ? 0f : 180f, 0f);
            }
        }
    }

    private static void DarkenRoadRubble(Transform roadsParent)
    {
        foreach (Renderer r in roadsParent.GetComponentsInChildren<Renderer>())
        {
            if (darkenedCobbleMat == null && r.sharedMaterial != null)
            {
                darkenedCobbleMat = new Material(r.sharedMaterial);
                Color coolDarkSlate = new Color(0.28f, 0.33f, 0.46f, 1f);
                darkenedCobbleMat.color = coolDarkSlate;
                if (darkenedCobbleMat.HasProperty("_BaseColor"))
                {
                    darkenedCobbleMat.SetColor("_BaseColor", coolDarkSlate);
                }
            }

            if (darkenedCobbleMat != null)
            {
                r.sharedMaterial = darkenedCobbleMat;
            }
        }
    }

    public void ClearSpawned()
    {
        placedHazards.Clear();

        for (int i = transform.childCount - 1; i >= 0; i--)
        {
            Transform child = transform.GetChild(i);
            if (child.name == "RuntimeSpawnContainer")
            {
                child.name = "RuntimeSpawnContainer_Disposed";
                child.gameObject.SetActive(false);
                Destroy(child.gameObject);
            }
        }

        GameObject fresh = new GameObject("RuntimeSpawnContainer");
        fresh.transform.SetParent(transform, false);
        spawnContainer = fresh.transform;
    }

    public void Respawn(bool allowObstacles = true)
    {
        EnsurePrefabsLoaded();
        ClearSpawned();

        if (lanePositionsX == null || lanePositionsX.Length == 0)
        {
            lanePositionsX = new[] { -2f, 0f, 2f };
        }

        if (rowPositionsLocalZ == null || rowPositionsLocalZ.Length == 0)
        {
            rowPositionsLocalZ = new[] { 5f, 15f, 25f };
        }

        bool spawnedPowerUpThisTile = false;
        int prevSafeLane = Random.Range(0, lanePositionsX.Length);
        int[] safeLanePerRow = new int[rowPositionsLocalZ.Length];

        // 1. Place Obstacles & Power-Ups first and record exact 3D bounds of EVERY placed object!
        for (int row = 0; row < rowPositionsLocalZ.Length; row++)
        {
            float rowZ = rowPositionsLocalZ[row];

            int safeLane = Mathf.Clamp(prevSafeLane + Random.Range(-1, 2), 0, lanePositionsX.Length - 1);
            prevSafeLane = safeLane;
            safeLanePerRow[row] = safeLane;

            if (allowObstacles && obstaclePrefabs != null && obstaclePrefabs.Length > 0 && Random.value <= obstacleChance)
            {
                for (int lane = 0; lane < lanePositionsX.Length; lane++)
                {
                    if (lane == safeLane) continue;

                    if (Random.value <= 0.65f)
                    {
                        GameObject prefab = obstaclePrefabs[Random.Range(0, obstaclePrefabs.Length)];
                        if (prefab == null) continue;

                        GameObject obstacle = Instantiate(prefab, spawnContainer);
                        obstacle.transform.localPosition = new Vector3(lanePositionsX[lane], 0f, rowZ);
                        obstacle.transform.localRotation = Quaternion.identity;

                        MeasureLocalVisualBounds(obstacle, out float topY, out float halfDepthZ);

                        SlotKind kind;
                        if (prefab.name.Contains("HighBeam"))
                        {
                            kind = SlotKind.SlideArch;
                        }
                        else if (prefab.name.Contains("Tall") || prefab.name.Contains("Obelisk") || prefab.name.Contains("Crypt"))
                        {
                            kind = SlotKind.TallBlocker;
                        }
                        else
                        {
                            kind = SlotKind.JumpableLow;
                        }

                        placedHazards.Add(new PlacedHazard
                        {
                            lane = lane,
                            z = rowZ,
                            halfDepthZ = Mathf.Max(0.85f, halfDepthZ),
                            topY = topY,
                            kind = kind
                        });
                    }
                }
            }

            if (allowObstacles && !spawnedPowerUpThisTile && powerUpPrefabs != null && powerUpPrefabs.Length > 0 && Random.value <= powerUpChance)
            {
                GameObject pPrefab = powerUpPrefabs[Random.Range(0, powerUpPrefabs.Length)];
                if (pPrefab != null)
                {
                    GameObject powerUp = Instantiate(pPrefab, spawnContainer);
                    Vector3 pPos = new Vector3(lanePositionsX[safeLane], 1.15f, rowZ);
                    if (powerUp.TryGetComponent<PowerUpPickup>(out var pickupComp))
                    {
                        pickupComp.SetBaseLocalPosition(pPos);
                    }
                    else
                    {
                        powerUp.transform.localPosition = pPos;
                    }

                    placedHazards.Add(new PlacedHazard
                    {
                        lane = safeLane,
                        z = rowZ,
                        halfDepthZ = 1.6f,
                        topY = 2.0f,
                        kind = SlotKind.PowerUp
                    });
                    spawnedPowerUpThisTile = true;
                }
            }
        }

        // 2. Spawn LONG, RANDOMIZED CHAINS OF SOULS (5 to 11 souls!) that snake down a lane (or weave along the safe path),
        //    checking EVERY individual soul against placedHazards so:
        //    - Empty ground -> floor height (0.78m)
        //    - SlideArch -> low slide height (0.46m)
        //    - JumpableLow -> smooth high jump parabola strictly above measured topY (+0.65..+1.05m)
        //    - TallBlocker / PowerUp -> smoothly shifts to the safe lane (ZERO clipping ever!)
        if (soulPrefab != null && Random.value <= soulChainChance)
        {
            SpawnLongRandomSoulChain(safeLanePerRow);
        }
    }

    private void SpawnLongRandomSoulChain(int[] safeLanePerRow)
    {
        int chainCount = Random.Range(minChainSouls, maxChainSouls + 1);
        float maxStartZ = Mathf.Max(2.5f, 28.0f - chainCount * soulChainSpacingZ);
        float startZ = Random.Range(2.0f, maxStartZ);

        // 65% chance: dedicated single-lane chain (can jump over low obstacles & slide under gates in that lane!);
        // 35% chance: flowing safe-path river following the open lanes
        bool followSingleLane = Random.value <= 0.65f;
        int chosenLane = Random.Range(0, lanePositionsX.Length);

        for (int i = 0; i < chainCount; i++)
        {
            float z = startZ + i * soulChainSpacingZ;
            if (z > 28.5f) break;

            int rowIdx = z < 10f ? 0 : (z < 20f ? 1 : 2);
            int lane = followSingleLane ? chosenLane : safeLanePerRow[Mathf.Clamp(rowIdx, 0, safeLanePerRow.Length - 1)];

            // Check if this exact (lane, z) overlaps or approaches any placed obstacle/power-up!
            if (!TryResolveSafeSoulHeight(lane, z, out float y))
            {
                // Blocked by a TallBlocker (Crypt/Obelisk) or PowerUp -> switch chain cleanly into this row's safe lane!
                lane = safeLanePerRow[Mathf.Clamp(rowIdx, 0, safeLanePerRow.Length - 1)];
                chosenLane = lane;
                if (!TryResolveSafeSoulHeight(lane, z, out y))
                {
                    continue;
                }
            }

            SpawnSoulAt(new Vector3(lanePositionsX[lane], y, z));
        }
    }

    private bool TryResolveSafeSoulHeight(int lane, float z, out float resolvedY)
    {
        resolvedY = floorSoulHeightY;

        for (int i = 0; i < placedHazards.Count; i++)
        {
            PlacedHazard h = placedHazards[i];
            if (h.lane != lane) continue;

            float dz = Mathf.Abs(z - h.z);
            float clearanceZoneZ = h.halfDepthZ + 1.85f;
            if (dz > clearanceZoneZ) continue;

            switch (h.kind)
            {
                case SlotKind.TallBlocker:
                case SlotKind.PowerUp:
                    // Never spawn a soul through or near a tall mausoleum/obelisk or power-up!
                    return false;

                case SlotKind.SlideArch:
                    // Duck souls cleanly down onto the floor underneath the overhead arch beam!
                    resolvedY = 0.46f;
                    return true;

                case SlotKind.JumpableLow:
                    // Smooth parabolic jump arc strictly above the obstacle's measured top mesh!
                    float u = Mathf.Clamp01(dz / clearanceZoneZ); // 0 at obstacle center -> 1 at outer edge
                    float arc = 1f - u * u;
                    float minSafeOverMesh = h.topY + 0.55f;
                    float peakY = Mathf.Max(2.40f, h.topY + 1.05f);
                    resolvedY = Mathf.Max(dz <= h.halfDepthZ + 0.55f ? minSafeOverMesh : floorSoulHeightY,
                                          Mathf.Lerp(floorSoulHeightY, peakY, arc));
                    return true;
            }
        }

        return true;
    }

    private void MeasureLocalVisualBounds(GameObject obj, out float maxTopY, out float halfDepthZ)
    {
        maxTopY = 0.85f;
        float minZ = float.MaxValue;
        float maxZ = float.MinValue;
        bool any = false;

        foreach (Renderer r in obj.GetComponentsInChildren<Renderer>())
        {
            Vector3 localMin = transform.InverseTransformPoint(r.bounds.min);
            Vector3 localMax = transform.InverseTransformPoint(r.bounds.max);
            float top = Mathf.Max(localMin.y, localMax.y);
            if (top > maxTopY) maxTopY = top;
            minZ = Mathf.Min(minZ, Mathf.Min(localMin.z, localMax.z));
            maxZ = Mathf.Max(maxZ, Mathf.Max(localMin.z, localMax.z));
            any = true;
        }

        halfDepthZ = any ? Mathf.Max(0.75f, (maxZ - minZ) * 0.5f) : 0.85f;
    }

    private void SpawnSoulAt(Vector3 localPos)
    {
        GameObject soul = Instantiate(soulPrefab, spawnContainer);
        if (soul.TryGetComponent<SoulCollectible>(out var sc))
        {
            sc.SetBaseLocalPosition(localPos);
        }
        else
        {
            soul.transform.localPosition = localPos;
        }
    }
}
