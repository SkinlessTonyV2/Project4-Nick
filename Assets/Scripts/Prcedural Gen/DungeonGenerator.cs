using System.Collections;
using System.Collections.Generic;
using Unity.AI.Navigation;
using UnityEngine;
using UnityEngine.AI;

public class DungeonGenerator : MonoBehaviour
{
    public const int MaxEnvironments = 3;

    // Name of the empty child object in the boss arena that marks where the player appears
    private const string BossSpawnName = "PlayerSpawn";

    public class Cell
    {
        public bool visited = false;
        public bool[] status = new bool[4];
    }

    [System.Serializable]
    public class Rule
    {
        public GameObject room;
        public Vector2Int minPosition;
        public Vector2Int maxPosition;

        public bool obligatory;

        [Tooltip("Rooms of this type can't spawn closer than this many steps (cells) to another room of the same type. 2 = never next to each other, 3 = at least 3 steps apart. 0 = no limit. Ignored for obligatory rooms.")]
        public int minCellsFromSame = 0;

        public int ProbabilityOfSpawning(int x, int y)
        {
            // 0 - cannot spawn 1 - can spawn 2 - HAS to spawn

            // A normal room left at the default (0,0) to (0,0) range can spawn anywhere
            if (!obligatory && minPosition == Vector2Int.zero && maxPosition == Vector2Int.zero)
            {
                return 1;
            }

            if (x >= minPosition.x && x <= maxPosition.x && y >= minPosition.y && y <= maxPosition.y)
            {
                return obligatory ? 2 : 1;
            }

            return 0;
        }
    }

    [System.Serializable]
    public class DungeonEnvironment
    {
        public string name;
        public Rule[] rooms;
        [Tooltip("Room used for the final cell. Put a NextLevelTrigger object inside it so the player can leave.")]
        public GameObject exitRoom;
        [Tooltip("Optional. Room used for the start cell.")]
        public GameObject spawnRoom;
        [Tooltip("The enemy for each floor of this environment. Element 0 = floor 1, Element 1 = floor 2, Element 2 = floor 3. If there are fewer elements than floors, the last one is reused. Leave the boss out; it comes from the Boss Arena.")]
        public GameObject[] floorEnemies;
    }

    [Header("Dungeon")]
    public Vector2Int size;
    public int startPos = 0;
    public Vector2 offset;

    [Header("Progression")]
    [Tooltip("Played in order, starting at Element 0. Maximum of 3.")]
    public DungeonEnvironment[] environments = new DungeonEnvironment[MaxEnvironments];
    [Min(1)]
    public int floorsPerEnvironment = 3;

    [Header("Enemies")]
    [Tooltip("Chance that each room (except the start and exit rooms) spawns an enemy. 0 = never, 1 = every room.")]
    [Range(0f, 1f)]
    public float enemySpawnChance = 0.5f;

    [Header("Final Boss")]
    [Tooltip("Loaded after the last floor of the last environment. Add an empty child named PlayerSpawn to set where the player appears.")]
    public GameObject bossArena;

    [Header("Spawn")]
    public bool customSpawn;
    public Vector2Int spawnCell;

    [Header("Player")]
    public GameObject player;
    public float spawnHeight = 1f;
    [Tooltip("Extra offset for dungeon floors, and for the boss arena if it has no PlayerSpawn child.")]
    public Vector3 landingOffset = Vector3.zero;

    // A run = one time a level is generated (every floor, plus the boss arena)
    public static int runCount = 0;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetRunCount()
    {
        runCount = 0;
        OverallFloor = 1;
    }

    public static int OverallFloor { get; private set; } = 1;

    public int CurrentEnvironmentIndex { get; private set; } = 0;
    public int CurrentFloor { get; private set; } = 1;
    public bool InBossArena { get; private set; } = false;

    private NavMeshSurface navMeshSurface;

    List<Cell> board;

    private Dictionary<int, GameObject> spawnedRooms = new Dictionary<int, GameObject>();

    private GameObject spawnedArena;
    private bool changingRun = false;

    private int EnvironmentCount
    {
        get { return environments == null ? 0 : Mathf.Min(environments.Length, MaxEnvironments); }
    }

    // Stops the Inspector list from growing past the limit
    void OnValidate()
    {
        if (environments != null && environments.Length > MaxEnvironments)
        {
            System.Array.Resize(ref environments, MaxEnvironments);
        }
    }

    void Start()
    {
        CheckSetup();
        StartRun();
    }

    // Reports missing setup as soon as the game starts, not several floors in
    void CheckSetup()
    {
        if (EnvironmentCount == 0)
        {
            Debug.LogError("DungeonGenerator: add at least one entry to 'Environments'.", this);
        }

        for (int e = 0; e < EnvironmentCount; e++)
        {
            DungeonEnvironment env = environments[e];

            if (env == null || env.rooms == null || env.rooms.Length == 0)
            {
                Debug.LogError("DungeonGenerator: Environment " + (e + 1) + " has no rooms.", this);
            }
            else if (env.exitRoom == null)
            {
                Debug.LogWarning("DungeonGenerator: Environment " + (e + 1) + " has no Exit Room. Make sure the player has another way to reach a NextLevelTrigger.", this);
            }
        }

        if (bossArena == null)
        {
            Debug.LogError("DungeonGenerator: no Boss Arena assigned.", this);
        }
    }

    public void NextRun()
    {
        if (changingRun) return;

        if (InBossArena) return;

        bool bossIsNext = CurrentFloor >= floorsPerEnvironment && CurrentEnvironmentIndex >= EnvironmentCount - 1;

        if (bossIsNext && bossArena == null)
        {
            Debug.LogError("DungeonGenerator: can't enter the boss arena because none is assigned.", this);
            return;
        }

        changingRun = true;
        AdvanceProgress();
        StartCoroutine(NextRunRoutine());
    }

    void AdvanceProgress()
    {
        if (CurrentFloor < floorsPerEnvironment)
        {
            CurrentFloor++;
        }
        else if (CurrentEnvironmentIndex < EnvironmentCount - 1)
        {
            CurrentEnvironmentIndex++;
            CurrentFloor = 1;
        }
        else
        {
            InBossArena = true;
        }
    }

    [ContextMenu("Skip To Next Floor")]
    void SkipToNextFloor()
    {
        if (Application.isPlaying) NextRun();
    }

    IEnumerator NextRunRoutine()
    {
        foreach (Transform child in transform)
        {
            child.gameObject.SetActive(false);
            Destroy(child.gameObject);
        }

        spawnedRooms.Clear();

        // Wait a frame so the old rooms are really gone before building the new ones
        yield return null;

        StartRun();
        changingRun = false;
    }

    void StartRun()
    {
        navMeshSurface = GetComponent<NavMeshSurface>();

        runCount++;

        // Set before anything spawns, because enemies check this when they wake up
        OverallFloor = InBossArena
            ? EnvironmentCount * floorsPerEnvironment + 1
            : CurrentEnvironmentIndex * floorsPerEnvironment + CurrentFloor;

        if (InBossArena)
        {
            Debug.Log("DungeonGenerator: entering the boss arena.");
            spawnedArena = Instantiate(bossArena, Vector3.zero, Quaternion.identity, transform);
        }
        else
        {
            Debug.Log("DungeonGenerator: environment " + (CurrentEnvironmentIndex + 1) + ", floor " + CurrentFloor);
            MazeGenerator();
        }

        // Build navigation mesh once, after the level exists
        if (navMeshSurface != null)
        {
            navMeshSurface.BuildNavMesh();
        }

        if (InBossArena)
        {
            PlacePlayerInBossArena();
        }
        else
        {
            SpawnEnemies();
            PlacePlayerAtStart();
        }
    }

    // Hands this environment's enemy list and the spawned rooms to the EnemySpawner
    void SpawnEnemies()
    {
        DungeonEnvironment env = CurrentEnvironmentIndex < EnvironmentCount ? environments[CurrentEnvironmentIndex] : null;

        if (env == null) return;

        EnemySpawner.SpawnInRooms(
            env.floorEnemies,
            CurrentFloor,
            spawnedRooms,
            GetSpawnCell(),
            size.x * size.y - 1,
            enemySpawnChance,
            navMeshSurface != null);
    }

    // Moves the player into the start room
    void PlacePlayerAtStart()
    {
        int cell = GetSpawnCell();
        spawnedRooms.TryGetValue(cell, out GameObject room);

        MovePlayer(FloorPoint(room, CellPosition(cell)) + landingOffset + Vector3.up * spawnHeight);
    }

    // Moves the player to the arena's PlayerSpawn child, or its center if there isn't one
    void PlacePlayerInBossArena()
    {
        foreach (Transform t in spawnedArena.GetComponentsInChildren<Transform>())
        {
            if (t.name == BossSpawnName)
            {
                MovePlayer(t.position + Vector3.up * spawnHeight);
                return;
            }
        }

        Debug.LogWarning("DungeonGenerator: boss arena has no '" + BossSpawnName + "' child, so the player is placed at its center.");
        MovePlayer(FloorPoint(spawnedArena, Vector3.zero) + landingOffset + Vector3.up * spawnHeight);
    }

    void MovePlayer(Vector3 position)
    {
        GameObject p = player != null ? player : GameObject.FindGameObjectWithTag("Player");

        if (p == null)
        {
            Debug.LogWarning("DungeonGenerator: no player assigned and nothing tagged 'Player' found.");
            return;
        }

        Debug.Log("DungeonGenerator: placing '" + p.name + "' at " + position);

        // A CharacterController overrides direct position changes, so switch it off briefly
        CharacterController cc = p.GetComponent<CharacterController>();
        bool ccWasEnabled = cc != null && cc.enabled;
        if (ccWasEnabled) cc.enabled = false;

        p.transform.position = position;

        Rigidbody rb = p.GetComponent<Rigidbody>();
        if (rb != null)
        {
            rb.position = position;
            if (!rb.isKinematic) rb.linearVelocity = Vector3.zero;
        }

        if (ccWasEnabled) cc.enabled = true;
    }

    // World position of a cell's room
    Vector3 CellPosition(int cellIndex)
    {
        int i = cellIndex % size.x;
        int j = cellIndex / size.x;
        return new Vector3(i * offset.x, 0f, -j * offset.y);
    }

    // Center of a room's footprint at floor height. Uses the room's actual visuals,
    // so it still lands in the middle of the room even if the prefab's pivot is in a corner.
    Vector3 FloorPoint(GameObject room, Vector3 fallback)
    {
        if (room == null) return fallback;

        Renderer[] renderers = room.GetComponentsInChildren<Renderer>();
        if (renderers.Length == 0) return fallback;

        Bounds bounds = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++)
        {
            bounds.Encapsulate(renderers[i].bounds);
        }

        return new Vector3(bounds.center.x, fallback.y, bounds.center.z);
    }

    // Cell index of the room the player spawns in
    int GetSpawnCell()
    {
        if (!customSpawn)
        {
            return startPos;
        }

        Vector2Int c = spawnCell;

        if (c.x < 0 || c.x >= size.x || c.y < 0 || c.y >= size.y)
        {
            Debug.LogWarning("Spawn cell " + c + " is outside the " + size.x + "x" + size.y + " grid. Using Start Pos.");
            return startPos;
        }

        int index = c.x + c.y * size.x;

        if (index == size.x * size.y - 1)
        {
            Debug.LogWarning("Spawn cell can't be the exit room. Using Start Pos.");
            return startPos;
        }

        return index;
    }

    // Returns only the rules that won't break generation: prefab assigned and has RoomBehaviour
    Rule[] GetUsableRooms(Rule[] source)
    {
        List<Rule> usable = new List<Rule>();

        if (source != null)
        {
            for (int r = 0; r < source.Length; r++)
            {
                if (source[r] == null || source[r].room == null)
                {
                    Debug.LogError("DungeonGenerator: Environment " + (CurrentEnvironmentIndex + 1) + ", Rooms element " + r + " has no room prefab assigned, so it is skipped.");
                }
                else if (source[r].room.GetComponent<RoomBehaviour>() == null)
                {
                    Debug.LogError("DungeonGenerator: Environment " + (CurrentEnvironmentIndex + 1) + ", Rooms element " + r + " ('" + source[r].room.name + "') has no RoomBehaviour script on its prefab, so it is skipped.");
                }
                else
                {
                    usable.Add(source[r]);
                }
            }
        }

        return usable.ToArray();
    }

    // Returns the prefab if it can be used as a room, otherwise null
    GameObject UsableRoom(GameObject prefab, string label)
    {
        if (prefab == null) return null;

        if (prefab.GetComponent<RoomBehaviour>() == null)
        {
            Debug.LogError("DungeonGenerator: " + label + " ('" + prefab.name + "') has no RoomBehaviour script, so it is ignored.");
            return null;
        }

        return prefab;
    }

    // True if a room of this type already sits within the rule's minimum distance of (x, y).
    // Distance is counted in steps across the grid.
    static bool TooCloseToSame(Rule rule, List<Vector2Int> placedCells, int x, int y)
    {
        if (rule.minCellsFromSame <= 0) return false;

        foreach (Vector2Int c in placedCells)
        {
            if (Mathf.Abs(c.x - x) + Mathf.Abs(c.y - y) < rule.minCellsFromSame)
            {
                return true;
            }
        }

        return false;
    }

    void GenerateDungeon()
    {
        int lastCellIndex = size.x * size.y - 1;

        DungeonEnvironment environment = CurrentEnvironmentIndex < EnvironmentCount ? environments[CurrentEnvironmentIndex] : null;

        if (environment == null)
        {
            Debug.LogError("DungeonGenerator: no environment set up for index " + CurrentEnvironmentIndex + ".");
            return;
        }

        Rule[] rooms = GetUsableRooms(environment.rooms);
        GameObject exitRoom = UsableRoom(environment.exitRoom, "Exit Room");
        GameObject spawnRoom = UsableRoom(environment.spawnRoom, "Spawn Room");

        if (rooms.Length == 0)
        {
            Debug.LogError("DungeonGenerator: no usable rooms in environment " + (CurrentEnvironmentIndex + 1) + ". Fill in its 'Rooms' list with prefabs that have a RoomBehaviour script.");
            return;
        }

        // Where each room type has been placed so far, for the minimum-distance rule
        List<Vector2Int>[] placed = new List<Vector2Int>[rooms.Length];
        for (int k = 0; k < placed.Length; k++)
        {
            placed[k] = new List<Vector2Int>();
        }

        for (int i = 0; i < size.x; i++)
        {
            for (int j = 0; j < size.y; j++)
            {
                Cell currentCell = board[(i + j * size.x)];

                if (currentCell.visited)
                {
                    int randomRoom = -1;
                    List<int> allowedRooms = new List<int>();  // can spawn here and isn't too close to the same type
                    List<int> fittingRooms = new List<int>();  // can spawn here, ignoring distance

                    for (int k = 0; k < rooms.Length; k++)
                    {
                        int p = rooms[k].ProbabilityOfSpawning(i, j);

                        if (p == 2)
                        {
                            randomRoom = k;
                            break;
                        }
                        else if (p == 1)
                        {
                            fittingRooms.Add(k);

                            if (!TooCloseToSame(rooms[k], placed[k], i, j))
                            {
                                allowedRooms.Add(k);
                            }
                        }
                    }

                    if (randomRoom == -1)
                    {
                        // If every room type is too close here, ignore the distance rule rather than fail
                        List<int> pool = allowedRooms.Count > 0 ? allowedRooms : fittingRooms;

                        if (pool.Count > 0)
                        {
                            randomRoom = pool[Random.Range(0, pool.Count)];
                        }
                        else
                        {
                            randomRoom = 0;
                        }
                    }

                    // The final cell uses the dedicated exit room, if one is assigned
                    GameObject roomPrefab = rooms[randomRoom].room;
                    if (i + j * size.x == lastCellIndex && exitRoom != null)
                    {
                        roomPrefab = exitRoom;
                    }

                    // The start cell uses the dedicated spawn room, if one is assigned
                    if (i + j * size.x == GetSpawnCell() && spawnRoom != null)
                    {
                        roomPrefab = spawnRoom;
                    }

                    // Only rooms that really came from the list count for the distance rule
                    if (roomPrefab == rooms[randomRoom].room)
                    {
                        placed[randomRoom].Add(new Vector2Int(i, j));
                    }

                    var newRoom = Instantiate(roomPrefab, new Vector3(i * offset.x, 0f, -j * offset.y), Quaternion.identity, transform).GetComponent<RoomBehaviour>();

                    newRoom.UpdateRoom(currentCell.status);
                    newRoom.name += " " + i + "-" + j;
                    spawnedRooms[i + j * size.x] = newRoom.gameObject;
                }
            }
        }
    }

    void MazeGenerator()
    {
        board = new List<Cell>();

        for (int i = 0; i < size.x; i++)
        {
            for (int j = 0; j < size.y; j++)
            {
                board.Add(new Cell());
            }
        }

        int currentCell = GetSpawnCell();

        Stack<int> path = new Stack<int>();

        int k = 0;

        while (k < 1000)
        {
            k++;

            board[currentCell].visited = true;

            if (currentCell == board.Count - 1)
            {
                break;
            }

            //Check the cell's neighbors
            List<int> neighbors = CheckNeighbors(currentCell);

            if (neighbors.Count == 0)
            {
                if (path.Count == 0)
                {
                    break;
                }
                else
                {
                    currentCell = path.Pop();
                }
            }
            else
            {
                path.Push(currentCell);

                int newCell = neighbors[Random.Range(0, neighbors.Count)];

                if (newCell > currentCell)
                {
                    //down or right
                    if (newCell - 1 == currentCell)
                    {
                        board[currentCell].status[2] = true;
                        currentCell = newCell;
                        board[currentCell].status[3] = true;
                    }
                    else
                    {
                        board[currentCell].status[1] = true;
                        currentCell = newCell;
                        board[currentCell].status[0] = true;
                    }
                }
                else
                {
                    //up or left
                    if (newCell + 1 == currentCell)
                    {
                        board[currentCell].status[3] = true;
                        currentCell = newCell;
                        board[currentCell].status[2] = true;
                    }
                    else
                    {
                        board[currentCell].status[0] = true;
                        currentCell = newCell;
                        board[currentCell].status[1] = true;
                    }
                }
            }
        }

        GenerateDungeon();
    }

    List<int> CheckNeighbors(int cell)
    {
        List<int> neighbors = new List<int>();

        //check up neighbor
        if (cell - size.x >= 0 && !board[(cell - size.x)].visited)
        {
            neighbors.Add((cell - size.x));
        }

        //check down neighbor
        if (cell + size.x < board.Count && !board[(cell + size.x)].visited)
        {
            neighbors.Add((cell + size.x));
        }

        //check right neighbor
        if ((cell + 1) % size.x != 0 && !board[(cell + 1)].visited)
        {
            neighbors.Add((cell + 1));
        }

        //check left neighbor
        if (cell % size.x != 0 && !board[(cell - 1)].visited)
        {
            neighbors.Add((cell - 1));
        }

        return neighbors;
    }
}
