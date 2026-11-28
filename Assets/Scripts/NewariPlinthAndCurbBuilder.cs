using UnityEngine;

#if UNITY_EDITOR
using UnityEditor;
#endif

[ExecuteInEditMode]
public class NewariPlinthAndCurbBuilder : MonoBehaviour
{
    [Header("Octagonal Plinth (Chyasingh Dega Base)")]
    [Tooltip("Number of stepped plinth tiers")]
    public int plinthTiers = 3;
    [Tooltip("Base radius of the lowest tier (in meters)")]
    public float baseRadius = 5.2f;
    [Tooltip("Radius step decrease per tier")]
    public float radiusStep = 0.5f;
    [Tooltip("Height of each step (in meters)")]
    public float stepHeight = 0.25f;
    [Tooltip("If false, colliders work but mesh is invisible")]
    public bool renderPlinthMesh = true;

    [Header("Courtyard & Curbing (Chikan Appa)")]
    [Tooltip("Total width/length of the courtyard square")]
    public float courtyardSize = 25f;
    [Tooltip("Width of the outer stone border")]
    public float curbWidth = 0.6f;
    [Tooltip("Height of the stone border curb")]
    public float curbHeight = 0.2f;
    public bool generateCurbs = true;

    [Header("Materials")]
    public Material stoneMaterial;

    [ContextMenu("Generate Architecture")]
    public void Build()
    {
        ClearExisting();

        if (stoneMaterial == null)
        {
            Shader litShader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            stoneMaterial = new Material(litShader);
            stoneMaterial.name = "M_NewariGreyStone";
            stoneMaterial.color = new Color(0.48f, 0.46f, 0.44f);
        }

        GameObject plinthRoot = new GameObject("Plinth_Tiers_Octagonal");
        plinthRoot.transform.SetParent(transform, false);

        for (int i = 0; i < plinthTiers; i++)
        {
            float currentRadius = Mathf.Max(0.5f, baseRadius - (i * radiusStep));
            float yBottom = i * stepHeight;

            GameObject tierObj = new GameObject(string.Format("Plinth_Tier_{0}", i + 1));
            tierObj.transform.SetParent(plinthRoot.transform, false);
            tierObj.transform.localPosition = new Vector3(0, yBottom, 0);

            MeshFilter mf = tierObj.AddComponent<MeshFilter>();
            MeshRenderer mr = tierObj.AddComponent<MeshRenderer>();
            MeshCollider mc = tierObj.AddComponent<MeshCollider>();

            Mesh mesh = CreateOctagonPrismMesh(currentRadius, stepHeight);
            mf.sharedMesh = mesh;
            mc.sharedMesh = mesh;
            mr.sharedMaterial = stoneMaterial;
            mr.enabled = renderPlinthMesh;
        }

        if (generateCurbs)
        {
            GameObject curbRoot = new GameObject("Courtyard_StoneCurbs");
            curbRoot.transform.SetParent(transform, false);

            float halfSize = courtyardSize * 0.5f;

            CreateCurbBlock(curbRoot.transform, new Vector3(0, curbHeight * 0.5f, halfSize), new Vector3(courtyardSize + curbWidth * 2, curbHeight, curbWidth), "Curb_North");
            CreateCurbBlock(curbRoot.transform, new Vector3(0, curbHeight * 0.5f, -halfSize), new Vector3(courtyardSize + curbWidth * 2, curbHeight, curbWidth), "Curb_South");
            CreateCurbBlock(curbRoot.transform, new Vector3(halfSize, curbHeight * 0.5f, 0), new Vector3(curbWidth, curbHeight, courtyardSize), "Curb_East");
            CreateCurbBlock(curbRoot.transform, new Vector3(-halfSize, curbHeight * 0.5f, 0), new Vector3(curbWidth, curbHeight, courtyardSize), "Curb_West");
        }

        Debug.Log("Newari Plinth and Curbing generated successfully!");
    }

    [ContextMenu("Clear")]
    public void ClearExisting()
    {
        while (transform.childCount > 0)
        {
            DestroyImmediate(transform.GetChild(0).gameObject);
        }
    }

    private void CreateCurbBlock(Transform parent, Vector3 localPos, Vector3 size, string blockName)
    {
        GameObject curb = GameObject.CreatePrimitive(PrimitiveType.Cube);
        curb.name = blockName;
        curb.transform.SetParent(parent, false);
        curb.transform.localPosition = localPos;
        curb.transform.localScale = size;
        if (stoneMaterial != null)
        {
            curb.GetComponent<MeshRenderer>().sharedMaterial = stoneMaterial;
        }
    }

    private Mesh CreateOctagonPrismMesh(float radius, float height)
    {
        Mesh mesh = new Mesh();
        mesh.name = "Octagonal_Plinth_Tier";

        int sides = 8;
        Vector3[] vertices = new Vector3[sides * 4 + 2];
        Vector2[] uvs = new Vector2[vertices.Length];

        int topCenterIdx = 0;
        vertices[topCenterIdx] = new Vector3(0, height, 0);
        uvs[topCenterIdx] = new Vector2(0.5f, 0.5f);

        int bottomCenterIdx = 1;
        vertices[bottomCenterIdx] = new Vector3(0, 0, 0);
        uvs[bottomCenterIdx] = new Vector2(0.5f, 0.5f);

        int vOffset = 2;
        int topRingStart = vOffset;
        for (int i = 0; i < sides; i++)
        {
            float angle = i * Mathf.PI * 2f / sides + (Mathf.PI / 8f);
            float x = Mathf.Cos(angle) * radius;
            float z = Mathf.Sin(angle) * radius;
            vertices[vOffset] = new Vector3(x, height, z);
            uvs[vOffset] = new Vector2(x / (radius * 2f) + 0.5f, z / (radius * 2f) + 0.5f);
            vOffset++;
        }

        int botRingStart = vOffset;
        for (int i = 0; i < sides; i++)
        {
            float angle = i * Mathf.PI * 2f / sides + (Mathf.PI / 8f);
            float x = Mathf.Cos(angle) * radius;
            float z = Mathf.Sin(angle) * radius;
            vertices[vOffset] = new Vector3(x, 0, z);
            uvs[vOffset] = new Vector2(x / (radius * 2f) + 0.5f, z / (radius * 2f) + 0.5f);
            vOffset++;
        }

        int sideStart = vOffset;
        for (int i = 0; i < sides; i++)
        {
            float angle = i * Mathf.PI * 2f / sides + (Mathf.PI / 8f);
            float x = Mathf.Cos(angle) * radius;
            float z = Mathf.Sin(angle) * radius;
            vertices[vOffset] = new Vector3(x, height, z);
            uvs[vOffset] = new Vector2((float)i / sides, 1f);
            vOffset++;
            vertices[vOffset] = new Vector3(x, 0, z);
            uvs[vOffset] = new Vector2((float)i / sides, 0f);
            vOffset++;
        }

        System.Collections.Generic.List<int> tris = new System.Collections.Generic.List<int>();

        for (int i = 0; i < sides; i++)
        {
            int next = (i + 1) % sides;
            tris.Add(topCenterIdx);
            tris.Add(topRingStart + next);
            tris.Add(topRingStart + i);
        }

        for (int i = 0; i < sides; i++)
        {
            int next = (i + 1) % sides;
            tris.Add(bottomCenterIdx);
            tris.Add(botRingStart + i);
            tris.Add(botRingStart + next);
        }

        for (int i = 0; i < sides; i++)
        {
            int next = (i + 1) % sides;
            int t1 = sideStart + (i * 2);
            int b1 = sideStart + (i * 2) + 1;
            int t2 = sideStart + (next * 2);
            int b2 = sideStart + (next * 2) + 1;

            tris.Add(t1);
            tris.Add(t2);
            tris.Add(b1);

            tris.Add(b1);
            tris.Add(t2);
            tris.Add(b2);
        }

        mesh.vertices = vertices;
        mesh.uv = uvs;
        mesh.triangles = tris.ToArray();
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }
}