using System.Collections.Generic;
using System.IO;
using Sentinel.Core;
using Sentinel.Enemies;
using Sentinel.Enemies.BehaviorTree;
using Sentinel.Enemies.FSM;
using Sentinel.Game;
using Sentinel.Player;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;

namespace Sentinel.EditorTools
{
    /// <summary>
    /// One-click demo scene generator:  Sentinel ▸ Build Demo Scene.
    /// Creates the arena, the player, the enemy prefab, patrol routes, spawn points and the game objects.
    /// Everything is generated from code so the whole project stays reviewable as plain text.
    /// </summary>
    public static class SentinelSceneBuilder
    {
        private const string ScenePath = "Assets/Scenes/Sentinel_Arena.unity";
        private const string PrefabPath = "Assets/Prefabs/Enemy.prefab";
        private const string MaterialFolder = "Assets/Materials";

        [MenuItem("Sentinel/Build Demo Scene")]
        public static void Build()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            EnsureFolder("Assets/Scenes");
            EnsureFolder("Assets/Prefabs");
            EnsureFolder(MaterialFolder);

            Material ground = MakeMaterial("Ground", new Color(0.22f, 0.24f, 0.27f));
            Material wall = MakeMaterial("Wall", new Color(0.55f, 0.57f, 0.60f));
            Material cover = MakeMaterial("Cover", new Color(0.35f, 0.42f, 0.25f));
            Material enemyBody = MakeMaterial("EnemyBody", Color.white);
            Material dark = MakeMaterial("Dark", new Color(0.08f, 0.08f, 0.09f));

            // Enemy prefab is built first (in an empty scene) and then referenced by the spawner.
            EnemyAgent enemyPrefab = BuildEnemyPrefab(enemyBody, dark);

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            BuildLighting();
            BuildLevel(ground, wall, cover);
            GameObject player = BuildPlayer(dark);
            Transform[] spawnPoints = BuildSpawnPoints();
            PatrolRoute[] routes = BuildPatrolRoutes();
            BuildGameManager(player, enemyPrefab, spawnPoints, routes);

            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            EditorUtility.DisplayDialog(
                "Sentinel",
                "Demo scene created at\n" + ScenePath + "\n\nPress Play to try it. " +
                "Commit Assets/Scenes, Assets/Prefabs and Assets/Materials (with their .meta files) to Git.",
                "OK");
        }

        [MenuItem("Sentinel/Open Demo Scene")]
        public static void Open()
        {
            if (!File.Exists(ScenePath))
            {
                EditorUtility.DisplayDialog("Sentinel", "Scene not found. Run  Sentinel ▸ Build Demo Scene  first.", "OK");
                return;
            }

            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                EditorSceneManager.OpenScene(ScenePath);
            }
        }

        // ------------------------------------------------------------------ scene pieces

        private static void BuildLighting()
        {
            var lightObject = new GameObject("Directional Light");
            var light = lightObject.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.1f;
            light.shadows = LightShadows.Soft;
            lightObject.transform.rotation = Quaternion.Euler(50f, -30f, 0f);

            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.45f, 0.47f, 0.52f);
        }

        private static void BuildLevel(Material ground, Material wall, Material cover)
        {
            var level = new GameObject("Level");

            Box("Ground", level.transform, new Vector3(0f, -0.5f, 0f), new Vector3(60f, 1f, 60f), ground);

            // Outer walls
            Box("Wall_N", level.transform, new Vector3(0f, 2f, 30.5f), new Vector3(62f, 4f, 1f), wall);
            Box("Wall_S", level.transform, new Vector3(0f, 2f, -30.5f), new Vector3(62f, 4f, 1f), wall);
            Box("Wall_E", level.transform, new Vector3(30.5f, 2f, 0f), new Vector3(1f, 4f, 62f), wall);
            Box("Wall_W", level.transform, new Vector3(-30.5f, 2f, 0f), new Vector3(1f, 4f, 62f), wall);

            // Inner walls: they block line of sight and create flanking routes.
            Box("Inner_A", level.transform, new Vector3(-10f, 2f, 6f), new Vector3(16f, 4f, 1f), wall);
            Box("Inner_B", level.transform, new Vector3(12f, 2f, -6f), new Vector3(16f, 4f, 1f), wall);
            Box("Inner_C", level.transform, new Vector3(0f, 2f, -16f), new Vector3(1f, 4f, 12f), wall);
            Box("Inner_D", level.transform, new Vector3(-20f, 2f, -6f), new Vector3(1f, 4f, 12f), wall);
            Box("Inner_E", level.transform, new Vector3(20f, 2f, 14f), new Vector3(1f, 4f, 12f), wall);
            Box("Inner_F", level.transform, new Vector3(-8f, 2f, 20f), new Vector3(12f, 4f, 1f), wall);

            // Low cover crates
            Vector3[] crates =
            {
                new Vector3(-6f, 0.6f, -6f), new Vector3(8f, 0.6f, 2f), new Vector3(-14f, 0.6f, 12f),
                new Vector3(6f, 0.6f, 16f), new Vector3(-24f, 0.6f, -20f), new Vector3(24f, 0.6f, -18f),
                new Vector3(14f, 0.6f, 24f), new Vector3(-4f, 0.6f, -24f)
            };
            for (int i = 0; i < crates.Length; i++)
            {
                Box("Crate_" + i, level.transform, crates[i], new Vector3(2f, 1.2f, 2f), cover);
            }

            // The NavMesh is baked at runtime by NavMeshBootstrap from the colliders under "Level".
            var surface = level.AddComponent<NavMeshSurface>();
            surface.collectObjects = CollectObjects.Children;
            surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
            level.AddComponent<NavMeshBootstrap>();
        }

        private static GameObject BuildPlayer(Material dark)
        {
            var player = new GameObject("Player");
            player.tag = "Player";
            player.transform.position = new Vector3(0f, 0.1f, -26f);

            var controller = player.AddComponent<CharacterController>();
            controller.height = 1.8f;
            controller.radius = 0.35f;
            controller.center = new Vector3(0f, 0.9f, 0f);

            var pivot = new GameObject("CameraPivot");
            pivot.transform.SetParent(player.transform, false);
            pivot.transform.localPosition = new Vector3(0f, 1.6f, 0f);

            var cameraObject = new GameObject("Main Camera");
            cameraObject.tag = "MainCamera";
            cameraObject.transform.SetParent(pivot.transform, false);
            var cam = cameraObject.AddComponent<Camera>();
            cam.fieldOfView = 75f;
            cam.nearClipPlane = 0.05f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.05f, 0.07f, 0.10f);
            cameraObject.AddComponent<AudioListener>();

            // Simple rifle "view model"
            var rifle = GameObject.CreatePrimitive(PrimitiveType.Cube);
            rifle.name = "Rifle";
            rifle.transform.SetParent(cameraObject.transform, false);
            rifle.transform.localPosition = new Vector3(0.25f, -0.22f, 0.6f);
            rifle.transform.localScale = new Vector3(0.08f, 0.1f, 0.55f);
            Object.DestroyImmediate(rifle.GetComponent<Collider>());
            rifle.GetComponent<Renderer>().sharedMaterial = dark;

            var movement = player.AddComponent<PlayerController>();
            movement.cameraPivot = pivot.transform;

            var shooter = player.AddComponent<PlayerShooter>();
            shooter.cam = cam;

            player.AddComponent<Health>();
            return player;
        }

        private static Transform[] BuildSpawnPoints()
        {
            Vector3[] positions =
            {
                new Vector3(-24f, 0f, 24f), new Vector3(24f, 0f, 24f), new Vector3(0f, 0f, 26f),
                new Vector3(-26f, 0f, 4f), new Vector3(26f, 0f, 4f), new Vector3(10f, 0f, 20f)
            };

            var root = new GameObject("SpawnPoints");
            var points = new List<Transform>();
            for (int i = 0; i < positions.Length; i++)
            {
                var point = new GameObject("Spawn_" + i).transform;
                point.SetParent(root.transform, false);
                point.position = positions[i];
                points.Add(point);
            }

            return points.ToArray();
        }

        private static PatrolRoute[] BuildPatrolRoutes()
        {
            var root = new GameObject("PatrolRoutes");

            Vector3[][] layouts =
            {
                new[] { new Vector3(-20f, 0f, 24f), new Vector3(-8f, 0f, 14f), new Vector3(0f, 0f, 24f), new Vector3(10f, 0f, 12f) },
                new[] { new Vector3(24f, 0f, 4f), new Vector3(10f, 0f, 10f), new Vector3(14f, 0f, -12f), new Vector3(26f, 0f, -14f) },
                new[] { new Vector3(-24f, 0f, 10f), new Vector3(-12f, 0f, 0f), new Vector3(-14f, 0f, -18f), new Vector3(-24f, 0f, -26f) },
                new[] { new Vector3(0f, 0f, 0f), new Vector3(8f, 0f, 8f), new Vector3(-8f, 0f, -2f), new Vector3(4f, 0f, -10f) }
            };

            var routes = new List<PatrolRoute>();
            for (int r = 0; r < layouts.Length; r++)
            {
                var routeObject = new GameObject("Route_" + r);
                routeObject.transform.SetParent(root.transform, false);
                var route = routeObject.AddComponent<PatrolRoute>();

                var waypoints = new List<Transform>();
                for (int p = 0; p < layouts[r].Length; p++)
                {
                    var waypoint = new GameObject("WP_" + p).transform;
                    waypoint.SetParent(routeObject.transform, false);
                    waypoint.position = layouts[r][p];
                    waypoints.Add(waypoint);
                }

                route.points = waypoints.ToArray();
                routes.Add(route);
            }

            return routes.ToArray();
        }

        private static void BuildGameManager(GameObject player, EnemyAgent enemyPrefab, Transform[] spawnPoints, PatrolRoute[] routes)
        {
            var go = new GameObject("GameManager");
            var manager = go.AddComponent<GameManager>();
            var spawner = go.AddComponent<EnemySpawner>();
            go.AddComponent<HUD>();

            spawner.enemyPrefab = enemyPrefab;
            spawner.spawnPoints = spawnPoints;
            spawner.routes = routes;

            manager.playerHealth = player.GetComponent<Health>();
            manager.playerController = player.GetComponent<PlayerController>();
            manager.playerShooter = player.GetComponent<PlayerShooter>();
            manager.spawner = spawner;
        }

        // ------------------------------------------------------------------ enemy prefab

        private static EnemyAgent BuildEnemyPrefab(Material body, Material gunMaterial)
        {
            var root = new GameObject("Enemy");

            var capsule = root.AddComponent<CapsuleCollider>();
            capsule.center = new Vector3(0f, 1f, 0f);
            capsule.height = 2f;
            capsule.radius = 0.5f;

            var agent = root.AddComponent<NavMeshAgent>();
            agent.radius = 0.5f;
            agent.height = 2f;
            agent.speed = 3.5f;
            agent.acceleration = 14f;
            agent.angularSpeed = 360f;
            agent.stoppingDistance = 0.2f;

            root.AddComponent<Health>();
            root.AddComponent<EnemySensor>();
            var enemy = root.AddComponent<EnemyAgent>();

            // Both brains start disabled; EnemyAgent.SetMode enables exactly one of them.
            var fsm = root.AddComponent<EnemyFSMBrain>();
            fsm.enabled = false;
            var tree = root.AddComponent<EnemyBTBrain>();
            tree.enabled = false;

            root.AddComponent<EnemyDebugOverlay>();

            var bodyObject = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            bodyObject.name = "Body";
            bodyObject.transform.SetParent(root.transform, false);
            bodyObject.transform.localPosition = new Vector3(0f, 1f, 0f);
            Object.DestroyImmediate(bodyObject.GetComponent<Collider>());
            bodyObject.GetComponent<Renderer>().sharedMaterial = body;

            var gun = GameObject.CreatePrimitive(PrimitiveType.Cube);
            gun.name = "Gun";
            gun.transform.SetParent(root.transform, false);
            gun.transform.localPosition = new Vector3(0.35f, 1.15f, 0.45f);
            gun.transform.localScale = new Vector3(0.12f, 0.15f, 0.7f);
            Object.DestroyImmediate(gun.GetComponent<Collider>());
            gun.GetComponent<Renderer>().sharedMaterial = gunMaterial;

            enemy.bodyRenderer = bodyObject.GetComponent<Renderer>();

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Object.DestroyImmediate(root);
            return prefab.GetComponent<EnemyAgent>();
        }

        // ------------------------------------------------------------------ helpers

        private static GameObject Box(string name, Transform parent, Vector3 position, Vector3 scale, Material material)
        {
            var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            box.name = name;
            box.transform.SetParent(parent, false);
            box.transform.localPosition = position;
            box.transform.localScale = scale;
            box.GetComponent<Renderer>().sharedMaterial = material;
            return box;
        }

        private static Material MakeMaterial(string name, Color color)
        {
            string path = MaterialFolder + "/" + name + ".mat";

            var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing != null)
            {
                existing.color = color;
                return existing;
            }

            Shader shader = Shader.Find("Standard");
            if (shader == null) shader = Shader.Find("Universal Render Pipeline/Lit");

            var material = new Material(shader) { name = name };
            material.color = color;
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;

            string parent = Path.GetDirectoryName(path).Replace('\\', '/');
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }
    }
}
