using Unity.AI.Navigation;
using UnityEngine;

namespace Sentinel.Game
{
    /// <summary>
    /// Bakes the NavMesh when the scene starts, so no baked NavMesh asset has to be stored in Git.
    /// Runs before everything else (spawner, enemies) thanks to the negative execution order.
    /// </summary>
    [DefaultExecutionOrder(-100)]
    [RequireComponent(typeof(NavMeshSurface))]
    public class NavMeshBootstrap : MonoBehaviour
    {
        private void Awake()
        {
            GetComponent<NavMeshSurface>().BuildNavMesh();
        }
    }
}
