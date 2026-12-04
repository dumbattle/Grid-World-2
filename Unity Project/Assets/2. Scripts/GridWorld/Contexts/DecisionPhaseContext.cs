namespace GridWorld {
    public class DecisionPhaseContext : WorldFunctionContext
                                      , IPerm_ReadEntities
                                      , IPerm_QueryEntities
                                      , IPerm_RequestMove
                                      , IPerm_ManagePlayerInput
                                      , IPerm_WriteInteractAttempts
                                      , IPerm_ClearInteractAttempts { }
}
