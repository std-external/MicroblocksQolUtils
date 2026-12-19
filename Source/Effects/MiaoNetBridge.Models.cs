using System.Collections;
using System.Linq.Expressions;
using System.Reflection;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Monocle;

namespace Celeste.Mod.MicroblocksQolUtils;

public readonly record struct RemotePlayer(
    int Id,
    string Name,
    Vector2 Position,
    string Room,
    Color Color
);
