using UnityEngine;

#if UNITY_EDITOR
using UnityEditor;
#endif

[ExecuteInEditMode]
public class AnimatedSkyboxSetup : MonoBehaviour
{
    [Header("Skybox Material")]
    public Material skyboxMaterial;

    [ContextMenu("Assign Skybox To Scene")]
    public void ApplySkybox()
    {
        if (skyboxMaterial == null)
        {
            Shader skyShader = Shader.Find("Skybox/AnimatedCloudsSkybox");
            if (skyShader != null)
            {
                skyboxMaterial = new Material(skyShader);
                skyboxMaterial.name = "M_AnimatedCloudsSky";
#if UNITY_EDITOR
                string matPath = "Assets/materials/M_AnimatedCloudsSky.mat";
                if (!AssetDatabase.IsValidFolder("Assets/materials"))
                {
                    AssetDatabase.CreateFolder("Assets", "materials");
                }
                AssetDatabase.CreateAsset(skyboxMaterial, matPath);
                AssetDatabase.SaveAssets();
#endif
            }
        }

        if (skyboxMaterial != null)
        {
            RenderSettings.skybox = skyboxMaterial;
            DynamicGI.UpdateEnvironment();
            Debug.Log("Animated Clouds Skybox successfully applied to RenderSettings.skybox!");
        }
        else
        {
            Debug.LogError("Could not find shader Skybox/AnimatedCloudsSkybox!");
        }
    }
}