namespace GridWorld {
    public class AIContext : WorldFunctionContext
                           , IPerm_ReadTileAccess
                           , IPerm_ReadEntities
                           , IPerm_QueryEntities
                           , IPerm_ReadAreas
                           , IPerm_RequestMove { }
}
