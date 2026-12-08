using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Skyfall.Editor
{
    public static class BuildTutorialFenceBoundary
    {
        private const string ScenePath = "Assets/00_Scenes/Tutorial de Paintball.unity";
        private const string BoundaryName = "TutorialFenceBoundary_Auto";
        private const float Height = 24f;
        private const float Thickness = 0.9f;

        [MenuItem("Skyfall/Paintball/Report Tutorial Collider Gaps")]
        public static void ReportColliderGaps()
        {
            GameObject arena = GameObject.Find("PaintballArena");
            if (arena == null) { Debug.LogError("PaintballArena was not found."); return; }
            var lines = new List<string>();
            foreach (Transform child in arena.transform)
            {
                if (child.GetComponentsInChildren<Renderer>(true).Length == 0) continue;
                bool hasSolid = false;
                foreach (Collider collider in child.GetComponentsInChildren<Collider>(true))
                    if (!collider.isTrigger) { hasSolid = true; break; }
                if (!hasSolid) lines.Add(child.name);
            }
            File.WriteAllLines("Library/TutorialColliderAudit.txt", lines);
            Debug.Log($"Tutorial collider audit: {lines.Count} arena objects lack a solid collider. " +
                "Details: Library/TutorialColliderAudit.txt");
        }

        [MenuItem("Skyfall/Paintball/Build Tutorial Fence Boundary")]
        public static void Build()
        {
            var scene = EditorSceneManager.GetActiveScene();
            if (scene.path != ScenePath || EditorApplication.isPlaying)
            {
                Debug.LogError("Open Tutorial de Paintball in Edit Mode to build the fence boundary.");
                return;
            }

            GameObject arena = GameObject.Find("PaintballArena");
            if (arena == null || arena.scene != scene)
            {
                Debug.LogError("PaintballArena was not found in the tutorial scene.");
                return;
            }

            var fences = new List<Transform>();
            var extension = new List<Transform>();
            foreach (Transform candidate in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include,
                         FindObjectsSortMode.None))
            {
                if (candidate.gameObject.scene != scene || !candidate.gameObject.activeInHierarchy)
                    continue;
                bool original = candidate.name == "Valla" || candidate.name.StartsWith("Valla (");
                bool added = candidate.name == "valla2" || candidate.name.StartsWith("valla2 (");
                if (!original && !added)
                    continue;
                if (PrefabUtility.GetNearestPrefabInstanceRoot(candidate.gameObject) != candidate.gameObject)
                    continue;
                (added ? extension : fences).Add(candidate);
            }

            if (fences.Count < 3)
            {
                Debug.LogError($"Only {fences.Count} fence instances were found; boundary was not changed.");
                return;
            }

            SortAroundCenter(fences);
            if (extension.Count > 0)
            {
                SortAroundCenter(extension);
                int originalGap = LongestGapIndex(fences);
                int extensionGap = LongestGapIndex(extension);
                var path = new List<Transform>();
                for (int i = 0; i < extension.Count; i++)
                    path.Add(extension[(extensionGap + 1 + i) % extension.Count]);
                Vector3 before = fences[originalGap].position;
                Vector3 after = fences[(originalGap + 1) % fences.Count].position;
                float forward = Vector3.Distance(before, path[0].position) +
                    Vector3.Distance(path[path.Count - 1].position, after);
                float reverse = Vector3.Distance(before, path[path.Count - 1].position) +
                    Vector3.Distance(path[0].position, after);
                if (reverse < forward) path.Reverse();
                fences.InsertRange(originalGap + 1, path);
            }

            int addedColliders = ConfigureModelColliders(arena.transform);
            Vector3 center = Vector3.zero;
            float lowestY = float.PositiveInfinity;
            foreach (Transform fence in fences)
            {
                center += fence.position;
                lowestY = Mathf.Min(lowestY, fence.position.y);
            }
            center /= fences.Count;

            Transform previous = arena.transform.Find(BoundaryName);
            if (previous != null) Object.DestroyImmediate(previous.gameObject);

            var boundary = new GameObject(BoundaryName);
            boundary.transform.SetParent(arena.transform, false);
            float wallCenterY = lowestY - 1f + Height * 0.5f;
            float longestGap = 0f;

            for (int i = 0; i < fences.Count; i++)
            {
                Vector3 from = fences[i].position;
                Vector3 to = fences[(i + 1) % fences.Count].position;
                Vector3 direction = new Vector3(to.x - from.x, 0f, to.z - from.z);
                float length = direction.magnitude;
                longestGap = Mathf.Max(longestGap, length);
                if (length < 0.01f) continue;

                var segment = new GameObject($"FenceWall_{i + 1:00}");
                segment.layer = LayerMask.NameToLayer("Ignore Raycast");
                segment.transform.SetParent(boundary.transform, false);
                segment.transform.position = new Vector3((from.x + to.x) * 0.5f,
                    wallCenterY, (from.z + to.z) * 0.5f);
                segment.transform.rotation = Quaternion.LookRotation(direction.normalized, Vector3.up)
                    * Quaternion.Euler(0f, 90f, 0f);
                var collider = segment.AddComponent<BoxCollider>();
                collider.size = new Vector3(length + Thickness, Height, Thickness);
                collider.isTrigger = false;
            }

            Physics.SyncTransforms();
            int openDirections = 0;
            int boundaryLayer = 1 << LayerMask.NameToLayer("Ignore Raycast");
            for (int level = 0; level < 2; level++)
            for (int angle = 0; angle < 72; angle++)
            {
                float radians = angle * Mathf.PI * 2f / 72f;
                Vector3 direction = new Vector3(Mathf.Cos(radians), 0f, Mathf.Sin(radians));
                Vector3 origin = new Vector3(center.x, lowestY + (level == 0 ? 1.5f : 8f), center.z);
                if (!Physics.Raycast(origin, direction, out RaycastHit hit, 100f, boundaryLayer,
                        QueryTriggerInteraction.Ignore) || !hit.collider.transform.IsChildOf(boundary.transform))
                    openDirections++;
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log($"Tutorial fence boundary closed with {fences.Count} fences, {extension.Count} from valla2, and " +
                $"{boundary.transform.childCount} solid walls. Longest center gap: {longestGap:F1} m. " +
                $"Added fitted colliders: {addedColliders}. Open ray directions: {openDirections}/144.");
            if (openDirections > 0)
                Debug.LogError("The tutorial fence boundary has an open direction; inspect its colliders.");
        }

        private static void SortAroundCenter(List<Transform> items)
        {
            Vector3 center = Vector3.zero;
            foreach (Transform item in items) center += item.position;
            center /= items.Count;
            items.Sort((a, b) => Mathf.Atan2(a.position.z - center.z, a.position.x - center.x)
                .CompareTo(Mathf.Atan2(b.position.z - center.z, b.position.x - center.x)));
        }

        private static int LongestGapIndex(List<Transform> items)
        {
            int index = 0;
            float longest = 0f;
            for (int i = 0; i < items.Count; i++)
            {
                float gap = Vector3.Distance(items[i].position, items[(i + 1) % items.Count].position);
                if (gap > longest) { longest = gap; index = i; }
            }
            return index;
        }

        private static int ConfigureModelColliders(Transform arena)
        {
            int count = 0;
            foreach (Transform root in arena)
            {
                string name = root.name.ToLowerInvariant();
                bool model = name == "valla2" || name.StartsWith("valla2 (") ||
                    name == "baul" || name.StartsWith("baul (") ||
                    name == "suministros" || name.StartsWith("suministros (") ||
                    name == "marcador" || name.StartsWith("marcador (");
                if (!model || root.GetComponentsInChildren<Collider>(true).Length > 0) continue;
                bool found = false;
                Bounds bounds = new Bounds();
                foreach (MeshFilter filter in root.GetComponentsInChildren<MeshFilter>(true))
                {
                    if (filter.sharedMesh == null) continue;
                    Bounds mesh = filter.sharedMesh.bounds;
                    for (int x = 0; x <= 1; x++)
                    for (int y = 0; y <= 1; y++)
                    for (int z = 0; z <= 1; z++)
                    {
                        Vector3 point = new Vector3(x == 0 ? mesh.min.x : mesh.max.x,
                            y == 0 ? mesh.min.y : mesh.max.y, z == 0 ? mesh.min.z : mesh.max.z);
                        point = root.InverseTransformPoint(filter.transform.TransformPoint(point));
                        if (!found) { bounds = new Bounds(point, Vector3.zero); found = true; }
                        else bounds.Encapsulate(point);
                    }
                }
                if (!found) continue;
                BoxCollider collider = root.gameObject.AddComponent<BoxCollider>();
                collider.center = bounds.center;
                collider.size = bounds.size;
                collider.isTrigger = false;
                count++;
            }
            return count;
        }
    }
}
