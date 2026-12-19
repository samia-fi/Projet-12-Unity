using UnityEngine;
using System.Collections.Generic;

public class CoverageGrid : MonoBehaviour
{
    public Transform house;
    public Transform robot;

    public float cellSize = 0.1f;
    public float floorTolerance = 0.035f;
    public float brushRadius = 0.175f;

    public Color dirtyColor = new Color(0.55f, 0.32f, 0.12f, 0.45f);
    public Color cleanColor = new Color(0.15f, 0.85f, 0.45f, 0.45f);

    public int TotalCells { get; private set; }
    public int CleanedCells { get; private set; }

    public float CoveragePercent => TotalCells == 0 ? 0f : 100f * CleanedCells / TotalCells;
    public float TotalArea => TotalCells * cellSize * cellSize;
    public float CleanedArea => CleanedCells * cellSize * cellSize;
    public bool Ready { get; private set; }

    private class Cell
    {
        public Vector3 position;
        public bool cleaned;
        public int vertexIndex;
    }

    private readonly Dictionary<Vector2Int, Cell> cells = new Dictionary<Vector2Int, Cell>();

    private Mesh gridMesh;
    private Material gridMaterial;
    private List<Color> colorsList;
    private float floorY;

    System.Collections.IEnumerator Start()
    {
        yield return new WaitForSeconds(1f);
        BuildGrid();
    }

    bool IsHouse(Collider c)
    {
        return c.transform.IsChildOf(house);
    }

    bool FindFloor(Vector3 origin, float distance, out RaycastHit floor)
    {
        floor = default;
        float nearest = float.MaxValue;
        bool found = false;

        foreach (RaycastHit hit in Physics.RaycastAll(origin, Vector3.down, distance, ~0, QueryTriggerInteraction.Ignore))
        {
            if (!IsHouse(hit.collider)) continue;

            if (nearest > hit.distance)
            {
                nearest = hit.distance;
                floor = hit;
                found = true;
            }
        }

        return found;
    }

    public void BuildGrid()
    {
        if (house == null || robot == null)
        {
            Debug.LogError("CoverageGrid : references manquantes.");
            return;
        }

        Physics.SyncTransforms();

        Vector3 rayOrigin = robot.position + Vector3.up * 0.15f;

        if (!FindFloor(rayOrigin, 3f, out RaycastHit start))
        {
            Debug.LogError("CoverageGrid : sol introuvable.");
            return;
        }

        floorY = start.point.y;

        var renderers = house.GetComponentsInChildren<Renderer>();
        if (renderers.Length == 0) return;

        Bounds bounds = renderers[0].bounds;
        foreach (Renderer r in renderers)
            bounds.Encapsulate(r.bounds);

        cells.Clear();
        CleanedCells = 0;
        TotalCells = 0;

        List<Vector3> vertices = new List<Vector3>();
        List<int> triangles = new List<int>();
        colorsList = new List<Color>();

        int minX = Mathf.FloorToInt(bounds.min.x / cellSize);
        int maxX = Mathf.CeilToInt(bounds.max.x / cellSize);
        int minZ = Mathf.FloorToInt(bounds.min.z / cellSize);
        int maxZ = Mathf.CeilToInt(bounds.max.z / cellSize);

        for (int x = minX; maxX > x; x++)
        {
            for (int z = minZ; maxZ > z; z++)
            {
                Vector3 p = new Vector3((x + 0.5f) * cellSize, floorY, (z + 0.5f) * cellSize);
                Vector3 origin = p + Vector3.up * 0.12f;

                if (!FindFloor(origin, 0.20f, out RaycastHit hit))
                    continue;

                if (Mathf.Abs(hit.point.y - floorY) > floorTolerance)
                    continue;

                if (0.8f > hit.normal.y)
                    continue;

                bool blocked = false;

                var obstacles = Physics.OverlapBox(
                    p + Vector3.up * 0.065f,
                    new Vector3(cellSize * 0.45f, 0.035f, cellSize * 0.45f),
                    Quaternion.identity,
                    ~0, QueryTriggerInteraction.Ignore);

                foreach (Collider c in obstacles)
                {
                    if (IsHouse(c))
                    {
                        blocked = true;
                        break;
                    }
                }

                if (blocked) continue;

                p.y = hit.point.y + 0.004f;

                Cell cell = new Cell
                {
                    position = p,
                    vertexIndex = vertices.Count
                };

                cells.Add(new Vector2Int(x, z), cell);

                float h = cellSize * 0.49f;
                int i = vertices.Count;

                vertices.Add(transform.InverseTransformPoint(p + new Vector3(-h, 0, -h)));
                vertices.Add(transform.InverseTransformPoint(p + new Vector3(-h, 0, h)));
                vertices.Add(transform.InverseTransformPoint(p + new Vector3(h, 0, h)));
                vertices.Add(transform.InverseTransformPoint(p + new Vector3(h, 0, -h)));

                triangles.Add(i);
                triangles.Add(i + 1);
                triangles.Add(i + 2);
                triangles.Add(i);
                triangles.Add(i + 2);
                triangles.Add(i + 3);

                for (int j = 0; 4 > j; j++)
                    colorsList.Add(dirtyColor);
            }
        }

        TotalCells = cells.Count;

        if (gridMesh != null) Destroy(gridMesh);

        gridMesh = new Mesh();
        gridMesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;

        gridMesh.SetVertices(vertices);
        gridMesh.SetTriangles(triangles, 0);
        gridMesh.SetColors(colorsList);
        gridMesh.RecalculateNormals();
        gridMesh.RecalculateBounds();

        MeshFilter mf = gameObject.GetComponent(typeof(MeshFilter)) as MeshFilter;
        if (mf == null) mf = gameObject.AddComponent(typeof(MeshFilter)) as MeshFilter;

        MeshRenderer mr = gameObject.GetComponent(typeof(MeshRenderer)) as MeshRenderer;
        if (mr == null) mr = gameObject.AddComponent(typeof(MeshRenderer)) as MeshRenderer;

        mf.sharedMesh = gridMesh;

        Shader shader = Shader.Find("RobotCleaner/Coverage");
        if (shader != null)
        {
            if (gridMaterial != null) Destroy(gridMaterial);
            gridMaterial = new Material(shader);
            mr.sharedMaterial = gridMaterial;
        }
        else
        {
            Debug.LogError("Coverage shader introuvable.");
            mr.enabled = false;
        }

        Ready = TotalCells > 0;
        Debug.Log("CoverageGrid : " + TotalCells + " cellules, " + TotalArea.ToString("F2") + " m2");
    }

    public void CleanAt(Vector3 position)
    {
        if (!Ready) return;
        if (Mathf.Abs(position.y - floorY) > 0.20f) return;

        int x = Mathf.FloorToInt(position.x / cellSize);
        int z = Mathf.FloorToInt(position.z / cellSize);
        int range = Mathf.CeilToInt(brushRadius / cellSize);

        bool changed = false;

        for (int dx = -range; range >= dx; dx++)
        {
            for (int dz = -range; range >= dz; dz++)
            {
                Vector2Int key = new Vector2Int(x + dx, z + dz);
                if (!cells.TryGetValue(key, out Cell cell)) continue;
                if (cell.cleaned) continue;

                float px = cell.position.x - position.x;
                float pz = cell.position.z - position.z;
                if (px * px + pz * pz > brushRadius * brushRadius) continue;

                cell.cleaned = true;
                CleanedCells++;
                changed = true;

                for (int i = 0; 4 > i; i++)
                    colorsList[cell.vertexIndex + i] = cleanColor;
            }
        }

        if (changed)
            gridMesh.SetColors(colorsList);
    }

    public void ResetCoverage()
    {
        if (!Ready) return;
        CleanedCells = 0;

        foreach (var kvp in cells)
        {
            kvp.Value.cleaned = false;
            for (int i = 0; 4 > i; i++)
                colorsList[kvp.Value.vertexIndex + i] = dirtyColor;
        }

        if (gridMesh != null)
            gridMesh.SetColors(colorsList);
    }

    public void ResetGrid() => ResetCoverage();

    public bool IsWalkable(Vector2Int key) => cells.ContainsKey(key);

    public bool IsWalkable(Vector2Int key, float clearance)
    {
        if (!cells.ContainsKey(key)) return false;

        int r = Mathf.CeilToInt(clearance / cellSize);
        float rSq = clearance * clearance;

        for (int dx = -r; r >= dx; dx++)
        {
            for (int dz = -r; r >= dz; dz++)
            {
                if ((dx * cellSize) * (dx * cellSize) + (dz * cellSize) * (dz * cellSize) > rSq)
                    continue;

                if (!cells.ContainsKey(new Vector2Int(key.x + dx, key.y + dz)))
                    return false;
            }
        }
        return true;
    }

    public bool IsWalkable(int x, int z) => cells.ContainsKey(new Vector2Int(x, z));
    public bool IsCellWalkable(int x, int z) => cells.ContainsKey(new Vector2Int(x, z));
    public bool IsCleaned(Vector2Int key) => cells.TryGetValue(key, out Cell c) && c.cleaned;
    public bool IsDirty(Vector2Int key) => cells.TryGetValue(key, out Cell c) && !c.cleaned;
    public bool IsCellCleaned(int x, int z) => IsCleaned(new Vector2Int(x, z));

    public Vector2Int WorldToCell(Vector3 pos)
    {
        return new Vector2Int(
            Mathf.FloorToInt(pos.x / cellSize),
            Mathf.FloorToInt(pos.z / cellSize)
        );
    }

    public Vector3 CellToWorld(Vector2Int key)
    {
        if (cells.TryGetValue(key, out Cell c))
            return c.position;

        return new Vector3((key.x + 0.5f) * cellSize, floorY, (key.y + 0.5f) * cellSize);
    }

    public Vector3 CellToWorld(int x, int z) => CellToWorld(new Vector2Int(x, z));
    public IEnumerable<Vector2Int> GetAllCells() => cells.Keys;
}
