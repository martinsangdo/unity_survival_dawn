using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using Torchlight;
public static class RelaySetup
{
    public static void Create()
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
        var cam = new GameObject("Main Camera").AddComponent<Camera>();
        cam.tag = "MainCamera"; cam.orthographic = true; cam.orthographicSize = 6.5f;
        cam.transform.position = Vector3.back * 10;
        cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Color.black;
        var data = AssetDatabase.LoadAssetAtPath<NightData>("Assets/Campaign.asset");
        if (!data) { data = ScriptableObject.CreateInstance<NightData>(); data.Generate(); AssetDatabase.CreateAsset(data, "Assets/Campaign.asset"); }
        new GameObject("Relay").AddComponent<GameManager>().data = data;
        EditorSceneManager.SaveScene(scene, "Assets/Relay.unity");
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene("Assets/Relay.unity", true) };
        AssetDatabase.SaveAssets();
    }
}
