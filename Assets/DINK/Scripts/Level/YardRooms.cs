using System.Collections.Generic;
using System.Linq;
using UnityEngine;

internal sealed class YardRooms
{
    internal const float HalfRoom = 7.4f;
    internal const float CellSize = 20f;
    internal const float WallHeight = 4.4f;
    internal const float DoorWidth = 6.4f;
    private const float Thickness = 0.4f;

    internal sealed class Room
    {
        internal readonly Vector2Int Cell;
        internal readonly int Depth;
        internal readonly Dictionary<Vector2Int, float> Doors = new();
        internal Vector3 Center => new(Cell.x * CellSize, 0f, Cell.y * CellSize);

        internal Room(Vector2Int cell, int depth)
        {
            Cell = cell;
            Depth = depth;
        }
    }

    private static readonly Vector2Int[] Directions =
        { Vector2Int.right, Vector2Int.up, Vector2Int.left, Vector2Int.down };

    private readonly Transform root;
    private readonly YardScenery scenery;
    private readonly Material ground;
    private readonly Material wall;
    private readonly int obstacleLayer;
    private readonly System.Random random;
    private readonly Dictionary<Vector2Int, Room> cells = new();
    internal readonly List<Room> Rooms = new();
    internal string Code { get; private set; }

    internal YardRooms(Transform root, Material ground, Material wall, int obstacleLayer, System.Random random)
    {
        this.root = root;
        scenery = root.gameObject.AddComponent<YardScenery>();
        this.ground = ground;
        this.wall = wall;
        this.obstacleLayer = obstacleLayer;
        this.random = random;
    }

    internal void Build(int count, GameObject[] modules)
    {
        AddRoom(Vector2Int.zero, 0);
        while (Rooms.Count < count)
        {
            var frontier = new List<(Room room, Vector2Int direction)>();
            foreach (Room room in Rooms)
            foreach (Vector2Int direction in Directions)
            {
                Vector2Int cell = room.Cell + direction;
                if (cell.x >= 0 && cell.x < 3 && cell.y >= 0 && cell.y < 2 && !cells.ContainsKey(cell))
                    frontier.Add((room, direction));
            }

            var edge = frontier[random.Next(frontier.Count)];
            var next = AddRoom(edge.room.Cell + edge.direction, edge.room.Depth + 1);
            float offset = random.Next(2) == 0 ? -1.65f : 1.65f;
            edge.room.Doors.Add(edge.direction, offset);
            next.Doors.Add(-edge.direction, offset);
            CreateCorridor(edge.room, edge.direction, offset);
        }

        var codes = new List<string>();
        for (int index = 0; index < Rooms.Count; index++)
        {
            Room room = Rooms[index];
            var group = new GameObject(index == 0 ? "Dispatch Room" : $"Room {index}").transform;
            group.SetParent(root, false);
            group.position = room.Center;
            Box(group, "Room Floor", room.Center - Vector3.up * 0.2f,
                new Vector3(HalfRoom * 2, .4f, HalfRoom * 2), ground, 0);

            foreach (Vector2Int direction in Directions)
                CreateWall(group, room, direction);

            int kind = -1;
            int turn = 0;
            Transform sceneryModule = null;
            if (index > 0)
            {
                kind = (index - 1) % modules.Length;
                turn = random.Next(4);
                GameObject prefab = modules[kind];
                GameObject module = Object.Instantiate(prefab, room.Center,
                    Quaternion.Euler(0f, 90f * turn, 0f), group);
                module.name = prefab.name;
                sceneryModule = module.transform;
                if (kind == 1)
                {
                    WidenContainerGap(module.transform.Find("Container A"), -2.85f);
                    WidenContainerGap(module.transform.Find("Container B"), 2.85f);
                }
            }

            scenery.Decorate(group, kind, sceneryModule);
            string doors = string.Join("", Directions.Select(direction =>
                room.Doors.TryGetValue(direction, out float opening) ? opening > 0f ? "+" : "-" : "x"));
            codes.Add($"{room.Cell.x}{room.Cell.y}:{doors}:{kind}{turn}");
        }

        Code = string.Join("/", codes);
    }

    private static void WidenContainerGap(Transform container, float x)
    {
        if (container == null)
            return;

        Vector3 position = container.localPosition;
        position.x = x;
        container.localPosition = position;
    }

    internal static Vector3 Axis(Vector2Int direction) => new(direction.x, 0f, direction.y);
    internal static Vector3 Tangent(Vector2Int direction) => direction.x != 0 ? Vector3.forward : Vector3.right;

    private Room AddRoom(Vector2Int cell, int depth)
    {
        var room = new Room(cell, depth);
        Rooms.Add(room);
        cells.Add(cell, room);
        return room;
    }

    private void CreateCorridor(Room room, Vector2Int direction, float offset)
    {
        var group = new GameObject("Link Corridor").transform;
        group.SetParent(root, false);
        Vector3 tangent = Tangent(direction);
        Vector3 center = room.Center + Axis(direction) * (CellSize * 0.5f) + tangent * offset;
        float length = CellSize - HalfRoom * 2;
        Vector3 Size(float w, float h, float l) => direction.x != 0 ? new Vector3(l, h, w) : new Vector3(w, h, l);
        Box(group, "Corridor Floor", center - Vector3.up * .2f, Size(DoorWidth, .4f, length + .25f), ground, 0);
        foreach (int sign in new[] { -1, 1 })
        {
            Vector3 side = center + tangent * sign * (DoorWidth * .5f + Thickness * .5f);
            Box(group, "Corridor Wall", side + Vector3.up * (WallHeight * .5f),
                Size(Thickness, WallHeight, length + Thickness), wall, obstacleLayer);
        }
    }

    private void CreateWall(Transform group, Room room, Vector2Int direction)
    {
        float limit = HalfRoom + Thickness * .5f;
        if (!room.Doors.TryGetValue(direction, out float offset))
        {
            Segment(-limit, limit);
            return;
        }

        Segment(-limit, offset - DoorWidth * .5f);
        Segment(offset + DoorWidth * .5f, limit);

        void Segment(float from, float to)
        {
            float length = to - from;
            Vector3 center = room.Center + Axis(direction) * HalfRoom +
                Tangent(direction) * ((from + to) * .5f) + Vector3.up * (WallHeight * .5f);
            Vector3 size = direction.x != 0 ? new Vector3(Thickness, WallHeight, length)
                : new Vector3(length, WallHeight, Thickness);
            Box(group, "Room Wall", center, size, wall, obstacleLayer);
            Vector3 inside = center - room.Center - Axis(direction) * (Thickness * .5f);
            inside.y = 0f;
            scenery.DetailWall(group, inside, Tangent(direction), length);
        }
    }

    private static void Box(Transform group, string name, Vector3 position, Vector3 size, Material material, int layer)
    {
        var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
        box.name = name;
        box.transform.SetParent(group, false);
        box.transform.position = position;
        box.transform.localScale = size;
        box.layer = layer;
        box.GetComponent<Renderer>().sharedMaterial = material;
    }
}


