using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;

[InitializeOnLoad]
public static class AutoSceneFixer
{
    private static bool hasRun = false;

    static AutoSceneFixer()
    {
        EditorApplication.update += OnEditorUpdate;
        EditorApplication.playModeStateChanged += OnPlayModeChanged;
    }

    private static void OnPlayModeChanged(PlayModeStateChange state)
    {
        if (state == PlayModeStateChange.EnteredEditMode)
        {
            hasRun = false;
        }
    }

    private static void OnEditorUpdate()
    {
        if (hasRun) return;
        if (EditorApplication.isPlaying || EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (EditorApplication.isCompiling || EditorApplication.isUpdating) return;

        hasRun = true;
        RunFixOnce();
    }

    [MenuItem("Tools/Fix Chibi & Scene Setup Now")]
    public static void RunFixOnce()
    {
        if (EditorApplication.isPlaying) return;

        GameObject dega = GameObject.Find("Chyasin_Dega");
        GameObject pavement = GameObject.Find("Pavement");
        GameObject chibi = GameObject.Find("ChibiGirl");
        GameObject oldArch = GameObject.Find("Newari_Architecture");

        // 1. Remove old octagonal Newari_Architecture if still present
        if (oldArch != null)
        {
            Object.DestroyImmediate(oldArch);
        }

        // 2. Ensure Animated Clouds Skybox is created and assigned
        Shader skyShader = Shader.Find("Skybox/AnimatedCloudsSkybox");
        if (skyShader != null)
        {
            if (!AssetDatabase.IsValidFolder("Assets/materials"))
            {
                AssetDatabase.CreateFolder("Assets", "materials");
            }
            string skyMatPath = "Assets/materials/M_AnimatedCloudsSky.mat";
            Material skyMat = AssetDatabase.LoadAssetAtPath<Material>(skyMatPath);
            if (skyMat == null)
            {
                skyMat = new Material(skyShader);
                skyMat.name = "M_AnimatedCloudsSky";
                AssetDatabase.CreateAsset(skyMat, skyMatPath);
                AssetDatabase.SaveAssets();
            }
            if (RenderSettings.skybox != skyMat)
            {
                RenderSettings.skybox = skyMat;
                DynamicGI.UpdateEnvironment();
            }
        }

        // 3. Ensure Pavement is active and has a thick BoxCollider so nothing can fall through
        float groundY = 0f;
        if (pavement != null)
        {
            if (!pavement.activeSelf) pavement.SetActive(true);
            groundY = pavement.transform.position.y;

            BoxCollider boxCol = pavement.GetComponent<BoxCollider>();
            if (boxCol == null)
            {
                boxCol = pavement.AddComponent<BoxCollider>();
            }
            boxCol.center = new Vector3(0f, -0.5f, 0f);
            boxCol.size = new Vector3(10f, 1.0f, 10f);
            EditorUtility.SetDirty(pavement);
        }

        // 4. Find or Instantiate ChibiGirl in Scene and snap her feet onto Pavement
        if (chibi == null)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Newari_Girl/ChibiGirl.fbx");
            if (prefab != null)
            {
                chibi = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
                chibi.name = "ChibiGirl";
            }
        }

        if (chibi != null)
        {
            CharacterController cc = chibi.GetComponent<CharacterController>();
            if (cc == null) cc = chibi.AddComponent<CharacterController>();

            ChibiWASDController ctrl = chibi.GetComponent<ChibiWASDController>();
            if (ctrl == null) ctrl = chibi.AddComponent<ChibiWASDController>();

            foreach (Transform child in chibi.transform)
            {
                if (child.localPosition.sqrMagnitude > 1.0f)
                {
                    child.localPosition = Vector3.zero;
                }
            }

            // Place ChibiGirl in front of Chyasin_Dega on Pavement
            Vector3 targetPos = chibi.transform.position;
            targetPos.y = groundY;
            if (Mathf.Abs(targetPos.x) > 12f || Mathf.Abs(targetPos.z) > 12f)
            {
                targetPos.x = (dega != null) ? dega.transform.position.x : 0.4f;
                targetPos.z = (dega != null) ? dega.transform.position.z - 4.0f : -2.5f;
            }
            chibi.transform.position = targetPos;

            Renderer[] renderers = chibi.GetComponentsInChildren<Renderer>();
            if (renderers != null && renderers.Length > 0)
            {
                Bounds b = renderers[0].bounds;
                for (int i = 1; i < renderers.Length; i++) b.Encapsulate(renderers[i].bounds);

                float dy = groundY - b.min.y;
                chibi.transform.position += new Vector3(0f, dy + 0.01f, 0f);
            }

            ctrl.EditorAutoLoadClips();
            ctrl.FitColliderToMesh();
            EditorUtility.SetDirty(chibi);
            EditorUtility.SetDirty(ctrl);
            EditorUtility.SetDirty(cc);

            // 5. Hook up Main Camera with ThirdPersonOrbitCamera
            Camera mainCam = Camera.main;
            if (mainCam != null)
            {
                ThirdPersonOrbitCamera orbit = mainCam.GetComponent<ThirdPersonOrbitCamera>();
                if (orbit == null) orbit = mainCam.gameObject.AddComponent<ThirdPersonOrbitCamera>();
                orbit.target = chibi.transform;
                orbit.targetOffset = new Vector3(0f, 0.85f, 0f);
                orbit.distance = 3.5f;
                orbit.yMinLimit = -50f;

                Vector3 focus = chibi.transform.position + orbit.targetOffset;
                Vector3 camPos = focus + new Vector3(0f, 1.1f, -3.3f);
                mainCam.transform.position = camPos;
                mainCam.transform.rotation = Quaternion.LookRotation(focus - camPos);
                EditorUtility.SetDirty(mainCam.gameObject);
                EditorUtility.SetDirty(orbit);
            }

            // 6. Hook up Gamified Heritage Lore Manager
            GameObject loreObj = GameObject.Find("Heritage_Lore_System");
            if (loreObj == null)
            {
                loreObj = new GameObject("Heritage_Lore_System");
            }
            HeritageLoreManager loreMgr = loreObj.GetComponent<HeritageLoreManager>();
            if (loreMgr == null)
            {
                loreMgr = loreObj.AddComponent<HeritageLoreManager>();
            }
            loreMgr.playerTransform = chibi.transform;
            loreMgr.loreEntries.Clear(); // Force refresh to new perimeter coordinates

            // Clean up old scene totems if present so they respawn freshly in 3 directions
            foreach (GameObject oldTotem in GameObject.FindObjectsByType<GameObject>(FindObjectsSortMode.None))
            {
                if (oldTotem.name.StartsWith("Heritage_Totem_"))
                {
                    Object.DestroyImmediate(oldTotem);
                }
            }

            EditorUtility.SetDirty(loreObj);
            EditorUtility.SetDirty(loreMgr);

            // 7. Clean up any conflicting procedural cliff meshes and spawn REAL Forst Conifers
            GameObject oldMtn = GameObject.Find("Mountain_Top_Environment");
            if (oldMtn != null) Object.DestroyImmediate(oldMtn);

            GameObject mtnObj = GameObject.Find("Mountain_Environment_Builder");
            if (mtnObj == null)
            {
                mtnObj = new GameObject("Mountain_Environment_Builder");
            }
            MountainEnvironmentBuilder mtnBuilder = mtnObj.GetComponent<MountainEnvironmentBuilder>();
            if (mtnBuilder == null)
            {
                mtnBuilder = mtnObj.AddComponent<MountainEnvironmentBuilder>();
            }
            mtnBuilder.BuildEnvironment();
            EditorUtility.SetDirty(mtnObj);
            EditorUtility.SetDirty(mtnBuilder);
        }

        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        EditorSceneManager.SaveOpenScenes();
        Debug.Log("[AutoSceneFixer] Scene automatically fixed and saved!");
    }
}