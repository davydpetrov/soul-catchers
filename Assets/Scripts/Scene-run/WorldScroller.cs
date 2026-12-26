using System;
using System.Collections.Generic;
using UnityEngine;

public class WorldScroller : MonoBehaviour
{
    [Header("Tiles & Movement")]
    [Tooltip("Tiles ordered from nearest to farthest along Z. Auto-populated if left empty.")]
    [SerializeField] private List<Transform> tiles = new List<Transform>();

    [Tooltip("World scroll speed towards the player in units per second.")]
    [SerializeField] private float scrollSpeed = 10.5f;

    [Tooltip("Length of a single tile along the Z axis. Auto-detected if set to 0.")]
    [SerializeField] private float tileLength = 0f;

    [Tooltip("Z threshold behind the player at which a tile wraps to the front.")]
    [SerializeField] private float despawnZ = -15f;

    [Header("Speed Scaling (Continuous + Every-Minute Boost)")]
    [SerializeField] private bool increaseSpeedOverTime = true;
    [SerializeField] private float speedAcceleration = 0.18f;
    [SerializeField] private float minuteSpeedStep = 2.5f;
    [SerializeField] private float maxScrollSpeed = 28f;

    private float baseScrollSpeed = 10.5f;
    private float baseRunTime;
    private int lastSpeedUpMinute;
    private float speedBoostMultiplier = 1f;
    private float speedBoostRemaining;

    public event Action<int> OnMinuteSpeedUp;

    public float BaseSpeed => baseScrollSpeed;
    public float CurrentSpeed => scrollSpeed * speedBoostMultiplier;
    public float MaxSpeed => maxScrollSpeed;
    public float SpeedNormalized => Mathf.InverseLerp(baseScrollSpeed, maxScrollSpeed, CurrentSpeed);
    public float TileLength => tileLength;
    public IReadOnlyList<Transform> Tiles => tiles;
    public bool IsSpeedBoostActive => speedBoostRemaining > 0f;
    public float SpeedBoostRemaining => speedBoostRemaining;

    private void Awake()
    {
        if (tiles == null || tiles.Count == 0)
        {
            foreach (Transform child in transform)
            {
                if (child.name.StartsWith("Tile"))
                {
                    tiles.Add(child);
                }
            }
        }

        tiles.RemoveAll(t => t == null);
        tiles.Sort((a, b) => a.position.z.CompareTo(b.position.z));

        if (tileLength <= 0f && tiles.Count > 0)
        {
            tileLength = DetectTileLength(tiles[0]);
        }

        baseScrollSpeed = Mathf.Max(1f, scrollSpeed);
    }

    public void ConfigureRunnerPacing(float startSpeed, float accelPerSec, float minuteStep, float maxSpeed, float wrapDespawnZ)
    {
        scrollSpeed = startSpeed;
        baseScrollSpeed = startSpeed;
        increaseSpeedOverTime = true;
        speedAcceleration = accelPerSec;
        minuteSpeedStep = minuteStep;
        maxScrollSpeed = maxSpeed;
        despawnZ = wrapDespawnZ;
    }

    public void EnsureTileCount(int targetCount, float firstTileStartZ = -30f)
    {
        tiles.RemoveAll(t => t == null);
        if (tiles.Count == 0) return;

        if (tileLength <= 0f)
        {
            tileLength = DetectTileLength(tiles[0]);
        }

        Transform template = tiles[0];
        while (tiles.Count < targetCount)
        {
            GameObject clone = Instantiate(template.gameObject, template.parent);
            clone.name = $"Tile_Extra_{tiles.Count}";
            tiles.Add(clone.transform);
        }

        // Lay out all tiles seamlessly from firstTileStartZ (-30) forward (-30, 0, 30, 60, 90, 120, 150)
        // so there is 60m of road BEHIND The Watcher (at Z=30) and 150m AHEAD — road can NEVER disappear!
        for (int i = 0; i < tiles.Count; i++)
        {
            Vector3 p = tiles[i].position;
            p.z = firstTileStartZ + i * tileLength;
            tiles[i].position = p;
        }
    }

    private void Update()
    {
        if (tiles.Count == 0 || tileLength <= 0f)
        {
            return;
        }

        if (GameManager.Instance != null && !GameManager.Instance.IsRunning)
        {
            return;
        }

        baseRunTime += Time.deltaTime;
        int currentMinute = Mathf.FloorToInt(baseRunTime / 60f);
        if (currentMinute > lastSpeedUpMinute)
        {
            lastSpeedUpMinute = currentMinute;
            scrollSpeed = Mathf.Min(maxScrollSpeed, scrollSpeed + minuteSpeedStep);
            OnMinuteSpeedUp?.Invoke(currentMinute);
        }

        if (increaseSpeedOverTime)
        {
            scrollSpeed = Mathf.Min(maxScrollSpeed, scrollSpeed + speedAcceleration * Time.deltaTime);
        }

        if (speedBoostRemaining > 0f)
        {
            speedBoostRemaining -= Time.deltaTime;
            if (speedBoostRemaining <= 0f)
            {
                speedBoostRemaining = 0f;
                speedBoostMultiplier = 1f;
            }
        }

        float deltaZ = CurrentSpeed * Time.deltaTime;

        for (int i = 0; i < tiles.Count; i++)
        {
            Transform tile = tiles[i];
            Vector3 pos = tile.position;
            pos.z -= deltaZ;
            tile.position = pos;
        }

        for (int i = 0; i < tiles.Count; i++)
        {
            Transform tile = tiles[i];
            if (tile.position.z < despawnZ)
            {
                Transform frontTile = GetFrontMostTile();
                Vector3 newPos = tile.position;
                newPos.z = frontTile.position.z + tileLength;
                tile.position = newPos;

                if (tile.TryGetComponent<TrackSpawner>(out var spawner))
                {
                    spawner.Respawn(allowObstacles: true);
                }
            }
        }
    }

    public void ApplySpeedBoost(float multiplier, float duration)
    {
        speedBoostMultiplier = Mathf.Max(1f, multiplier);
        speedBoostRemaining = Mathf.Max(speedBoostRemaining, duration);
    }

    private Transform GetFrontMostTile()
    {
        Transform front = tiles[0];
        for (int i = 1; i < tiles.Count; i++)
        {
            if (tiles[i].position.z > front.position.z)
            {
                front = tiles[i];
            }
        }
        return front;
    }

    private float DetectTileLength(Transform tile)
    {
        Transform ground = tile.Find("Ground");
        if (ground != null && ground.TryGetComponent<Renderer>(out var groundRenderer))
        {
            return Mathf.Round(groundRenderer.bounds.size.z);
        }

        return 30f;
    }

    public void SetSpeed(float newSpeed)
    {
        scrollSpeed = Mathf.Max(0f, newSpeed);
    }
}
