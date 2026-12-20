using Sentinel.Core;
using Sentinel.Enemies;
using Sentinel.Player;
using UnityEngine;

namespace Sentinel.Game
{
    /// <summary>Immediate-mode HUD (OnGUI) so the project needs no UI package or prefab.</summary>
    public class HUD : MonoBehaviour
    {
        private GameManager gm;
        private Health playerHealth;
        private PlayerShooter shooter;
        private EnemySpawner spawner;

        private float hurtAlpha;
        private GUIStyle small;
        private GUIStyle big;
        private GUIStyle huge;

        private void Start()
        {
            gm = GameManager.Instance;
            playerHealth = gm.playerHealth;
            shooter = gm.playerShooter;
            spawner = gm.spawner;
            playerHealth.Damaged += OnHurt;
        }

        private void OnDestroy()
        {
            if (playerHealth != null) playerHealth.Damaged -= OnHurt;
        }

        private void OnHurt(float amount, GameObject source)
        {
            hurtAlpha = 0.45f;
        }

        private void Update()
        {
            hurtAlpha = Mathf.MoveTowards(hurtAlpha, 0f, Time.deltaTime * 1.2f);
        }

        private void OnGUI()
        {
            if (gm == null) return;
            EnsureStyles();

            float w = Screen.width;
            float h = Screen.height;

            if (hurtAlpha > 0.001f) FillRect(new Rect(0, 0, w, h), new Color(0.8f, 0f, 0f, hurtAlpha));

            if (!gm.GameOver)
            {
                FillRect(new Rect(w / 2f - 1f, h / 2f - 9f, 2f, 18f), new Color(1f, 1f, 1f, 0.85f));
                FillRect(new Rect(w / 2f - 9f, h / 2f - 1f, 18f, 2f), new Color(1f, 1f, 1f, 0.85f));
            }

            DrawHealth(h);
            DrawAmmo(w, h);
            DrawStats();

            if (gm.GameOver) DrawGameOver(w, h);
        }

        private void DrawHealth(float h)
        {
            Rect bar = new Rect(20f, h - 42f, 260f, 20f);
            FillRect(bar, new Color(0f, 0f, 0f, 0.6f));
            FillRect(new Rect(bar.x, bar.y, bar.width * playerHealth.Normalized, bar.height),
                Color.Lerp(new Color(0.9f, 0.15f, 0.15f), new Color(0.2f, 0.85f, 0.3f), playerHealth.Normalized));
            Label(bar, "HP " + Mathf.CeilToInt(playerHealth.Current), small, TextAnchor.MiddleCenter);
        }

        private void DrawAmmo(float w, float h)
        {
            string text = shooter.IsReloading ? "RELOADING..." : shooter.Ammo + " / " + shooter.MagazineSize;
            Label(new Rect(w - 260f, h - 50f, 240f, 32f), text, big, TextAnchor.MiddleRight);
        }

        private void DrawStats()
        {
            string fsm = ColorUtility.ToHtmlStringRGB(EnemyAgent.FsmColor);
            string bt = ColorUtility.ToHtmlStringRGB(EnemyAgent.BtColor);

            string status = spawner.WaveActive
                ? "Alive: " + spawner.Alive
                : "Next wave in " + Mathf.CeilToInt(Mathf.Max(0f, spawner.Countdown)) + "s";

            string text =
                "<b>WAVE " + spawner.Wave + "</b>   " + status + "\n" +
                "Score " + gm.Score + "   Time " + Mathf.FloorToInt(gm.SurvivalTime) + "s\n\n" +
                "<b>Enemy AI</b>\n" +
                "<color=#" + fsm + ">■ Finite State Machine</color>\n" +
                "<color=#" + bt + ">■ Behavior Tree</color>\n\n" +
                "Kills            <color=#" + fsm + ">" + gm.KillsByMode[0] + "</color> | <color=#" + bt + ">" + gm.KillsByMode[1] + "</color>\n" +
                "Damage to you  <color=#" + fsm + ">" + Mathf.RoundToInt(gm.DamageToPlayerByMode[0]) + "</color> | <color=#" + bt + ">" + Mathf.RoundToInt(gm.DamageToPlayerByMode[1]) + "</color>\n\n" +
                "<size=11>WASD move · Shift sprint (loud) · LMB shoot (loud) · R reload\nF1 AI labels · Esc free mouse</size>";

            FillRect(new Rect(12f, 12f, 270f, 190f), new Color(0f, 0f, 0f, 0.45f));
            Label(new Rect(20f, 16f, 260f, 184f), text, small, TextAnchor.UpperLeft);
        }

        private void DrawGameOver(float w, float h)
        {
            FillRect(new Rect(0, 0, w, h), new Color(0f, 0f, 0f, 0.65f));
            Label(new Rect(0, h / 2f - 80f, w, 70f), "YOU DIED", huge, TextAnchor.MiddleCenter);

            string summary =
                "Reached wave " + spawner.Wave + "  ·  Score " + gm.Score + "  ·  Survived " + Mathf.FloorToInt(gm.SurvivalTime) + "s\n" +
                "Press R to restart";
            Label(new Rect(0, h / 2f, w, 70f), summary, big, TextAnchor.UpperCenter);
        }

        // ------------------------------------------------------------------ helpers

        private void EnsureStyles()
        {
            if (small != null) return;

            small = new GUIStyle(GUI.skin.label) { fontSize = 13, richText = true, wordWrap = false };
            small.normal.textColor = Color.white;

            big = new GUIStyle(GUI.skin.label) { fontSize = 24, fontStyle = FontStyle.Bold, richText = true };
            big.normal.textColor = Color.white;

            huge = new GUIStyle(GUI.skin.label) { fontSize = 64, fontStyle = FontStyle.Bold };
            huge.normal.textColor = new Color(0.9f, 0.2f, 0.2f);
        }

        private static void FillRect(Rect rect, Color color)
        {
            GUI.color = color;
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = Color.white;
        }

        private static void Label(Rect rect, string text, GUIStyle style, TextAnchor anchor)
        {
            style.alignment = anchor;
            GUI.Label(rect, text, style);
        }
    }
}
