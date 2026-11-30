namespace GridWorld {
    /// <summary>
    /// Runs one tick: Spawn (spawn zones), Cutscene (interaction, then cutscenes), Decision (player
    /// input and AI), then Movement. Deliberately hard-coded. A game that needs different phases
    /// writes its own manager and calls these systems alongside its own.
    /// </summary>
    public class PhaseExecutionManager {
        SpawnSystem spawn = new SpawnSystem();
        InteractionSystem interaction = new InteractionSystem();
        TriggerSystem triggers = new TriggerSystem();
        CutsceneSystem cutscenes = new CutsceneSystem();
        PlayerInputSystem playerInput = new PlayerInputSystem();
        AISystem ai = new AISystem();
        MovementSystem movement = new MovementSystem();

        public void Tick(WorldInstance world) {
            var spawnPhase = world.GetContext<SpawnContext>();
            var interactionPhase = world.GetContext<InteractionContext>();
            var triggerPhase = world.GetContext<TriggerContext>();
            var cutscenePhase = world.GetContext<CutsceneSystemContext>();
            var decision = world.GetContext<DecisionPhaseContext>();
            var aiDecision = world.GetContext<AIContext>();
            var movementPhase = world.GetContext<MovementPhaseContext>();

            // Spawning first, so a new mob decides on the tick it appears, and a removed one is
            // forgotten before anything else runs.
            spawn.Run(spawnPhase);

            // Interaction and triggers queue cutscenes that the cutscene system starts in the same
            // phase, so both run before it. The other way round, an interact cutscene would start a
            // tick later, leaving a tick for its NPC's AI to walk away, and a trigger's would let the
            // player walk on past its tile. Interaction and triggers don't depend on each other.
            interaction.Run(interactionPhase);
            triggers.Run(triggerPhase);

            // Before the decision phase, so a cutscene's locks hold on the tick it starts, and a
            // finished cutscene's entities can decide on the tick it ends.
            cutscenes.Run(cutscenePhase);

            // Both decision systems write requests for different entities, so their order doesn't matter.
            playerInput.Run(decision);
            ai.Run(aiDecision);
            movement.Run(movementPhase);
        }
    }
}
