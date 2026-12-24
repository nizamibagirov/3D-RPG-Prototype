using System.Collections.Generic;
using System.Globalization;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace _3DRPGPrototype.EditorTools
{
    /// <summary>
    /// Menu "Tools > Village > Build Sample Scene": makes a NEW scene and places the village models by the list
    /// in Village_Sample_Layout.txt. It never changes the scenes of the game.
    /// </summary>
    public static class VillageSampleBuilder
    {
        const string Root = "Assets/_Project/Art/Models/Village/";
        const string LayoutPath = Root + "Environment/Village_Sample_Layout.txt";
        const string ScenePath = Root + "Environment/Village_Sample.unity";

        [MenuItem("Tools/Village/Build Sample Scene")]
        static void Build()
        {
            TextAsset layout = AssetDatabase.LoadAssetAtPath<TextAsset>(LayoutPath);
            if (layout == null)
            {
                Debug.LogError("Village sample: the layout file was not found: " + LayoutPath);
                return;
            }

            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            Transform root = new GameObject("Village_Environment").transform;
            var groups = new Dictionary<string, Transform>();
            var models = new Dictionary<string, GameObject>();
            int placed = 0;

            foreach (string rawLine in layout.text.Split('\n'))
            {
                string line = rawLine.Trim();
                if (line.Length == 0 || line[0] == '#') continue;

                // file  x  z  turn  scale  stretch
                string[] p = line.Split(' ');
                if (p.Length < 6) continue;

                if (!models.TryGetValue(p[0], out GameObject model))
                {
                    model = AssetDatabase.LoadAssetAtPath<GameObject>(Root + p[0] + ".fbx");
                    models[p[0]] = model;
                    if (model == null) Debug.LogWarning("Village sample: model is missing, skipped: " + p[0]);
                }
                if (model == null) continue;

                int slash = p[0].LastIndexOf('/');
                string groupName = slash < 0 ? "Buildings" : p[0].Substring(p[0].LastIndexOf('/', slash - 1) + 1, slash - p[0].LastIndexOf('/', slash - 1) - 1);
                if (!groups.TryGetValue(groupName, out Transform group))
                {
                    group = new GameObject(groupName).transform;
                    group.SetParent(root, false);
                    groups[groupName] = group;
                }

                float scale = Number(p[4]);
                GameObject item = (GameObject)PrefabUtility.InstantiatePrefab(model, group);
                item.transform.localPosition = new Vector3(Number(p[1]), 0f, Number(p[2]));
                item.transform.localRotation = Quaternion.Euler(0f, Number(p[3]), 0f);
                item.transform.localScale = new Vector3(scale, scale, scale * Number(p[5]));
                placed++;
            }

            Camera camera = Camera.main;
            if (camera != null)
            {
                camera.transform.position = new Vector3(3f, 34f, -46f);
                camera.transform.rotation = Quaternion.Euler(36f, 0f, 0f);
                camera.farClipPlane = 400f;
            }

            EditorSceneManager.SaveScene(scene, ScenePath);
            Debug.Log("Village sample: " + placed + " objects placed. Scene: " + ScenePath);
        }

        static float Number(string text)
        {
            return float.Parse(text, NumberStyles.Float, CultureInfo.InvariantCulture);
        }
    }
}
