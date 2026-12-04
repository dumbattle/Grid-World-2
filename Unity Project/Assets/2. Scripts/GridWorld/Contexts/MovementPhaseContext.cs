namespace GridWorld {
    public class MovementPhaseContext : WorldFunctionContext
                                      , IPerm_ReadTileAccess
                                      , IPerm_ReadEntities
                                      , IPerm_QueryEntities
                                      , IPerm_ReadEntityDefinitions
                                      , IPerm_ResolveMovement { }
}
