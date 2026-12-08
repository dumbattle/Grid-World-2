using System;
using NUnit.Framework;

namespace GridWorld.Tests {
    public class AuthoringFilterTests {
        static readonly Func<AuthoringFile, bool> AllPending = f => true;
        static readonly Func<AuthoringFile, bool> NonePending = f => false;

        static AuthoringFile File(string name, AuthoringFileKind kind = AuthoringFileKind.Edit) {
            return new AuthoringFile { kind = kind, name = name, path = name };
        }

        static AuthoringArea Area(string id, bool exists = true, params AuthoringFile[] edits) {
            var area = new AuthoringArea { areaId = id, exists = exists };
            area.edits.AddRange(edits);
            return area;
        }

        [Test]
        public void FilesToShow_AreaWithoutFiles_HiddenByDefault() {
            var filter = new AuthoringFilter();

            Assert.IsNull(filter.FilesToShow(Area("TEST_a"), AllPending));
            filter.onlyAreasWithFiles = false;
            Assert.IsNotNull(filter.FilesToShow(Area("TEST_a"), AllPending));
        }

        [Test]
        public void FilesToShow_SearchMatchesArea_ShowsAllItsFiles() {
            var filter = new AuthoringFilter { search = "test_A" };

            var files = filter.FilesToShow(Area("TEST_a", true, File("one.txt"), File("two.txt")), AllPending);

            Assert.AreEqual(2, files.Count);
        }

        [Test]
        public void FilesToShow_SearchMatchesFile_ShowsOnlyThatFile() {
            var filter = new AuthoringFilter { search = "two" };

            var files = filter.FilesToShow(Area("TEST_a", true, File("one.txt"), File("two.txt")), AllPending);

            CollectionAssert.AreEqual(new[] { "two.txt" }, files.ConvertAll(f => f.name));
            Assert.IsNull(filter.FilesToShow(Area("TEST_b", true, File("one.txt")), AllPending));
        }

        [Test]
        public void FilesToShow_OnlyPending_HidesUpToDateFiles() {
            var filter = new AuthoringFilter { onlyPending = true, onlyAreasWithFiles = false };
            var broken = File("broken.txt");
            broken.error = "test.txt:1: bad";

            var files = filter.FilesToShow(Area("TEST_a", true, File("done.txt"), broken), NonePending);

            CollectionAssert.AreEqual(new[] { "broken.txt" }, files.ConvertAll(f => f.name));
            Assert.IsNull(filter.FilesToShow(Area("TEST_b", true, File("done.txt")), NonePending));
        }

        [Test]
        public void FilesToShow_OnlyPending_KeepsSpecForAreaNotBuilt() {
            var filter = new AuthoringFilter { onlyPending = true };
            var area = Area("TEST_new", false);
            area.specs.Add(File("TEST_new.txt", AuthoringFileKind.Spec));

            var files = filter.FilesToShow(area, NonePending);

            Assert.AreEqual(1, files.Count);
        }

        [Test]
        public void Shows_FileOutsideAnArea_MatchesNameOnly() {
            var filter = new AuthoringFilter { search = "talk" };

            Assert.IsTrue(filter.Shows(File("TEST_talk.txt", AuthoringFileKind.Dialogue), AllPending));
            Assert.IsFalse(filter.Shows(File("TEST_signs.txt", AuthoringFileKind.Dialogue), AllPending));
        }
    }
}
