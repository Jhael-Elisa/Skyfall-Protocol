using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Skyfall.Editor
{
    public static class BakePaintballOcclusion
    {
        private const string ScenePath = "Assets/00_Scenes/Tutorial de Paintball.unity";

        [MenuItem("Skyfall/Optimization/Bake Tutorial Occlusion")]
        public static void Bake()
        {
            var scene = EditorSceneManager.GetActiveScene();
            if (scene.path != ScenePath)
            {
                Debug.LogError("Open Tutorial de Paintball before baking its occlusion data.");
                return;
            }

            if (scene.isDirty) EditorSceneManager.SaveScene(scene);
            scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

            GameObject arena = GameObject.Find("PaintballArena");
            if (arena == null)
            {
                Debug.LogError("PaintballArena was not found in the tutorial scene.");
                return;
            }

            int occludees = 0;
            int occluders = 0;
            Bounds viewBounds = default;
            bool hasViewBounds = false;
            foreach (Renderer renderer in arena.GetComponentsInChildren<Renderer>(true))
            {
                if (renderer.gameObject.activeInHierarchy)
                {
                    if (!hasViewBounds) { viewBounds = renderer.bounds; hasViewBounds = true; }
                    else viewBounds.Encapsulate(renderer.bounds);
                }
                if (renderer is not MeshRenderer || !renderer.gameObject.activeInHierarchy) continue;
                if (renderer.GetComponentInParent<Rigidbody>() != null ||
                    renderer.GetComponentInParent<Animator>() != null) continue;

                GameObject go = renderer.gameObject;
                StaticEditorFlags flags = GameObjectUtility.GetStaticEditorFlags(go);
                flags |= StaticEditorFlags.OccludeeStatic;

                // Only large, opaque scenery should hide objects behind it.
                bool opaque = true;
                foreach (Material material in renderer.sharedMaterials)
                    if (material != null && material.renderQueue >= 3000) opaque = false;

                if (opaque && renderer.bounds.size.magnitude >= 3f)
                {
                    flags |= StaticEditorFlags.OccluderStatic;
                    occluders++;
                }
                else flags &= ~StaticEditorFlags.OccluderStatic;

                GameObjectUtility.SetStaticEditorFlags(go, flags);
                occludees++;
            }

            // The terrain is permanent and blocks distant parts of the arena.
            foreach (Terrain terrain in Object.FindObjectsByType<Terrain>(FindObjectsInactive.Exclude))
            {
                if (terrain.gameObject.scene != scene) continue;
                var flags = GameObjectUtility.GetStaticEditorFlags(terrain.gameObject);
                GameObjectUtility.SetStaticEditorFlags(terrain.gameObject,
                    flags | StaticEditorFlags.OccluderStatic | StaticEditorFlags.OccludeeStatic);
            }

            foreach (Camera camera in Object.FindObjectsByType<Camera>(FindObjectsInactive.Exclude))
            {
                if (camera.gameObject.scene != scene) continue;
                camera.useOcclusionCulling = true;
                if (hasViewBounds) viewBounds.Encapsulate(camera.transform.position);
            }

            if (!hasViewBounds)
            {
                Debug.LogError("The arena has no active renderers for an occlusion area.");
                return;
            }

            GameObject volumeObject = GameObject.Find("TutorialOcclusionArea");
            if (volumeObject == null) volumeObject = new GameObject("TutorialOcclusionArea");
            OcclusionArea volume = volumeObject.GetComponent<OcclusionArea>();
            if (volume == null) volume = volumeObject.AddComponent<OcclusionArea>();
            volumeObject.transform.position = viewBounds.center;
            volume.center = Vector3.zero;
            volume.size = viewBounds.size + new Vector3(30f, 16f, 30f);
            var serializedVolume = new SerializedObject(volume);
            SerializedProperty isViewVolume = serializedVolume.FindProperty("m_IsViewVolume");
            if (isViewVolume == null)
            {
                Debug.LogError("Could not enable the Occlusion Area View Volume setting.");
                return;
            }
            isViewVolume.boolValue = true;
            serializedVolume.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);

            bool baked = StaticOcclusionCulling.Compute();
            if (baked)
            {
                EditorSceneManager.SaveScene(scene);
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();
                Debug.Log($"Tutorial occlusion baked: {occluders} occluders, {occludees} occludees.");
            }
            else Debug.LogError("Tutorial occlusion bake did not complete.");
        }
    }
}
