namespace GridWorld {
    public class SpawnContext : WorldFunctionContext
                              , IPerm_ReadTileAccess
                              , IPerm_ReadEntities
                              , IPerm_QueryEntities
                              , IPerm_ReadAreas
                              , IPerm_ReadCamera
                              , IPerm_SpawnEntities
                              , IPerm_QuerySpawnZones { }
}
