
using UnityEngine;
using System.Collections.Generic;

public class SmartCleaning : ICleaningStrategy
{
    private CoverageGrid grid;
    private Transform robot;

    private float robotRadius;

    private HashSet<Vector2Int> walkable =
        new HashSet<Vector2Int>();

    private Dictionary<Vector2Int, float> rejected =
        new Dictionary<Vector2Int, float>();

    private List<Vector2Int> path =
        new List<Vector2Int>();

    private int pathIndex;
    private int lastCleanedCells;

    private float retryTimer;
    private float blockedTimer;
    private float progressTimer;

    private Vector3 lastPosition;

    private Vector2Int target;

    private bool initialized;

    public bool Finished { get; private set; }

    public string Status { get; private set; }

    private static readonly Vector2Int[] Directions =
    {
        Vector2Int.up,
        Vector2Int.down,
        Vector2Int.left,
        Vector2Int.right
    };

    public SmartCleaning(
        CoverageGrid coverage,
        Transform robotTransform,
        float radius)
    {
        grid = coverage;
        robot = robotTransform;
        robotRadius = radius;
    }

    public void Reset()
    {
        walkable.Clear();
        rejected.Clear();
        path.Clear();

        pathIndex = 0;
        retryTimer = 0f;
        blockedTimer = 0f;
        progressTimer = 0f;

        initialized = false;
        Finished = false;

        lastPosition = robot.position;
        lastCleanedCells = 0;

        Status = "Initialisation";
    }

    void BuildNavigation()
    {
        walkable.Clear();

        foreach (Vector2Int key in grid.GetAllCells())
        {
            if (grid.IsWalkable(key, robotRadius))
                walkable.Add(key);
        }

        initialized = true;

        Debug.Log(
            "Smart Cleaning : " +
            walkable.Count +
            " cellules navigables"
        );
    }

    bool FindStart(out Vector2Int start)
    {
        start = grid.WorldToCell(robot.position);

        if (walkable.Contains(start))
            return true;

        float best = float.MaxValue;
        bool found = false;

        foreach (Vector2Int key in walkable)
        {
            Vector3 p = grid.CellToWorld(key);
            Vector3 delta = p - robot.position;
            delta.y = 0f;

            if (delta.sqrMagnitude < best)
            {
                best = delta.sqrMagnitude;
                start = key;
                found = true;
            }
        }

        return found && best <= 0.25f * 0.25f;
    }

    float Heuristic(Vector2Int a, Vector2Int b)
    {
        return Mathf.Abs(a.x - b.x)
             + Mathf.Abs(a.y - b.y);
    }

    List<Vector2Int> FindPath(
        Vector2Int start,
        Vector2Int goal)
    {
        List<Vector2Int> open =
            new List<Vector2Int>();

        HashSet<Vector2Int> closed =
            new HashSet<Vector2Int>();

        Dictionary<Vector2Int, Vector2Int> parent =
            new Dictionary<Vector2Int, Vector2Int>();

        Dictionary<Vector2Int, float> cost =
            new Dictionary<Vector2Int, float>();

        open.Add(start);
        cost[start] = 0f;

        while (open.Count > 0)
        {
            Vector2Int current = open[0];

            float best =
                cost[current] +
                Heuristic(current, goal);

            foreach (Vector2Int node in open)
            {
                float score =
                    cost[node] +
                    Heuristic(node, goal);

                if (score < best)
                {
                    best = score;
                    current = node;
                }
            }

            if (current == goal)
            {
                List<Vector2Int> result =
                    new List<Vector2Int>();

                result.Add(current);

                while (parent.ContainsKey(current))
                {
                    current = parent[current];
                    result.Add(current);
                }

                result.Reverse();
                return result;
            }

            open.Remove(current);
            closed.Add(current);

            foreach (Vector2Int direction in Directions)
            {
                Vector2Int next = current + direction;

                if (!walkable.Contains(next) ||
                    closed.Contains(next))
                    continue;

                float newCost = cost[current] + 1f;

                if (!cost.ContainsKey(next) ||
                    newCost < cost[next])
                {
                    cost[next] = newCost;
                    parent[next] = current;

                    if (!open.Contains(next))
                        open.Add(next);
                }
            }
        }

        return null;
    }

    int DirtyScore(Vector2Int key)
    {
        int score = 0;

        Vector3 center = grid.CellToWorld(key);

        int range = Mathf.CeilToInt(
            grid.brushRadius / grid.cellSize);

        for (int x = -range; x <= range; x++)
        {
            for (int z = -range; z <= range; z++)
            {
                Vector2Int neighbour =
                    key + new Vector2Int(x, z);

                Vector3 p =
                    grid.CellToWorld(neighbour);

                if ((p - center).sqrMagnitude <=
                    grid.brushRadius * grid.brushRadius
                    && grid.IsDirty(neighbour))
                {
                    score++;
                }
            }
        }

        return score;
    }

    bool Plan()
    {
        path.Clear();
        pathIndex = 0;

        if (!FindStart(out Vector2Int start))
        {
            Status = "Position hors navigation";
            return false;
        }

        // Recherche des cellules accessibles.
        Queue<Vector2Int> queue =
            new Queue<Vector2Int>();

        Dictionary<Vector2Int, int> distance =
            new Dictionary<Vector2Int, int>();

        queue.Enqueue(start);
        distance[start] = 0;

        float bestScore = -1f;
        bool found = false;

        while (queue.Count > 0)
        {
            Vector2Int current = queue.Dequeue();

            bool excluded =
                rejected.TryGetValue(
                    current, out float until)
                && until > Time.time;

            if (!excluded)
            {
                int dirty = DirtyScore(current);

                if (dirty > 0)
                {
                    float score =
                        dirty /
                        (1f + distance[current] * 0.15f);

                    if (score > bestScore)
                    {
                        bestScore = score;
                        target = current;
                        found = true;
                    }
                }
            }

            foreach (Vector2Int d in Directions)
            {
                Vector2Int next = current + d;

                if (!walkable.Contains(next) ||
                    distance.ContainsKey(next))
                    continue;

                distance[next] =
                    distance[current] + 1;

                queue.Enqueue(next);
            }
        }

        if (!found)
        {
            Status = "Aucune cible accessible disponible";
            return false;
        }

        path = FindPath(start, target);

        if (path == null || path.Count == 0)
        {
            path = new List<Vector2Int>();
            return false;
        }

        pathIndex = 0;
        blockedTimer = 0f;
        progressTimer = 0f;

        lastPosition = robot.position;
        lastCleanedCells = grid.CleanedCells;

        Status = "Navigation A*";

        return true;
    }

    public void Replan()
    {
        if (path.Count > 0)
            rejected[target] = Time.time + 30f;

        path.Clear();

        pathIndex = 0;
        blockedTimer = 0f;
        progressTimer = 0f;
        retryTimer = 0.3f;

        Status = "Recalcul du chemin";
    }

    public void Tick(
        RobotSensors s,
        float dt,
        out float move,
        out float turn)
    {
        move = 0f;
        turn = 0f;

        if (grid == null || !grid.Ready)
        {
            Status = "Attente de la grille";
            return;
        }

        if (grid.CleanedCells >= grid.TotalCells)
        {
            Finished = true;
            Status = "Nettoyage termine";
            return;
        }

        if (!initialized)
            BuildNavigation();

        if (retryTimer > 0f)
        {
            retryTimer -= dt;
            return;
        }

        if (path.Count == 0)
        {
            if (!Plan())
                retryTimer = 2f;

            return;
        }

        // Detection d'une absence de progression.
        Vector3 displacement =
            robot.position - lastPosition;

        displacement.y = 0f;

        if (displacement.magnitude >= 0.05f)
        {
            progressTimer = 0f;
            lastPosition = robot.position;
        }
        else
        {
            progressTimer += dt;
        }

        if (progressTimer > 6f)
        {
            Replan();
            return;
        }

        // Passage au prochain point du chemin.
        while (pathIndex < path.Count)
        {
            Vector3 delta =
                grid.CellToWorld(path[pathIndex])
                - robot.position;

            delta.y = 0f;

            if (delta.magnitude > 0.045f)
                break;

            pathIndex++;
        }

        if (pathIndex >= path.Count)
        {
            if (grid.CleanedCells == lastCleanedCells)
                rejected[target] = Time.time + 30f;

            path.Clear();
            return;
        }

        Vector3 destination =
            grid.CellToWorld(path[pathIndex]);

        Vector3 direction =
            destination - robot.position;

        direction.y = 0f;

        float angle = Vector3.SignedAngle(
            robot.forward,
            direction.normalized,
            Vector3.up
        );

        turn = Mathf.Clamp(angle / 30f, -1f, 1f);

        // S'orienter avant d'avancer.
        if (Mathf.Abs(angle) > 12f)
        {
            Status = "Orientation vers la cible";
            return;
        }

        bool blocked =
            s.obstacleFront ||
            s.bumperTriggered ||
            s.cliffLeft ||
            s.cliffRight;

        if (blocked)
        {
            move = 0f;
            turn = 0f;

            blockedTimer += dt;
            Status = "Passage bloque";

            if (blockedTimer > 1.5f)
                Replan();

            return;
        }

        blockedTimer = 0f;

        move = Mathf.Clamp(
            direction.magnitude / 0.12f,
            0.25f, 1f);

        Status = "Navigation A*";

        Debug.DrawLine(
            robot.position,
            destination + Vector3.up * 0.1f,
            Color.cyan
        );

        for (int i = pathIndex;
             i < path.Count - 1; i++)
        {
            Debug.DrawLine(
                grid.CellToWorld(path[i])
                    + Vector3.up * 0.05f,
                grid.CellToWorld(path[i + 1])
                    + Vector3.up * 0.05f,
                Color.blue
            );
        }
    }
}
