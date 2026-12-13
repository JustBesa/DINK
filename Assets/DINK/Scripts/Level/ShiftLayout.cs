using System.Collections.Generic;
using Unity.AI.Navigation;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

[DefaultExecutionOrder(-100)]
public sealed class ShiftLayout : MonoBehaviour
{
    [SerializeField] private YardPrototype rover;
    [SerializeField] private NavMeshSurface navigation;
    [SerializeField] private YardRobot[] robots;
    [SerializeField] private GameObject[] oldLayout;
    [SerializeField] private GameObject[] modules;
    [SerializeField] private PrototypeScrap[] scrapTemplates;

    [SerializeField] private GameObject skillCabinetPrefab;
    [SerializeField] private Material groundMaterial;
    [SerializeField] private Material wallMaterial;
    private readonly List<SkillCabinet> skillCabinets = new();

    public IReadOnlyList<SkillCabinet> SkillCabinets => skillCabinets;

    private static int nextDifficulty = 1;
    private static int? nextSeed;

    public int Difficulty { get; private set; }
    public int Seed { get; private set; }
    public RushSalvage Rush { get; private set; }
    public string LayoutCode { get; private set; }
    internal YardRooms GeneratedYard { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetShiftSelection()
    {
        nextDifficulty = 1;
        nextSeed = null;
    }

    public static void ConfigureNextShift(int difficulty, int? seed = null)
    {
        nextDifficulty = Mathf.Clamp(difficulty, 1, 3);
        nextSeed = seed;
    }

    public void LoadShift(int difficulty)
    {
        ConfigureNextShift(difficulty);
        SceneManager.LoadScene(gameObject.scene.name);
    }

    private void Start()
    {
        Difficulty = nextDifficulty;
        Seed = nextSeed ?? Random.Range(1, int.MaxValue);
        nextSeed = null;
        var random = new System.Random(Seed);
        var agents = new List<NavMeshAgent>();
        foreach (YardRobot robot in robots)
        {
            var agent = robot.GetComponent<NavMeshAgent>();
            agent.enabled = false;
            agents.Add(agent);
        }

        foreach (GameObject item in oldLayout)
            item.SetActive(false);
        foreach (PrototypeScrap template in scrapTemplates)
            template.gameObject.SetActive(false);

        GeneratedYard = new YardRooms(transform, groundMaterial, wallMaterial, YardPrototype.YardObstacleLayer, random);
        GeneratedYard.Build(Difficulty + 3, modules);
        LayoutCode = GeneratedYard.Code;
        PopulateRooms(GeneratedYard, random);
        rover.SetShiftRules(Difficulty switch { 1 => 40, 2 => 70, _ => 90 },
            Difficulty switch { 1 => 90f, 2 => 105f, _ => 115f });
        Physics.SyncTransforms();
        navigation.BuildNavMesh();
        YardCameraClearance.AddCameraVolumes(transform);
        Physics.SyncTransforms();
        PlaceRobots(GeneratedYard, agents);
        ShiftLighting.Apply(rover, Difficulty, GeneratedYard);

        Rush = gameObject.AddComponent<RushSalvage>();
        Rush.Begin(rover, scrapTemplates[scrapTemplates.Length - 1], Difficulty, Seed, RushPositions(GeneratedYard));
    }

    private void PopulateRooms(YardRooms yard, System.Random random)
    {
        var rooms = new List<YardRooms.Room>(yard.Rooms);
        YardRooms.Room entry = rooms[0];
        rooms.RemoveAt(0);
        rooms.Sort((a, b) => a.Depth.CompareTo(b.Depth));

        Vector3 sale = entry.Center + new Vector3(0f, 0f, -3.55f);
        rover.sellZone.transform.position = new Vector3(sale.x, rover.sellZone.transform.position.y, sale.z);
        Vector2Int exit = Vector2Int.up;
        foreach (Vector2Int door in entry.Doors.Keys)
        {
            exit = door;
            break;
        }
        var controller = rover.GetComponent<CharacterController>();
        controller.enabled = false;
        rover.transform.SetPositionAndRotation(entry.Center + Vector3.up * .12f,
            Quaternion.LookRotation(YardRooms.Axis(exit)));
        controller.enabled = true;

        var locations = new[] { new Vector3(-5.65f, 0f, -3.5f), new Vector3(5.65f, 0f, 3.5f),
            new Vector3(-5.65f, 0f, 3.5f), new Vector3(5.65f, 0f, -3.5f) };
        Shuffle(locations, random);
        int count = Difficulty == 1 ? 6 : Difficulty == 2 ? 8 : 10;
        for (int index = 0; index < count; index++)
        {
            var center = rooms[index % rooms.Count].Center;
            PrototypeScrap template = scrapTemplates[index % scrapTemplates.Length];
            Vector3 point = center + locations[index / rooms.Count] + Vector3.up * template.transform.position.y;
            PrototypeScrap piece = Instantiate(template, point, Quaternion.Euler(0f, 90f, 0f));
            piece.name = $"{template.name} {index + 1}";
            piece.gameObject.SetActive(true);
        }

        if (skillCabinetPrefab == null)
            return;

        int first = random.Next(rooms.Count - 1);
        int second = random.Next(first + 1, rooms.Count);
        SpawnSkillCabinet(rooms[first], random);
        SpawnSkillCabinet(rooms[second], random);
    }

    private void SpawnSkillCabinet(YardRooms.Room room, System.Random random)
    {
        float side = random.Next(2) == 0 ? -1f : 1f;
        Vector3 point = room.Center + new Vector3(side * 5.65f, 0f, 0f);
        Quaternion facing = Quaternion.Euler(0f, side * 90f, 0f);
        skillCabinets.Add(Instantiate(skillCabinetPrefab, point, facing, transform).GetComponent<SkillCabinet>());
    }

    private void PlaceRobots(YardRooms yard, List<NavMeshAgent> agents)
    {
        var rooms = new List<YardRooms.Room>(yard.Rooms);
        rooms.Sort((a, b) => a.Depth.CompareTo(b.Depth));
        for (int index = 0; index < robots.Length; index++)
        {
            YardRobot robot = robots[index];
            NavMeshAgent agent = agents[index];
            bool scavenger = robot.role == YardRobot.Role.Scavenger;
            YardRooms.Room home = scavenger ? rooms[1] : rooms[rooms.Count - 1];
            YardRooms.Room away = scavenger ? rooms[2] : rooms[rooms.Count - 2];
            Vector3 start = home.Center + new Vector3(scavenger ? -3.8f : 3.8f, 0f, 3.9f);

            robot.patrolPoints[0].position = away.Center;
            robot.patrolPoints[1].position = home.Center + new Vector3(0f, 0f, -4.3f);
            robot.patrolPoints[2].position = home.Center;
            if (scavenger)
                robot.dropOff.position = home.Center + new Vector3(-3.7f, 0f, -4.15f);
            else
                agent.speed += (Difficulty - 1) * 0.3f;

            if (!NavMesh.SamplePosition(start, out NavMeshHit hit, 2f, agent.areaMask))
            {
                Debug.LogError($"Could not place {robot.name} on NavMesh for seed {Seed}.", this);
                continue;
            }

            robot.transform.SetPositionAndRotation(hit.position,
                Quaternion.LookRotation((robot.patrolPoints[0].position - start).normalized));
            agent.enabled = true;
        }
    }

    private static Vector3[] RushPositions(YardRooms yard)
    {
        var rooms = new List<YardRooms.Room>(yard.Rooms);
        rooms.Sort((a, b) => b.Depth.CompareTo(a.Depth));
        return new[]
        {
            rooms[0].Center + new Vector3(-1.8f, .6f, 4.5f),
            rooms[0].Center + new Vector3(1.8f, .6f, -4.5f),
            rooms[1].Center + new Vector3(-1.8f, .6f, 4.5f),
            rooms[1].Center + new Vector3(1.8f, .6f, -4.5f)
        };
    }

    private static void Shuffle<T>(T[] values, System.Random random)
    {
        for (int index = values.Length - 1; index > 0; index--)
        {
            int other = random.Next(index + 1);
            (values[index], values[other]) = (values[other], values[index]);
        }
    }
}








