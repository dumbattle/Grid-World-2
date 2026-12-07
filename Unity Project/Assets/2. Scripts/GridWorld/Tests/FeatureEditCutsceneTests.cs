using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace GridWorld.Tests {
    /// <summary>Feature edits on [SerializeReference] cutscene fields: their class, and fields inside them.</summary>
    public class FeatureEditCutsceneTests {
        static readonly RectInt bounds = new RectInt(0, 0, 20, 20);

        GameObject gridObject;

        [SetUp]
        public void SetUp() {
            gridObject = new GameObject("TEST_Edit Grid", typeof(Grid));
        }

        [TearDown]
        public void TearDown() {
            if (gridObject != null) {
                Object.DestroyImmediate(gridObject);
            }
        }

        InteractTileBehaviour Sign(string id, ICutscene cutscene) {
            var signObject = new GameObject($"TEST_Sign {id}");
            signObject.transform.SetParent(gridObject.transform, false);
            signObject.transform.position = new Vector3(3.5f, 4.5f, 0f);

            var sign = signObject.AddComponent<InteractTileBehaviour>();
            var properties = new SerializedObject(sign);
            properties.FindProperty("id").stringValue = id;
            properties.FindProperty("cutscene").managedReferenceValue = cutscene;
            properties.ApplyModifiedPropertiesWithoutUndo();
            return sign;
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

        static string Field(Object target, string path) {
            return FeatureEditValues.Describe(new SerializedObject(target).FindProperty(path));
        }

        static string Messages(FeatureEditPlan plan) {
            return string.Join("\n", plan.results.ConvertAll(r => r.message));
        }

        [Test]
        public void Describe_Cutscene_IsItsClassName() {
            var sign = Sign("sign_1", new SerializableTestCutscene("hello"));

            Assert.AreEqual(nameof(SerializableTestCutscene), Field(sign, "cutscene"));
            Assert.AreEqual("hello", Field(sign, "cutscene.note"));
        }

        [Test]
        public void Describe_EmptyCutscene_IsNone() {
            var sign = Sign("sign_1", null);

            Assert.AreEqual(FeatureEditValues.None, Field(sign, "cutscene"));
        }

        [Test]
        public void Commit_FieldInsideCutscene_ChangesIt() {
            var sign = Sign("sign_1", new SerializableTestCutscene("hello"));

            var plan = Evaluate("set sign_1 InteractTileBehaviour.cutscene.note from hello to bye\n");
            Assert.AreEqual(FeatureEditStatus.Change, plan.results[0].status, Messages(plan));
            FeatureEditApplier.Commit(plan);

            Assert.AreEqual("bye", Field(sign, "cutscene.note"));
        }

        [Test]
        public void Evaluate_FieldInsideCutsceneAlreadySet_IsAlreadyApplied() {
            Sign("sign_1", new SerializableTestCutscene("bye"));

            var plan = Evaluate("set sign_1 InteractTileBehaviour.cutscene.note from hello to bye\n");

            Assert.AreEqual(FeatureEditStatus.AlreadyApplied, plan.results[0].status, Messages(plan));
        }

        [Test]
        public void Commit_ChangeClass_StartsFromItsDefaults() {
            var sign = Sign("sign_1", new SerializableTestCutscene("hello"));

            var plan = Evaluate($"set sign_1 InteractTileBehaviour.cutscene from {nameof(SerializableTestCutscene)} to {nameof(ShowDialogueCutscene)}\n");
            Assert.AreEqual(FeatureEditStatus.Change, plan.results[0].status, Messages(plan));
            FeatureEditApplier.Commit(plan);

            Assert.AreEqual(nameof(ShowDialogueCutscene), Field(sign, "cutscene"));
            Assert.AreEqual(FeatureEditValues.None, Field(sign, "cutscene.dialogue"));
        }

        [Test]
        public void Commit_FullClassName_IsAccepted() {
            var sign = Sign("sign_1", null);

            var plan = Evaluate($"set sign_1 InteractTileBehaviour.cutscene from none to {typeof(SerializableTestCutscene).FullName}\n");
            Assert.AreEqual(FeatureEditStatus.Change, plan.results[0].status, Messages(plan));
            FeatureEditApplier.Commit(plan);

            Assert.AreEqual(nameof(SerializableTestCutscene), Field(sign, "cutscene"));
        }

        [Test]
        public void Commit_ChangeClassThenSetItsField_SetsBoth() {
            var sign = Sign("sign_1", null);

            var plan = Evaluate(
                $"set sign_1 InteractTileBehaviour.cutscene from none to {nameof(SerializableTestCutscene)}\n" +
                "set sign_1 InteractTileBehaviour.cutscene.note from \"\" to hi\n");
            Assert.IsFalse(plan.hasConflicts, Messages(plan));
            FeatureEditApplier.Commit(plan);

            Assert.AreEqual("hi", Field(sign, "cutscene.note"));
        }

        [Test]
        public void Evaluate_SetFieldThenChangeClass_Conflicts() {
            Sign("sign_1", new SerializableTestCutscene("hello"));

            var plan = Evaluate(
                "set sign_1 InteractTileBehaviour.cutscene.note from hello to bye\n" +
                $"set sign_1 InteractTileBehaviour.cutscene from {nameof(SerializableTestCutscene)} to {nameof(ShowDialogueCutscene)}\n");

            Assert.AreEqual(FeatureEditStatus.Conflict, plan.results[1].status);
            StringAssert.Contains("Change the class first", plan.results[1].message);
        }

        [Test]
        public void Commit_ToNone_ClearsIt() {
            var sign = Sign("sign_1", new SerializableTestCutscene("hello"));

            var plan = Evaluate($"set sign_1 InteractTileBehaviour.cutscene from {nameof(SerializableTestCutscene)} to none\n");
            Assert.AreEqual(FeatureEditStatus.Change, plan.results[0].status, Messages(plan));
            FeatureEditApplier.Commit(plan);

            Assert.AreEqual(FeatureEditValues.None, Field(sign, "cutscene"));
        }

        [Test]
        public void Evaluate_StaleClass_Conflicts() {
            Sign("sign_1", new ShowDialogueCutscene());

            var plan = Evaluate($"set sign_1 InteractTileBehaviour.cutscene from {nameof(SerializableTestCutscene)} to none\n");

            Assert.AreEqual(FeatureEditStatus.Conflict, plan.results[0].status);
            StringAssert.Contains($"is {nameof(ShowDialogueCutscene)}", plan.results[0].message);
        }

        [TestCase("NoSuchCutsceneAnywhere", "no class called")]
        [TestCase(nameof(TileOccupancy), "isn't a ICutscene")]
        [TestCase(nameof(LambdaCutscene), "can't be stored here")]
        public void Evaluate_ClassTheFieldCantHold_Conflicts(string className, string message) {
            Sign("sign_1", null);

            var plan = Evaluate($"set sign_1 InteractTileBehaviour.cutscene from none to {className}\n");

            Assert.AreEqual(FeatureEditStatus.Conflict, plan.results[0].status);
            StringAssert.Contains(message, plan.results[0].message);
        }

        [Test]
        public void Evaluate_FieldInsideEmptyCutscene_SaysToSetTheClass() {
            Sign("sign_1", null);

            var plan = Evaluate("set sign_1 InteractTileBehaviour.cutscene.note from hello to bye\n");

            Assert.AreEqual(FeatureEditStatus.Conflict, plan.results[0].status);
            StringAssert.Contains("is none", plan.results[0].message);
        }

        [Test]
        public void Evaluate_FieldTheCutsceneDoesntHave_NamesItsClass() {
            Sign("sign_1", new ShowDialogueCutscene());

            var plan = Evaluate("set sign_1 InteractTileBehaviour.cutscene.note from hello to bye\n");

            Assert.AreEqual(FeatureEditStatus.Conflict, plan.results[0].status);
            StringAssert.Contains($"holds {nameof(ShowDialogueCutscene)}", plan.results[0].message);
        }
    }
}
