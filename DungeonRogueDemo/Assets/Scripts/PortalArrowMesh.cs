
using UnityEngine;

[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class PortalArrowMesh : MonoBehaviour
{
    [Header("箭头尺寸")]
    public float length = 1f;
    public float width = 0.5f;
    public float thickness = 0.12f;
    public float headLength = 0.3f;

    private void Start()
    {
        GenerateArrow();
    }

    private void GenerateArrow()
    {
        Mesh mesh = new Mesh();
        mesh.name = "PortalArrowMesh";

        float halfWidth = width * 0.5f;
        float halfThickness = thickness * 0.5f;
        float shaftEnd = length - headLength;

        // 箭头整体沿本地 Z+ 方向
        Vector3[] vertices =
        {
            // 箭杆底部四个顶点
            new Vector3(-halfWidth * 0.35f, -halfThickness, 0),
            new Vector3( halfWidth * 0.35f, -halfThickness, 0),
            new Vector3(-halfWidth * 0.35f, -halfThickness, shaftEnd),
            new Vector3( halfWidth * 0.35f, -halfThickness, shaftEnd),

            // 箭杆顶部四个顶点
            new Vector3(-halfWidth * 0.35f, halfThickness, 0),
            new Vector3( halfWidth * 0.35f, halfThickness, 0),
            new Vector3(-halfWidth * 0.35f, halfThickness, shaftEnd),
            new Vector3( halfWidth * 0.35f, halfThickness, shaftEnd),

            // 箭头尖端底部
            new Vector3(-halfWidth, -halfThickness, shaftEnd),
            new Vector3( halfWidth, -halfThickness, shaftEnd),
            new Vector3(0, -halfThickness, length),

            // 箭头尖端顶部
            new Vector3(-halfWidth, halfThickness, shaftEnd),
            new Vector3( halfWidth, halfThickness, shaftEnd),
            new Vector3(0, halfThickness, length)
        };

        int[] triangles =
        {
            // 箭杆底面
            0, 2, 1, 1, 2, 3,
            // 箭杆顶面
            4, 5, 6, 5, 7, 6,
            // 箭杆左右侧面
            0, 1, 4, 1, 5, 4,
            2, 6, 3, 3, 6, 7,
            // 箭杆前后侧面
            0, 4, 2, 2, 4, 6,
            1, 3, 5, 3, 7, 5,

            // 箭头上表面
            11, 13, 12,
            // 箭头下表面
            8, 9, 10,
            // 箭头左侧面
            8, 10, 11,
            10, 13, 11,
            // 箭头右侧面
            9, 12, 10,
            10, 12, 13,
            // 箭头前后连接面
            8, 11, 9,
            9, 11, 12
        };

        mesh.vertices = vertices;
        mesh.triangles = triangles;
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();

        GetComponent<MeshFilter>().mesh = mesh;
    }
}
