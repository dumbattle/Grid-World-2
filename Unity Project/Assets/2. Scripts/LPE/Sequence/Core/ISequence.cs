/// <summary>
/// Expected usage:
/// <code>
/// ISequence s;
/// 
/// while (true) {
///     s.Next();       // call next before checking done
///     if (s.Done()) { // Allow at least 1 guarenteed call to Next 
///         break();    // Further calls to Next() may break sequence
///     }
/// }
/// s.OnComplete();     // Clears all data, possibly returns sequences to object pools
/// s = null;           // Sequence may be reused elsewhere, clear reference to avoid problems
/// </code>
/// </summary>
public interface ISequence {
    /// <summary>
    /// The most Next() calls the default FastForward() makes before giving up.
    /// </summary>
    const int FAST_FORWARD_LIMIT = 10000;

    /// <summary>
    /// Next should always be called at least once
    /// </summary>
    void Next();

    /// <summary>
    /// Make sure to call Next() before checking this
    /// Single step sequences may always return true here,
    /// </summary>
    bool Done();

    /// <summary>
    /// The sequence may be returned to an object pool, so you should release any references
    /// </summary>
    void OnComplete();

    /// <summary>
    /// Runs the rest of the sequence within this call. Call it in place of Next(), under the same rule:
    /// not once Done() is true. Done() is true afterwards, unless the safety limit was hit.
    /// The default calls Next() until done. Override it for a sequence that waits on something
    /// Next() can't finish by itself, such as an animation or player input.
    /// </summary>
    void FastForward() {
        var safety = new LPE.LoopSafety(FAST_FORWARD_LIMIT);
        safety.SetLog(null);
        // do-while: a single step sequence may report Done() before its first Next()
        do {
            Next();
            if (!safety.Next()) {
                UnityEngine.Debug.LogError($"{GetType().Name} didn't finish fast forwarding after {FAST_FORWARD_LIMIT} steps");
                return;
            }
        } while (!Done());
    }
}
