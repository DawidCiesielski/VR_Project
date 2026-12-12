using System.Collections.Generic;
using EndlessRunner.Core;
using EndlessRunner.Player;
using UnityEngine;
using UnityEngine.Pool;

namespace EndlessRunner.Level
{
    /// <summary>
    /// Generates rows of obstacles and coin lines ahead of the player and recycles them behind.
    /// Rows get denser and block more lanes as the player speeds up, but one lane always
    /// stays passable. Heights are measured from the player's starting height.
    /// </summary>
    public sealed class LevelSpawner : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private PlayerController player;
        [SerializeField] private DifficultyController difficulty;

        [Header("Obstacles")]
        [SerializeField] private List<ObstacleDefinition> obstacles = ObstacleDefinition.CreateDefaults();

        [Header("Coins")]
        [Tooltip("Optional. Needs a trigger collider. A placeholder is generated when empty.")]
        [SerializeField] private Coin coinPrefab;
        [SerializeField, Min(0.5f)] private float coinSpacing = 2f;
        [Tooltip("Low enough to be collected while sliding.")]
        [SerializeField, Min(0f)] private float coinHeight = 0.8f;
        [SerializeField, Range(0f, 1f)] private float coinLineChance = 0.85f;

        [Header("Spawning")]
        [SerializeField, Min(0f)] private float safeStartDistance = 32f;
        [SerializeField, Min(10f)] private float spawnAheadDistance = 100f;
        [SerializeField, Min(0f)] private float despawnBehindDistance = 20f;
        [Tooltip("Reaction time between rows (seconds at current scroll speed): easy -> hard.")]
        [SerializeField] private Vector2 rowGapSeconds = new Vector2(0.5f, 0.22f);
        [SerializeField, Min(1f)] private float minRowGapDistance = 4.5f;
        [Tooltip("Chance that a row blocks two lanes: easy -> hard.")]
        [SerializeField] private Vector2 twoLaneChance = new Vector2(0.4f, 0.65f);
        [Tooltip("Chance that a row blocks all three lanes (one stays jumpable, slidable or a ramp): easy -> hard.")]
        [SerializeField] private Vector2 threeLaneChance = new Vector2(0.1f, 0.28f);

        private struct ActiveObstacle
        {
            public Obstacle Instance;
            public ObjectPool<Obstacle> Pool;
        }

        private readonly Dictionary<ObstacleDefinition, ObjectPool<Obstacle>> obstaclePools = new Dictionary<ObstacleDefinition, ObjectPool<Obstacle>>();
        private readonly List<ActiveObstacle> activeObstacles = new List<ActiveObstacle>();
        private readonly List<Coin> activeCoins = new List<Coin>();
        private readonly List<ObstacleDefinition> candidates = new List<ObstacleDefinition>();
        private readonly int[] laneOrder = new int[PlayerController.LaneCount];
        private readonly bool[] blockedLanes = new bool[PlayerController.LaneCount];

        private ObjectPool<Coin> coinPool;
        private Transform obstacleRoot;
        private Transform coinRoot;
        private float groundY;
        private float nextRowZ;

        private void Awake()
        {
            obstacleRoot = new GameObject("Obstacles").transform;
            obstacleRoot.SetParent(transform, false);
            coinRoot = new GameObject("Coins").transform;
            coinRoot.SetParent(transform, false);

            foreach (ObstacleDefinition definition in obstacles)
                obstaclePools[definition] = CreateObstaclePool(definition);

            coinPool = new ObjectPool<Coin>(CreateCoin,
                coin => coin.gameObject.SetActive(true),
                coin => coin.gameObject.SetActive(false),
                coin => Destroy(coin.gameObject),
                collectionCheck: false, defaultCapacity: 32);

            groundY = player.transform.position.y;
            nextRowZ = player.transform.position.z + safeStartDistance;
        }

        private void Update()
        {
            float playerZ = player.transform.position.z;

            while (nextRowZ < playerZ + spawnAheadDistance)
                SpawnRow();

            DespawnBehind(playerZ - despawnBehindDistance);
        }

        private void SpawnRow()
        {
            float difficulty01 = difficulty.Difficulty01;
            CollectUnlockedDefinitions(difficulty.ElapsedTime);

            int blockedCount = RollBlockedLaneCount(difficulty01);
            ShuffleLanes();
            System.Array.Clear(blockedLanes, 0, blockedLanes.Length);

            float rowLength = 1f;
            bool hasPassableLane = blockedCount < PlayerController.LaneCount;

            for (int i = 0; i < blockedCount; i++)
            {
                bool mustBePassable = !hasPassableLane && i == blockedCount - 1;
                ObstacleDefinition definition = PickDefinition(mustBePassable);
                if (definition == null)
                    continue;

                hasPassableLane |= definition.CanPassWithoutDodging;
                int lane = laneOrder[i];
                blockedLanes[lane] = true;
                SpawnObstacle(definition, lane, nextRowZ);
                rowLength = Mathf.Max(rowLength, definition.size.z);
            }

            float referenceSpeed = Mathf.Max(difficulty.CurrentSpeed, difficulty.RunSpeed);
            float gapSeconds = Mathf.Lerp(rowGapSeconds.x, rowGapSeconds.y, difficulty01);
            float gap = Mathf.Max(minRowGapDistance, referenceSpeed * gapSeconds);
            float rowEndZ = nextRowZ + rowLength;

            if (Random.value < coinLineChance)
                SpawnCoinLine(rowEndZ, rowEndZ + gap);

            nextRowZ = rowEndZ + gap;
        }

        private void CollectUnlockedDefinitions(float elapsedTime)
        {
            candidates.Clear();
            foreach (ObstacleDefinition definition in obstacles)
            {
                if (definition.unlockTime <= elapsedTime && definition.weight > 0f)
                    candidates.Add(definition);
            }
        }

        private int RollBlockedLaneCount(float difficulty01)
        {
            float roll = Random.value;
            float three = Mathf.Lerp(threeLaneChance.x, threeLaneChance.y, difficulty01);
            float two = Mathf.Lerp(twoLaneChance.x, twoLaneChance.y, difficulty01);

            if (roll < three)
                return 3;
            return roll < three + two ? 2 : 1;
        }

        private void ShuffleLanes()
        {
            for (int i = 0; i < laneOrder.Length; i++)
                laneOrder[i] = i;

            for (int i = laneOrder.Length - 1; i > 0; i--)
            {
                int j = Random.Range(0, i + 1);
                (laneOrder[i], laneOrder[j]) = (laneOrder[j], laneOrder[i]);
            }
        }

        private ObstacleDefinition PickDefinition(bool mustBePassable)
        {
            float totalWeight = 0f;
            foreach (ObstacleDefinition definition in candidates)
            {
                if (!mustBePassable || definition.CanPassWithoutDodging)
                    totalWeight += definition.weight;
            }

            float roll = Random.value * totalWeight;
            foreach (ObstacleDefinition definition in candidates)
            {
                if (mustBePassable && !definition.CanPassWithoutDodging)
                    continue;

                roll -= definition.weight;
                if (roll <= 0f)
                    return definition;
            }
            return null;
        }

        private void SpawnObstacle(ObstacleDefinition definition, int lane, float startZ)
        {
            ObjectPool<Obstacle> pool = obstaclePools[definition];
            Obstacle obstacle = pool.Get();
            obstacle.transform.position = new Vector3(player.GetLaneX(lane), groundY + definition.bottomHeight, startZ + definition.size.z * 0.5f);
            activeObstacles.Add(new ActiveObstacle { Instance = obstacle, Pool = pool });
        }

        private void SpawnCoinLine(float fromZ, float toZ)
        {
            int lane = PickFreeLane();
            if (lane < 0)
                return;

            float x = player.GetLaneX(lane);
            for (float z = fromZ + coinSpacing; z <= toZ - coinSpacing; z += coinSpacing)
            {
                Coin coin = coinPool.Get();
                coin.transform.position = new Vector3(x, groundY + coinHeight, z);
                coin.Initialize(ReleaseCoin);
                activeCoins.Add(coin);
            }
        }

        private int PickFreeLane()
        {
            foreach (int lane in laneOrder)
            {
                if (!blockedLanes[lane])
                    return lane;
            }
            return -1;
        }

        private void DespawnBehind(float limitZ)
        {
            for (int i = activeObstacles.Count - 1; i >= 0; i--)
            {
                ActiveObstacle active = activeObstacles[i];
                float endZ = active.Instance.transform.position.z + active.Instance.Length * 0.5f;
                if (endZ >= limitZ)
                    continue;

                active.Pool.Release(active.Instance);
                activeObstacles.RemoveAt(i);
            }

            for (int i = activeCoins.Count - 1; i >= 0; i--)
            {
                if (activeCoins[i].transform.position.z < limitZ)
                    ReleaseCoin(activeCoins[i]);
            }
        }

        private void ReleaseCoin(Coin coin)
        {
            if (activeCoins.Remove(coin))
                coinPool.Release(coin);
        }

        private ObjectPool<Obstacle> CreateObstaclePool(ObstacleDefinition definition) => new ObjectPool<Obstacle>(
            () => CreateObstacle(definition),
            obstacle => obstacle.gameObject.SetActive(true),
            obstacle => obstacle.gameObject.SetActive(false),
            obstacle => Destroy(obstacle.gameObject),
            collectionCheck: false, defaultCapacity: 8);

        private Obstacle CreateObstacle(ObstacleDefinition definition)
        {
            GameObject instance = definition.prefab != null
                ? Instantiate(definition.prefab, obstacleRoot)
                : PlaceholderFactory.CreateObstacle(definition, obstacleRoot);

            instance.name = definition.type.ToString();
            if (!instance.TryGetComponent(out Obstacle obstacle))
                obstacle = instance.AddComponent<Obstacle>();

            obstacle.Initialize(definition.type, definition.size.z);
            return obstacle;
        }

        private Coin CreateCoin() => coinPrefab != null
            ? Instantiate(coinPrefab, coinRoot)
            : PlaceholderFactory.CreateCoin(coinRoot);
    }
}
