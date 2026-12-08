namespace Celeste.Mod.MicroblocksQolUtils;

/// <summary>
/// Blink phase of one text caret. Every field owns its own phase so moving the caret or
/// typing restarts the cycle from the visible half, like a native text box; the scene-wide
/// <c>Scene.BetweenInterval</c> phase cannot do that and can even hide the caret the moment
/// a field is opened. Free of game types, so the tests can exercise it directly.
/// </summary>
internal sealed class TextCaretBlink {
    /// <summary>Length of one half of the cycle; the caret is drawn during the first half.</summary>
    public const float HalfPeriod = 0.53f;

    private const float Period = HalfPeriod * 2f;

    private float elapsed;

    /// <summary>True while the caret is in the visible half of the cycle.</summary>
    public bool Visible => elapsed < HalfPeriod;

    /// <summary>Restarts the cycle so the caret is visible from this frame on.</summary>
    public void Reset() => elapsed = 0f;

    public void Advance(float deltaTime) {
        if (deltaTime <= 0f) return;
        elapsed = (elapsed + deltaTime) % Period;
    }
}
