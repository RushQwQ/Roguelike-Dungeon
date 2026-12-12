
using System.Collections.Generic;
using UnityEngine;

public class AStarPathfinder : MonoBehaviour
{
    [Header("地图引用")]
    public DungeonGenerator dungeonGenerator;

    private class Node
    {
        public Vector2Int position;
        public int gCost;
        public int hCost;
        public int FCost => gCost + hCost;
        public Node parent;

        public Node(Vector2Int position)
        {
            this.position = position;
        }
    }

    // 八方向移动
    private readonly Vector2Int[] directions =
    {
        // 四个直线方向
        new Vector2Int(1, 0),
        new Vector2Int(-1, 0),
        new Vector2Int(0, 1),
        new Vector2Int(0, -1),

        // 四个斜线方向
        new Vector2Int(1, 1),
        new Vector2Int(1, -1),
        new Vector2Int(-1, 1),
        new Vector2Int(-1, -1)
    };

    public List<Vector3> FindPath(
        Vector3 startWorld,
        Vector3 targetWorld)
    {
        List<Vector3> path = new List<Vector3>();

        if (dungeonGenerator == null ||
            dungeonGenerator.Map == null)
        {
            Debug.LogError("AStarPathfinder：地图引用无效！");
            return path;
        }

        Vector2Int start = WorldToGrid(startWorld);
        Vector2Int target = WorldToGrid(targetWorld);

        if (!IsWalkable(start) || !IsWalkable(target))
            return path;

        List<Node> openList = new List<Node>();

        HashSet<Vector2Int> closedSet =
            new HashSet<Vector2Int>();

        Dictionary<Vector2Int, Node> nodeMap =
            new Dictionary<Vector2Int, Node>();

        Node startNode = new Node(start);
        startNode.gCost = 0;
        startNode.hCost = GetDistance(start, target);

        openList.Add(startNode);
        nodeMap[start] = startNode;

        while (openList.Count > 0)
        {
            Node current = openList[0];

            foreach (Node node in openList)
            {
                if (node.FCost < current.FCost ||
                    (node.FCost == current.FCost &&
                     node.hCost < current.hCost))
                {
                    current = node;
                }
            }

            openList.Remove(current);
            closedSet.Add(current.position);

            if (current.position == target)
            {
                BuildPath(current, path);
                return path;
            }

            foreach (Vector2Int direction in directions)
            {
                Vector2Int neighborPosition =
                    current.position + direction;

                if (!IsWalkable(neighborPosition) ||
                    closedSet.Contains(neighborPosition))
                {
                    continue;
                }

                // 判断是否为斜向移动
                bool isDiagonal =
                    direction.x != 0 &&
                    direction.y != 0;

                // 斜向移动时检查两侧格子
                // 防止从墙角斜穿过去
                if (isDiagonal)
                {
                    Vector2Int horizontal =
                        current.position +
                        new Vector2Int(direction.x, 0);

                    Vector2Int vertical =
                        current.position +
                        new Vector2Int(0, direction.y);

                    if (!IsWalkable(horizontal) ||
                        !IsWalkable(vertical))
                    {
                        continue;
                    }
                }

                // 直线移动代价10，斜向移动代价14
                int movementCost = isDiagonal ? 14 : 10;

                int tentativeGCost =
                    current.gCost + movementCost;

                if (!nodeMap.TryGetValue(
                    neighborPosition, out Node neighbor))
                {
                    neighbor = new Node(neighborPosition);
                    nodeMap[neighborPosition] = neighbor;
                }
                else if (tentativeGCost >= neighbor.gCost)
                {
                    continue;
                }

                neighbor.gCost = tentativeGCost;

                neighbor.hCost =
                    GetDistance(neighborPosition, target);

                neighbor.parent = current;

                if (!openList.Contains(neighbor))
                {
                    openList.Add(neighbor);
                }
            }
        }

        return path;
    }

    // 根据目标节点回溯生成路径
    private void BuildPath(
        Node targetNode,
        List<Vector3> path)
    {
        Node current = targetNode;

        while (current != null)
        {
            path.Add(GridToWorld(current.position));
            current = current.parent;
        }

        path.Reverse();
    }

    // 八方向启发式距离
    private int GetDistance(
        Vector2Int a,
        Vector2Int b)
    {
        int distanceX = Mathf.Abs(a.x - b.x);
        int distanceZ = Mathf.Abs(a.y - b.y);

        int diagonal = Mathf.Min(distanceX, distanceZ);
        int straight = Mathf.Abs(distanceX - distanceZ);

        return diagonal * 14 + straight * 10;
    }

    // 判断格子是否可以通行
    private bool IsWalkable(Vector2Int position)
    {
        if (!dungeonGenerator.IsInsideMap(
            position.x, position.y))
        {
            return false;
        }

        return dungeonGenerator.Map[
            position.x, position.y] == CellType.Floor;
    }

    // 世界坐标转换为网格坐标
    private Vector2Int WorldToGrid(Vector3 worldPosition)
    {
        float cellSize = dungeonGenerator.cellSize;

        int x = Mathf.RoundToInt(
            worldPosition.x / cellSize +
            (dungeonGenerator.width - 1) * 0.5f);

        int z = Mathf.RoundToInt(
            worldPosition.z / cellSize +
            (dungeonGenerator.height - 1) * 0.5f);

        return new Vector2Int(x, z);
    }

    // 网格坐标转换为世界坐标
    private Vector3 GridToWorld(Vector2Int gridPosition)
    {
        float cellSize = dungeonGenerator.cellSize;

        float x =
            (gridPosition.x -
             (dungeonGenerator.width - 1) * 0.5f) *
            cellSize;

        float z =
            (gridPosition.y -
             (dungeonGenerator.height - 1) * 0.5f) *
            cellSize;

        return new Vector3(x, 0f, z);
    }
}
