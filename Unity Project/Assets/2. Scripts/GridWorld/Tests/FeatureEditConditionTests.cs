using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace GridWorld.Tests {
    /// <summary>Feature edits on load conditions and talk variants, through the generic 'set'.</summary>
    public class FeatureEditConditionTests {
        const string Folder = "Assets/TEST_FeatureEditConditions";
        const string KeyPath = Folder + "/TEST_Key.asset";
        const string DialoguePath = Folder + "/TEST_Dialogue.asset";
        static readonly RectInt bounds = new RectInt(0, 0, 20, 20);

        GameObject gridObject;

        [SetUp]
        public void SetUp() {
            gridObject = new GameObject("TEST_Edit Grid", typeof(Grid));
            AssetDatabase.CreateFolder("Assets", "TEST_FeatureEditConditions");

            var key = ScriptableObject.CreateInstance<ProgressKeySO>();
            var keyProperties = new SerializedObject(key);
            keyProperties.FindProperty("id").stringValue = "TEST_edit_key";
            keyProperties.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.CreateAsset(key, KeyPath);
            AssetDatabase.CreateAsset(ScriptableObject.CreateInstance<DialogueSO>(), DialoguePath);
        }

        [TearDown]
        public void TearDown() {
            if (gridObject != null) {
                Object.DestroyImmediate(gridObject);
            }
            AssetDatabase.DeleteAsset(Folder);
        }

        NpcBehaviour Npc(string id) {
            var npcObject = new GameObject($"TEST_Npc {id}");
            npcObject.transform.SetParent(gridObject.transform, false);
            npcObject.transform.position = new Vector3(3.5f, 4.5f, 0f);

            var npc = npcObject.AddComponent<NpcBehaviour>();
            var properties = new SerializedObject(npc);
            properties.FindProperty("id").stringValue = id;
            properties.ApplyModifiedPropertiesWithoutUndo();
            return npc;
        }

        FeatureEditPlan Evaluate(string edits) {
            var errors = new List<string>();
            var file = FeatureEditParser.Parse("area: meadow\nworld: Assets/World.asset\n" + edits, "edits.txt", errors);
            CollectionAssert.IsEmpty(errors, "The test's edit file should parse.");

            var plan = new FeatureEditPlan { file = file };
            var features = new List<IdentifiedFeatureBehaviour>(gridObject.GetComponentsInChildren<IdentifiedFeatureBehaviour>(true));
            FeatureEditApplier.Evaluate(plan, features, gridObject.GetComponent<Grid>(), bounds);
            return plan;
        }

        void Apply(string edits) {
            var plan = Evaluate(edits);
            Assert.IsFalse(plan.hasConflicts, Messages(plan));
            FeatureEditApplier.Commit(plan);
        }

        static string Field(Object target, string path) {
            return FeatureEditValues.Describe(new SerializedObject(target).FindProperty(path.Replace("[", ".Array.data[")));
        }

        static string Messages(FeatureEditPlan plan) {
            return string.Join("\n", plan.results.ConvertAll(r => r.message));
        }

        [Test]
        public void Commit_LoadWhenAtLeast_SetsClassAndKey() {
            var npc = Npc("npc_1");

            Apply(
                "set npc_1 NpcBehaviour.loadWhen from none to ProgressAtLeast\n" +
                $"set npc_1 NpcBehaviour.loadWhen.key from none to {KeyPath}\n");

            var condition = npc.loadCondition as ProgressAtLeast;
            Assert.IsNotNull(condition);
            Assert.AreEqual(KeyPath, AssetDatabase.GetAssetPath(condition.progressKey));
            Assert.AreEqual(1, condition.value);
        }

        [Test]
        public void Commit_NestedCondition_SetsEachLevel() {
            var npc = Npc("npc_1");

            Apply(
                "set npc_1 NpcBehaviour.loadWhen from none to ProgressNot\n" +
                "set npc_1 NpcBehaviour.loadWhen.condition from none to ProgressAtLeast\n" +
                $"set npc_1 NpcBehaviour.loadWhen.condition.key from none to {KeyPath}\n");

            Assert.AreEqual(nameof(ProgressNot), Field(npc, "loadWhen"));
            Assert.AreEqual(nameof(ProgressAtLeast), Field(npc, "loadWhen.condition"));
            Assert.AreEqual(KeyPath, Field(npc, "loadWhen.condition.key"));
        }

        [Test]
        public void Commit_AllWithTwoConditions_SetsBoth() {
            var npc = Npc("npc_1");

            Apply(
                "set npc_1 NpcBehaviour.loadWhen from none to ProgressAll\n" +
                "set npc_1 NpcBehaviour.loadWhen.conditions.size from 0 to 2\n" +
                "set npc_1 NpcBehaviour.loadWhen.conditions[0] from none to ProgressAtLeast\n" +
                "set npc_1 NpcBehaviour.loadWhen.conditions[1] from none to ProgressNot\n" +
                $"set npc_1 NpcBehaviour.loadWhen.conditions[0].key from none to {KeyPath}\n");

            Assert.AreEqual(nameof(ProgressAtLeast), Field(npc, "loadWhen.conditions[0]"));
            Assert.AreEqual(nameof(ProgressNot), Field(npc, "loadWhen.conditions[1]"));
            Assert.AreEqual(KeyPath, Field(npc, "loadWhen.conditions[0].key"));
        }

        [Test]
        public void Commit_LoadWhenToNone_ClearsIt() {
            var npc = Npc("npc_1");
            Apply("set npc_1 NpcBehaviour.loadWhen from none to ProgressAtLeast\n");

            Apply("set npc_1 NpcBehaviour.loadWhen from ProgressAtLeast to none\n");

            Assert.IsNull(npc.loadCondition);
        }

        [Test]
        public void Evaluate_SameFileTwice_IsAllAlreadyApplied() {
            Npc("npc_1");
            const string Edits =
                "set npc_1 NpcBehaviour.loadWhen from none to ProgressNot\n" +
                "set npc_1 NpcBehaviour.loadWhen.condition from none to ProgressAtLeast\n" +
                "set npc_1 NpcBehaviour.loadWhen.condition.n from 1 to 3\n";
            Apply(Edits);

            var plan = Evaluate(Edits);

            foreach (var result in plan.results) {
                Assert.AreEqual(FeatureEditStatus.AlreadyApplied, result.status, result.message);
            }
        }

        [Test]
        public void Evaluate_ClassThatIsntACondition_Conflicts() {
            Npc("npc_1");

            var plan = Evaluate($"set npc_1 NpcBehaviour.loadWhen from none to {nameof(ShowDialogueCutscene)}\n");

            Assert.AreEqual(FeatureEditStatus.Conflict, plan.results[0].status);
        }

        [Test]
        public void Commit_TalkVariant_SetsConditionAndDialogue() {
            var npc = Npc("npc_1");
            var talk = npc.gameObject.AddComponent<NpcTalkBehaviour>();

            Apply(
                "set npc_1 NpcTalkBehaviour.variants.size from 0 to 1\n" +
                "set npc_1 NpcTalkBehaviour.variants[0].when from none to ProgressAtLeast\n" +
                $"set npc_1 NpcTalkBehaviour.variants[0].when.key from none to {KeyPath}\n" +
                $"set npc_1 NpcTalkBehaviour.variants[0].dialogue from none to {DialoguePath}\n");

            Assert.AreEqual(nameof(ProgressAtLeast), Field(talk, "variants[0].when"));
            Assert.AreEqual(KeyPath, Field(talk, "variants[0].when.key"));
            Assert.AreEqual(DialoguePath, Field(talk, "variants[0].dialogue"));
        }

        [Test]
        public void Commit_TalkVariantsSizeToZero_ClearsThem() {
            var npc = Npc("npc_1");
            var talk = npc.gameObject.AddComponent<NpcTalkBehaviour>();
            Apply(
                "set npc_1 NpcTalkBehaviour.variants.size from 0 to 1\n" +
                "set npc_1 NpcTalkBehaviour.variants[0].when from none to ProgressAtLeast\n");

            Apply("set npc_1 NpcTalkBehaviour.variants.size from 1 to 0\n");

            Assert.AreEqual("0", Field(talk, "variants.Array.size"));
        }

        // A grown list starts its new element as a copy of the last one. Its condition must be its own
        // instance, or editing it would change the element it was copied from.
        [Test]
        public void Commit_GrowTalkVariants_NewConditionIsItsOwn() {
            var npc = Npc("npc_1");
            var talk = npc.gameObject.AddComponent<NpcTalkBehaviour>();
            Apply(
                "set npc_1 NpcTalkBehaviour.variants.size from 0 to 1\n" +
                "set npc_1 NpcTalkBehaviour.variants[0].when from none to ProgressAtLeast\n");

            Apply(
                "set npc_1 NpcTalkBehaviour.variants.size from 1 to 2\n" +
                "set npc_1 NpcTalkBehaviour.variants[1].when.n from 1 to 2\n");

            Assert.AreEqual("2", Field(talk, "variants[1].when.n"));
            Assert.AreEqual("1", Field(talk, "variants[0].when.n"));
        }

        // A list that holds conditions directly starts a new element empty rather than as a copy, so
        // it needs a class before its fields can be set.
        [Test]
        public void Commit_GrowAllConditions_NewConditionStartsEmpty() {
            var npc = Npc("npc_1");
            Apply(
                "set npc_1 NpcBehaviour.loadWhen from none to ProgressAll\n" +
                "set npc_1 NpcBehaviour.loadWhen.conditions.size from 0 to 1\n" +
                "set npc_1 NpcBehaviour.loadWhen.conditions[0] from none to ProgressAtLeast\n");

            Apply(
                "set npc_1 NpcBehaviour.loadWhen.conditions.size from 1 to 2\n" +
                "set npc_1 NpcBehaviour.loadWhen.conditions[1] from none to ProgressAtLeast\n" +
                "set npc_1 NpcBehaviour.loadWhen.conditions[1].n from 1 to 2\n");

            Assert.AreEqual("2", Field(npc, "loadWhen.conditions[1].n"));
            Assert.AreEqual("1", Field(npc, "loadWhen.conditions[0].n"));
        }
    }
}
