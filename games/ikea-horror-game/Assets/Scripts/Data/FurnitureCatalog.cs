using System;
using UnityEngine;

namespace InfiniteStore
{
    public enum ShowroomType { LivingRoom, Bedroom, Kitchen }

    // Order matters: FurnitureCatalog.entries is indexed by this enum.
    public enum FurnitureId
    {
        Sofa, Armchair, CoffeeTable, TvCabinet, Bookshelf,
        DoubleBed, Wardrobe, BedsideTable, Desk,
        KitchenSink, KitchenIsland, Refrigerator, DiningTable, Chair,
        FloorLamp, WallPanel, Pillar, CeilingLight, CeilingLightLit, ExitSign,
    }

    [Serializable]
    public struct FurnitureEntry
    {
        public FurnitureId id;
        public GameObject prefab;
        [Tooltip("Material slots that get a random accent color per instance.")]
        public int[] accentSlots;
    }

    // Built by Infinite Store > Build Game Scene. Holds every prefab and material the store generator places.
    [CreateAssetMenu(menuName = "Infinite Store/Furniture Catalog")]
    public sealed class FurnitureCatalog : ScriptableObject
    {
        public FurnitureEntry[] entries;

        [Header("Showroom shell")]
        public GameObject floorSlab;
        public GameObject ceilingSlab;
        public GameObject rug;
        public GameObject partition;

        [Header("Materials")]
        [Tooltip("Indexed by ShowroomType.")]
        public Material[] floorMaterials;
        public Material[] rugMaterials;
        public Material[] accentMaterials;

        public ref readonly FurnitureEntry Get(FurnitureId id) => ref entries[(int)id];
    }
}
