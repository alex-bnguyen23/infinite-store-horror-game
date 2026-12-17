using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace InfiniteStore
{
    // Keeps the number of active employees at the difficulty target (game rules, section 4).
    // All employees are created once; spawning and despawning only reuse the pool.
    public sealed class EmployeeDirector : MonoBehaviour
    {
        public const float DespawnDistance = 24f;

        [SerializeField] EmployeeAI employeePrefab;
        [SerializeField] PlayerController player;
        [SerializeField] StoreGenerator store;
        [SerializeField] NavMeshBaker navMesh;

        readonly List<EmployeeAI> idle = new List<EmployeeAI>(Difficulty.MaxEmployees);
        readonly List<EmployeeAI> active = new List<EmployeeAI>(Difficulty.MaxEmployees);
        float nextCheck;

        public int ActiveCount => active.Count;
        public IReadOnlyList<EmployeeAI> Active => active;

        void Awake()
        {
            // Instantiate under an inactive holder so no NavMeshAgent wakes up before the NavMesh exists.
            var holder = new GameObject("Employee Pool");
            holder.SetActive(false);
            holder.transform.SetParent(transform, false);
            for (int i = 0; i < Difficulty.MaxEmployees; i++)
            {
                var e = Instantiate(employeePrefab, holder.transform);
                e.name = $"Employee {i + 1}";
                e.gameObject.SetActive(false);
                e.transform.SetParent(transform, false);
                idle.Add(e);
            }
            Destroy(holder);
        }

        void Update()
        {
            var gm = GameManager.Instance;
            if (gm == null || gm.State != RunState.Running || !navMesh.HasNavMesh) return;
            if (Time.time < nextCheck) return;
            nextCheck = Time.time + 0.5f;

            Vector3 p = player.transform.position;
            for (int i = active.Count - 1; i >= 0; i--)
            {
                var e = active[i];
                bool tooFar = (e.transform.position - p).sqrMagnitude > DespawnDistance * DespawnDistance;
                if ((tooFar && !e.IsHunting) || !store.IsLoaded(e.transform.position))
                {
                    e.gameObject.SetActive(false);
                    active.RemoveAt(i);
                    idle.Add(e);
                }
            }

            var stage = gm.Stage;
            if (active.Count < stage.Employees && idle.Count > 0) TrySpawn(stage);
        }

        void TrySpawn(in DifficultyStage stage)
        {
            float radius = Difficulty.SpawnDistance(stage);
            Vector3 origin = player.transform.position;
            Vector3 forward = player.Forward;

            for (int attempt = 0; attempt < 10; attempt++)
            {
                // Prefer the space ahead of the player so pressure stays where they are going.
                float angle = attempt < 6 ? Random.Range(-100f, 100f) : Random.Range(0f, 360f);
                Vector3 dir = Quaternion.Euler(0f, angle, 0f) * forward;
                Vector3 candidate = origin + dir * (radius + Random.Range(0f, 3f));
                if (!NavMesh.SamplePosition(candidate, out var hit, 2f, NavMesh.AllAreas)) continue;
                if ((hit.position - origin).sqrMagnitude < radius * radius) continue;
                if (!store.IsLoaded(hit.position)) continue;

                var e = idle[idle.Count - 1];
                idle.RemoveAt(idle.Count - 1);
                e.Activate(hit.position, player);
                active.Add(e);
                return;
            }
        }
    }
}
