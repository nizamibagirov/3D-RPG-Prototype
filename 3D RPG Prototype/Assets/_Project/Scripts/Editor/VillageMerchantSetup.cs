using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;

namespace _3DRPGPrototype.EditorTools
{
    /// <summary>
    /// Menu "Tools > Village > Merchant": puts the merchant, his two camels and the two stopping places into the open scene
    /// and connects them to the MerchantCaravan object. Everything can be undone with Ctrl+Z.
    /// </summary>
    public static class VillageMerchantSetup
    {
        const string People = "Assets/_Project/Art/Models/Village/Characters/";
        const string Places = "Assets/_Project/Art/Models/Village/Merchant/";
        const string RootName = "Caravan_Models";
        const string Title = "Village merchant";

        [MenuItem("Tools/Village/Merchant/Put Caravan Into The Game")]
        static void Setup()
        {
            if (EditorApplication.isPlaying)
            {
                EditorUtility.DisplayDialog(Title, "Stop Play first.", "OK");
                return;
            }

            MerchantCaravan caravan = FindCaravan();
            if (caravan == null)
            {
                EditorUtility.DisplayDialog(Title, "There is no Merchant in the open scene. Open the game scene first.", "OK");
                return;
            }

            GameObject man = Load(People + "Merchant.fbx");
            GameObject camel1 = Load(People + "Camel_1.fbx");
            GameObject camel2 = Load(People + "Camel_2.fbx");
            GameObject rope = Load(Places + "Caravan_Rope.fbx");
            GameObject stop1 = Load(Places + "Merchant_Stop_1.fbx");
            GameObject stop2 = Load(Places + "Merchant_Stop_2.fbx");
            if (man == null || camel1 == null || camel2 == null || rope == null || stop1 == null || stop2 == null)
            {
                EditorUtility.DisplayDialog(Title, "Some models are missing. Import Merchant.unitypackage again.", "OK");
                return;
            }

            Undo.IncrementCurrentGroup();
            Undo.SetCurrentGroupName("Put caravan models");
            int group = Undo.GetCurrentGroup();
            Transform parent = caravan.transform;

            Transform old = parent.Find(RootName);
            if (old != null) Undo.DestroyObjectImmediate(old.gameObject);

            // the script switches every renderer of the merchant on, so the old cube must lose its renderer
            MeshRenderer cube = caravan.GetComponent<MeshRenderer>();
            if (cube != null) Undo.DestroyObjectImmediate(cube);
            MeshFilter cubeMesh = caravan.GetComponent<MeshFilter>();
            if (cubeMesh != null) Undo.DestroyObjectImmediate(cubeMesh);

            // the root cancels the stretch of the merchant object and stands on the ground
            NavMeshAgent agent = caravan.GetComponent<NavMeshAgent>();
            Vector3 s = parent.lossyScale;
            var root = new GameObject(RootName);
            Undo.RegisterCreatedObjectUndo(root, "Create caravan");
            root.transform.SetParent(parent, false);
            root.transform.localScale = new Vector3(1f / s.x, 1f / s.y, 1f / s.z);
            root.transform.localPosition = new Vector3(0f, agent != null ? -agent.baseOffset : 0f, 0f);

            Transform merchant = Add(man, root.transform, 0f, 1.7f);
            Transform first = Add(camel1, root.transform, -3.6f, 1.75f);
            Transform second = Add(camel2, root.transform, -8.2f, 1.75f);
            Transform rope1 = Add(rope, root.transform, 0f, 0f);
            Transform rope2 = Add(rope, root.transform, 0f, 0f);

            // the camels can be clicked too
            AddBox(first);
            AddBox(second);

            CaravanTrain train = root.AddComponent<CaravanTrain>();
            train.leader = merchant;
            train.camels = new[] { first, second };
            train.distances = new[] { 3.6f, 8.2f };
            train.ropes = new[] { rope1, rope2 };
            train.ropeStarts = new[] { Bone(merchant, "PropL"), Bone(first, "Tail") };
            train.ropeEnds = new[] { Bone(first, "Head"), Bone(second, "Head") };

            // the two stopping places
            var data = new SerializedObject(caravan);
            SerializedProperty stops = data.FindProperty("stops");
            GameObject[] places = { stop1, stop2 };
            int placed = 0;
            for (int i = 0; i < places.Length && i < stops.arraySize; i++)
            {
                var stop = stops.GetArrayElementAtIndex(i).objectReferenceValue as Transform;
                if (stop == null) continue;

                foreach (GameObject place in places)
                {
                    Transform before = stop.Find(place.name);
                    if (before != null) Undo.DestroyObjectImmediate(before.gameObject);
                }

                var item = (GameObject)PrefabUtility.InstantiatePrefab(places[i], stop);
                Undo.RegisterCreatedObjectUndo(item, "Create stop");
                item.name = places[i].name;
                placed++;
            }

            Undo.CollapseUndoOperations(group);
            EditorSceneManager.MarkSceneDirty(caravan.gameObject.scene);
            Selection.activeGameObject = caravan.gameObject;
            if (SceneView.lastActiveSceneView != null)
                SceneView.lastActiveSceneView.LookAt(root.transform.position, Quaternion.Euler(30f, -60f, 0f), 9f);

            EditorUtility.DisplayDialog(Title, "Done! The caravan is connected, stops with a model: " + placed + ".\nSave the scene with Ctrl+S.", "OK");
        }

        static MerchantCaravan FindCaravan()
        {
            foreach (MerchantCaravan c in Resources.FindObjectsOfTypeAll<MerchantCaravan>())
                if (c.gameObject.scene.IsValid() && !EditorUtility.IsPersistent(c)) return c;
            return null;
        }

        static GameObject Load(string path)
        {
            return AssetDatabase.LoadAssetAtPath<GameObject>(path);
        }

        static Transform Add(GameObject model, Transform root, float z, float walkSpeed)
        {
            var item = (GameObject)PrefabUtility.InstantiatePrefab(model, root);
            item.name = model.name;
            item.transform.localPosition = new Vector3(0f, 0f, z);

            // walking and standing animations (the importer normally adds this component by itself)
            if (walkSpeed > 0f && item.GetComponent<Animation>() != null && item.GetComponent<CharacterMotion>() == null)
                item.AddComponent<CharacterMotion>().naturalWalkSpeed = walkSpeed;

            return item.transform;
        }

        static void AddBox(Transform camel)
        {
            BoxCollider box = camel.gameObject.AddComponent<BoxCollider>();
            box.size = new Vector3(1.8f, 3f, 3.6f);
            box.center = new Vector3(0f, 1.5f, 0.4f);
        }

        /// <summary>Finds a bone whose name is this word or ends with it (P1_PropL).</summary>
        static Transform Bone(Transform model, string word)
        {
            foreach (Transform t in model.GetComponentsInChildren<Transform>(true))
                if (t.name == word || t.name.EndsWith("_" + word)) return t;

            Debug.LogWarning("Caravan: the bone was not found: " + word + " in " + model.name);
            return null;
        }
    }
}
