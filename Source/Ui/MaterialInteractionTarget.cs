using System.Reflection;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Monocle;

namespace Celeste.Mod.MicroblocksQolUtils;

internal readonly record struct MaterialInteractionTarget(
    string Key,
    MaterialRect Bounds,
    bool Enabled = true,
    bool Focused = false,
    string TouchKind = "tap",
    string TouchText = "",
    int TouchMaxLength = 128,
    Action<string>? TouchTextChanged = null
);
