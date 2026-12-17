namespace InfiniteStore
{
    public readonly struct Placement
    {
        public readonly FurnitureId Id;
        public readonly float X, Z, Yaw;

        public Placement(FurnitureId id, float x, float z, float yaw = 0f)
        {
            Id = id; X = x; Z = z; Yaw = yaw;
        }
    }

    // Furniture groups. Each fits inside one 3.5 m x 3.5 m quadrant of a showroom in any rotation,
    // so the lanes along the cell edges and through the cell centre always stay clear.
    // Local +Z is the group's "front"; the whole group is turned 0/90/180/270 degrees when placed.
    public static class ShowroomLayouts
    {
        static Placement P(FurnitureId id, float x, float z, float yaw = 0f) => new Placement(id, x, z, yaw);

        public static readonly Placement[][] LivingRoom =
        {
            new[] { P(FurnitureId.Sofa, 0f, -1.1f), P(FurnitureId.CoffeeTable, 0f, 0.1f), P(FurnitureId.Armchair, -1.2f, 0.9f, 135f) },
            new[] { P(FurnitureId.TvCabinet, 0f, -1.45f), P(FurnitureId.Armchair, -0.6f, 0.7f, 180f), P(FurnitureId.Armchair, 0.6f, 0.7f, 180f) },
            new[] { P(FurnitureId.Bookshelf, -0.55f, -1.5f), P(FurnitureId.Bookshelf, 0.55f, -1.5f), P(FurnitureId.Armchair, 0f, 0.2f, 180f), P(FurnitureId.FloorLamp, 1.35f, -1.35f) },
            new[] { P(FurnitureId.Sofa, 0f, -1.1f), P(FurnitureId.FloorLamp, -1.45f, -1.35f), P(FurnitureId.CoffeeTable, 0f, 0.2f), P(FurnitureId.Bookshelf, 1.2f, 1.2f, 90f) },
        };

        public static readonly Placement[][] Bedroom =
        {
            new[] { P(FurnitureId.DoubleBed, 0f, -0.55f), P(FurnitureId.BedsideTable, -1.25f, -1.4f), P(FurnitureId.BedsideTable, 1.25f, -1.4f) },
            new[] { P(FurnitureId.Wardrobe, -0.8f, -1.4f), P(FurnitureId.Bookshelf, 0.85f, -1.5f), P(FurnitureId.FloorLamp, 1.3f, 0.8f) },
            new[] { P(FurnitureId.Desk, 0f, -1.35f), P(FurnitureId.Chair, 0f, -0.6f, 180f), P(FurnitureId.FloorLamp, 1.35f, -1.35f), P(FurnitureId.Wardrobe, 0f, 1.3f, 180f) },
            new[] { P(FurnitureId.DoubleBed, -0.3f, -0.55f), P(FurnitureId.BedsideTable, 1.0f, -1.4f), P(FurnitureId.Wardrobe, 1.25f, 0.6f, 270f) },
        };

        public static readonly Placement[][] Kitchen =
        {
            new[] { P(FurnitureId.KitchenSink, -0.45f, -1.4f), P(FurnitureId.Refrigerator, 0.95f, -1.35f) },
            new[] { P(FurnitureId.KitchenIsland, 0f, 0f), P(FurnitureId.Refrigerator, -1.3f, -1.3f) },
            new[] { P(FurnitureId.DiningTable, 0f, 0f), P(FurnitureId.Chair, -0.5f, -0.75f), P(FurnitureId.Chair, 0.5f, -0.75f), P(FurnitureId.Chair, -0.5f, 0.75f, 180f), P(FurnitureId.Chair, 0.5f, 0.75f, 180f) },
            new[] { P(FurnitureId.KitchenSink, 0f, -1.4f), P(FurnitureId.KitchenIsland, 0f, 0.5f) },
        };

        public static Placement[][] For(ShowroomType type) => type switch
        {
            ShowroomType.LivingRoom => LivingRoom,
            ShowroomType.Bedroom => Bedroom,
            _ => Kitchen,
        };
    }
}
