using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace GridWorld {
    /// <summary>
    /// Applies a feature edit file to its area's scene. Each edit is checked against the scene first,
    /// and if any conflicts, nothing is applied. Changes are one Undo step and the scene is left
    /// unsaved, so they can be checked before saving bakes them.
    /// </summary>
    public static class FeatureEditApplier {
        const string UndoName = "Apply Feature Edits";
        const string ScriptsFolder = "Assets/2. Scripts/";

        static readonly Regex arrayIndex = new Regex(@"\[(\d+)\]");

        /// <summary>
        /// Finds the area, opens its scene if it isn't open, and evaluates every edit. If the file has
        /// errors, any scene it opened is closed again.
        /// </summary>
        public static FeatureEditPlan Prepare(FeatureEditFile file) {
            var plan = new FeatureEditPlan { file = file };
            var world = AssetDatabase.LoadAssetAtPath<WorldDataSO>(file.world);
            if (world == null) {
                plan.errors.Add($"{file.source}: there's no world data asset at '{file.world}'.");
                return plan;
            }
            var data = MapSpecChecks.FindArea(world, file.areaId);
            if (data == null) {
                plan.errors.Add($"{file.source}: world '{world.name}' has no area '{file.areaId}'.");
                return plan;
            }
            if (string.IsNullOrEmpty(data.scenePath) || !File.Exists(data.scenePath)) {
                plan.errors.Add($"{file.source}: area '{file.areaId}' has no scene at '{data.scenePath}'. Open and save its scene to fix the path.");
                return plan;
            }

            plan.scene = SceneManager.GetSceneByPath(data.scenePath);
            if (!plan.scene.isLoaded) {
                if (NewAreaCreator.HasUntitledScene()) {
                    plan.errors.Add("Unity can't open the area's scene next to an untitled one. Save it first, or open the area's scene.");
                    return plan;
                }
                plan.scene = EditorSceneManager.OpenScene(data.scenePath, OpenSceneMode.Additive);
                plan.openedScene = true;
            }

            plan.area = MapSpecApplier.FindInScene(plan.scene, file.areaId);
            if (plan.area == null) {
                plan.errors.Add($"{data.scenePath} has no {nameof(AreaBehaviour)} with ID '{file.areaId}'.");
                Cancel(plan);
                return plan;
            }

            // Read before evaluating, so the index doesn't include the features the file adds.
            var id2elsewhere = FindAddedIdsElsewhere(plan);
            Evaluate(plan, FeatureIdChecks.InScene(plan.scene), plan.area.grid, plan.area.bounds);
            foreach (var result in plan.results) {
                if (result.edit.kind == FeatureEditKind.Add && result.status == FeatureEditStatus.Change
                    && id2elsewhere.TryGetValue(result.edit.id, out string elsewhere)) {
                    Conflict(result, elsewhere);
                }
            }
            return plan;
        }

        // Evaluate checks IDs in the area's own scene. This finds an added ID that other areas use.
        static Dictionary<string, string> FindAddedIdsElsewhere(FeatureEditPlan plan) {
            var id2elsewhere = new Dictionary<string, string>(FeatureIds.comparer);
            foreach (var edit in plan.file.edits) {
                if (edit.kind != FeatureEditKind.Add) {
                    continue;
                }
                foreach (var entry in FeatureIdIndex.Current.WithId(edit.id)) {
                    bool inThisScene = entry.isOpen ? entry.feature.gameObject.scene == plan.scene : entry.areaId == plan.file.areaId;
                    if (!inThisScene) {
                        var where = entry.areaId.Length > 0 ? $"area '{entry.areaId}'" : "no area";
                        id2elsewhere[edit.id] = $"'{edit.id}' is already used by {entry.label} in {where}. Feature IDs are unique across the world.";
                        break;
                    }
                }
            }
            return id2elsewhere;
        }

        /// <summary>
        /// Works out each edit's status against these features, in file order, and stages the changes.
        /// Later edits see earlier ones, so an array can grow and then have its new element set.
        /// </summary>
        /// <param name="bounds">The area's bounds in scene tiles, for warning about moves outside them.</param>
        public static void Evaluate(FeatureEditPlan plan, IReadOnlyList<IdentifiedFeatureBehaviour> features, Grid grid, RectInt bounds) {
            var component2serialized = new Dictionary<Object, SerializedObject>();
            var editedProperties = new HashSet<KeyValuePair<Object, string>>();
            // Features grow as the file adds them, and only components made here may be set without 'from'.
            var allFeatures = new List<IdentifiedFeatureBehaviour>(features);
            var createdComponents = new HashSet<Object>();
            plan.featureParent = grid.transform;

            foreach (var edit in plan.file.edits) {
                var result = new FeatureEditResult { edit = edit, status = FeatureEditStatus.Change };
                plan.results.Add(result);

                var matches = new List<IdentifiedFeatureBehaviour>();
                foreach (var feature in allFeatures) {
                    if (feature != null && FeatureIds.Same(feature.featureId, edit.id)) {
                        matches.Add(feature);
                    }
                }
                if (edit.kind == FeatureEditKind.Add) {
                    EvaluateAdd(plan, result, matches, grid, bounds, allFeatures, createdComponents);
                    continue;
                }
                if (matches.Count == 0) {
                    if (edit.kind == FeatureEditKind.Remove) {
                        Already(result, $"there's no '{edit.id}', so it's already removed.");
                    }
                    else {
                        Conflict(result, $"there's no feature '{edit.id}' in area '{plan.file.areaId}'.");
                    }
                    continue;
                }
                if (matches.Count > 1) {
                    Conflict(result, $"{matches.Count} features have the ID '{edit.id}'. Fix them with Grid World → Fix Feature IDs.");
                    continue;
                }

                var target = matches[0];
                switch (edit.kind) {
                    case FeatureEditKind.Move:
                        EvaluateMove(plan, result, target, grid, bounds);
                        break;
                    case FeatureEditKind.Remove:
                        EvaluateRemove(plan, result, target, grid);
                        break;
                    case FeatureEditKind.Face:
                        EvaluateField(result, target, "facing", component2serialized, editedProperties, createdComponents);
                        break;
                    case FeatureEditKind.Set:
                        EvaluateSet(result, target, component2serialized, editedProperties, createdComponents);
                        break;
                    case FeatureEditKind.Attach:
                        EvaluateAttach(plan, result, target, createdComponents);
                        break;
                    case FeatureEditKind.Detach:
                        EvaluateDetach(plan, result, target);
                        break;
                }
            }

            foreach (var serialized in component2serialized.Values) {
                if (serialized.hasModifiedProperties) {
                    plan.serializedObjects.Add(serialized);
                }
            }
        }

        /// <summary>Makes the staged changes as one Undo step and marks the scenes dirty. Doesn't save.</summary>
        public static void Commit(FeatureEditPlan plan) {
            if (plan.hasConflicts) {
                throw new System.InvalidOperationException("A plan with conflicts can't be committed.");
            }
            if (plan.committed) {
                throw new System.InvalidOperationException("This plan has already been committed.");
            }
            plan.committed = true;

            var scenes = new HashSet<Scene>();
            // A group of its own, so one Undo reverts exactly this file.
            Undo.IncrementCurrentGroup();
            Undo.SetCurrentGroupName(UndoName);
            int group = Undo.GetCurrentGroup();
            // Created objects first, so their field changes below are part of the same Undo step.
            foreach (var created in plan.createdObjects) {
                created.hideFlags = HideFlags.None;
                foreach (var component in created.GetComponents<Component>()) {
                    component.hideFlags = HideFlags.None;
                }
                created.transform.SetParent(plan.featureParent, true);
                scenes.Add(created.scene);
                Undo.RegisterCreatedObjectUndo(created, UndoName);
            }
            foreach (var attached in plan.attachedComponents) {
                if (!plan.createdObjects.Contains(attached.gameObject)) {
                    scenes.Add(attached.gameObject.scene);
                    Undo.RegisterCreatedObjectUndo(attached, UndoName);
                }
            }
            foreach (var serialized in plan.serializedObjects) {
                scenes.Add(((Component)serialized.targetObject).gameObject.scene);
                serialized.ApplyModifiedProperties();
            }
            foreach (var move in plan.moves) {
                scenes.Add(move.Key.gameObject.scene);
                Undo.RecordObject(move.Key, UndoName);
                move.Key.position = move.Value;
            }
            foreach (var removal in plan.removals) {
                scenes.Add(removal.scene);
                Undo.DestroyObjectImmediate(removal);
            }
            foreach (var detached in plan.detachedComponents) {
                scenes.Add(detached.gameObject.scene);
                Undo.DestroyObjectImmediate(detached);
            }
            Undo.CollapseUndoOperations(group);

            foreach (var scene in scenes) {
                if (scene.IsValid()) {
                    EditorSceneManager.MarkSceneDirty(scene);
                }
            }
            FeatureIdIndex.Invalidate();
        }

        /// <summary>
        /// Drops the staged changes, destroying any added features and attached components, and closes
        /// the area's scene if <see cref="Prepare"/> opened it.
        /// </summary>
        public static void Cancel(FeatureEditPlan plan) {
            if (!plan.committed) {
                foreach (var attached in plan.attachedComponents) {
                    if (attached != null) {
                        Object.DestroyImmediate(attached);
                    }
                }
                foreach (var created in plan.createdObjects) {
                    if (created != null) {
                        Object.DestroyImmediate(created);
                    }
                }
                plan.attachedComponents.Clear();
                plan.createdObjects.Clear();
            }
            if (plan.openedScene && plan.scene.isLoaded) {
                EditorSceneManager.CloseScene(plan.scene, true);
            }
            plan.openedScene = false;
        }

        static void EvaluateMove(FeatureEditPlan plan, FeatureEditResult result, IdentifiedFeatureBehaviour target, Grid grid, RectInt bounds) {
            var edit = result.edit;
            var transform = target.transform;
            var current = Tile(grid, transform.position);
            var from = Tile(edit.from);
            var to = Tile(edit.to);
            if (current == to) {
                Already(result, $"'{edit.id}' is already at {Text(to)}.");
                return;
            }
            if (current != from) {
                Conflict(result, $"'{edit.id}' is at {Text(current)}, not {Text(from)}.");
                return;
            }

            // The tile's centre, keeping the object's depth.
            var center = grid.GetCellCenterWorld(new Vector3Int(to.x, to.y, 0));
            plan.moves.Add(new KeyValuePair<Transform, Vector3>(transform, new Vector3(center.x, center.y, transform.position.z)));

            if (!bounds.Contains(to)) {
                result.warnings.Add($"{Text(to)} is outside area '{plan.file.areaId}', whose bounds are {bounds.x} {bounds.y} {bounds.width} {bounds.height}.");
            }
            foreach (var behaviour in target.GetComponents<MonoBehaviour>()) {
                if (behaviour == null) {
                    continue;
                }
                var regionSpace = new SerializedObject(behaviour).FindProperty("regionSpace");
                if (regionSpace != null && regionSpace.propertyType == SerializedPropertyType.Enum && regionSpace.enumValueIndex == (int)TileSpace.Area) {
                    result.warnings.Add($"{behaviour.GetType().Name}'s region is in area tiles, so it stays where it is. Check '{edit.id}' is still inside it.");
                }
            }
            if (target.GetComponent<PatrolAIBehaviour>() != null) {
                result.warnings.Add($"'{edit.id}' patrols, and its route is relative to it, so the whole route moves too.");
            }
        }

        static void EvaluateRemove(FeatureEditPlan plan, FeatureEditResult result, IdentifiedFeatureBehaviour target, Grid grid) {
            var edit = result.edit;
            var gameObject = target.gameObject;
            var current = Tile(grid, target.transform.position);
            var at = Tile(edit.from);
            if (current != at) {
                Conflict(result, $"'{edit.id}' is at {Text(current)}, not {Text(at)}.");
                return;
            }
            if (target.transform.childCount > 0) {
                Conflict(result, $"'{gameObject.name}' has child objects, which removing would delete too. Remove it by hand.");
                return;
            }
            if (PrefabUtility.IsPartOfPrefabInstance(gameObject)) {
                Conflict(result, $"'{gameObject.name}' is part of a prefab instance. Remove it by hand.");
                return;
            }
            if (gameObject.GetComponents<IdentifiedFeatureBehaviour>().Length > 1) {
                Conflict(result, $"'{gameObject.name}' holds other features too, which removing would delete. Remove it by hand.");
                return;
            }
            plan.removals.Add(gameObject);
        }

        static void EvaluateAdd(FeatureEditPlan plan, FeatureEditResult result, List<IdentifiedFeatureBehaviour> matches, Grid grid, RectInt bounds,
                                List<IdentifiedFeatureBehaviour> allFeatures, HashSet<Object> createdComponents) {
            var edit = result.edit;
            var type = FindScriptType(edit.component, typeof(IdentifiedFeatureBehaviour), "feature", out string typeError);
            if (type == null) {
                Conflict(result, typeError);
                return;
            }
            var tile = Tile(edit.to);
            if (matches.Count == 1) {
                var existing = matches[0];
                var existingTile = Tile(grid, existing.transform.position);
                if (existing.GetType() == type && existingTile == tile) {
                    Already(result, $"'{edit.id}' is already a {type.Name} at {Text(tile)}.");
                }
                else {
                    Conflict(result, $"'{edit.id}' already exists, as a {existing.GetType().Name} at {Text(existingTile)}.");
                }
                return;
            }
            if (matches.Count > 1) {
                Conflict(result, $"{matches.Count} features have the ID '{edit.id}'. Fix them with Grid World → Fix Feature IDs.");
                return;
            }

            // Hidden and unsaved until Commit puts it under the area. Adding the component runs its
            // Reset, so it starts with the same defaults as one added in the Inspector.
            var created = EditorUtility.CreateGameObjectWithHideFlags(edit.id, HideFlags.HideInHierarchy | HideFlags.DontSave);
            created.transform.position = grid.GetCellCenterWorld(new Vector3Int(tile.x, tile.y, 0));
            var feature = (IdentifiedFeatureBehaviour)created.AddComponent(type);
            var properties = new SerializedObject(feature);
            properties.FindProperty("id").stringValue = edit.id;
            properties.ApplyModifiedPropertiesWithoutUndo();

            plan.createdObjects.Add(created);
            createdComponents.Add(feature);
            allFeatures.Add(feature);
            if (!bounds.Contains(tile)) {
                result.warnings.Add($"{Text(tile)} is outside area '{plan.file.areaId}', whose bounds are {bounds.x} {bounds.y} {bounds.width} {bounds.height}.");
            }
        }

        // Attach takes add-ons: components that require a feature component, such as an NPC's AI or
        // talk. So a typo can't attach something unrelated, and Unity never adds a missing feature.
        static void EvaluateAttach(FeatureEditPlan plan, FeatureEditResult result, IdentifiedFeatureBehaviour target, HashSet<Object> createdComponents) {
            var edit = result.edit;
            var type = FindScriptType(edit.component, typeof(MonoBehaviour), "component", out string typeError);
            if (type == null) {
                Conflict(result, typeError);
                return;
            }
            if (typeof(IdentifiedFeatureBehaviour).IsAssignableFrom(type)) {
                Conflict(result, $"{type.Name} is a feature, not an add-on. Add it with 'add' and its own ID.");
                return;
            }
            var required = RequiredTypes(type);
            if (!required.Exists(r => typeof(IdentifiedFeatureBehaviour).IsAssignableFrom(r))) {
                Conflict(result, $"{type.Name} isn't an add-on. 'attach' takes components that need a feature on the same object, such as {nameof(NpcTalkBehaviour)} or {nameof(WanderAIBehaviour)}.");
                return;
            }

            var gameObject = target.gameObject;
            if (FindExactly(gameObject, type).Count > 0) {
                Already(result, $"'{edit.id}' already has {type.Name}.");
                return;
            }
            foreach (var requiredType in required) {
                if (gameObject.GetComponent(requiredType) == null) {
                    Conflict(result, $"{type.Name} needs a {requiredType.Name}, and '{edit.id}' doesn't have one.");
                    return;
                }
            }
            if (PrefabUtility.IsPartOfPrefabInstance(gameObject)) {
                Conflict(result, $"'{gameObject.name}' is part of a prefab instance. Attach {type.Name} by hand.");
                return;
            }

            var component = gameObject.AddComponent(type);
            plan.attachedComponents.Add(component);
            createdComponents.Add(component);
        }

        static void EvaluateDetach(FeatureEditPlan plan, FeatureEditResult result, IdentifiedFeatureBehaviour target) {
            var edit = result.edit;
            var type = FindScriptType(edit.component, typeof(MonoBehaviour), "component", out string typeError);
            if (type == null) {
                Conflict(result, typeError);
                return;
            }
            if (typeof(IdentifiedFeatureBehaviour).IsAssignableFrom(type)) {
                Conflict(result, $"{type.Name} is the feature itself. Delete the whole feature with 'remove'.");
                return;
            }

            var gameObject = target.gameObject;
            var found = FindExactly(gameObject, type);
            if (found.Count == 0) {
                Already(result, $"'{edit.id}' has no {type.Name}, so it's already detached.");
                return;
            }
            if (found.Count > 1) {
                Conflict(result, $"'{edit.id}' has {found.Count} {type.Name} components, so it's unclear which to detach.");
                return;
            }
            var component = found[0];

            // Unity refuses to destroy a component another one requires, unless something else meets the need.
            foreach (var other in gameObject.GetComponents<Component>()) {
                if (other == null || other == component || plan.detachedComponents.Contains(other)) {
                    continue;
                }
                foreach (var requiredType in RequiredTypes(other.GetType())) {
                    if (requiredType.IsAssignableFrom(type) && !HasOther(gameObject, requiredType, component, plan.detachedComponents)) {
                        Conflict(result, $"{other.GetType().Name} needs {type.Name}. Detach {other.GetType().Name} first.");
                        return;
                    }
                }
            }
            if (PrefabUtility.IsPartOfPrefabInstance(component)) {
                Conflict(result, $"{type.Name} on '{gameObject.name}' is part of a prefab instance. Detach it by hand.");
                return;
            }
            plan.detachedComponents.Add(component);
        }

        /// <summary>A class from the project's scripts with this name or full name, or null with an error.</summary>
        static System.Type FindScriptType(string name, System.Type baseType, string kind, out string error) {
            error = null;
            var found = new List<System.Type>();
            System.Type abstractMatch = null;
            // The cache leaves out the base class, which may be named too, such as an abstract feature.
            var candidates = new List<System.Type>(TypeCache.GetTypesDerivedFrom(baseType)) { baseType };
            foreach (var type in candidates) {
                if (type.Name != name && type.FullName != name) {
                    continue;
                }
                if (!IsProjectScript(type)) {
                    continue;
                }
                if (type.IsAbstract || type.IsGenericTypeDefinition) {
                    abstractMatch = type;
                    continue;
                }
                found.Add(type);
            }
            if (found.Count == 1) {
                return found[0];
            }
            if (found.Count > 1) {
                error = $"more than one {kind} class is called '{name}'. Use its full name, like {found[0].FullName}.";
            }
            else if (abstractMatch != null) {
                error = $"{abstractMatch.Name} is abstract. Name one of the classes based on it.";
            }
            else {
                error = $"there's no {kind} class called '{name}' in {ScriptsFolder}.";
            }
            return null;
        }

        static bool IsProjectScript(System.Type type) {
            foreach (var guid in AssetDatabase.FindAssets($"t:MonoScript {type.Name}")) {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                var script = AssetDatabase.LoadAssetAtPath<MonoScript>(path);
                if (script != null && script.GetClass() == type) {
                    return path.StartsWith(ScriptsFolder);
                }
            }
            return false;
        }

        // [RequireComponent] on the class and its bases.
        static List<System.Type> RequiredTypes(System.Type type) {
            var required = new List<System.Type>();
            for (var current = type; current != null && current != typeof(MonoBehaviour); current = current.BaseType) {
                foreach (RequireComponent attribute in current.GetCustomAttributes(typeof(RequireComponent), false)) {
                    foreach (var requiredType in new[] { attribute.m_Type0, attribute.m_Type1, attribute.m_Type2 }) {
                        if (requiredType != null && !required.Contains(requiredType)) {
                            required.Add(requiredType);
                        }
                    }
                }
            }
            return required;
        }

        static List<Component> FindExactly(GameObject gameObject, System.Type type) {
            var found = new List<Component>();
            foreach (var component in gameObject.GetComponents(type)) {
                if (component != null && component.GetType() == type) {
                    found.Add(component);
                }
            }
            return found;
        }

        static bool HasOther(GameObject gameObject, System.Type type, Component except, List<Component> detached) {
            foreach (var component in gameObject.GetComponents(type)) {
                if (component != except && !detached.Contains(component)) {
                    return true;
                }
            }
            return false;
        }

        static void EvaluateSet(FeatureEditResult result, IdentifiedFeatureBehaviour target, Dictionary<Object, SerializedObject> component2serialized, HashSet<KeyValuePair<Object, string>> editedProperties, HashSet<Object> createdComponents) {
            var edit = result.edit;
            int dot = edit.path.IndexOf('.');
            var typeName = edit.path.Substring(0, dot);
            var fieldPath = edit.path.Substring(dot + 1);

            MonoBehaviour component = null;
            int found = 0;
            foreach (var behaviour in target.GetComponents<MonoBehaviour>()) {
                if (behaviour != null && behaviour.GetType().Name == typeName && IsProjectScript(behaviour)) {
                    component = behaviour;
                    found++;
                }
            }
            if (found == 0) {
                Conflict(result, $"'{edit.id}' has no {typeName}.");
                return;
            }
            if (found > 1) {
                Conflict(result, $"'{edit.id}' has {found} {typeName} components, so the field is ambiguous.");
                return;
            }
            if (component == target && fieldPath == "id") {
                Conflict(result, "rename features with Grid World → Fix Feature IDs, which checks the new ID.");
                return;
            }
            EvaluateProperty(result, component, fieldPath, component2serialized, editedProperties, createdComponents);
        }

        static void EvaluateField(FeatureEditResult result, IdentifiedFeatureBehaviour target, string fieldPath, Dictionary<Object, SerializedObject> component2serialized, HashSet<KeyValuePair<Object, string>> editedProperties, HashSet<Object> createdComponents) {
            if (result.edit.kind == FeatureEditKind.Face && result.edit.to[0].Equals("none", System.StringComparison.OrdinalIgnoreCase)) {
                Conflict(result, "a feature must face up, right, down, or left.");
                return;
            }
            EvaluateProperty(result, target, fieldPath, component2serialized, editedProperties, createdComponents);
        }

        static void EvaluateProperty(FeatureEditResult result, MonoBehaviour component, string fieldPath, Dictionary<Object, SerializedObject> component2serialized, HashSet<KeyValuePair<Object, string>> editedProperties, HashSet<Object> createdComponents) {
            var edit = result.edit;
            if (!component2serialized.TryGetValue(component, out var serialized)) {
                serialized = new SerializedObject(component);
                component2serialized.Add(component, serialized);
            }

            var property = FindProperty(serialized, fieldPath, out string pathError);
            if (property == null) {
                Conflict(result, $"{component.GetType().Name} {pathError}");
                return;
            }
            if (!editedProperties.Add(new KeyValuePair<Object, string>(component, property.propertyPath))) {
                Conflict(result, $"another edit in the file already changes {component.GetType().Name}.{fieldPath}.");
                return;
            }
            if (property.propertyType == SerializedPropertyType.ManagedReference) {
                // A new class starts from its defaults, which would undo those earlier edits.
                foreach (var edited in editedProperties) {
                    if (edited.Key == component && edited.Value.StartsWith(property.propertyPath + ".")) {
                        Conflict(result, $"an earlier edit in the file sets a field inside {component.GetType().Name}.{fieldPath}. Change the class first, then set its fields.");
                        return;
                    }
                }
            }

            var current = FeatureEditValues.Describe(property);
            string fromError = null;
            var from = edit.from == null ? null : FeatureEditValues.Normalize(property, edit.from, out fromError);
            var to = FeatureEditValues.Normalize(property, edit.to, out string toError);
            if (current == null || (edit.from != null && from == null) || to == null) {
                Conflict(result, $"{component.GetType().Name}.{fieldPath}: {fromError ?? toError ?? $"fields of type {property.propertyType} can't be edited from text."}");
                return;
            }
            if (current == to) {
                Already(result, $"{component.GetType().Name}.{fieldPath} is already {Quote(to)}.");
                return;
            }
            if (edit.from == null) {
                // Without 'from', only a component made by this run is safe to change. When the file
                // runs again, its add or attach is already applied, so the value must already match.
                if (!createdComponents.Contains(component)) {
                    Conflict(result, $"{component.GetType().Name}.{fieldPath} is {Quote(current)}, not {Quote(to)}. A set without 'from' changes only a component this file adds, and '{edit.id}' already had it, so give its current value with 'from'.");
                    return;
                }
            }
            else if (current != from) {
                Conflict(result, $"{component.GetType().Name}.{fieldPath} is {Quote(current)}, not {Quote(from)}.");
                return;
            }

            var writeError = FeatureEditValues.Write(property, edit.to);
            if (writeError != null) {
                Conflict(result, $"{component.GetType().Name}.{fieldPath}: {writeError}");
            }
        }

        /// <summary>
        /// Turns mapread's paths, points[1].tile and points.size, into a property. Returns null and sets
        /// <paramref name="error"/>, which reads after the object's type name, if there's no such field.
        /// </summary>
        internal static SerializedProperty FindProperty(SerializedObject serialized, string fieldPath, out string error) {
            error = null;
            if (fieldPath.StartsWith("m_")) {
                error = $"field '{fieldPath}' belongs to Unity, and edits only change the component's own fields.";
                return null;
            }

            var unityPath = arrayIndex.Replace(fieldPath, ".Array.data[$1]");
            SerializedProperty property = null;
            if (unityPath.EndsWith(".size")) {
                var list = serialized.FindProperty(unityPath.Substring(0, unityPath.Length - ".size".Length));
                if (list != null && list.isArray && list.propertyType != SerializedPropertyType.String) {
                    property = serialized.FindProperty(list.propertyPath + ".Array.size");
                }
            }
            if (property == null) {
                property = serialized.FindProperty(unityPath);
            }

            if (property == null) {
                error = ReferenceOnPath(serialized, unityPath, fieldPath) ?? $"has no field '{fieldPath}'. Check the name, and that a list element isn't past the list's size.";
                return null;
            }
            if (property.isArray && property.propertyType != SerializedPropertyType.String) {
                error = $"field '{fieldPath}' is a list. Set '{fieldPath}.size', or an element like '{fieldPath}[0]'.";
                return null;
            }
            if (property.propertyType == SerializedPropertyType.Generic) {
                error = $"field '{fieldPath}' has fields of its own. Set one of them, like '{fieldPath}.<field>'.";
                return null;
            }
            return property;
        }

        // When a missing field is inside a [SerializeReference] field, such as cutscene.dialogue, says
        // what that field holds, since the class decides which fields exist.
        static string ReferenceOnPath(SerializedObject serialized, string unityPath, string fieldPath) {
            int dot = unityPath.LastIndexOf('.');
            while (dot > 0) {
                var prefix = serialized.FindProperty(unityPath.Substring(0, dot));
                if (prefix != null && prefix.propertyType == SerializedPropertyType.ManagedReference) {
                    var holds = FeatureEditValues.Describe(prefix);
                    var name = MapreadPath(prefix.propertyPath);
                    return holds == FeatureEditValues.None
                        ? $"field '{name}' is none, so it has no '{fieldPath}'. Set '{name}' to a class first."
                        : $"field '{name}' holds {holds}, which has no '{fieldPath}'.";
                }
                dot = unityPath.LastIndexOf('.', dot - 1);
            }
            return null;
        }

        static string MapreadPath(string unityPath) {
            return unityPath.Replace(".Array.data[", "[");
        }

        static bool IsProjectScript(MonoBehaviour behaviour) {
            var script = MonoScript.FromMonoBehaviour(behaviour);
            return script != null && AssetDatabase.GetAssetPath(script).StartsWith(ScriptsFolder);
        }

        static void Already(FeatureEditResult result, string message) {
            result.status = FeatureEditStatus.AlreadyApplied;
            result.message = message;
        }

        static void Conflict(FeatureEditResult result, string message) {
            result.status = FeatureEditStatus.Conflict;
            result.message = message;
            result.warnings.Clear();
        }

        static Vector2Int Tile(Grid grid, Vector3 position) {
            var cell = grid.WorldToCell(position);
            return new Vector2Int(cell.x, cell.y);
        }

        static Vector2Int Tile(string[] tokens) {
            return new Vector2Int(int.Parse(tokens[0]), int.Parse(tokens[1]));
        }

        static string Text(Vector2Int tile) {
            return $"{tile.x} {tile.y}";
        }

        static string Quote(string value) {
            return value.Length == 0 || value.IndexOf(' ') >= 0 ? $"\"{value}\"" : value;
        }
    }
}
