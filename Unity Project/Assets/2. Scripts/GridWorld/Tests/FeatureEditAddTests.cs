using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace GridWorld.Tests {
    /// <summary>Feature edits that add features, and attach or detach their add-ons.</summary>
    public class FeatureEditAddTests {
        static readonly RectInt bounds = new RectInt(0, 0, 20, 20);

        GameObject gridObject;
        readonly List<FeatureEditPlan> plans = new List<FeatureEditPlan>();

        [SetUp]
        public void SetUp() {
            gridObject = new GameObject("TEST_Edit Grid", typeof(Grid));
        }

        [TearDown]
        public void TearDown() {
            // Uncommitted plans still hold hidden objects and attached components.
            foreach (var plan in plans) {
                FeatureEditApplier.Cancel(plan);
            }
            plans.Clear();
            if (gridObject != null) {
                Object.DestroyImmediate(gridObject);
            }
        }

        NpcBehaviour Npc(string id, int x, int y) {
            var npcObject = new GameObject($"TEST_Npc {id}");
            npcObject.transform.SetParent(gridObject.transform, false);
            npcObject.transform.position = new Vector3(x + 0.5f, y + 0.5f, 0f);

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
            plans.Add(plan);
            var features = new List<IdentifiedFeatureBehaviour>(gridObject.GetComponentsInChildren<IdentifiedFeatureBehaviour>(true));
            FeatureEditApplier.Evaluate(plan, features, gridObject.GetComponent<Grid>(), bounds);
            return plan;
        }

        NpcBehaviour FindNpc(string id) {
            foreach (var npc in gridObject.GetComponentsInChildren<NpcBehaviour>(true)) {
                if (npc.featureId == id) {
                    return npc;
                }
            }
            return null;
        }

        static int CountNpcsAnywhere(string id) {
            int count = 0;
            foreach (var npc in Resources.FindObjectsOfTypeAll<NpcBehaviour>()) {
                if (npc.featureId == id && !EditorUtility.IsPersistent(npc)) {
                    count++;
                }
            }
            return count;
        }

        static string Field(Object target, string path) {
            return FeatureEditValues.Describe(new SerializedObject(target).FindProperty(path));
        }

        static string Messages(FeatureEditPlan plan) {
            return string.Join("\n", plan.results.ConvertAll(r => r.message));
        }

        const string AddGuardWithWander =
            "add guard_2 NpcBehaviour at 3 4\n" +
            "attach guard_2 WanderAIBehaviour\n" +
            "set guard_2 WanderAIBehaviour.minWaitTicks to 10\n";

        [Test]
        public void Commit_Add_CreatesFeatureOnTileUnderTheArea() {
            var plan = Evaluate("add guard_2 NpcBehaviour at 3 4\n");
            Assert.AreEqual(FeatureEditStatus.Change, plan.results[0].status, Messages(plan));
            FeatureEditApplier.Commit(plan);

            var npc = FindNpc("guard_2");
            Assert.IsNotNull(npc);
            Assert.AreEqual(gridObject.transform, npc.transform.parent);
            Assert.AreEqual("guard_2", npc.gameObject.name);
            Assert.AreEqual(new Vector3Int(3, 4, 0), gridObject.GetComponent<Grid>().WorldToCell(npc.transform.position));
            Assert.AreEqual(HideFlags.None, npc.gameObject.hideFlags);
            Assert.AreEqual(HideFlags.None, npc.hideFlags);
        }

        [Test]
        public void Commit_AddAttachAndSetWithoutFrom_SetsTheNewComponent() {
            var plan = Evaluate(AddGuardWithWander);
            Assert.IsFalse(plan.hasConflicts, Messages(plan));
            FeatureEditApplier.Commit(plan);

            var wander = FindNpc("guard_2").GetComponent<WanderAIBehaviour>();
            Assert.IsNotNull(wander);
            Assert.AreEqual("10", Field(wander, "minWaitTicks"));
            // Reset ran, so the region is the default 5x5 around the NPC.
            Assert.AreEqual((int)TileSpace.Relative, new SerializedObject(wander).FindProperty("regionSpace").enumValueIndex);
        }

        [Test]
        public void Evaluate_SameFileAfterCommit_IsAllAlreadyApplied() {
            FeatureEditApplier.Commit(Evaluate(AddGuardWithWander));

            var again = Evaluate(AddGuardWithWander);

            Assert.AreEqual(3, again.Count(FeatureEditStatus.AlreadyApplied), Messages(again));
            Assert.AreEqual(1, CountNpcsAnywhere("guard_2"));
        }

        [Test]
        public void Evaluate_AddWhereIdExistsElsewhere_Conflicts() {
            Npc("guard_2", 1, 1);

            var plan = Evaluate("add guard_2 NpcBehaviour at 3 4\n");

            Assert.AreEqual(FeatureEditStatus.Conflict, plan.results[0].status);
            StringAssert.Contains("already exists, as a NpcBehaviour at 1 1", plan.results[0].message);
        }

        [Test]
        public void Evaluate_AddWhereIdIsAnotherFeatureType_Conflicts() {
            Npc("guard_2", 3, 4);

            var plan = Evaluate("add guard_2 TriggerBehaviour at 3 4\n");

            Assert.AreEqual(FeatureEditStatus.Conflict, plan.results[0].status);
            StringAssert.Contains("already exists", plan.results[0].message);
        }

        [TestCase("NoSuchFeatureAnywhere", "no feature class called")]
        [TestCase(nameof(IdentifiedFeatureBehaviour), "is abstract")]
        [TestCase(nameof(WanderAIBehaviour), "no feature class called")]
        public void Evaluate_AddClassThatIsntAFeature_Conflicts(string className, string message) {
            var plan = Evaluate($"add guard_2 {className} at 3 4\n");

            Assert.AreEqual(FeatureEditStatus.Conflict, plan.results[0].status);
            StringAssert.Contains(message, plan.results[0].message);
        }

        [Test]
        public void Cancel_AfterAdd_DestroysTheNewObject() {
            var plan = Evaluate("add guard_2 NpcBehaviour at 3 4\n");
            Assert.AreEqual(1, CountNpcsAnywhere("guard_2"));

            FeatureEditApplier.Cancel(plan);

            Assert.AreEqual(0, CountNpcsAnywhere("guard_2"));
        }

        [Test]
        public void Commit_Attach_AddsTheComponent() {
            var npc = Npc("guard_1", 1, 1);

            var plan = Evaluate($"attach guard_1 {nameof(NpcTalkBehaviour)}\n");
            Assert.AreEqual(FeatureEditStatus.Change, plan.results[0].status, Messages(plan));
            FeatureEditApplier.Commit(plan);

            Assert.IsNotNull(npc.GetComponent<NpcTalkBehaviour>());
        }

        [Test]
        public void Cancel_AfterAttach_RemovesTheComponent() {
            var npc = Npc("guard_1", 1, 1);

            var plan = Evaluate($"attach guard_1 {nameof(NpcTalkBehaviour)}\n");
            FeatureEditApplier.Cancel(plan);

            Assert.IsNull(npc.GetComponent<NpcTalkBehaviour>());
        }

        [Test]
        public void Evaluate_AttachWhatItHas_IsAlreadyApplied() {
            Npc("guard_1", 1, 1).gameObject.AddComponent<NpcTalkBehaviour>();

            var plan = Evaluate($"attach guard_1 {nameof(NpcTalkBehaviour)}\n");

            Assert.AreEqual(FeatureEditStatus.AlreadyApplied, plan.results[0].status, Messages(plan));
        }

        [TestCase(nameof(AreaBehaviour), "isn't an add-on")]
        [TestCase(nameof(InteractTileBehaviour), "is a feature")]
        [TestCase(nameof(SpawnSpinAIBehaviour), "needs a SpawnZoneBehaviour")]
        [TestCase("NoSuchComponentAnywhere", "no component class called")]
        public void Evaluate_AttachThatDoesntFit_Conflicts(string className, string message) {
            Npc("guard_1", 1, 1);

            var plan = Evaluate($"attach guard_1 {className}\n");

            Assert.AreEqual(FeatureEditStatus.Conflict, plan.results[0].status);
            StringAssert.Contains(message, plan.results[0].message);
        }

        [Test]
        public void Commit_Detach_RemovesTheComponent() {
            var npc = Npc("guard_1", 1, 1);
            npc.gameObject.AddComponent<SpinAIBehaviour>();

            var plan = Evaluate($"detach guard_1 {nameof(SpinAIBehaviour)}\n");
            Assert.AreEqual(FeatureEditStatus.Change, plan.results[0].status, Messages(plan));
            FeatureEditApplier.Commit(plan);

            Assert.IsNull(npc.GetComponent<SpinAIBehaviour>());
        }

        [Test]
        public void Evaluate_DetachWhatItLacks_IsAlreadyApplied() {
            Npc("guard_1", 1, 1);

            var plan = Evaluate($"detach guard_1 {nameof(SpinAIBehaviour)}\n");

            Assert.AreEqual(FeatureEditStatus.AlreadyApplied, plan.results[0].status, Messages(plan));
        }

        [Test]
        public void Evaluate_DetachTheFeature_Conflicts() {
            Npc("guard_1", 1, 1);

            var plan = Evaluate($"detach guard_1 {nameof(NpcBehaviour)}\n");

            Assert.AreEqual(FeatureEditStatus.Conflict, plan.results[0].status);
            StringAssert.Contains("'remove'", plan.results[0].message);
        }

        [Test]
        public void Evaluate_SetWithoutFromOnComponentItHad_Conflicts() {
            Npc("guard_1", 1, 1).gameObject.AddComponent<WanderAIBehaviour>();

            var plan = Evaluate(
                $"attach guard_1 {nameof(WanderAIBehaviour)}\n" +
                "set guard_1 WanderAIBehaviour.minWaitTicks to 10\n");

            Assert.AreEqual(FeatureEditStatus.AlreadyApplied, plan.results[0].status, Messages(plan));
            Assert.AreEqual(FeatureEditStatus.Conflict, plan.results[1].status);
            StringAssert.Contains("already had it", plan.results[1].message);
        }
    }
}
