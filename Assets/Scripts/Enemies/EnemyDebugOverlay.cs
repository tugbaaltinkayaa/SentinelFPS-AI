using UnityEngine;

namespace Sentinel.Enemies
{
    /// <summary>Floating label above each enemy showing its current AI state and health. Toggle with F1.</summary>
    public class EnemyDebugOverlay : MonoBehaviour
    {
        public static bool Visible = true;

        [SerializeField] private float maxDistance = 40f;

        private static GUIStyle labelStyle;
        private EnemyAgent enemy;

        private void Awake()
        {
            enemy = GetComponent<EnemyAgent>();
        }

        private void OnGUI()
        {
            if (!Visible || enemy == null || enemy.Health == null || enemy.Health.IsDead) return;

            Camera cam = Camera.main;
            if (cam == null) return;

            Vector3 screen = cam.WorldToScreenPoint(transform.position + Vector3.up * 2.35f);
            if (screen.z <= 0f || screen.z > maxDistance) return;

            if (labelStyle == null)
            {
                labelStyle = new GUIStyle(GUI.skin.label)
                {
                    alignment = TextAnchor.MiddleCenter,
                    fontSize = 12,
                    fontStyle = FontStyle.Bold
                };
            }

            float y = Screen.height - screen.y;
            Rect label = new Rect(screen.x - 80f, y - 18f, 160f, 18f);
            Rect shadow = new Rect(label.x + 1f, label.y + 1f, label.width, label.height);

            Color tint = enemy.mode == AIMode.FiniteStateMachine ? EnemyAgent.FsmColor : EnemyAgent.BtColor;

            labelStyle.normal.textColor = Color.black;
            GUI.Label(shadow, enemy.CurrentStateName, labelStyle);
            labelStyle.normal.textColor = Color.Lerp(tint, Color.white, 0.35f);
            GUI.Label(label, enemy.CurrentStateName, labelStyle);

            // Health bar
            float health = enemy.Health.Normalized;
            Rect bar = new Rect(screen.x - 25f, y + 2f, 50f, 5f);
            GUI.color = new Color(0f, 0f, 0f, 0.65f);
            GUI.DrawTexture(bar, Texture2D.whiteTexture);
            GUI.color = Color.Lerp(Color.red, Color.green, health);
            GUI.DrawTexture(new Rect(bar.x, bar.y, bar.width * health, bar.height), Texture2D.whiteTexture);
            GUI.color = Color.white;
        }
    }
}
