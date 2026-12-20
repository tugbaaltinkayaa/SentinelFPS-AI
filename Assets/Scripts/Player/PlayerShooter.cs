using Sentinel.Core;
using UnityEngine;

namespace Sentinel.Player
{
    /// <summary>Hitscan rifle: hold the left mouse button to fire, R to reload. Gunshots are loud.</summary>
    public class PlayerShooter : MonoBehaviour
    {
        public Camera cam;

        [Header("Weapon")]
        [SerializeField] private float damage = 25f;
        [SerializeField] private float fireRate = 8f;          // shots per second
        [SerializeField] private float range = 120f;
        [SerializeField] private int magazineSize = 30;
        [SerializeField] private float reloadTime = 1.6f;

        [Header("Noise (AI hearing)")]
        [SerializeField] private float shotNoiseRadius = 35f;

        private float nextShotTime;
        private float reloadEndTime;

        public int Ammo { get; private set; }
        public int MagazineSize => magazineSize;
        public bool IsReloading { get; private set; }
        public bool InputEnabled { get; set; } = true;

        private void Awake()
        {
            Ammo = magazineSize;
        }

        private void Update()
        {
            if (!InputEnabled || Cursor.lockState != CursorLockMode.Locked) return;

            if (IsReloading)
            {
                if (Time.time >= reloadEndTime)
                {
                    IsReloading = false;
                    Ammo = magazineSize;
                }
                return;
            }

            if (Input.GetKeyDown(KeyCode.R) && Ammo < magazineSize)
            {
                StartReload();
                return;
            }

            if (Input.GetMouseButton(0) && Time.time >= nextShotTime)
            {
                if (Ammo <= 0)
                {
                    StartReload();
                    return;
                }

                Fire();
            }
        }

        private void StartReload()
        {
            IsReloading = true;
            reloadEndTime = Time.time + reloadTime;
        }

        private void Fire()
        {
            nextShotTime = Time.time + 1f / fireRate;
            Ammo--;

            Transform view = cam.transform;
            Vector3 origin = view.position;
            Vector3 muzzle = origin + view.forward * 0.6f + view.right * 0.25f - view.up * 0.2f;
            Vector3 end = origin + view.forward * range;

            if (Physics.Raycast(origin, view.forward, out RaycastHit hit, range, ~0, QueryTriggerInteraction.Ignore))
            {
                end = hit.point;

                IDamageable target = hit.collider.GetComponentInParent<IDamageable>();
                if (target != null)
                {
                    target.TakeDamage(damage, gameObject);
                }
            }

            Tracer.Spawn(muzzle, end, new Color(1f, 0.9f, 0.4f));
            NoiseSystem.Emit(transform.position, shotNoiseRadius);
        }
    }
}
