using UnityEngine;

namespace Sentinel.Core
{
    /// <summary>Spawns a short-lived line so hitscan shots are visible.</summary>
    public static class Tracer
    {
        private static Material material;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            material = null;
        }

        public static void Spawn(Vector3 from, Vector3 to, Color color, float lifetime = 0.06f, float width = 0.03f)
        {
            if (material == null)
            {
                material = new Material(Shader.Find("Sprites/Default"));
            }

            var go = new GameObject("Tracer");
            var line = go.AddComponent<LineRenderer>();
            line.sharedMaterial = material;
            line.positionCount = 2;
            line.SetPosition(0, from);
            line.SetPosition(1, to);
            line.startWidth = width;
            line.endWidth = width;
            line.startColor = color;
            line.endColor = color;
            line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            Object.Destroy(go, lifetime);
        }
    }
}
