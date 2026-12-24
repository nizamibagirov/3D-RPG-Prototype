using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace _3DRPGPrototype.EditorTools
{
    /// <summary>
    /// Menu "Tools > Village > Bridge": puts the bridge models into the open scene and connects them
    /// to the stages of the BridgeBuilding script. Everything can be undone with Ctrl+Z.
    /// </summary>
    public static class VillageBridgeSetup
    {
        const string Folder = "Assets/_Project/Art/Models/Village/Bridge/";
        const string RootName = "Bridge_Models";
        const string Title = "Village bridge";

        static readonly string[] Names =
        {
            "Bridge_Broken", "Bridge_Site", "Bridge_River", "Bridge_Foundation", "Bridge_Frame", "Bridge_Deck"
        };
        static readonly string[] StageNames = { "Foundation", "Frame", "Deck" };

        [MenuItem("Tools/Village/Bridge/Put Models Into The Game")]
        static void Setup()
        {
            BridgeBuilding bridge = FindBridge();
            if (bridge == null) return;

            var models = new GameObject[Names.Length];
            for (int i = 0; i < Names.Length; i++)
            {
                models[i] = AssetDatabase.LoadAssetAtPath<GameObject>(Folder + Names[i] + ".fbx");
                if (models[i] != null) continue;

                EditorUtility.DisplayDialog(Title, "The model is missing: " + Names[i] + ".\nImport Bridge.unitypackage again.", "OK");
                return;
            }

            Undo.IncrementCurrentGroup();
            Undo.SetCurrentGroupName("Put bridge models");
            int group = Undo.GetCurrentGroup();
            Transform parent = bridge.transform;

            // the models of an earlier run are replaced, the old cubes are only switched off
            for (int i = parent.childCount - 1; i >= 0; i--)
            {
                GameObject child = parent.GetChild(i).gameObject;
                if (child.name == RootName)
                {
                    Undo.DestroyObjectImmediate(child);
                    continue;
                }
                Undo.RecordObject(child, "Hide old part");
                child.SetActive(false);
            }

            // the bridge object is stretched: the root cancels its scale, so the models keep their real size
            Vector3 s = parent.lossyScale;
            var root = new GameObject(RootName);
            Undo.RegisterCreatedObjectUndo(root, "Create bridge models");
            root.transform.SetParent(parent, false);
            root.transform.localScale = new Vector3(1f / s.x, 1f / s.y, 1f / s.z);
            root.transform.position = new Vector3(parent.position.x, 0f, parent.position.z);

            var parts = new GameObject[Names.Length];
            for (int i = 0; i < Names.Length; i++)
            {
                parts[i] = (GameObject)PrefabUtility.InstantiatePrefab(models[i], root.transform);
                parts[i].name = Names[i];
                parts[i].SetActive(i < 3);
            }

            BridgeRuins ruins = root.AddComponent<BridgeRuins>();
            ruins.ruins = parts[0];
            ruins.foundation = parts[3];

            // the slots of the script
            var data = new SerializedObject(bridge);
            SerializedProperty stages = data.FindProperty("stages");
            if (stages.arraySize < StageNames.Length) stages.arraySize = StageNames.Length;
            for (int i = 0; i < StageNames.Length; i++)
            {
                SerializedProperty stage = stages.GetArrayElementAtIndex(i);
                stage.FindPropertyRelative("name").stringValue = StageNames[i];
                stage.FindPropertyRelative("visual").objectReferenceValue = parts[3 + i];
            }

            SerializedProperty hide = data.FindProperty("hideWhenBuilt");
            hide.arraySize = 1;
            hide.GetArrayElementAtIndex(0).objectReferenceValue = parts[1];
            data.FindProperty("showWhenBuilt").arraySize = 0;
            data.FindProperty("interactDistance").floatValue = 13f;
            data.ApplyModifiedProperties();

            // the whole bridge can be clicked, not only its middle
            BoxCollider box = bridge.GetComponent<BoxCollider>();
            if (box != null)
            {
                Undo.RecordObject(box, "Resize bridge collider");
                box.size = new Vector3(21f / s.x, 3.2f / s.y, 6.4f / s.z);
                box.center = new Vector3(0f, (1.6f - parent.position.y) / s.y, 0f);
            }

            Undo.CollapseUndoOperations(group);
            EditorSceneManager.MarkSceneDirty(bridge.gameObject.scene);
            Selection.activeGameObject = bridge.gameObject;
            if (SceneView.lastActiveSceneView != null)
                SceneView.lastActiveSceneView.LookAt(root.transform.position, Quaternion.Euler(40f, -20f, 0f), 16f);

            EditorUtility.DisplayDialog(Title, "Done! The models are connected to the 3 stages.\nSave the scene with Ctrl+S.", "OK");
        }

        [MenuItem("Tools/Village/Bridge/Show Next Stage")]
        static void ShowNextStage()
        {
            BridgeBuilding bridge = FindBridge();
            if (bridge == null) return;

            Transform root = bridge.transform.Find(RootName);
            if (root == null)
            {
                EditorUtility.DisplayDialog(Title, "First use: Tools > Village > Bridge > Put Models Into The Game", "OK");
                return;
            }

            int done = 0;
            for (int i = 0; i < 3; i++)
                if (IsShown(root, Names[3 + i])) done = i + 1;
            done = (done + 1) % 4;

            Show(root, Names[0], done == 0);
            Show(root, Names[1], done < 3);
            for (int i = 0; i < 3; i++) Show(root, Names[3 + i], i < done);

            EditorSceneManager.MarkSceneDirty(bridge.gameObject.scene);
            Debug.Log("Bridge preview: " + (done == 0 ? "broken" : StageNames[done - 1]));
        }

        static BridgeBuilding FindBridge()
        {
            if (EditorApplication.isPlaying)
            {
                EditorUtility.DisplayDialog(Title, "Stop Play first.", "OK");
                return null;
            }

            BridgeBuilding[] all = Resources.FindObjectsOfTypeAll<BridgeBuilding>();
            foreach (BridgeBuilding b in all)
                if (b.gameObject.scene.IsValid() && !EditorUtility.IsPersistent(b)) return b;

            EditorUtility.DisplayDialog(Title, "There is no Bridge in the open scene. Open the game scene first.", "OK");
            return null;
        }

        static bool IsShown(Transform root, string part)
        {
            Transform t = root.Find(part);
            return t != null && t.gameObject.activeSelf;
        }

        static void Show(Transform root, string part, bool on)
        {
            Transform t = root.Find(part);
            if (t == null || t.gameObject.activeSelf == on) return;

            Undo.RecordObject(t.gameObject, "Show bridge stage");
            t.gameObject.SetActive(on);
        }
    }
}
