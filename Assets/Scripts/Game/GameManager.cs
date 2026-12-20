using Sentinel.Core;
using Sentinel.Enemies;
using Sentinel.Player;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Sentinel.Game
{
    /// <summary>Score, game over, restart, and per-AI statistics (which brain performs better?).</summary>
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        public Health playerHealth;
        public PlayerController playerController;
        public PlayerShooter playerShooter;
        public EnemySpawner spawner;

        /// <summary>Enemies killed by the player, indexed by <see cref="AIMode"/>.</summary>
        public readonly int[] KillsByMode = new int[2];

        /// <summary>Damage dealt to the player, indexed by <see cref="AIMode"/>.</summary>
        public readonly float[] DamageToPlayerByMode = new float[2];

        public int Score { get; private set; }
        public bool GameOver { get; private set; }
        public float SurvivalTime { get; private set; }
        public int TotalKills => KillsByMode[0] + KillsByMode[1];

        private void Awake()
        {
            Instance = this;
            Time.timeScale = 1f;
        }

        private void OnEnable()
        {
            EnemyAgent.AnyDied += OnEnemyDied;
        }

        private void OnDisable()
        {
            EnemyAgent.AnyDied -= OnEnemyDied;
        }

        private void Start()
        {
            playerHealth.Damaged += OnPlayerDamaged;
            playerHealth.Died += OnPlayerDied;
        }

        private void OnDestroy()
        {
            if (playerHealth != null)
            {
                playerHealth.Damaged -= OnPlayerDamaged;
                playerHealth.Died -= OnPlayerDied;
            }
        }

        private void Update()
        {
            if (!GameOver) SurvivalTime += Time.deltaTime;

            if (Input.GetKeyDown(KeyCode.F1))
            {
                EnemyDebugOverlay.Visible = !EnemyDebugOverlay.Visible;
            }

            if (GameOver && Input.GetKeyDown(KeyCode.R))
            {
                Restart();
            }
        }

        public void Restart()
        {
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        private void OnEnemyDied(EnemyAgent enemy)
        {
            KillsByMode[(int)enemy.mode]++;
            Score += 100;
        }

        private void OnPlayerDamaged(float amount, GameObject source)
        {
            if (source == null) return;

            EnemyAgent enemy = source.GetComponent<EnemyAgent>();
            if (enemy != null) DamageToPlayerByMode[(int)enemy.mode] += amount;
        }

        private void OnPlayerDied(GameObject killer)
        {
            GameOver = true;
            playerController.SetInputEnabled(false);
            playerShooter.InputEnabled = false;

            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
    }
}
