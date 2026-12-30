using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class MinimapUI : MonoBehaviour
{
    [Header("地图引用")]
    public DungeonConnectivity connectivity;
    public EnemySpawner enemySpawner;
    public DungeonPointGenerator dungeonPoints;
    public Transform player;

    [Header("左上角显示")]
    [Min(80f)] public float mapSize = 240f;
    public Vector2 margin = new Vector2(24f, 24f);
    [Min(2f)] public float playerDotSize = 11f;
    [Min(2f)] public float enemyDotSize = 7f;
    [Min(2f)] public float portalMarkerSize = 10f;
    public Color wallColor = new Color(0.12f, 0.16f, 0.21f, 1f);
    public Color floorColor = new Color(0.35f, 0.42f, 0.48f, 1f);
    public Color playerColor = new Color(0.2f, 0.65f, 1f, 1f);
    public Color enemyColor = new Color(1f, 0.22f, 0.2f, 1f);
    public Color portalColor = new Color(1f, 0.85f, 0.1f, 1f);

    private RectTransform panel;
    private RectTransform mapRect;
    private RawImage mapImage;
    private Image playerDot;
    private Image portalMarker;
    private readonly List<Image> enemyDots = new List<Image>();
    private CellType[,] displayedMap;
    private Texture2D mapTexture;
    private Texture2D dotTexture;
    private Sprite dotSprite;

    private void Start()
    {
        CreateInterface();
    }

    private void CreateInterface()
    {
        GameObject panelObject = new GameObject("Minimap", typeof(RectTransform), typeof(Image));
        panel = panelObject.GetComponent<RectTransform>();
        panel.SetParent(transform, false);
        panel.anchorMin = panel.anchorMax = new Vector2(0f, 1f);
        panel.pivot = new Vector2(0f, 1f);
        panel.anchoredPosition = new Vector2(margin.x, -margin.y);
        panel.sizeDelta = Vector2.one * mapSize;
        Image border = panel.GetComponent<Image>();
        border.color = new Color(0.06f, 0.08f, 0.11f, 0.95f);
        border.raycastTarget = false;

        GameObject mapObject = new GameObject("Terrain", typeof(RectTransform), typeof(RawImage));
        mapRect = mapObject.GetComponent<RectTransform>();
        mapRect.SetParent(panel, false);
        mapRect.anchorMin = Vector2.zero;
        mapRect.anchorMax = Vector2.one;
        mapRect.offsetMin = Vector2.one * 3f;
        mapRect.offsetMax = Vector2.one * -3f;
        mapImage = mapObject.GetComponent<RawImage>();
        mapImage.raycastTarget = false;

        const int resolution = 32;
        dotTexture = new Texture2D(resolution, resolution, TextureFormat.RGBA32, false);
        dotTexture.filterMode = FilterMode.Bilinear;
        Color[] pixels = new Color[resolution * resolution];
        for (int y = 0; y < resolution; y++)
            for (int x = 0; x < resolution; x++)
            {
                float distance = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f),
                    Vector2.one * (resolution * 0.5f));
                pixels[y * resolution + x] = new Color(1f, 1f, 1f,
                    Mathf.Clamp01(resolution * 0.5f - distance));
            }
        dotTexture.SetPixels(pixels);
        dotTexture.Apply();
        dotSprite = Sprite.Create(dotTexture, new Rect(0, 0, resolution, resolution),
            Vector2.one * 0.5f);
        playerDot = CreateDot("Player", playerColor, playerDotSize);
        portalMarker = CreateDot("Portal", portalColor, portalMarkerSize);
        portalMarker.sprite = null;
        portalMarker.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 45f);
        portalMarker.gameObject.SetActive(false);
    }

    private Image CreateDot(string dotName, Color color, float size)
    {
        GameObject dotObject = new GameObject(dotName, typeof(RectTransform), typeof(Image));
        RectTransform rect = dotObject.GetComponent<RectTransform>();
        rect.SetParent(mapRect, false);
        rect.anchorMin = rect.anchorMax = Vector2.zero;
        rect.pivot = Vector2.one * 0.5f;
        rect.sizeDelta = Vector2.one * size;
        Image image = dotObject.GetComponent<Image>();
        image.sprite = dotSprite;
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    private void LateUpdate()
    {
        if (mapImage == null || connectivity == null || !connectivity.IsRepaired ||
            connectivity.dungeonGenerator == null)
            return;

        DungeonGenerator generator = connectivity.dungeonGenerator;
        CellType[,] map = generator.Map;
        if (map == null || generator.cellSize <= 0f)
            return;
        if (map != displayedMap)
            DrawTerrain(map);

        UpdateDot(playerDot, player, generator);
        IReadOnlyList<GameObject> enemies = enemySpawner != null ? enemySpawner.SpawnedEnemies : null;
        int used = 0;
        if (enemies != null)
        {
            foreach (GameObject enemy in enemies)
            {
                if (enemy == null || !enemy.activeInHierarchy) continue;
                if (used == enemyDots.Count)
                    enemyDots.Add(CreateDot("Enemy", enemyColor, enemyDotSize));
                UpdateDot(enemyDots[used], enemy.transform, generator);
                used++;
            }
        }
        for (int i = used; i < enemyDots.Count; i++)
            enemyDots[i].gameObject.SetActive(false);
        if (dungeonPoints != null && dungeonPoints.HasExit)
        {
            UpdateDot(portalMarker, dungeonPoints.ExitWorldPosition, generator);
            portalMarker.transform.SetAsLastSibling();
        }
        else
        {
            portalMarker.gameObject.SetActive(false);
        }
        playerDot.transform.SetAsLastSibling();
    }

    private void DrawTerrain(CellType[,] map)
    {
        displayedMap = map;
        int width = map.GetLength(0);
        int height = map.GetLength(1);
        if (mapTexture != null) Destroy(mapTexture);
        mapTexture = new Texture2D(width, height, TextureFormat.RGBA32, false);
        mapTexture.filterMode = FilterMode.Point;
        mapTexture.wrapMode = TextureWrapMode.Clamp;
        Color[] pixels = new Color[width * height];
        for (int z = 0; z < height; z++)
            for (int x = 0; x < width; x++)
                pixels[z * width + x] = map[x, z] == CellType.Wall ? wallColor : floorColor;
        mapTexture.SetPixels(pixels);
        mapTexture.Apply();
        mapImage.texture = mapTexture;
    }

    private void UpdateDot(Image dot, Transform target, DungeonGenerator generator)
    {
        if (dot == null) return;
        if (target == null)
        {
            dot.gameObject.SetActive(false);
            return;
        }
        UpdateDot(dot, target.position, generator);
    }

    private void UpdateDot(Image dot, Vector3 position, DungeonGenerator generator)
    {
        float x = position.x / (generator.width * generator.cellSize) + 0.5f;
        float y = position.z / (generator.height * generator.cellSize) + 0.5f;
        bool inside = x >= 0f && x <= 1f && y >= 0f && y <= 1f;
        dot.gameObject.SetActive(inside);
        if (inside)
            dot.rectTransform.anchoredPosition = new Vector2(x * mapRect.rect.width, y * mapRect.rect.height);
    }

    private void OnDestroy()
    {
        if (panel != null) Destroy(panel.gameObject);
        if (mapTexture != null) Destroy(mapTexture);
        if (dotSprite != null) Destroy(dotSprite);
        if (dotTexture != null) Destroy(dotTexture);
    }
}
