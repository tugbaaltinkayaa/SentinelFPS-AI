using Sentinel.Enemies;
using UnityEngine;
using UnityEngine.AI;

namespace Sentinel.Game
{
    public enum SpawnMix
    {
        /// <summary>Alternates FSM and Behavior Tree enemies (best for comparing them side by side).</summary>
        Mixed,
        FsmOnly,
        BehaviorTreeOnly
    }

    /// <summary>Spawns waves of enemies that get a little more accurate and more numerous every wave.</summary>
    public class EnemySpawner : MonoBehaviour
    {
        public EnemyAgent enemyPrefab;
        public Transform[] spawnPoints;
        public PatrolRoute[] routes;

        [Header("Waves")]
        public SpawnMix mix = SpawnMix.Mixed;
        public int firstWaveSize = 4;
        public int growthPerWave = 2;
        public int maxPerWave = 16;
        public float initialDelay = 3f;
        public float timeBetweenWaves = 5f;

        private bool waveActive;

        public int Wave { get; private set; }
        public float Countdown { get; private set; }
        public bool WaveActive => waveActive;

        public int Alive
        {
            get
            {
                int count = 0;
                foreach (EnemyAgent enemy in EnemyAgent.All)
                {
                    if (!enemy.Health.IsDead) count++;
                }
                return count;
            }
        }

        private void Start()
        {
            Countdown = initialDelay;
        }

        private void Update()
        {
            if (GameManager.Instance != null && GameManager.Instance.GameOver) return;

            if (waveActive)
            {
                if (Alive == 0)
                {
                    waveActive = false;
                    Countdown = timeBetweenWaves;
                }
                return;
            }

            Countdown -= Time.deltaTime;
            if (Countdown <= 0f) SpawnWave();
        }

        private void SpawnWave()
        {
            Wave++;
            int count = Mathf.Min(maxPerWave, firstWaveSize + growthPerWave * (Wave - 1));

            for (int i = 0; i < count; i++)
            {
                SpawnOne(i);
            }

            waveActive = true;
        }

        private void SpawnOne(int index)
        {
            if (spawnPoints == null || spawnPoints.Length == 0 || enemyPrefab == null) return;

            Transform point = spawnPoints[index % spawnPoints.Length];
            Vector3 position = point.position + new Vector3(Random.Range(-2f, 2f), 0f, Random.Range(-2f, 2f));

            if (!NavMesh.SamplePosition(position, out NavMeshHit hit, 4f, NavMesh.AllAreas)) return;

            EnemyAgent enemy = Instantiate(enemyPrefab, hit.position, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f));
            enemy.SetMode(PickMode(index));
            enemy.accuracy = Mathf.Clamp01(0.45f + 0.04f * Wave); // enemies improve each wave

            if (routes != null && routes.Length > 0)
            {
                enemy.route = routes[Random.Range(0, routes.Length)];
                enemy.PatrolIndex = Random.Range(0, Mathf.Max(1, enemy.route.Count));
            }
        }

        private AIMode PickMode(int index)
        {
            switch (mix)
            {
                case SpawnMix.FsmOnly: return AIMode.FiniteStateMachine;
                case SpawnMix.BehaviorTreeOnly: return AIMode.BehaviorTree;
                default: return index % 2 == 0 ? AIMode.FiniteStateMachine : AIMode.BehaviorTree;
            }
        }

        private void OnDrawGizmos()
        {
            if (spawnPoints == null) return;

            Gizmos.color = Color.red;
            foreach (Transform point in spawnPoints)
            {
                if (point != null) Gizmos.DrawWireSphere(point.position + Vector3.up * 0.5f, 0.7f);
            }
        }
    }
}
