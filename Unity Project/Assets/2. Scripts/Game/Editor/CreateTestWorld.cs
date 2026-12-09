using System.IO;
using GridWorld;
using LPE;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;
using UnityEngine.UIElements;

namespace Game {
    /// <summary>
    /// <b>Grid World → Test → Create Test World</b>: builds three placeholder areas in a row (C, A, B), a house
    /// interior, a main scene, and their data assets, then bakes them. Everything goes in Test folders, named with a
    /// <c>TEST_</c> prefix, and is replaced on each run. Runs without dialogs in batch mode.
    /// </summary>
    public static class CreateTestWorld {
        const string ScenesFolder = "Assets/1. Scenes/Test";
        const string SpritesFolder = "Assets/3. Sprites/Test";
        const string TilesFolder = "Assets/6. Tiles/Test";
        const string AudioFolder = "Assets/7. Audio/Test";
        const string DataFolder = "Assets/8. Data/Test";
        const string InputActionsPath = "Assets/InputSystem_Actions.inputactions";
        static readonly string[] folders = { ScenesFolder, SpritesFolder, TilesFolder, AudioFolder, DataFolder };

        // Constants so the large-area stress test only needs a change here.
        const int AreaWidth = 24;
        const int AreaHeight = 16;
        const int TilePixels = 16;
        static readonly Vector2Int spawnTile = new Vector2Int(5, 5);

        // A walled house in TEST_a, with its door in the middle of its bottom wall, and the interior it leads to.
        const string HouseId = "TEST_house";
        const int HouseWidth = 10;
        const int HouseHeight = 8;
        static readonly RectInt HouseBlock = new RectInt(19, 8, 3, 3);
        static readonly Vector2Int HouseDoorTile = new Vector2Int(20, 8);
        static readonly Vector2Int HouseExitTile = new Vector2Int(5, 0);
        static readonly Vector2Int HouseArrivalTile = new Vector2Int(5, 1);

        [MenuItem("Grid World/Test/Create Test World")]
        public static void Create() {
            bool batch = Application.isBatchMode;

            if (!batch && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) {
                return;
            }
            if (!batch && AnyFolderExists() && !EditorUtility.DisplayDialog(
                    "Create Test World", "This replaces the existing test world in the Test folders.", "Replace", "Cancel")) {
                return;
            }

            // Leave the scenes about to be deleted.
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            foreach (var folder in folders) {
                if (AssetDatabase.IsValidFolder(folder)) {
                    AssetDatabase.DeleteAsset(folder);
                }
                EnsureFolder(folder);
            }

            var groundA = CreateTile("TEST_GroundA", new Color32(92, 160, 72, 255), new Color32(80, 140, 62, 255));
            var groundB = CreateTile("TEST_GroundB", new Color32(164, 168, 80, 255), new Color32(146, 150, 68, 255));
            var wall = CreateTile("TEST_Wall", new Color32(70, 66, 80, 255), new Color32(110, 104, 122, 255));
            var floor = CreateTile("TEST_Floor", new Color32(156, 112, 76, 255), new Color32(136, 96, 64, 255));

            // Each asset is configured before CreateAsset writes it. Edits made after creating an
            // asset at a path that held one before were sometimes lost when the next scene opened.
            var table = CreateAsset<TilePropertyTableSO>("TEST_TilePropertyTable", asset => {
                asset.SetEntry(groundA, TileBits.EnterAll);
                asset.SetEntry(groundB, TileBits.EnterAll);
                asset.SetEntry(wall, 0);
                asset.SetEntry(floor, TileBits.EnterAll);
            });

            var settings = CreateAsset<WorldSettingsSO>("TEST_WorldSettings");
            CreateAsset<EntityDefinitionSO>("TEST_Player");
            CreateDefinition("TEST_Villager", new Color32(88, 148, 232, 255), 16);
            CreateDefinition("TEST_Guard", new Color32(168, 96, 216, 255), 20);
            CreateDefinition("TEST_Slime", new Color32(220, 72, 120, 255), 24);
            var talkerSpeaker = CreateSpeaker("TEST_Speaker_Talker", "Test Talker",
                CreateIcon("TEST_Icon_Talker", new Color32(88, 148, 232, 255), smile: false),
                "happy", CreateIcon("TEST_Icon_Talker_Happy", new Color32(88, 148, 232, 255), smile: true),
                CreateBlip("TEST_Blip_Talker", 880));
            var visitorSpeaker = CreateSpeaker("TEST_Speaker_Visitor", "Test Visitor",
                CreateIcon("TEST_Icon_Visitor", new Color32(216, 176, 72, 255), smile: true));
            CreateDefinition("TEST_Talker", new Color32(88, 148, 232, 255), 16, talkerSpeaker);
            CreateDialogue("TEST_Dialogue_Talker", new[] {
                "Hello there. My name and icon come from the speaker on my entity definition.",
                "This page picks my 'happy' expression.",
                "This page hides the icon, so only my name shows.",
                "This page hides the name, so only my icon shows.",
                "This page names another speaker, which replaces mine.",
                "This page picks an expression I don't have, so my default icon shows with a warning.",
                "This page has <b>bold</b>, <i>italic</i>, and <color=#FFD24A>coloured</color> words. No tag should ever show as text. Interact again closes the box.",
            }, (index, page) => {
                switch (index) {
                    case 1:
                        page.FindPropertyRelative("expression").stringValue = "happy";
                        break;
                    case 2:
                        page.FindPropertyRelative("hideIcon").boolValue = true;
                        break;
                    case 3:
                        page.FindPropertyRelative("hideName").boolValue = true;
                        break;
                    case 4:
                        page.FindPropertyRelative("speaker").objectReferenceValue = visitorSpeaker;
                        break;
                    case 5:
                        page.FindPropertyRelative("expression").stringValue = "typo";
                        break;
                }
            });
            CreateDialogue("TEST_Dialogue_Sign", "A test sign. Signs are interact tiles that show a dialogue.");
            CreateDialogue("TEST_Dialogue_Question", new[] { "A test question, shown at the top. Pick with up, down, and interact. Cancel picks No." }, null,
                cancelChoice: 1, choices: new[] { "Yes", "No" }, position: DialogueBoxPosition.Top);
            CreateDialogue("TEST_Dialogue_Yes", "You picked Yes, the first choice.");
            CreateDialogue("TEST_Dialogue_No", "You picked No, the second choice.");
            CreateDialogue("TEST_Dialogue_Elder", "A test elder. Talking to me advances TEST_met_elder. The test talker by the spawn now says something new, and if you go into the house and come back out, a friend stands to my right.");
            CreateDialogue("TEST_Dialogue_Talker_MetElder", "You've met the elder! This is my talk variant for TEST_met_elder at least 1. It replaced my usual pages straight away.");
            CreateDialogue("TEST_Dialogue_Friend","I load only once TEST_met_elder is at least 1.");
            CreateDialogue("TEST_Dialogue_Once", "A single-use trigger. It advances TEST_trigger_seen and removes itself, and doesn't come back when the area reloads.");
            CreateProgressKey("TEST_Key_MetElder", "TEST_met_elder");
            CreateProgressKey("TEST_Key_TriggerSeen", "TEST_trigger_seen");
            CreatePanelSettings();
            var defaultBlip = CreateBlip("TEST_Blip_Default", 440);
            var lastIndicator = CreateSquareIndicator("TEST_Indicator_Last");
            CreateAsset<DialogueBoxSettingsSO>("TEST_DialogueBoxSettings", boxSettings => {
                var properties = new SerializedObject(boxSettings);
                properties.FindProperty("defaultBlip").objectReferenceValue = defaultBlip;
                properties.FindProperty("lastPageIndicator").objectReferenceValue = lastIndicator;
                properties.ApplyModifiedPropertiesWithoutUndo();
            });

            var world = CreateAsset<WorldDataSO>("TEST_WorldData", asset => {
                var properties = new SerializedObject(asset);
                properties.FindProperty("worldSettings").objectReferenceValue = settings;
                properties.FindProperty("tilePropertyTable").objectReferenceValue = table;
                properties.ApplyModifiedPropertiesWithoutUndo();
            });

            CreateAsset<AreaDataSO>("TEST_AreaA");
            CreateAsset<AreaDataSO>("TEST_AreaB");
            CreateAsset<AreaDataSO>("TEST_AreaC");
            CreateAsset<AreaDataSO>("TEST_AreaHouse");
            AssetDatabase.SaveAssets();

            // Area scenes are created additively, which needs a saved scene already open.
            var mainPath = $"{ScenesFolder}/TEST_Main.unity";
            CreateMainScene(mainPath);
            BuildSceneList.Add(mainPath);

            // Opening the main scene as Single unloaded the assets created above, so load them again.
            world = Load<WorldDataSO>(DataFolder, "TEST_WorldData");
            var player = Load<EntityDefinitionSO>(DataFolder, "TEST_Player");
            var villager = Load<EntityDefinitionSO>(DataFolder, "TEST_Villager");
            var guard = Load<EntityDefinitionSO>(DataFolder, "TEST_Guard");
            var talker = Load<EntityDefinitionSO>(DataFolder, "TEST_Talker");
            var slime = Load<EntityDefinitionSO>(DataFolder, "TEST_Slime");
            var talkerDialogue = Load<DialogueSO>(DataFolder, "TEST_Dialogue_Talker");
            var signDialogue = Load<DialogueSO>(DataFolder, "TEST_Dialogue_Sign");
            var questionCutscene = new TestQuestionCutscene(Load<DialogueSO>(DataFolder, "TEST_Dialogue_Question"),
                Load<DialogueSO>(DataFolder, "TEST_Dialogue_Yes"), Load<DialogueSO>(DataFolder, "TEST_Dialogue_No"));
            var metElder = Load<ProgressKeySO>(DataFolder, "TEST_Key_MetElder");
            var triggerSeen = Load<ProgressKeySO>(DataFolder, "TEST_Key_TriggerSeen");
            var elderCutscene = new TestProgressCutscene(Load<DialogueSO>(DataFolder, "TEST_Dialogue_Elder"), metElder);
            var friendDialogue = Load<DialogueSO>(DataFolder, "TEST_Dialogue_Friend");
            var talkerMetElderDialogue = Load<DialogueSO>(DataFolder, "TEST_Dialogue_Talker_MetElder");
            var onceCutscene = new TestProgressCutscene(Load<DialogueSO>(DataFolder, "TEST_Dialogue_Once"), triggerSeen, "TEST_a_once_trigger");
            var dataA = Load<AreaDataSO>(DataFolder, "TEST_AreaA");
            var dataB = Load<AreaDataSO>(DataFolder, "TEST_AreaB");
            var dataC = Load<AreaDataSO>(DataFolder, "TEST_AreaC");
            var dataHouse = Load<AreaDataSO>(DataFolder, "TEST_AreaHouse");
            var floorTile = Load<TileBase>(TilesFolder, "TEST_Floor");
            var groundTileA = Load<TileBase>(TilesFolder, "TEST_GroundA");
            var groundTileB = Load<TileBase>(TilesFolder, "TEST_GroundB");
            var wallTile = Load<TileBase>(TilesFolder, "TEST_Wall");

            var boundsA = new RectInt(0, 0, AreaWidth, AreaHeight);
            var boundsB = new RectInt(AreaWidth, 0, AreaWidth, AreaHeight);
            // West of A, touching A but not B, so standing in C deactivates B.
            var boundsC = new RectInt(-AreaWidth, 0, AreaWidth, AreaHeight);

            // Walls on the outer edges only, so the areas join along their shared borders.
            CreateAreaScene("TEST_a", "a", boundsA, dataA, world, groundTileA, wallTile, westWall: false, eastWall: false,
                block: new RectInt(8, 6, 3, 3), player: player, addNpcs: root => {
                    AddSpinner(root, "TEST_a_spinner", villager, new Vector2Int(3, 10));
                    // Three tiles above the spawn: walk up two and press interact.
                    AddGreeter(root, "TEST_a_greeter", villager, new Vector2Int(spawnTile.x, spawnTile.y + 3));
                    // Two tiles right of and below the spawn: stand left of it and press interact. Press
                    // the despawn key while the screen is black to see the cutscene fast forward.
                    AddFader(root, "TEST_a_fader", villager, new Vector2Int(spawnTile.x + 2, spawnTile.y - 2));
                    // The bottom row of the wall block: face it from below and press interact.
                    AddInteractTile(root, "TEST_a_dance_wall", new Vector2Int(8, 6), new Vector2Int(3, 1), new TestDanceCutscene());
                    // Three tiles left of the spawn: walk left two and press interact.
                    // Says its variant once the elder has been met, with no reload.
                    var testTalker = AddTalker(root, "TEST_a_talker", talker, new Vector2Int(spawnTile.x - 3, spawnTile.y), talkerDialogue);
                    AddTalkVariant(testTalker, new ProgressAtLeast(metElder), talkerMetElderDialogue);
                    // The middle of the wall block's right side: face it from the right and press interact.
                    AddInteractTile(root, "TEST_a_sign", new Vector2Int(10, 7), Vector2Int.one, new ShowDialogueCutscene(signDialogue));
                    // The middle of the wall block's left side: face it from the left and press interact.
                    AddInteractTile(root, "TEST_a_question", new Vector2Int(8, 7), Vector2Int.one, questionCutscene);
                    // Three tiles below the spawn: walk down onto it.
                    AddTrigger(root, "TEST_a_dance_trigger", new Vector2Int(spawnTile.x, spawnTile.y - 3), Vector2Int.one, new TestDanceCutscene());
                    // The middle of the wall block's top side: face it from above and press interact to unload
                    // the dance trigger, then walk onto the trigger and nothing plays.
                    AddInteractTile(root, "TEST_a_unload_trigger", new Vector2Int(9, 8), Vector2Int.one, new TestUnloadFeatureCutscene("TEST_a_dance_trigger"));
                    // The gap in the house's bottom wall: walk up into it.
                    AddDoor(root, "TEST_a_house_door", HouseDoorTile, HouseId, HouseArrivalTile, Direction4.Enum.up);
                    // Up near the top wall, left of the patrol: talk to the elder, go into the house so
                    // TEST_a unloads, come back out, and the friend appears on the elder's right.
                    AddNpcWithInteraction(root, "TEST_Elder", "TEST_a_elder", villager, new Vector2Int(6, 12), elderCutscene);
                    var friend = AddTalker(root, "TEST_a_elder_friend", villager, new Vector2Int(7, 12), friendDialogue);
                    SetLoadWhen(friend.GetComponent<NpcBehaviour>(), new ProgressAtLeast(metElder));
                    // Near the bottom-left corner: walk onto it once. It's gone at once, and stays gone.
                    var once = AddTrigger(root, "TEST_a_once_trigger", new Vector2Int(2, 2), Vector2Int.one, onceCutscene);
                    SetLoadWhen(once, new ProgressNot(new ProgressAtLeast(triggerSeen)));
                    AddWanderer(root, "TEST_a_wanderer", villager, new Vector2Int(15, 4), new RectInt(12, 2, 7, 5));
                    AddPatroller(root, "TEST_a_patroller", guard, PatrolMode.PingPong,
                        new PatrolPointSettings(new Vector2Int(12, 12), Direction4.Enum.left, 60),
                        new PatrolPointSettings(new Vector2Int(20, 12), Direction4.Enum.right, 60));
                }, house: HouseBlock, opening: HouseDoorTile);
            CreateAreaScene("TEST_b", "b", boundsB, dataB, world, groundTileB, wallTile, westWall: false, eastWall: true,
                block: new RectInt(AreaWidth + 8, 9, 4, 2), player: null, addNpcs: root => {
                    AddPatroller(root, "TEST_b_patroller", guard, PatrolMode.Loop,
                        new PatrolPointSettings(new Vector2Int(AreaWidth + 4, 4), Direction4.Enum.none, 0),
                        new PatrolPointSettings(new Vector2Int(AreaWidth + 16, 4), Direction4.Enum.up, 30),
                        new PatrolPointSettings(new Vector2Int(AreaWidth + 16, 7), Direction4.Enum.none, 0),
                        new PatrolPointSettings(new Vector2Int(AreaWidth + 4, 7), Direction4.Enum.down, 30));
                    AddWanderer(root, "TEST_b_wanderer", villager, new Vector2Int(AreaWidth + 14, 12), new RectInt(AreaWidth + 12, 11, 8, 3));
                    AddSpawnZone(root, "TEST_b_slime_zone", slime, new RectInt(AreaWidth + 17, 1, 5, 9), maxCount: 4, respawnDelayTicks: 180);
                });
            CreateAreaScene("TEST_c", "c", boundsC, dataC, world, groundTileB, wallTile, westWall: true, eastWall: false,
                block: new RectInt(-AreaWidth + 4, 10, 3, 2), player: null, addNpcs: root => {
                    AddWanderer(root, "TEST_c_wanderer", villager, new Vector2Int(-12, 7), new RectInt(-16, 4, 9, 6));
                });
            // An interior, authored at (0,0). The bake places it below the outdoor areas. Its exit is
            // the gap in its bottom wall, one tile below where the door from TEST_a arrives.
            CreateAreaScene(HouseId, "house", new RectInt(0, 0, HouseWidth, HouseHeight), dataHouse, world, floorTile, wallTile, westWall: true, eastWall: true,
                block: default, player: null, addNpcs: root => {
                    AddDoor(root, "TEST_house_exit", HouseExitTile, "TEST_a", HouseDoorTile + Vector2Int.down, Direction4.Enum.down);
                }, opening: HouseExitTile, interior: true);

            AssetDatabase.SaveAssets();

            var problem = FindWorldDataProblem();
            if (problem != null) {
                Debug.LogError($"Grid World: the test world wasn't created correctly: {problem}. See the errors above, then run Create Test World again.");
                return;
            }
            Debug.Log("Grid World: created the test world.");
        }

        static T Load<T>(string folder, string name) where T : Object {
            return AssetDatabase.LoadAssetAtPath<T>($"{folder}/{name}.asset");
        }

        static bool AnyFolderExists() {
            foreach (var folder in folders) {
                if (AssetDatabase.IsValidFolder(folder)) {
                    return true;
                }
            }
            return false;
        }

        static void EnsureFolder(string path) {
            var parts = path.Split('/');
            var current = parts[0];

            for (int i = 1; i < parts.Length; i++) {
                var next = $"{current}/{parts[i]}";
                if (!AssetDatabase.IsValidFolder(next)) {
                    AssetDatabase.CreateFolder(current, parts[i]);
                }
                current = next;
            }
        }

        static T CreateAsset<T>(string name, System.Action<T> configure = null) where T : ScriptableObject {
            var asset = ScriptableObject.CreateInstance<T>();
            configure?.Invoke(asset);
            AssetDatabase.CreateAsset(asset, $"{DataFolder}/{name}.asset");
            return asset;
        }

        static void CreateDefinition(string name, Color32 color, int walkTicks, SpeakerSO speaker = null) {
            CreateAsset<EntityDefinitionSO>(name, definition => {
                var properties = new SerializedObject(definition);
                properties.FindProperty("placeholderColor").colorValue = color;
                properties.FindProperty("walkTicksPerTile").intValue = walkTicks;
                properties.FindProperty("speaker").objectReferenceValue = speaker;
                properties.ApplyModifiedPropertiesWithoutUndo();
            });
        }

        static void CreateDialogue(string name, params string[] pages) {
            CreateDialogue(name, pages, null);
        }

        static void CreateDialogue(string name, string[] pages, System.Action<int, SerializedProperty> configurePage,
                                   int cancelChoice = -1, string[] choices = null, DialogueBoxPosition position = DialogueBoxPosition.Bottom) {
            CreateAsset<DialogueSO>(name, dialogue => {
                var properties = new SerializedObject(dialogue);
                var array = properties.FindProperty("pages");
                array.arraySize = pages.Length;
                for (int i = 0; i < pages.Length; i++) {
                    var page = array.GetArrayElementAtIndex(i);
                    page.FindPropertyRelative("text").stringValue = pages[i];
                    configurePage?.Invoke(i, page);
                }
                if (choices != null) {
                    var choiceArray = properties.FindProperty("choices");
                    choiceArray.arraySize = choices.Length;
                    for (int i = 0; i < choices.Length; i++) {
                        choiceArray.GetArrayElementAtIndex(i).stringValue = choices[i];
                    }
                }
                properties.FindProperty("cancelChoice").intValue = cancelChoice;
                properties.FindProperty("position").enumValueIndex = (int)position;
                properties.ApplyModifiedPropertiesWithoutUndo();
            });
        }

        static SpeakerSO CreateSpeaker(string name, string displayName, Sprite icon, string expression = null, Sprite expressionIcon = null,
                                       AudioClip blip = null) {
            return CreateAsset<SpeakerSO>(name, speaker => {
                var properties = new SerializedObject(speaker);
                properties.FindProperty("displayName").stringValue = displayName;
                properties.FindProperty("defaultIcon").objectReferenceValue = icon;
                properties.FindProperty("textBlip").objectReferenceValue = blip;
                if (expression != null) {
                    var expressions = properties.FindProperty("expressions");
                    expressions.arraySize = 1;
                    var entry = expressions.GetArrayElementAtIndex(0);
                    entry.FindPropertyRelative("name").stringValue = expression;
                    entry.FindPropertyRelative("icon").objectReferenceValue = expressionIcon;
                }
                properties.ApplyModifiedPropertiesWithoutUndo();
            });
        }

        // A placeholder face: two eyes, and a flat or smiling mouth.
        static Sprite CreateIcon(string name, Color32 fill, bool smile) {
            var edge = new Color32(30, 30, 40, 255);
            var pixels = new Color32[TilePixels * TilePixels];
            for (int y = 0; y < TilePixels; y++) {
                for (int x = 0; x < TilePixels; x++) {
                    bool border = x == 0 || y == 0 || x == TilePixels - 1 || y == TilePixels - 1;
                    bool eye = y == 10 && (x == 5 || x == 10);
                    bool mouth = (y == 5 && x >= 5 && x <= 10) || (smile && y == 6 && (x == 4 || x == 11));
                    pixels[x + y * TilePixels] = border || eye || mouth ? edge : fill;
                }
            }
            return WriteSprite($"{SpritesFolder}/{name}.png", pixels);
        }

        // A small filled square in the middle of a clear sprite, so the last page's indicator looks different.
        static Sprite CreateSquareIndicator(string name) {
            var fill = new Color32(230, 230, 242, 255);
            var pixels = new Color32[TilePixels * TilePixels];
            for (int y = 0; y < TilePixels; y++) {
                for (int x = 0; x < TilePixels; x++) {
                    bool inside = x >= 4 && x < 12 && y >= 4 && y < 12;
                    pixels[x + y * TilePixels] = inside ? fill : new Color32(0, 0, 0, 0);
                }
            }
            return WriteSprite($"{SpritesFolder}/{name}.png", pixels);
        }

        // A short square-wave beep that fades out, written as a 16-bit mono WAV.
        static AudioClip CreateBlip(string name, int frequency) {
            const int sampleRate = 22050;
            const int sampleCount = sampleRate / 25;
            var path = $"{AudioFolder}/{name}.wav";

            using (var stream = new FileStream(path, FileMode.Create))
            using (var writer = new BinaryWriter(stream)) {
                int dataBytes = sampleCount * 2;
                writer.Write(System.Text.Encoding.ASCII.GetBytes("RIFF"));
                writer.Write(36 + dataBytes);
                writer.Write(System.Text.Encoding.ASCII.GetBytes("WAVEfmt "));
                writer.Write(16);
                writer.Write((short)1);
                writer.Write((short)1);
                writer.Write(sampleRate);
                writer.Write(sampleRate * 2);
                writer.Write((short)2);
                writer.Write((short)16);
                writer.Write(System.Text.Encoding.ASCII.GetBytes("data"));
                writer.Write(dataBytes);
                for (int i = 0; i < sampleCount; i++) {
                    bool high = (i * frequency * 2 / sampleRate) % 2 == 0;
                    float fade = 1f - (float)i / sampleCount;
                    writer.Write((short)((high ? 1 : -1) * 6000 * fade));
                }
            }

            // Compressing a clip this short can leave it near-silent, so keep it as plain samples in memory.
            AssetDatabase.ImportAsset(path);
            var importer = (AudioImporter)AssetImporter.GetAtPath(path);
            var sampleSettings = importer.defaultSampleSettings;
            sampleSettings.compressionFormat = AudioCompressionFormat.PCM;
            sampleSettings.loadType = AudioClipLoadType.DecompressOnLoad;
            importer.defaultSampleSettings = sampleSettings;
            importer.loadInBackground = false;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<AudioClip>(path);
        }

        static Sprite WriteSprite(string path, Color32[] pixels) {
            var texture = new Texture2D(TilePixels, TilePixels);
            texture.SetPixels32(pixels);
            File.WriteAllBytes(path, texture.EncodeToPNG());
            Object.DestroyImmediate(texture);

            AssetDatabase.ImportAsset(path);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = TilePixels;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        // A panel made in code has no theme, so write the default runtime theme next to it.
        static void CreatePanelSettings() {
            var themePath = $"{DataFolder}/TEST_UITheme.tss";
            File.WriteAllText(themePath, "@import url(\"unity-theme://default\");\n");
            AssetDatabase.ImportAsset(themePath);
            var theme = AssetDatabase.LoadAssetAtPath<ThemeStyleSheet>(themePath);

            CreateAsset<PanelSettings>("TEST_PanelSettings", panel => {
                panel.themeStyleSheet = theme;
                panel.scaleMode = PanelScaleMode.ScaleWithScreenSize;
                panel.referenceResolution = new Vector2Int(1280, 720);
            });

            // Overrides a few of the box's default rules, to show a game's sheet winning over them.
            var boxSheetPath = $"{DataFolder}/TEST_DialogueBox.uss";
            File.WriteAllText(boxSheetPath,
                "/* TEST overrides for the text box. Same selectors as the default sheet, so these win. */\n" +
                ".gw-dialogue, .gw-dialogue__name-tab, .gw-dialogue__choices {\n" +
                "    border-color: rgb(120, 200, 255);\n" +
                "}\n\n" +
                ".gw-dialogue__name-tab {\n" +
                "    background-color: rgb(30, 70, 120);\n" +
                "}\n\n" +
                ".gw-dialogue__indicator, .gw-dialogue__choice-cursor {\n" +
                "    color: rgb(120, 200, 255);\n" +
                "}\n\n" +
                ".gw-dialogue__choice--selected .gw-dialogue__choice-text {\n" +
                "    color: rgb(255, 230, 120);\n" +
                "}\n");
            AssetDatabase.ImportAsset(boxSheetPath);
        }

        // Checks the saved world data, so a run that lost its edits can't pass as a success.
        static string FindWorldDataProblem() {
            var world = Load<WorldDataSO>(DataFolder, "TEST_WorldData");
            if (world == null) {
                return "TEST_WorldData is missing";
            }
            if (world.settings == null) {
                return "TEST_WorldData has no world settings";
            }
            if (world.tileProperties == null) {
                return "TEST_WorldData has no tile property table";
            }
            if (world.areas.Count != 4) {
                return $"TEST_WorldData has {world.areas.Count} areas instead of 4";
            }
            return null;
        }

        static GameObject AddNpc(Transform root, string name, string id, EntityDefinitionSO definition, Vector2Int tile) {
            var npcObject = new GameObject(name);
            npcObject.transform.SetParent(root, false);
            npcObject.transform.position = new Vector3(tile.x + 0.5f, tile.y + 0.5f);

            var npc = npcObject.AddComponent<NpcBehaviour>();
            var properties = new SerializedObject(npc);
            properties.FindProperty("id").stringValue = id;
            properties.FindProperty("definition").objectReferenceValue = definition;
            properties.FindProperty("facing").intValue = (int)Direction4.Enum.down;
            properties.ApplyModifiedPropertiesWithoutUndo();
            return npcObject;
        }

        static void AddSpinner(Transform root, string id, EntityDefinitionSO definition, Vector2Int tile) {
            AddNpc(root, "TEST_Spinner", id, definition, tile).AddComponent<SpinAIBehaviour>();
        }

        static void AddGreeter(Transform root, string id, EntityDefinitionSO definition, Vector2Int tile) {
            var interact = AddNpc(root, "TEST_Greeter", id, definition, tile).AddComponent<NpcInteractBehaviour>();
            var properties = new SerializedObject(interact);
            properties.FindProperty("cutscene").managedReferenceValue = new TestGreetCutscene(id);
            properties.ApplyModifiedPropertiesWithoutUndo();
        }

        static void AddFader(Transform root, string id, EntityDefinitionSO definition, Vector2Int tile) {
            var interact = AddNpc(root, "TEST_Fader", id, definition, tile).AddComponent<NpcInteractBehaviour>();
            var properties = new SerializedObject(interact);
            properties.FindProperty("cutscene").managedReferenceValue = new TestFadeCutscene(id);
            properties.ApplyModifiedPropertiesWithoutUndo();
        }

        static GameObject AddTalker(Transform root, string id, EntityDefinitionSO definition, Vector2Int tile, DialogueSO dialogue) {
            var talk = AddNpc(root, "TEST_Talker", id, definition, tile).AddComponent<NpcTalkBehaviour>();
            var properties = new SerializedObject(talk);
            properties.FindProperty("dialogue").objectReferenceValue = dialogue;
            properties.ApplyModifiedPropertiesWithoutUndo();
            return talk.gameObject;
        }

        static void AddNpcWithInteraction(Transform root, string name, string id, EntityDefinitionSO definition, Vector2Int tile, ICutscene cutscene) {
            var interact = AddNpc(root, name, id, definition, tile).AddComponent<NpcInteractBehaviour>();
            var properties = new SerializedObject(interact);
            properties.FindProperty("cutscene").managedReferenceValue = cutscene;
            properties.ApplyModifiedPropertiesWithoutUndo();
        }

        static void AddTalkVariant(GameObject npc, ProgressCondition condition, DialogueSO dialogue) {
            var properties = new SerializedObject(npc.GetComponent<NpcTalkBehaviour>());
            var variants = properties.FindProperty("variants");
            variants.arraySize++;
            var variant = variants.GetArrayElementAtIndex(variants.arraySize - 1);
            variant.FindPropertyRelative("when").managedReferenceValue = condition;
            variant.FindPropertyRelative("dialogue").objectReferenceValue = dialogue;
            properties.ApplyModifiedPropertiesWithoutUndo();
        }

        static void SetLoadWhen(IdentifiedFeatureBehaviour feature, ProgressCondition condition) {
            var properties = new SerializedObject(feature);
            properties.FindProperty("loadWhen").managedReferenceValue = condition;
            properties.ApplyModifiedPropertiesWithoutUndo();
        }

        static void CreateProgressKey(string name, string id) {
            CreateAsset<ProgressKeySO>(name, key => {
                var properties = new SerializedObject(key);
                properties.FindProperty("id").stringValue = id;
                properties.ApplyModifiedPropertiesWithoutUndo();
            });
        }

        static void AddInteractTile(Transform root, string id, Vector2Int tile, Vector2Int size, ICutscene cutscene) {
            var tileObject = new GameObject("TEST_Interact Tile");
            tileObject.transform.SetParent(root, false);
            tileObject.transform.position = new Vector3(tile.x + 0.5f, tile.y + 0.5f);

            var properties = new SerializedObject(tileObject.AddComponent<InteractTileBehaviour>());
            properties.FindProperty("id").stringValue = id;
            properties.FindProperty("size").vector2IntValue = size;
            properties.FindProperty("cutscene").managedReferenceValue = cutscene;
            properties.ApplyModifiedPropertiesWithoutUndo();
        }

        static TriggerBehaviour AddTrigger(Transform root, string id, Vector2Int tile, Vector2Int size, ICutscene cutscene) {
            var triggerObject = new GameObject("TEST_Trigger");
            triggerObject.transform.SetParent(root, false);
            triggerObject.transform.position = new Vector3(tile.x + 0.5f, tile.y + 0.5f);

            var trigger = triggerObject.AddComponent<TriggerBehaviour>();
            var properties = new SerializedObject(trigger);
            properties.FindProperty("id").stringValue = id;
            properties.FindProperty("size").vector2IntValue = size;
            properties.FindProperty("cutscene").managedReferenceValue = cutscene;
            properties.ApplyModifiedPropertiesWithoutUndo();
            return trigger;
        }

        static void AddDoor(Transform root, string id, Vector2Int tile, string destinationArea, Vector2Int destinationTile, Direction4.Enum facing) {
            var doorObject = new GameObject("TEST_Door");
            doorObject.transform.SetParent(root, false);
            doorObject.transform.position = new Vector3(tile.x + 0.5f, tile.y + 0.5f);

            var properties = new SerializedObject(doorObject.AddComponent<DoorBehaviour>());
            properties.FindProperty("id").stringValue = id;
            properties.FindProperty("destinationArea").stringValue = destinationArea;
            properties.FindProperty("destinationTile").vector2IntValue = destinationTile;
            properties.FindProperty("arrivalFacing").intValue = (int)facing;
            properties.ApplyModifiedPropertiesWithoutUndo();
        }

        static void AddWanderer(Transform root, string id, EntityDefinitionSO definition, Vector2Int tile, RectInt region) {
            var wander = AddNpc(root, "TEST_Wanderer", id, definition, tile).AddComponent<WanderAIBehaviour>();
            var properties = new SerializedObject(wander);
            properties.FindProperty("regionSpace").enumValueIndex = (int)TileSpace.Area;
            properties.FindProperty("region").rectIntValue = region;
            properties.ApplyModifiedPropertiesWithoutUndo();
        }

        // Points are given in area-local tiles for readability. The NPC starts on the first, and the
        // component stores them as offsets from it.
        static void AddPatroller(Transform root, string id, EntityDefinitionSO definition, PatrolMode mode, params PatrolPointSettings[] points) {
            var start = points[0].localTile;
            var patrol = AddNpc(root, $"TEST_Patroller ({mode})", id, definition, start).AddComponent<PatrolAIBehaviour>();
            var properties = new SerializedObject(patrol);
            var array = properties.FindProperty("points");
            array.arraySize = points.Length;
            for (int i = 0; i < points.Length; i++) {
                array.GetArrayElementAtIndex(i).boxedValue = points[i].Offset(-start);
            }
            properties.FindProperty("mode").enumValueIndex = (int)mode;
            properties.ApplyModifiedPropertiesWithoutUndo();
        }

        // The region is given in area-local tiles, and stored relative to the zone object.
        static void AddSpawnZone(Transform root, string id, EntityDefinitionSO definition, RectInt region, int maxCount, int respawnDelayTicks) {
            var zoneObject = new GameObject("TEST_Spawn Zone");
            zoneObject.transform.SetParent(root, false);
            zoneObject.transform.position = new Vector3(region.center.x, region.center.y);

            var zone = zoneObject.AddComponent<SpawnZoneBehaviour>();
            var properties = new SerializedObject(zone);
            properties.FindProperty("id").stringValue = id;
            properties.FindProperty("regionSpace").enumValueIndex = (int)TileSpace.Relative;
            properties.FindProperty("region").rectIntValue = TileSpaces.Convert(region, TileSpace.Area, TileSpace.Relative, TileSpaces.TileOf(zoneObject.transform));
            properties.FindProperty("definition").objectReferenceValue = definition;
            properties.FindProperty("maxCount").intValue = maxCount;
            properties.FindProperty("respawnDelayTicks").intValue = respawnDelayTicks;
            properties.ApplyModifiedPropertiesWithoutUndo();

            zoneObject.AddComponent<SpawnWanderAIBehaviour>();
        }

        static Tile CreateTile(string name, Color32 fill, Color32 edge) {
            var pixels = new Color32[TilePixels * TilePixels];
            for (int y = 0; y < TilePixels; y++) {
                for (int x = 0; x < TilePixels; x++) {
                    bool border = x == 0 || y == 0 || x == TilePixels - 1 || y == TilePixels - 1;
                    pixels[x + y * TilePixels] = border ? edge : fill;
                }
            }

            var tile = ScriptableObject.CreateInstance<Tile>();
            tile.sprite = WriteSprite($"{SpritesFolder}/{name}.png", pixels);
            tile.colliderType = Tile.ColliderType.None;
            AssetDatabase.CreateAsset(tile, $"{TilesFolder}/{name}.asset");
            return tile;
        }

        static void CreateMainScene(string path) {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Opening a scene as Single unloads the assets created before it, so load them after.
            var settings = Load<WorldSettingsSO>(DataFolder, "TEST_WorldSettings");
            var world = Load<WorldDataSO>(DataFolder, "TEST_WorldData");

            var cameraObject = new GameObject("TEST_Main Camera");
            cameraObject.tag = "MainCamera";
            cameraObject.transform.position = new Vector3(spawnTile.x + 0.5f, spawnTile.y + 0.5f, -10);

            var camera = cameraObject.AddComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = settings.viewTiles.y / 2f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color32(24, 24, 32, 255);
            cameraObject.AddComponent<AudioListener>();

            var rootObject = new GameObject("TEST_World Root");
            var root = rootObject.AddComponent<TestWorldRootBehaviour>();
            var rootProperties = new SerializedObject(root);
            rootProperties.FindProperty("worldData").objectReferenceValue = world;
            rootProperties.FindProperty("viewCamera").objectReferenceValue = camera;
            rootProperties.FindProperty("moveAction").objectReferenceValue = FindAction("Move");
            rootProperties.FindProperty("runAction").objectReferenceValue = FindAction("Sprint");
            rootProperties.FindProperty("interactAction").objectReferenceValue = FindAction("Interact");
            rootProperties.FindProperty("cancelAction").objectReferenceValue = FindAction("Cancel", "UI");
            rootProperties.FindProperty("despawnAction").objectReferenceValue = FindAction("Attack");
            rootProperties.FindProperty("cutsceneAction").objectReferenceValue = FindAction("Jump");

            var boxObject = new GameObject("TEST_Dialogue Box");
            var document = boxObject.AddComponent<UIDocument>();
            document.panelSettings = Load<PanelSettings>(DataFolder, "TEST_PanelSettings");
            var audioSource = boxObject.AddComponent<AudioSource>();
            audioSource.playOnAwake = false;
            var boxBehaviour = boxObject.AddComponent<DialogueBoxBehaviour>();
            var boxProperties = new SerializedObject(boxBehaviour);
            boxProperties.FindProperty("settings").objectReferenceValue = Load<DialogueBoxSettingsSO>(DataFolder, "TEST_DialogueBoxSettings");
            boxProperties.FindProperty("audioSource").objectReferenceValue = audioSource;
            var boxSheets = boxProperties.FindProperty("styleSheets");
            boxSheets.arraySize = 1;
            boxSheets.GetArrayElementAtIndex(0).objectReferenceValue = AssetDatabase.LoadAssetAtPath<StyleSheet>($"{DataFolder}/TEST_DialogueBox.uss");
            boxProperties.ApplyModifiedPropertiesWithoutUndo();
            rootProperties.FindProperty("dialogueBox").objectReferenceValue = boxBehaviour;

            // Sorted above the dialogue box, so a fade covers it.
            var fadeObject = new GameObject("TEST_Screen Fade");
            var fadeDocument = fadeObject.AddComponent<UIDocument>();
            fadeDocument.panelSettings = document.panelSettings;
            fadeDocument.sortingOrder = document.sortingOrder + 10;
            rootProperties.FindProperty("screenFade").objectReferenceValue = fadeObject.AddComponent<ScreenFadeBehaviour>();
            rootProperties.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.SaveScene(scene, path);
        }

        static InputActionReference FindAction(string name, string map = "Player") {
            foreach (var asset in AssetDatabase.LoadAllAssetsAtPath(InputActionsPath)) {
                if (asset is InputActionReference reference && reference.action != null
                        && reference.action.actionMap.name == map && reference.action.name == name) {
                    return reference;
                }
            }
            Debug.LogError($"Grid World: no {map}/{name} action in {InputActionsPath}.");
            return null;
        }

        static void CreateAreaScene(string areaId, string suffix, RectInt bounds, AreaDataSO data, WorldDataSO world, TileBase ground, TileBase wall,
                                    bool westWall, bool eastWall, RectInt block, EntityDefinitionSO player,
                                    System.Action<Transform> addNpcs, RectInt house = default, Vector2Int? opening = null,
                                    bool interior = false) {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            SceneManager.SetActiveScene(scene);

            var root = new GameObject($"TEST_Area {suffix}");
            root.AddComponent<Grid>();
            var area = root.AddComponent<AreaBehaviour>();

            var areaProperties = new SerializedObject(area);
            areaProperties.FindProperty("id").stringValue = areaId;
            areaProperties.FindProperty("areaData").objectReferenceValue = data;
            areaProperties.FindProperty("worldData").objectReferenceValue = world;
            areaProperties.FindProperty("tileBounds").rectIntValue = bounds;
            areaProperties.FindProperty("interior").boolValue = interior;
            areaProperties.ApplyModifiedPropertiesWithoutUndo();

            var groundObject = new GameObject("TEST_Ground");
            groundObject.transform.SetParent(root.transform, false);
            var tilemap = groundObject.AddComponent<Tilemap>();
            groundObject.AddComponent<TilemapRenderer>();
            groundObject.AddComponent<LogicLayerBehaviour>();

            for (int y = bounds.yMin; y < bounds.yMax; y++) {
                for (int x = bounds.xMin; x < bounds.xMax; x++) {
                    bool edge = y == bounds.yMin || y == bounds.yMax - 1
                             || (westWall && x == bounds.xMin)
                             || (eastWall && x == bounds.xMax - 1);
                    var tile = new Vector2Int(x, y);
                    bool blocked = (edge || block.Contains(tile) || house.Contains(tile)) && tile != opening;
                    tilemap.SetTile(new Vector3Int(x, y, 0), blocked ? wall : ground);
                }
            }

            if (player != null) {
                var spawnObject = new GameObject("TEST_Player Spawn");
                spawnObject.transform.SetParent(root.transform, false);
                spawnObject.transform.position = new Vector3(spawnTile.x + 0.5f, spawnTile.y + 0.5f);

                var spawn = spawnObject.AddComponent<PlayerSpawnBehaviour>();
                var spawnProperties = new SerializedObject(spawn);
                spawnProperties.FindProperty("id").stringValue = "TEST_player_spawn";
                spawnProperties.FindProperty("definition").objectReferenceValue = player;
                spawnProperties.FindProperty("facing").intValue = (int)Direction4.Enum.down;
                spawnProperties.ApplyModifiedPropertiesWithoutUndo();
            }

            addNpcs(root.transform);

            // Saving bakes the area through the save hook.
            EditorSceneManager.SaveScene(scene, $"{ScenesFolder}/TEST_Area_{suffix}.unity");
            EditorSceneManager.CloseScene(scene, true);
        }
    }
}
