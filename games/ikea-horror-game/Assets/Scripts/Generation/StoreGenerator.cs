using System;
using System.Collections.Generic;
using UnityEngine;

namespace InfiniteStore
{
    // Endless grid of 12 m showrooms around the player (game rules, section 2).
    // Cells within LoadRadius are loaded; a cell unloads once it is more than UnloadRadius cells away.
    // Every object is pooled, and a cell's contents come from (seed, x, z), so revisits look the same.
    [DefaultExecutionOrder(-40)]
    public sealed class StoreGenerator : MonoBehaviour
    {
        public const float CellSize = 12f;
        public const float CeilingHeight = 3f;
        public const int LoadRadius = 2;
        public const int UnloadRadius = 3;

        const float Half = CellSize * 0.5f;
        const float QuadrantOffset = 3f;

        [SerializeField] FurnitureCatalog catalog;
        [SerializeField] Transform player;

        [Header("Chances per showroom")]
        [SerializeField, Range(0f, 1f)] float partitionChance = 1f / 3f;
        [SerializeField, Range(0f, 1f)] float wallPanelChance = 0.2f;
        [SerializeField, Range(0f, 1f)] float emergencyLightChance = 0.25f;
        [SerializeField, Range(0f, 1f)] float flickerChance = 0.5f;
        [SerializeField, Range(0f, 1f)] float exitSignChance = 0.2f;
        [SerializeField, Range(0f, 1f)] float centrePillarChance = 0.25f;
        [SerializeField, Range(0f, 1f)] float emptyQuadrantChance = 0.12f;

        sealed class Showroom
        {
            public Vector2Int Cell;
            public GameObject Root;
            public readonly List<GameObject> Instances = new List<GameObject>(48);
            public readonly List<GameObject> Prefabs = new List<GameObject>(48);
        }

        readonly Dictionary<Vector2Int, Showroom> loaded = new Dictionary<Vector2Int, Showroom>();
        readonly Stack<Showroom> showroomPool = new Stack<Showroom>();
        readonly Dictionary<GameObject, Stack<GameObject>> objectPool = new Dictionary<GameObject, Stack<GameObject>>();
        readonly List<Vector2Int> toUnload = new List<Vector2Int>();
        Material[] materialScratch = new Material[16];

        int seed;
        Vector2Int currentCell;
        bool initialized;

        // Raised when the loaded block moves. Arg: bounds of the block, and whether it is the first build.
        public event Action<Bounds, bool> LoadedAreaChanged;

        public Bounds LoadedBounds { get; private set; }

        public static Vector2Int WorldToCell(Vector3 p) =>
            new Vector2Int(Mathf.RoundToInt(p.x / CellSize), Mathf.RoundToInt(p.z / CellSize));

        public static Vector3 CellCenter(Vector2Int c) => new Vector3(c.x * CellSize, 0f, c.y * CellSize);

        public bool IsLoaded(Vector3 worldPosition) => loaded.ContainsKey(WorldToCell(worldPosition));

        void Start()
        {
            seed = GameManager.Instance != null ? GameManager.Instance.Seed : 12345;
            currentCell = WorldToCell(player.position);
            RefreshCells(true);
            initialized = true;
        }

        void Update()
        {
            if (!initialized) return;
            Vector2Int cell = WorldToCell(player.position);
            if (cell != currentCell)
            {
                currentCell = cell;
                RefreshCells(false);
            }
        }

        void RefreshCells(bool first)
        {
            toUnload.Clear();
            foreach (var pair in loaded)
            {
                Vector2Int d = pair.Key - currentCell;
                if (Mathf.Max(Mathf.Abs(d.x), Mathf.Abs(d.y)) > UnloadRadius) toUnload.Add(pair.Key);
            }
            foreach (var c in toUnload) Unload(c);

            for (int x = -LoadRadius; x <= LoadRadius; x++)
            for (int z = -LoadRadius; z <= LoadRadius; z++)
            {
                var c = new Vector2Int(currentCell.x + x, currentCell.y + z);
                if (!loaded.ContainsKey(c)) Load(c);
            }

            Vector3 center = CellCenter(currentCell) + Vector3.up * 1.5f;
            float size = (LoadRadius * 2 + 1) * CellSize;
            LoadedBounds = new Bounds(center, new Vector3(size, 6f, size));
            LoadedAreaChanged?.Invoke(LoadedBounds, first);
        }

        void Load(Vector2Int cell)
        {
            var s = showroomPool.Count > 0 ? showroomPool.Pop() : CreateShowroom();
            s.Cell = cell;
            s.Root.name = $"Showroom {cell.x},{cell.y}";
            s.Root.transform.position = CellCenter(cell);
            s.Root.SetActive(true);
            Build(s);
            loaded.Add(cell, s);
        }

        void Unload(Vector2Int cell)
        {
            var s = loaded[cell];
            loaded.Remove(cell);
            for (int i = 0; i < s.Instances.Count; i++) Release(s.Instances[i], s.Prefabs[i]);
            s.Instances.Clear();
            s.Prefabs.Clear();
            s.Root.SetActive(false);
            showroomPool.Push(s);
        }

        Showroom CreateShowroom()
        {
            var root = new GameObject("Showroom");
            root.transform.SetParent(transform, false);
            // One walkable slab collider per cell. Navigation and the player stand on it.
            var box = root.AddComponent<BoxCollider>();
            box.center = new Vector3(0f, -0.1f, 0f);
            box.size = new Vector3(CellSize, 0.2f, CellSize);
            return new Showroom { Root = root };
        }

        void Build(Showroom s)
        {
            var rng = new Rng(Rng.Hash(seed, s.Cell.x, s.Cell.y));
            var type = (ShowroomType)rng.Range(0, 3);
            Vector3 c = CellCenter(s.Cell);

            // Shell: floor marks the showroom type, then rug and ceiling.
            var floor = Spawn(s, catalog.floorSlab, c + Vector3.down * 0.05f, Quaternion.identity);
            floor.GetComponent<Renderer>().sharedMaterial = catalog.floorMaterials[(int)type];
            Spawn(s, catalog.ceilingSlab, c + Vector3.up * (CeilingHeight + 0.05f), Quaternion.identity);

            var rug = Spawn(s, catalog.rug, c + Vector3.up * 0.005f, Quaternion.Euler(0f, rng.Chance(0.5f) ? 0f : 90f, 0f));
            rug.transform.localScale = new Vector3(rng.Range(3.5f, 5.5f), 0.01f, rng.Range(2.5f, 4f));
            rug.GetComponent<Renderer>().sharedMaterial = catalog.rugMaterials[rng.Range(0, catalog.rugMaterials.Length)];

            // Pillars: one on this cell's corner makes a full lattice; sometimes one in the middle.
            SpawnEntry(s, FurnitureId.Pillar, c + new Vector3(-Half, 0f, -Half), 0f, ref rng);
            if (rng.Chance(centrePillarChance)) SpawnEntry(s, FurnitureId.Pillar, c, 0f, ref rng);

            int partitionQuadrant = rng.Chance(partitionChance) ? rng.Range(0, 4) : -1;
            int wallQuadrant = rng.Chance(wallPanelChance) ? rng.Range(0, 4) : -1;
            if (wallQuadrant == partitionQuadrant) wallQuadrant = -1;

            var groups = ShowroomLayouts.For(type);
            for (int q = 0; q < 4; q++)
            {
                Vector3 qc = c + QuadrantCenter(q);
                float turn = 90f * rng.Range(0, 4);

                if (q == partitionQuadrant)
                {
                    Spawn(s, catalog.partition, qc, Quaternion.Euler(0f, turn, 0f));
                    continue;
                }
                if (q == wallQuadrant)
                {
                    var wall = SpawnEntry(s, FurnitureId.WallPanel, qc, turn, ref rng);
                    wall.transform.localScale = new Vector3(0.85f, 1f, 1f);
                    continue;
                }
                if (rng.Chance(emptyQuadrantChance)) continue;

                var group = groups[rng.Range(0, groups.Length)];
                Quaternion groupRotation = Quaternion.Euler(0f, turn, 0f);
                foreach (var p in group)
                {
                    Vector3 offset = groupRotation * new Vector3(p.X, 0f, p.Z);
                    SpawnEntry(s, p.Id, qc + offset, turn + p.Yaw, ref rng);
                }
            }

            // Ceiling fixtures: one in four showrooms has one on emergency power. The rest are main lights,
            // lit at the start of a run until StoreLights switches their bank off.
            int litQuadrant = rng.Chance(emergencyLightChance) ? rng.Range(0, 4) : -1;
            for (int q = 0; q < 4; q++)
            {
                Vector3 pos = c + QuadrantCenter(q) + Vector3.up * CeilingHeight;
                float yaw = rng.Chance(0.5f) ? 0f : 90f;
                if (q == litQuadrant)
                {
                    var lit = SpawnEntry(s, FurnitureId.CeilingLightLit, pos, yaw, ref rng);
                    var emergency = lit.GetComponentInChildren<EmergencyLight>();
                    if (emergency != null) emergency.Configure(rng.Chance(flickerChance), rng.Range(0f, 100f));
                }
                else
                {
                    var fixture = SpawnEntry(s, FurnitureId.CeilingLight, pos, yaw, ref rng);
                    if (fixture.TryGetComponent(out CeilingFixture main)) main.Configure(BankRoll(s.Cell, q));
                }
            }

            // Exit signs hang over a lane and lead nowhere.
            if (rng.Chance(exitSignChance))
            {
                bool alongZ = rng.Chance(0.5f);
                float side = rng.Chance(0.5f) ? QuadrantOffset : -QuadrantOffset;
                Vector3 pos = c + (alongZ ? new Vector3(0f, CeilingHeight - 0.05f, side) : new Vector3(side, CeilingHeight - 0.05f, 0f));
                SpawnEntry(s, FurnitureId.ExitSign, pos, alongZ ? 0f : 90f, ref rng);
            }
        }

        // Its own hash, not the showroom's rng, so lights out doesn't change any layout.
        float BankRoll(Vector2Int cell, int q) =>
            (Rng.Hash(seed ^ 0x4C696768, cell.x * 2 + (q & 1), cell.y * 2 + (q >> 1)) & 0xFFFFFF) / 16777216f;

        static Vector3 QuadrantCenter(int q) =>
            new Vector3((q & 1) == 0 ? -QuadrantOffset : QuadrantOffset, 0f, (q & 2) == 0 ? -QuadrantOffset : QuadrantOffset);

        GameObject SpawnEntry(Showroom s, FurnitureId id, Vector3 position, float yaw, ref Rng rng)
        {
            ref readonly var entry = ref catalog.Get(id);
            var go = Spawn(s, entry.prefab, position, Quaternion.Euler(0f, yaw, 0f));
            if (entry.accentSlots != null && entry.accentSlots.Length > 0 && catalog.accentMaterials.Length > 0)
                Recolor(go.GetComponent<MeshRenderer>(), entry.accentSlots, rng.Range(0, catalog.accentMaterials.Length));
            return go;
        }

        void Recolor(MeshRenderer renderer, int[] slots, int pick)
        {
            if (renderer == null) return;
            var source = renderer.sharedMaterials;
            if (materialScratch.Length != source.Length) materialScratch = new Material[source.Length];
            Array.Copy(source, materialScratch, source.Length);
            var accents = catalog.accentMaterials;
            for (int k = 0; k < slots.Length; k++)
            {
                int slot = slots[k];
                if (slot < materialScratch.Length) materialScratch[slot] = accents[(pick + k) % accents.Length];
            }
            renderer.sharedMaterials = materialScratch;
        }

        GameObject Spawn(Showroom s, GameObject prefab, Vector3 position, Quaternion rotation)
        {
            GameObject go;
            if (objectPool.TryGetValue(prefab, out var stack) && stack.Count > 0)
            {
                go = stack.Pop();
                go.transform.SetParent(s.Root.transform, false);
                go.transform.SetPositionAndRotation(position, rotation);
                go.transform.localScale = prefab.transform.localScale;
                go.SetActive(true);
            }
            else
            {
                go = Instantiate(prefab, position, rotation, s.Root.transform);
            }
            s.Instances.Add(go);
            s.Prefabs.Add(prefab);
            return go;
        }

        void Release(GameObject go, GameObject prefab)
        {
            go.SetActive(false);
            if (!objectPool.TryGetValue(prefab, out var stack))
            {
                stack = new Stack<GameObject>();
                objectPool.Add(prefab, stack);
            }
            stack.Push(go);
        }
    }
}
