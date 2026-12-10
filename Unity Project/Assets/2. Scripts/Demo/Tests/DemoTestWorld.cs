using System;
using System.Collections.Generic;
using GridWorld;
using LPE;
using UnityEditor;
using UnityEngine;

namespace Demo.Tests {
    /// <summary>
    /// A world with one open area from (-8,-8) to (7,7), ticked by the framework's phases, through
    /// GridWorld's public API only. Creates temporary assets and destroys them on dispose.
    /// </summary>
    class DemoTestWorld : IDisposable {
        class RequestCutsceneContext : WorldFunctionContext
                                     , IPerm_RequestCutscenes { }

        class ProgressContext : WorldFunctionContext
                              , IPerm_ReadProgress
                              , IPerm_AdvanceProgress { }

        public readonly WorldInstance world = new WorldInstance();
        readonly LoadedArea area;
        readonly PhaseExecutionManager phases;
        readonly EntityDefinitionSO definition;
        readonly List<UnityEngine.Object> created = new List<UnityEngine.Object>();

        public DemoTestWorld() {
            var bounds = new RectInt(-8, -8, 16, 16);
            var tiles = new ushort[bounds.width * bounds.height];
            for (int i = 0; i < tiles.Length; i++) {
                tiles[i] = TileBits.EnterAll;
            }
            var setup = world.GetContext<WorldSetupContext>();
            setup.AddArea("TEST_demo", new AreaTiles(bounds, tiles));
            area = setup.AddLoadedArea("TEST_demo");

            var catalogue = new WorldFeatureCatalogue();
            WorldFeatureTypesSO.RegisterBuiltIn(catalogue);
            phases = new PhaseExecutionManager(catalogue);
            definition = Create<EntityDefinitionSO>();
        }

        public T Create<T>() where T : ScriptableObject {
            var asset = ScriptableObject.CreateInstance<T>();
            created.Add(asset);
            return asset;
        }

        public ProgressKeySO ProgressKey(string id) {
            var key = Create<ProgressKeySO>();
            key.name = $"TEST_{id}";
            var properties = new SerializedObject(key);
            properties.FindProperty("id").stringValue = id;
            properties.ApplyModifiedPropertiesWithoutUndo();
            return key;
        }

        public DialogueSO Dialogue(string text, params string[] choices) {
            var dialogue = Create<DialogueSO>();
            dialogue.name = $"TEST_{text}";
            var properties = new SerializedObject(dialogue);
            var pages = properties.FindProperty("pages");
            pages.arraySize = 1;
            pages.GetArrayElementAtIndex(0).FindPropertyRelative("text").stringValue = text;
            var choiceArray = properties.FindProperty("choices");
            choiceArray.arraySize = choices.Length;
            for (int i = 0; i < choices.Length; i++) {
                choiceArray.GetArrayElementAtIndex(i).stringValue = choices[i];
            }
            properties.ApplyModifiedPropertiesWithoutUndo();
            return dialogue;
        }

        public EntityID SpawnPlayer(Vector2Int tile, Direction4 facing) {
            var setup = world.GetContext<FeatureLoadContext>();
            var feature = setup.SpawnEntity(setup.GetGlobalParent(), definition, tile, facing);
            setup.SetPlayer(feature.entity);
            return feature.entity;
        }

        /// <summary>A feature with a typed ID under the test area.</summary>
        public EntityID SpawnNpc(string featureId, Vector2Int tile, Direction4 facing) {
            return world.GetContext<FeatureLoadContext>().SpawnEntity(area, featureId, definition, tile, facing).entity;
        }

        public bool Exists(EntityID id) {
            return world.GetContext<CutsceneBuildContext>().EntityExists(id);
        }

        public Vector2Int TileOf(EntityID id) {
            world.GetContext<CutsceneBuildContext>().TryGetTile(id, out var tile);
            return tile;
        }

        public Direction4 FacingOf(EntityID id) {
            world.GetContext<CutsceneBuildContext>().TryGetFacing(id, out var facing);
            return facing;
        }

        public int GetProgress(ProgressKeySO key) {
            return world.GetContext<ProgressContext>().GetProgress(key);
        }

        public void SetProgress(ProgressKeySO key, int n) {
            world.GetContext<ProgressContext>().RaiseProgress(key, n);
        }

        /// <summary>Queues a cutscene, which starts on the next tick.</summary>
        public void RequestCutscene(ICutscene cutscene) {
            world.GetContext<RequestCutsceneContext>().RequestCutscene(cutscene);
        }

        /// <summary>The dialogue showing now, or null.</summary>
        public DialogueSO Posted() {
            return world.GetContext<DialogueUIContext>().TryGetDialogue(out var request) ? request.dialogue : null;
        }

        /// <summary>Closes the showing dialogue, as the text box does, with the picked choice.</summary>
        public void Answer(int choice = -1) {
            world.GetContext<DialogueUIContext>().FinishDialogue(choice);
        }

        public void Tick(int count = 1) {
            for (int i = 0; i < count; i++) {
                phases.Tick(world);
            }
        }

        public void Dispose() {
            foreach (var asset in created) {
                UnityEngine.Object.DestroyImmediate(asset);
            }
        }
    }
}
