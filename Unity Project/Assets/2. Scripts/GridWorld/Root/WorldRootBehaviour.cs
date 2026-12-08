using System.Collections.Generic;
using LPE;
using UnityEngine;
using UnityEngine.InputSystem;

namespace GridWorld {
    /// <summary>
    /// The trusted root, and the only holder of <see cref="WorldInstance"/>. Builds the world on
    /// start, then each frame stores input, runs whole ticks, and draws. A game that needs more
    /// writes its own root.
    /// </summary>
    public class WorldRootBehaviour : MonoBehaviour {
        // A stick has to pass this to count as a held direction.
        const float DirectionThreshold = 0.5f;

        [SerializeField] WorldDataSO worldData;
        [SerializeField] Camera viewCamera;
        [SerializeField] InputActionReference moveAction;
        [SerializeField] InputActionReference runAction;
        [SerializeField] InputActionReference interactAction;
        [Tooltip("Picks a dialogue's cancel choice. Empty means choices can't be cancelled.")]
        [SerializeField] InputActionReference cancelAction;
        [Tooltip("Shows cutscene dialogue. Without one, dialogue finishes at once.")]
        [SerializeField] DialogueBoxBehaviour dialogueBox;
        [Tooltip("Shows cutscene fades, such as through doors. Without one, a fade finishes at once.")]
        [SerializeField] ScreenFadeBehaviour screenFade;

        // Protected so a test or game root that extends this one stays the trusted holder.
        protected WorldInstance world;
        PhaseExecutionManager phases;
        TickClock clock = new TickClock();
        RenderContext render;
        AreaActivationContext activation;
        DialogueUIContext dialogueUI;
        ScreenFadeUIContext fadeUI;
        AreaActivationSystem areaActivation;
        AreaSceneLoader sceneLoader;
        WorldView view;
        CameraView cameraView;
        // Last frame's up and down, so the text box's choices move once per press.
        bool upWasHeld;
        bool downWasHeld;

        protected virtual void OnEnable() {
            EnableAction(moveAction);
            EnableAction(runAction);
            EnableAction(interactAction);
            EnableAction(cancelAction);
        }

        void Start() {
            if (worldData == null || worldData.settings == null) {
                Debug.LogError($"Grid World: '{name}' needs a world data asset that has world settings.", this);
                return;
            }

            var instance = new WorldInstance();
            var catalogue = worldData.BuildFeatureCatalogue();

            var setup = instance.GetContext<WorldSetupContext>();
            setup.SeedRandom(worldData.settings.seed);
            setup.SetViewSize(worldData.settings.viewTiles);
            // Adds every area and loads the player. Areas load their features once they activate.
            WorldStartup.Load(setup, instance.GetContext<FeatureLoadContext>(), worldData, catalogue);
            phases = new PhaseExecutionManager(catalogue);

            if (instance.player.IsValid()) {
                instance.cameraController = new FollowCameraController(instance.player);
            }

            world = instance;
            render = world.GetContext<RenderContext>();
            activation = world.GetContext<AreaActivationContext>();
            dialogueUI = world.GetContext<DialogueUIContext>();
            fadeUI = world.GetContext<ScreenFadeUIContext>();
            areaActivation = new AreaActivationSystem(worldData.settings);
            sceneLoader = new AreaSceneLoader(render, worldData.areas);
            view = new WorldView(transform);
            cameraView = new CameraView(viewCamera, worldData.settings);

            // Activate the starting areas now, so their scenes start loading on the first frame, and
            // load their features, so the first frame shows them.
            UpdateActiveAreas();
            phases.LoadActiveAreas(world);
            view.Tick(render);
        }

        void Update() {
            if (world == null) {
                return;
            }

            StoreInput();

            int ticks = clock.Advance(Time.deltaTime);
            for (int i = 0; i < ticks; i++) {
                TickWorld();
                UpdateActiveAreas();
                view.Tick(render);
            }

            UpdateDialogue(ticks);
            UpdateFade(ticks);
            sceneLoader.Update(render);
            view.Render(render, clock.alpha);
            cameraView.Render(render, clock.alpha);
        }

        // Before the scene loader's update, so an area activated this frame counts as not ready yet.
        void UpdateFade(int ticks) {
            if (screenFade != null) {
                screenFade.Advance(fadeUI, ticks, sceneLoader.AreActiveAreasReady(render));
                return;
            }
            if (fadeUI.IsFadePending()) {
                Debug.LogWarning($"Grid World: '{name}' has no screen fade, so a fade to {fadeUI.GetFadeTarget()} finished at once.", this);
                fadeUI.MarkFadeReached();
            }
        }

        /// <summary>The progress values, by key ID, for the Inspector's read-only view. Null outside Play mode.</summary>
        public IReadOnlyDictionary<string, int> GetProgressForDebug() {
            return world?.progress.id2value;
        }

        void OnDestroy() {
            view?.Dispose();
        }

        /// <summary>Runs the phases for one tick.</summary>
        protected virtual void TickWorld() {
            phases.Tick(world);
        }

        /// <summary>Once per frame, before any ticks: copies Unity input into world state.</summary>
        protected virtual void StoreInput() {
            var input = world.input;
            // Read once, so a press that closes the box this frame can't also reach the world.
            bool boxOpen = dialogueBox != null && dialogueBox.isOpen;
            var move = moveAction != null ? moveAction.action.ReadValue<Vector2>() : Vector2.zero;
            bool upHeld = move.y > DirectionThreshold;
            bool downHeld = move.y < -DirectionThreshold;

            // The player is locked while the box shows, so these presses only move the choice.
            if (dialogueBox != null && dialogueBox.isChoosing) {
                if (upHeld && !upWasHeld) {
                    dialogueBox.MoveChoice(-1);
                }
                if (downHeld && !downWasHeld) {
                    dialogueBox.MoveChoice(1);
                }
            }
            upWasHeld = upHeld;
            downWasHeld = downHeld;

            if (boxOpen && cancelAction != null && cancelAction.action.WasPressedThisFrame()) {
                dialogueBox.Cancel(dialogueUI);
            }

            input.SetDirectionHeld(Direction4.up, upHeld);
            input.SetDirectionHeld(Direction4.down, downHeld);
            input.SetDirectionHeld(Direction4.left, move.x < -DirectionThreshold);
            input.SetDirectionHeld(Direction4.right, move.x > DirectionThreshold);
            input.runHeld = runAction != null && runAction.action.IsPressed();

            // Buffered in ticks, so a press on a frame that runs no ticks is still there for the next one.
            if (interactAction != null && interactAction.action.WasPressedThisFrame()) {
                // The open text box takes the press, so the one that closes it can't start the talk again.
                if (boxOpen) {
                    dialogueBox.Advance(dialogueUI);
                }
                else {
                    input.PressInteract();
                }
            }
        }

        /// <summary>
        /// Once per frame, after the ticks: opens or closes the text box to match the posted dialogue,
        /// then reveals letters by the ticks that ran, so text speed is in ticks and pausing stops it.
        /// </summary>
        void UpdateDialogue(int ticks) {
            if (dialogueBox != null) {
                dialogueBox.Sync(dialogueUI);
                dialogueBox.Reveal(ticks);
                return;
            }
            if (dialogueUI.TryGetDialogue(out var request) && !request.finished) {
                var dialogue = request.dialogue;
                // Its cancel choice, else its first, so a cutscene that branches still gets an answer.
                int choice = dialogue.choiceCount == 0 ? -1 : Mathf.Max(0, dialogue.cancelChoiceIndex);
                Debug.LogWarning($"Grid World: '{name}' has no dialogue box, so dialogue '{dialogue.name}' finished at once, with choice {choice}.", this);
                dialogueUI.FinishDialogue(choice);
            }
        }

        void UpdateActiveAreas() {
            var controller = world.cameraController;
            if (controller != null) {
                areaActivation.Run(activation, controller.GetTarget(render));
            }
        }

        static void EnableAction(InputActionReference reference) {
            if (reference != null) {
                reference.action.Enable();
            }
        }
    }
}
