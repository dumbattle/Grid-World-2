using System.Collections.Generic;
using NUnit.Framework;

namespace GridWorld.Tests {
    public class AuthoringIndexTests {
        const string WorldPath = "Assets/TEST_World.asset";

        static List<AuthoringWorld> OneWorld(params string[] areaIds) {
            var world = new AuthoringWorld { path = WorldPath, name = "TEST_World" };
            foreach (var id in areaIds) {
                world.areas.Add(new AuthoringArea { areaId = id, exists = true });
            }
            return new List<AuthoringWorld> { world };
        }

        static AuthoringFile Spec(string areaId, string world = WorldPath, string extra = "") {
            var text = $"id: {areaId}\nworld: {world}\nbounds: 0 0 1 1\nlegend: grassland\n{extra}\n[Ground]\ng\n";
            return AuthoringIndex.Read(AuthoringFileKind.Spec, $"Maps/areas/{areaId}.txt", text);
        }

        static AuthoringFile Edit(string areaId, string name = null) {
            var text = $"area: {areaId}\nworld: {WorldPath}\ndetach TEST_spinner SpinAIBehaviour\n";
            return AuthoringIndex.Read(AuthoringFileKind.Edit, $"Maps/edits/{name ?? areaId}.txt", text);
        }

        [Test]
        public void Build_FilesForExistingArea_GoUnderIt() {
            var index = AuthoringIndex.Build(OneWorld("TEST_a"), new[] { Spec("TEST_a"), Edit("TEST_a", "b"), Edit("TEST_a", "a") });

            var area = index.worlds[0].areas[0];
            Assert.AreEqual(1, area.specs.Count);
            Assert.IsNull(area.specs[0].error);
            CollectionAssert.AreEqual(new[] { "a.txt", "b.txt" }, area.edits.ConvertAll(f => f.name));
            CollectionAssert.IsEmpty(index.problems);
        }

        [Test]
        public void Build_SpecForUnknownArea_AddsAnAreaToBuild() {
            var index = AuthoringIndex.Build(OneWorld("TEST_b"), new[] { Spec("TEST_a") });

            var areas = index.worlds[0].areas;
            CollectionAssert.AreEqual(new[] { "TEST_a", "TEST_b" }, areas.ConvertAll(a => a.areaId));
            Assert.IsFalse(areas[0].exists);
            Assert.AreEqual(1, areas[0].specs.Count);
        }

        [Test]
        public void Build_EditForUnknownArea_IsAProblem() {
            var index = AuthoringIndex.Build(OneWorld("TEST_b"), new[] { Edit("TEST_a") });

            Assert.AreEqual(1, index.problems.Count);
            StringAssert.Contains("has no area 'TEST_a'", index.problems[0].error);
            Assert.AreEqual(1, index.worlds[0].areas.Count);
        }

        [Test]
        public void Build_UnknownWorld_IsAProblem() {
            var index = AuthoringIndex.Build(OneWorld("TEST_a"), new[] { Spec("TEST_a", "Assets/Nowhere.asset") });

            Assert.AreEqual(1, index.problems.Count);
            StringAssert.Contains("no world data at 'Assets/Nowhere.asset'", index.problems[0].error);
        }

        [Test]
        public void Build_MissingHeader_IsAProblem() {
            var file = AuthoringIndex.Read(AuthoringFileKind.Edit, "Maps/edits/x.txt", "detach TEST_spinner SpinAIBehaviour\n");

            var index = AuthoringIndex.Build(OneWorld("TEST_a"), new[] { file });

            Assert.AreEqual(1, index.problems.Count);
            Assert.IsNotNull(index.problems[0].error);
        }

        [Test]
        public void Build_ErrorAfterTheHeader_StaysUnderTheArea() {
            var index = AuthoringIndex.Build(OneWorld("TEST_a"), new[] { Spec("TEST_a", extra: "colour: red") });

            var spec = index.worlds[0].areas[0].specs[0];
            StringAssert.Contains("unknown header 'colour'", spec.error);
            CollectionAssert.IsEmpty(index.problems);
        }

        [Test]
        public void Read_DialogueFile_CountsDialogues() {
            var text = "== Assets/TEST_One.asset\nHi.\n\n== Assets/TEST_Two.asset\nBye.\n";

            var file = AuthoringIndex.Read(AuthoringFileKind.Dialogue, "Maps/dialogue/x.txt", text);
            var index = AuthoringIndex.Build(OneWorld(), new[] { file });

            Assert.IsNull(file.error);
            Assert.AreEqual(2, file.dialogueCount);
            Assert.AreEqual(1, index.dialogue.Count);
        }

        [Test]
        public void Read_AssetFile_CountsAssets() {
            var text = "== Assets/TEST_One.asset\ntype: ProgressKeySO\nid: one\n\n== Assets/TEST_Two.asset\ntype: SpeakerSO\n";

            var file = AuthoringIndex.Read(AuthoringFileKind.Asset, "Maps/assets/x.txt", text);
            var index = AuthoringIndex.Build(OneWorld(), new[] { file });

            Assert.IsNull(file.error);
            Assert.AreEqual(2, file.assetCount);
            Assert.AreEqual(1, index.assets.Count);
            CollectionAssert.IsEmpty(index.problems);
        }
    }
}
