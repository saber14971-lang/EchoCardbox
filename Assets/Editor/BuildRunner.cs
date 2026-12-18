using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.Rendering;

public static class BuildRunner
{
    public static void BuildWindows()
    {
        PlayerSettings.companyName = "EchoCardbox";
        PlayerSettings.productName = "余响牌匣";
        PlayerSettings.runInBackground = true;
        IncludeRuntimeShaders();

        BuildPlayerOptions options = new BuildPlayerOptions
        {
            scenes = new[] { "Assets/Scenes/Main.unity" },
            locationPathName = "Builds/Windows/EchoCardbox.exe",
            target = BuildTarget.StandaloneWindows64,
            options = BuildOptions.None
        };
        BuildReport report = BuildPipeline.BuildPlayer(options);
        if (report.summary.result != BuildResult.Succeeded)
        {
            Debug.LogError("Windows build failed: " + report.summary.result);
            EditorApplication.Exit(1);
            return;
        }
        Debug.Log("Windows build succeeded: " + report.summary.outputPath + " bytes=" + report.summary.totalSize);
        EditorApplication.Exit(0);
    }

    // Shader.Find targets are stripped from player builds unless explicitly included.
    private static void IncludeRuntimeShaders()
    {
        string[] names = { "Standard", "Unlit/Texture", "Sprites/Default" };
        GraphicsSettings settings = AssetDatabase.LoadAssetAtPath<GraphicsSettings>("ProjectSettings/GraphicsSettings.asset");
        if (settings == null)
        {
            return;
        }
        SerializedObject so = new SerializedObject(settings);
        SerializedProperty list = so.FindProperty("m_AlwaysIncludedShaders");
        foreach (string name in names)
        {
            Shader shader = Shader.Find(name);
            if (shader == null)
            {
                continue;
            }
            bool present = false;
            for (int i = 0; i < list.arraySize; i++)
            {
                if (list.GetArrayElementAtIndex(i).objectReferenceValue == shader)
                {
                    present = true;
                    break;
                }
            }
            if (!present)
            {
                list.arraySize++;
                list.GetArrayElementAtIndex(list.arraySize - 1).objectReferenceValue = shader;
            }
        }
        so.ApplyModifiedPropertiesWithoutUndo();
        AssetDatabase.SaveAssets();
    }
}