namespace GridWorld {
    public enum FeatureEditKind {
        // Puts the feature's object on another tile.
        Move,
        // Changes the feature's facing.
        Face,
        // Changes one serialized field on one of the object's components.
        Set,
        // Deletes the feature's object.
        Remove,
        // Creates a new feature object on a tile.
        Add,
        // Adds an add-on component, such as an AI profile, to a feature's object.
        Attach,
        // Removes an add-on component from a feature's object.
        Detach,
    }
}
