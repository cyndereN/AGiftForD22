using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace D22.Editor
{
    public static class D22PlaceProps
    {
        const string CricketPath = "Assets/D22/Art/Props/Cricket/cricket.obj";
        const string WhetstonePath = "Assets/D22/Art/Props/Whetstone/whetstone_on_wall.obj";
        const string PigeonPath = "Assets/D22/Art/Props/Pigeon/tripo_convert_24c8a29c-a4ea-40f5-b13a-fda1d5340065.fbx";

        public static void PlaceBatch()
        {
            try
            {
                Place();
                EditorApplication.Exit(0);
            }
            catch (System.Exception e)
            {
                Debug.LogError(e);
                EditorApplication.Exit(1);
            }
        }

        [MenuItem("D22/Game/Place Story Props")]
        public static void Place()
        {
            EnsureProps<D22HutongProps>("D22_Hutong", PlaceHutong);
        }

        // The scenes already ship with props. Repair missing groups only, including
        // inactive roots in the lookup so another run preserves authored adjustments.
        static void EnsureProps<T>(string name, System.Action<GameObject> populate) where T : Component
        {
            string path = "Assets/D22/Scenes/" + name + ".unity";
            var previous = SceneManager.GetActiveScene();
            var scene = SceneManager.GetSceneByPath(path);
            bool opened = !scene.isLoaded;
            if (opened) scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
            try
            {
                foreach (var obj in scene.GetRootGameObjects())
                    if (obj.GetComponent<T>()) return;
                if (scene.isDirty) throw new System.InvalidOperationException("Save edits first: " + path);
                SceneManager.SetActiveScene(scene);
                var root = new GameObject("Story Props");
                try
                {
                    populate(root);
                    EditorSceneManager.MarkSceneDirty(scene);
                    if (!EditorSceneManager.SaveScene(scene)) throw new System.IO.IOException(path);
                }
                catch
                {
                    Object.DestroyImmediate(root);
                    throw;
                }
            }
            finally
            {
                if (previous.isLoaded) SceneManager.SetActiveScene(previous);
                if (opened) EditorSceneManager.CloseScene(scene, true);
            }
        }

        static void Prepare(string path)
        {
            var importer = AssetImporter.GetAtPath(path) as ModelImporter;
            if (importer == null) throw new System.IO.FileNotFoundException(path);
            importer.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
            importer.SaveAndReimport();
        }

        static void PlaceHutong(GameObject root)
        {
            Prepare(CricketPath);
            Prepare(WhetstonePath);
            Prepare(PigeonPath);
            var cricket = Spawn(CricketPath, root.transform, new Vector3(0f, 1f, 2f), new Vector3(0f, 20f, 0f), 0.22f);
            cricket.name = "Cricket";
            var stone = Spawn(WhetstonePath, root.transform, new Vector3(1.5f, 1f, 12.5f), new Vector3(0f, 90f, 0f), 1.1f);
            stone.name = "Whetstone";
            var flock = new GameObject("Pigeon Flock");
            flock.transform.SetParent(root.transform, false);
            flock.transform.position = new Vector3(9f, 3.2f, 21f);
            flock.AddComponent<D22PigeonFlock>();
            Vector3[] offsets =
            {
                new Vector3(0f, .15f, 0f),
                new Vector3(1.15f, .45f, .35f),
                new Vector3(-1f, .05f, .7f),
                new Vector3(.45f, .7f, -1.05f),
                new Vector3(-.55f, -.15f, -.85f)
            };
            for (int i = 0; i < offsets.Length; i++)
            {
                var bird = Spawn(PigeonPath, flock.transform, offsets[i], new Vector3(0f, i * 47f, 0f), .4f);
                bird.name = "Pigeon " + (i + 1);
            }
            root.AddComponent<D22HutongProps>();
            root.SetActive(false);
        }

        static GameObject Spawn(string path, Transform parent, Vector3 localPos, Vector3 euler, float targetSize)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (!prefab) throw new System.IO.FileNotFoundException(path);
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = Quaternion.Euler(euler);
            go.transform.localScale = Vector3.one;
            var renderers = go.GetComponentsInChildren<Renderer>();
            if (renderers.Length > 0)
            {
                var bounds = renderers[0].bounds;
                for (int i = 1; i < renderers.Length; i++) bounds.Encapsulate(renderers[i].bounds);
                float max = Mathf.Max(bounds.size.x, bounds.size.y, bounds.size.z);
                if (max > .001f) go.transform.localScale = Vector3.one * (targetSize / max);
            }
            return go;
        }
    }
}
