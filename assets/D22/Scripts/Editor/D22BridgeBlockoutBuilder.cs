using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace D22.Editor
{
    public static class D22BridgeBlockoutBuilder
    {
        const string Path = "Assets/D22/Scenes/D22_Bridge.unity";

        [MenuItem("D22/Game/Build Bridge Blockout")]
        public static void Build()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var root = new GameObject("Bridge Blockout");
            root.AddComponent<D22BridgeBlockout>().Build();
            var bridge = root.transform.Find("Bridge");
            if (bridge) bridge.gameObject.SetActive(true);
            EditorSceneManager.SaveScene(scene, Path);
            D22ProjectSetup.ConfigureBuildScenes();
            AssetDatabase.SaveAssets();
            Debug.Log("D22_BRIDGE_BLOCKOUT_BUILT");
        }
    }
}
