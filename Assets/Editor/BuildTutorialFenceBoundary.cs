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
        private const string SuppliesBoundaryName = "SuministrosFenceBoundary_Auto";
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

            GameObject supplies = GameObject.Find("Suministros");

            var fences = new List<Transform>();
            var extension = new List<Transform>();
            foreach (Transform candidate in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include))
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

            int addedColliders = ConfigureModelColliders(arena.transform);
            if (supplies != null && supplies.scene == scene)
            {
                addedColliders += ConfigureModelColliders(supplies.transform);
                Transform suppliesMesh = supplies.transform.Find("default");
                if (suppliesMesh != null)
                    addedColliders += EnsureFittedBoxCollider(suppliesMesh.gameObject);
            }

            SortAroundCenter(fences);
            var suppliesPath = new List<Transform>();
            int originalGap = LongestGapIndex(fences);

            if (extension.Count > 0)
            {
                SortAroundCenter(extension);
                int extensionGap = LongestGapIndex(extension);
                for (int i = 0; i < extension.Count; i++)
                    suppliesPath.Add(extension[(extensionGap + 1 + i) % extension.Count]);

                Vector3 before = GetAnchorPosition(fences[originalGap]);
                Vector3 after = GetAnchorPosition(fences[(originalGap + 1) % fences.Count]);
                float forward = Vector3.Distance(before, GetAnchorPosition(suppliesPath[0])) +
                    Vector3.Distance(GetAnchorPosition(suppliesPath[suppliesPath.Count - 1]), after);
                float reverse = Vector3.Distance(before, GetAnchorPosition(suppliesPath[suppliesPath.Count - 1])) +
                    Vector3.Distance(GetAnchorPosition(suppliesPath[0]), after);
                if (reverse < forward) suppliesPath.Reverse();

                if (supplies != null && supplies.scene == scene)
                {
                    Transform suppliesStructure = supplies.transform.Find("default");
                    Transform scoreboard = supplies.transform.Find("Marcador");
                    InsertEndpointBridge(suppliesPath, before, after, suppliesStructure, scoreboard);
                }
            }

            // Build arena fence walls (excluding the open entrance gap bridged by Suministros)
            Vector3 center = Vector3.zero;
            float lowestY = float.PositiveInfinity;
            foreach (Transform fence in fences)
            {
                Vector3 anchor = GetAnchorPosition(fence);
                center += anchor;
                lowestY = Mathf.Min(lowestY, anchor.y);
            }
            foreach (Transform fence in suppliesPath)
                lowestY = Mathf.Min(lowestY, GetAnchorPosition(fence).y);
            center /= fences.Count;

            Transform previousArenaBoundary = arena.transform.Find(BoundaryName);
            if (previousArenaBoundary != null) Object.DestroyImmediate(previousArenaBoundary.gameObject);

            var arenaBoundary = new GameObject(BoundaryName);
            arenaBoundary.transform.SetParent(arena.transform, false);
            float wallCenterY = lowestY - 1f + Height * 0.5f;
            float longestGap = 0f;

            int arenaWallIndex = 0;
            for (int i = 0; i < fences.Count; i++)
            {
                if (suppliesPath.Count > 0 && i == originalGap)
                    continue;

                Vector3 from = GetAnchorPosition(fences[i]);
                Vector3 to = GetAnchorPosition(fences[(i + 1) % fences.Count]);
                arenaWallIndex++;
                float len = CreateWallSegment(arenaBoundary.transform, $"FenceWall_{arenaWallIndex:00}",
                    from, to, wallCenterY);
                longestGap = Mathf.Max(longestGap, len);
            }

            // Build invisible fence boundary inside Suministros (like TutorialFenceBoundary_Auto in PaintballArena)
            Transform suppliesBoundaryParent = (supplies != null && supplies.scene == scene)
                ? supplies.transform
                : arena.transform;

            Transform previousSuppliesBoundary = suppliesBoundaryParent.Find(SuppliesBoundaryName);
            if (previousSuppliesBoundary != null) Object.DestroyImmediate(previousSuppliesBoundary.gameObject);
            Transform straySuppliesBoundary = arena.transform.Find(SuppliesBoundaryName);
            if (straySuppliesBoundary != null) Object.DestroyImmediate(straySuppliesBoundary.gameObject);

            int suppliesWallCount = 0;
            GameObject suppliesBoundary = null;
            if (suppliesPath.Count > 0)
            {
                suppliesBoundary = new GameObject(SuppliesBoundaryName);
                suppliesBoundary.transform.SetParent(suppliesBoundaryParent, false);
                Vector3 parentScale = suppliesBoundaryParent.localScale;
                if (Mathf.Abs(parentScale.x) > 1e-4f && Mathf.Abs(parentScale.y) > 1e-4f && Mathf.Abs(parentScale.z) > 1e-4f)
                {
                    suppliesBoundary.transform.localScale = new Vector3(
                        1f / parentScale.x,
                        1f / parentScale.y,
                        1f / parentScale.z);
                }

                var fullSuppliesChain = new List<Transform>();
                fullSuppliesChain.Add(fences[originalGap]);
                fullSuppliesChain.AddRange(suppliesPath);
                fullSuppliesChain.Add(fences[(originalGap + 1) % fences.Count]);

                for (int i = 0; i < fullSuppliesChain.Count - 1; i++)
                {
                    Vector3 from = GetAnchorPosition(fullSuppliesChain[i]);
                    Vector3 to = GetAnchorPosition(fullSuppliesChain[i + 1]);
                    suppliesWallCount++;
                    float len = CreateWallSegment(suppliesBoundary.transform, $"FenceWall_{suppliesWallCount:00}",
                        from, to, wallCenterY);
                    longestGap = Mathf.Max(longestGap, len);
                }

                // Also add direct high-height invisible walls along each valla2 span so every fence in Suministros is solid
                for (int i = 0; i < extension.Count; i++)
                {
                    if (TryGetMeshLongSpan(extension[i], out Vector3 spanStart, out Vector3 spanEnd))
                    {
                        CreateWallSegment(suppliesBoundary.transform, $"Valla2Wall_{i + 1:00}",
                            spanStart, spanEnd, wallCenterY);
                    }
                }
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
                if (!Physics.Raycast(origin, direction, out RaycastHit hit, 120f, boundaryLayer,
                        QueryTriggerInteraction.Ignore) ||
                    (!hit.collider.transform.IsChildOf(arenaBoundary.transform) &&
                     (suppliesBoundary == null || !hit.collider.transform.IsChildOf(suppliesBoundary.transform))))
                {
                    openDirections++;
                }
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log($"Tutorial fence boundary closed with {fences.Count} arena fences, {extension.Count} Suministros fences, " +
                $"{arenaBoundary.transform.childCount} arena walls, and {suppliesWallCount} Suministros walls. " +
                $"Longest center gap: {longestGap:F1} m. Added fitted colliders: {addedColliders}. " +
                $"Open ray directions: {openDirections}/144.");
            if (openDirections > 0)
                Debug.LogError("The tutorial fence boundary has an open direction; inspect its colliders.");
        }

        private static void InsertEndpointBridge(List<Transform> suppliesPath, Vector3 before, Vector3 after,
            Transform structureA, Transform structureB)
        {
            foreach (Transform candidate in new[] { structureA, structureB })
            {
                if (candidate == null || !candidate.gameObject.activeInHierarchy) continue;
                Vector3 pos = GetAnchorPosition(candidate);
                float distStart = Vector3.Distance(before, pos) +
                    Vector3.Distance(pos, GetAnchorPosition(suppliesPath[0]));
                float distEnd = Vector3.Distance(GetAnchorPosition(suppliesPath[suppliesPath.Count - 1]), pos) +
                    Vector3.Distance(pos, after);
                if (distStart <= distEnd)
                    suppliesPath.Insert(0, candidate);
                else
                    suppliesPath.Add(candidate);
            }
        }

        private static float CreateWallSegment(Transform parent, string name, Vector3 from, Vector3 to, float wallCenterY)
        {
            Vector3 direction = new Vector3(to.x - from.x, 0f, to.z - from.z);
            float length = direction.magnitude;
            if (length < 0.01f) return 0f;

            var segment = new GameObject(name);
            segment.layer = LayerMask.NameToLayer("Ignore Raycast");
            segment.transform.SetParent(parent, true);
            segment.transform.position = new Vector3((from.x + to.x) * 0.5f,
                wallCenterY, (from.z + to.z) * 0.5f);
            segment.transform.rotation = Quaternion.LookRotation(direction.normalized, Vector3.up)
                * Quaternion.Euler(0f, 90f, 0f);
            segment.transform.localScale = Vector3.one;

            // Compute world-accurate collider size even if parent has non-uniform scale (like Suministros 7,5,5)
            Vector3 lossy = segment.transform.lossyScale;
            float sx = Mathf.Abs(lossy.x) > 1e-4f ? Mathf.Abs(lossy.x) : 1f;
            float sy = Mathf.Abs(lossy.y) > 1e-4f ? Mathf.Abs(lossy.y) : 1f;
            float sz = Mathf.Abs(lossy.z) > 1e-4f ? Mathf.Abs(lossy.z) : 1f;

            var collider = segment.AddComponent<BoxCollider>();
            collider.size = new Vector3((length + Thickness) / sx, Height / sy, Thickness / sz);
            collider.isTrigger = false;
            return length;
        }

        private static Vector3 GetAnchorPosition(Transform item)
        {
            Renderer renderer = item.GetComponentInChildren<Renderer>();
            if (renderer != null)
                return new Vector3(renderer.bounds.center.x, item.position.y, renderer.bounds.center.z);
            return item.position;
        }

        private static bool TryGetMeshLongSpan(Transform item, out Vector3 start, out Vector3 end)
        {
            start = Vector3.zero;
            end = Vector3.zero;
            MeshFilter filter = item.GetComponentInChildren<MeshFilter>();
            if (filter == null || filter.sharedMesh == null) return false;

            Bounds mb = filter.sharedMesh.bounds;
            Vector3 xMin = filter.transform.TransformPoint(new Vector3(mb.min.x, mb.center.y, mb.center.z));
            Vector3 xMax = filter.transform.TransformPoint(new Vector3(mb.max.x, mb.center.y, mb.center.z));
            Vector3 zMin = filter.transform.TransformPoint(new Vector3(mb.center.x, mb.center.y, mb.min.z));
            Vector3 zMax = filter.transform.TransformPoint(new Vector3(mb.center.x, mb.center.y, mb.max.z));

            if (Vector3.Distance(xMin, xMax) >= Vector3.Distance(zMin, zMax))
            {
                start = xMin;
                end = xMax;
            }
            else
            {
                start = zMin;
                end = zMax;
            }
            return true;
        }

        private static void SortAroundCenter(List<Transform> items)
        {
            Vector3 center = Vector3.zero;
            foreach (Transform item in items) center += GetAnchorPosition(item);
            center /= items.Count;
            items.Sort((a, b) =>
            {
                Vector3 pa = GetAnchorPosition(a);
                Vector3 pb = GetAnchorPosition(b);
                return Mathf.Atan2(pa.z - center.z, pa.x - center.x)
                    .CompareTo(Mathf.Atan2(pb.z - center.z, pb.x - center.x));
            });
        }

        private static int LongestGapIndex(List<Transform> items)
        {
            int index = 0;
            float longest = 0f;
            for (int i = 0; i < items.Count; i++)
            {
                float gap = Vector3.Distance(GetAnchorPosition(items[i]),
                    GetAnchorPosition(items[(i + 1) % items.Count]));
                if (gap > longest) { longest = gap; index = i; }
            }
            return index;
        }

        private static int ConfigureModelColliders(Transform container)
        {
            int count = 0;
            foreach (Transform root in container)
            {
                string name = root.name.ToLowerInvariant();
                bool model = name == "valla2" || name.StartsWith("valla2 (") ||
                    name == "baul" || name.StartsWith("baul (") ||
                    name == "suministros" || name.StartsWith("suministros (") ||
                    name == "marcador" || name.StartsWith("marcador (");
                if (!model) continue;
                count += EnsureFittedBoxCollider(root.gameObject);
            }
            return count;
        }

        private static int EnsureFittedBoxCollider(GameObject target)
        {
            if (target.GetComponentsInChildren<Collider>(true).Length > 0) return 0;
            bool found = false;
            Bounds bounds = new Bounds();
            foreach (MeshFilter filter in target.GetComponentsInChildren<MeshFilter>(true))
            {
                if (filter.sharedMesh == null) continue;
                Bounds mesh = filter.sharedMesh.bounds;
                for (int x = 0; x <= 1; x++)
                for (int y = 0; y <= 1; y++)
                for (int z = 0; z <= 1; z++)
                {
                    Vector3 point = new Vector3(x == 0 ? mesh.min.x : mesh.max.x,
                        y == 0 ? mesh.min.y : mesh.max.y, z == 0 ? mesh.min.z : mesh.max.z);
                    point = target.transform.InverseTransformPoint(filter.transform.TransformPoint(point));
                    if (!found) { bounds = new Bounds(point, Vector3.zero); found = true; }
                    else bounds.Encapsulate(point);
                }
            }
            if (!found) return 0;
            BoxCollider collider = target.AddComponent<BoxCollider>();
            collider.center = bounds.center;
            collider.size = bounds.size;
            collider.isTrigger = false;
            return 1;
        }
    }
}
