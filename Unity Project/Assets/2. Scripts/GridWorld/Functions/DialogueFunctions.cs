using System;
using LPE;

namespace GridWorld {
    public static class DialogueFunctions {
        /// <summary>Gives an entity the dialogue a talk cutscene plays. An entity can have only one.</summary>
        public static void AddDialogue<T>(this T ctx, EntityID id, DialogueSO dialogue)
                    where T : IWorldFunctionContext, IPerm_SpawnEntities {
            if (dialogue == null) {
                throw new ArgumentNullException(nameof(dialogue));
            }
            if (!ctx.data.entityIds.Exists(id)) {
                throw new InvalidOperationException($"{id} doesn't exist, so it can't have dialogue.");
            }
            var components = ctx.data.components;
            if (components.dialogue.Has(id)) {
                throw new InvalidOperationException($"{id} already has dialogue. An entity can have only one.");
            }
            components.Register(components.dialogue, id, dialogue);
        }

        public static bool TryGetEntityDialogue<T>(this T ctx, EntityID id, out DialogueSO dialogue)
                    where T : IWorldFunctionContext, IPerm_ReadEntities {
            return ctx.data.components.dialogue.TryGet(id, out dialogue);
        }

        /// <summary>Shows a dialogue in the text box. Only one shows at a time, so this throws if one already is.</summary>
        public static void PostDialogue<T>(this T ctx, DialogueRequest request)
                    where T : IWorldFunctionContext, IPerm_PlayDialogue {
            if (request == null) {
                throw new ArgumentNullException(nameof(request));
            }
            var current = ctx.data.dialogue;
            if (current != null) {
                throw new InvalidOperationException($"Dialogue '{request.dialogue.name}' can't show, because '{current.dialogue.name}' already is.");
            }
            ctx.data.dialogue = request;
        }

        /// <summary>Removes the request, if it's still the one posted.</summary>
        public static void ClearDialogue<T>(this T ctx, DialogueRequest request)
                    where T : IWorldFunctionContext, IPerm_PlayDialogue {
            if (ctx.data.dialogue == request) {
                ctx.data.dialogue = null;
            }
        }

        /// <summary>
        /// Finishes the request without the player, for fast forwarding: unless the player already
        /// closed it, it picks the dialogue's cancel choice, which is -1 when it has none. Clears the
        /// request if it's posted.
        /// </summary>
        public static void SkipDialogue<T>(this T ctx, DialogueRequest request)
                    where T : IWorldFunctionContext, IPerm_PlayDialogue {
            if (request == null) {
                throw new ArgumentNullException(nameof(request));
            }
            // The player may have closed it already, and their choice stands.
            if (!request.finished) {
                request.choice = request.dialogue.cancelChoiceIndex;
                request.finished = true;
            }
            if (ctx.data.dialogue == request) {
                ctx.data.dialogue = null;
            }
        }

        /// <summary>The posted dialogue, including one that's finished but not yet cleared.</summary>
        public static bool TryGetDialogue<T>(this T ctx, out DialogueRequest request)
                    where T : IWorldFunctionContext, IPerm_DialogueUI {
            request = ctx.data.dialogue;
            return request != null;
        }

        /// <summary>
        /// Marks the posted dialogue finished, with the index of the picked choice, or -1 for none. Its
        /// cutscene carries on in the next tick. Throws if the choice isn't one of the dialogue's.
        /// </summary>
        public static void FinishDialogue<T>(this T ctx, int choice = -1)
                    where T : IWorldFunctionContext, IPerm_DialogueUI {
            var request = ctx.data.dialogue;
            if (request == null) {
                return;
            }
            if (choice < -1 || choice >= request.dialogue.choiceCount) {
                throw new ArgumentOutOfRangeException(nameof(choice), $"Dialogue '{request.dialogue.name}' has {request.dialogue.choiceCount} choices, so it can't finish with choice {choice}.");
            }
            request.choice = choice;
            request.finished = true;
        }
    }
}
