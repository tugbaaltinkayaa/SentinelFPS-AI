using UnityEngine;

namespace Sentinel.Enemies
{
    /// <summary>An ordered list of waypoints that enemies walk between while patrolling.</summary>
    public class PatrolRoute : MonoBehaviour
    {
        public enum Order { Loop, RandomPoint }

        public Order order = Order.Loop;
        public Transform[] points;

        public int Count => points == null ? 0 : points.Length;

        public Vector3 GetPoint(int index)
        {
            return points[Mathf.Abs(index) % points.Length].position;
        }

        /// <summary>Returns the index of the waypoint to visit after <paramref name="current"/>.</summary>
        public int Next(int current)
        {
            if (Count == 0) return 0;

            if (order == Order.RandomPoint && Count > 1)
            {
                int next;
                do
                {
                    next = Random.Range(0, Count);
                } while (next == current);
                return next;
            }

            return (current + 1) % Count;
        }

        private void OnDrawGizmos()
        {
            if (points == null) return;

            Gizmos.color = Color.cyan;
            for (int i = 0; i < points.Length; i++)
            {
                if (points[i] == null) continue;
                Gizmos.DrawSphere(points[i].position + Vector3.up * 0.2f, 0.3f);

                Transform next = points[(i + 1) % points.Length];
                if (next != null && order == Order.Loop)
                {
                    Gizmos.DrawLine(points[i].position + Vector3.up * 0.2f, next.position + Vector3.up * 0.2f);
                }
            }
        }
    }
}
