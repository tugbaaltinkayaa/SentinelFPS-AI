using UnityEngine;

namespace Sentinel.Core
{
    /// <summary>
    /// A tiny global "sound" bus. The player emits noise when sprinting or shooting,
    /// and every <c>EnemySensor</c> that is close enough "hears" it.
    /// Keeping this static keeps the player and the AI decoupled from each other.
    /// </summary>
    public static class NoiseSystem
    {
        public static event System.Action<Vector3, float> NoiseEmitted;

        /// <param name="position">World position of the sound.</param>
        /// <param name="radius">How far the sound travels, in meters.</param>
        public static void Emit(Vector3 position, float radius)
        {
            NoiseEmitted?.Invoke(position, radius);
        }
    }
}
