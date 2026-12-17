using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace InfiniteStore
{
    // Rebuilds one NavMesh over the loaded block of showrooms whenever the block moves.
    // Built from physics colliders on the geometry layers, so employees path around furniture.
    public sealed class NavMeshBaker : MonoBehaviour
    {
        public const float AgentRadius = 0.35f;
        public const float AgentHeight = 2.0f;

        [SerializeField] StoreGenerator store;
        [SerializeField] LayerMask geometryLayers = 1; // Default

        readonly List<NavMeshBuildSource> sources = new List<NavMeshBuildSource>(512);
        readonly List<NavMeshBuildMarkup> markups = new List<NavMeshBuildMarkup>();
        NavMeshData data;
        NavMeshDataInstance instance;
        AsyncOperation pendingBuild;
        Bounds pendingBounds;
        bool dirty;

        public bool HasNavMesh { get; private set; }

        void OnEnable()
        {
            data = new NavMeshData();
            instance = NavMesh.AddNavMeshData(data);
            store.LoadedAreaChanged += OnLoadedAreaChanged;
        }

        void OnDisable()
        {
            store.LoadedAreaChanged -= OnLoadedAreaChanged;
            instance.Remove();
        }

        void OnLoadedAreaChanged(Bounds bounds, bool first)
        {
            if (first)
            {
                Collect(bounds);
                NavMeshBuilder.UpdateNavMeshData(data, BuildSettings(), sources, bounds);
                HasNavMesh = true;
                return;
            }
            pendingBounds = bounds;
            dirty = true;
        }

        void Update()
        {
            if (!dirty || (pendingBuild != null && !pendingBuild.isDone)) return;
            dirty = false;
            Collect(pendingBounds);
            pendingBuild = NavMeshBuilder.UpdateNavMeshDataAsync(data, BuildSettings(), sources, pendingBounds);
        }

        void Collect(Bounds bounds)
        {
            Physics.SyncTransforms();
            NavMeshBuilder.CollectSources(bounds, geometryLayers, NavMeshCollectGeometry.PhysicsColliders, 0, markups, sources);
        }

        static NavMeshBuildSettings BuildSettings()
        {
            var s = NavMesh.GetSettingsByID(0);
            s.agentRadius = AgentRadius;
            s.agentHeight = AgentHeight;
            s.agentClimb = 0.3f;
            s.agentSlope = 30f;
            return s;
        }
    }
}
