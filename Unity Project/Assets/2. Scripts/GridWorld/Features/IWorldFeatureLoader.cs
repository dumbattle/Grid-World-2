using System;

namespace GridWorld {
    // Lets the catalogue hold feature types of any data type without exposing an untyped entry point.
    interface IWorldFeatureLoader {
        Type dataType { get; }
        bool loadsWithWorld { get; }
        LoadedFeature LoadRecord(FeatureLoadContext ctx, LoadedArea parent, AreaDataSO area, WorldFeatureData record);
    }
}
