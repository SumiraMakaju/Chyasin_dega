using System.Collections.Generic;
using UnityEngine;

#if UNITY_EDITOR
using UnityEditor;
#endif

[ExecuteInEditMode]
public class MountainEnvironmentBuilder : MonoBehaviour
{
    [Header("Real Forst Conifer Trees")]
    public GameObject coniferTallPrefab;
    public GameObject coniferMediumPrefab;
    public GameObject coniferSmallPrefab;

    [Header("Atmospheric Mountain Fog")]
    public bool enableAtmosphericFog = true;
    public Color fogColor = new Color(0.72f, 0.80f, 0.90f, 1.0f);
    public float fogDensity = 0.0035f;

    private struct TreePlacement
    {
        public Vector2 pos;
        public int type; // 0=Tall, 1=Medium, 2=Small
        public float scale;
        public float rotY;
        public TreePlacement(Vector2 p, int t, float s, float r) { pos = p; type = t; scale = s; rotY = r; }
    }

    private Transform treesRoot;

    void Awake()
    {
        AutoLoadForstPrefabs();
    }

    void Start()
    {
        AutoLoadForstPrefabs();

        if (transform.Find("Real_Himalayan_Trees") == null)
        {
            BuildEnvironment();
        }
    }

    [ContextMenu("Auto-Load Forst Prefabs")]
    public void AutoLoadForstPrefabs()
    {
#if UNITY_EDITOR
        string pathTall = "Assets/Forst/Conifers [BOTD]/Render Pipeline Support/URP/Prefabs/PF Conifer Tall BOTD URP.prefab";
        string pathMed = "Assets/Forst/Conifers [BOTD]/Render Pipeline Support/URP/Prefabs/PF Conifer Medium BOTD URP.prefab";
        string pathSmall = "Assets/Forst/Conifers [BOTD]/Render Pipeline Support/URP/Prefabs/PF Conifer Small BOTD URP.prefab";

        if (coniferTallPrefab == null) coniferTallPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(pathTall);
        if (coniferMediumPrefab == null) coniferMediumPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(pathMed);
        if (coniferSmallPrefab == null) coniferSmallPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(pathSmall);
#endif
    }

    [ContextMenu("Spawn Real Conifer Trees")]
    public void BuildEnvironment()
    {
        ClearEnvironment();
        AutoLoadForstPrefabs();

        treesRoot = new GameObject("Real_Himalayan_Trees").transform;
        treesRoot.SetParent(transform, false);

        float groundY = 0f;
        GameObject pavement = GameObject.Find("Pavement");
        if (pavement != null) groundY = pavement.transform.position.y;

        // Position real Forst conifer trees naturally around the courtyard perimeter
        // (Well outside Chyasingh Dega and the 3 discovery totems)
        TreePlacement[] placements = new TreePlacement[]
        {
            // North-West Perimeter (Behind-Left)
            new TreePlacement(new Vector2(-11.5f, 10.5f), 0, 1.15f, 24f),
            new TreePlacement(new Vector2(-8.8f, 12.8f), 1, 1.0f, 85f),
            new TreePlacement(new Vector2(-13.2f, 5.5f), 2, 0.9f, 140f),

            // North-East Perimeter (Behind-Right)
            new TreePlacement(new Vector2(11.5f, 10.5f), 0, 1.1f, 210f),
            new TreePlacement(new Vector2(8.8f, 12.8f), 1, 1.0f, 15f),
            new TreePlacement(new Vector2(13.2f, 5.5f), 2, 0.95f, 95f),

            // South-West Perimeter (Front-Left)
            new TreePlacement(new Vector2(-11.8f, -9.5f), 0, 1.05f, 310f),
            new TreePlacement(new Vector2(-8.2f, -12.5f), 1, 0.95f, 175f),

            // South-East Perimeter (Front-Right)
            new TreePlacement(new Vector2(11.8f, -9.5f), 0, 1.1f, 45f),
            new TreePlacement(new Vector2(8.2f, -12.5f), 1, 1.0f, 130f),

            // Far Flanks
            new TreePlacement(new Vector2(-13.5f, -1.5f), 1, 1.05f, 70f),
            new TreePlacement(new Vector2(13.5f, -1.5f), 1, 1.05f, 250f)
        };

        for (int i = 0; i < placements.Length; i++)
        {
            TreePlacement tp = placements[i];
            GameObject prefab = (tp.type == 0) ? coniferTallPrefab : ((tp.type == 1) ? coniferMediumPrefab : coniferSmallPrefab);
            if (prefab == null) prefab = coniferMediumPrefab ?? coniferTallPrefab;

            if (prefab != null)
            {
#if UNITY_EDITOR
                GameObject tree = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
#else
                GameObject tree = Instantiate(prefab);
#endif
                tree.name = $"Forst_Tree_{i + 1}_{prefab.name}";
                tree.transform.SetParent(treesRoot, false);
                tree.transform.position = new Vector3(tp.pos.x, groundY, tp.pos.y);
                tree.transform.rotation = Quaternion.Euler(0, tp.rotY, 0);
                tree.transform.localScale = Vector3.one * tp.scale;
            }
        }

        // Configure atmospheric fog
        if (enableAtmosphericFog)
        {
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Exponential;
            RenderSettings.fogDensity = fogDensity;
            RenderSettings.fogColor = fogColor;
        }

        Debug.Log("[MountainEnvironmentBuilder] Real Forst conifer trees spawned and aligned with courtyard!");
    }

    [ContextMenu("Clear Environment")]
    public void ClearEnvironment()
    {
        // Remove old procedural mountain objects completely
        Transform oldMtn = transform.Find("Mountain_Top_Environment");
        if (oldMtn != null) DestroyImmediate(oldMtn.gameObject);

        Transform oldTrees = transform.Find("Real_Himalayan_Trees");
        if (oldTrees != null) DestroyImmediate(oldTrees.gameObject);

        GameObject sceneOldMtn = GameObject.Find("Mountain_Top_Environment");
        if (sceneOldMtn != null) DestroyImmediate(sceneOldMtn);

        GameObject sceneOldTrees = GameObject.Find("Real_Himalayan_Trees");
        if (sceneOldTrees != null) DestroyImmediate(sceneOldTrees);
    }
}
