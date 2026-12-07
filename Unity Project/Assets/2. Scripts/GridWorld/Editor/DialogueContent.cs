using System.Collections.Generic;
using UnityEditor;

namespace GridWorld {
    /// <summary>
    /// Everything a <see cref="DialogueSO"/> holds, as plain values, so a dialogue file and an asset
    /// can be compared and the file written into the asset.
    /// </summary>
    public class DialogueContent {
        public SpeakerSO speaker;
        public DialogueBoxPosition position = DialogueBoxPosition.Bottom;
        public List<DialoguePageContent> pages = new List<DialoguePageContent>();
        public List<string> choices = new List<string>();
        public int cancelChoice = -1;

        public static DialogueContent From(DialogueSO dialogue) {
            var content = new DialogueContent {
                speaker = dialogue.speakerOverride,
                position = dialogue.boxPosition,
                cancelChoice = dialogue.cancelChoiceIndex,
            };
            for (int i = 0; i < dialogue.pageCount; i++) {
                var page = dialogue.GetPage(i);
                content.pages.Add(new DialoguePageContent {
                    text = page.pageText ?? "",
                    speaker = page.pageSpeaker,
                    expression = page.pageExpression ?? "",
                    name = page.pageName ?? "",
                    icon = page.pageIcon,
                    hideName = page.isNameHidden,
                    hideIcon = page.isIconHidden,
                });
            }
            for (int i = 0; i < dialogue.choiceCount; i++) {
                content.choices.Add(dialogue.GetChoice(i) ?? "");
            }
            return content;
        }

        /// <summary>Sets every field of a <see cref="DialogueSO"/>'s serialized object. The caller applies it.</summary>
        public void WriteTo(SerializedObject dialogue) {
            dialogue.FindProperty("speaker").objectReferenceValue = speaker;
            dialogue.FindProperty("position").intValue = (int)position;
            dialogue.FindProperty("cancelChoice").intValue = cancelChoice;

            var pageArray = dialogue.FindProperty("pages");
            pageArray.arraySize = pages.Count;
            for (int i = 0; i < pages.Count; i++) {
                var page = pages[i];
                var element = pageArray.GetArrayElementAtIndex(i);
                element.FindPropertyRelative("text").stringValue = page.text;
                element.FindPropertyRelative("speaker").objectReferenceValue = page.speaker;
                element.FindPropertyRelative("expression").stringValue = page.expression;
                element.FindPropertyRelative("nameOverride").stringValue = page.name;
                element.FindPropertyRelative("iconOverride").objectReferenceValue = page.icon;
                element.FindPropertyRelative("hideName").boolValue = page.hideName;
                element.FindPropertyRelative("hideIcon").boolValue = page.hideIcon;
            }

            var choiceArray = dialogue.FindProperty("choices");
            choiceArray.arraySize = choices.Count;
            for (int i = 0; i < choices.Count; i++) {
                choiceArray.GetArrayElementAtIndex(i).stringValue = choices[i];
            }
        }
    }
}
