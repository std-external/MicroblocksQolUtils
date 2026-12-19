using System.ComponentModel;
using Microsoft.Xna.Framework.Input;

namespace Celeste.Mod.MicroblocksQolUtils;

public enum MiniMapShape {
    Circle,
    Square
}

public enum MiniMapAvatarShape {
    Circle,
    Square
}

public enum MiniMapNameMode {
    None,
    WatchedOnly,
    Everyone
}

public enum RecordingPolicy {
    EveryRoom,
    GoldenRunsOnly
}

/// <summary>
/// How the exported BGM relates to the video edit. Member names are serialized in
/// existing settings files, so they keep their historical spelling:
/// <c>CaptureGameMix</c> = what the player heard (every room follows the source phase),
/// <c>SfxOnlyWithPostMix</c> = reconstruct from FMOD events and splice seamlessly,
/// with rhythm rooms still following the source phase.
/// </summary>
public enum BgmRecordingMode {
    CaptureGameMix,
    SfxOnlyWithPostMix
}

public enum CollisionBoxDisplayMode {
    Hidden,
    Visible,
    Only
}
