using System.Reflection;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Monocle;
using XnaMatrix = Microsoft.Xna.Framework.Matrix;

namespace Celeste.Mod.MicroblocksQolUtils;

/// <summary>
/// Shared texture upload and SpriteBatch transform helpers used by the
/// rasterized UI assets (Material symbols and system TrueType text).
/// </summary>
internal static class RasterShared {
    private const BindingFlags SpriteBatchFields = BindingFlags.Instance | BindingFlags.NonPublic;
    private static readonly FieldInfo SpriteBatchBeginCalledField = RequiredSpriteBatchField(
        "beginCalled", "_beginCalled");
    private static readonly FieldInfo SpriteBatchTransformMatrixField = RequiredSpriteBatchField(
        "transformMatrix", "_transformMatrix");

    public static Texture2D CreateTexture(PortableRasterImage image) {
        Color[] colors = new Color[image.Width * image.Height];
        for (int index = 0; index < colors.Length; index++) {
            int source = index * 4;
            colors[index] = new Color(
                image.BgraPremultiplied[source + 2],
                image.BgraPremultiplied[source + 1],
                image.BgraPremultiplied[source],
                image.BgraPremultiplied[source + 3]
            );
        }
        Texture2D texture = new(Engine.Graphics.GraphicsDevice, image.Width, image.Height);
        texture.SetData(colors);
        return texture;
    }

    public static BaseColor GetBaseColor(Color color) {
        if (color.A == 0) return new BaseColor(255, 255, 255);
        return new BaseColor(
            (byte)Math.Clamp((color.R * 255 + color.A / 2) / color.A, 0, 255),
            (byte)Math.Clamp((color.G * 255 + color.A / 2) / color.A, 0, 255),
            (byte)Math.Clamp((color.B * 255 + color.A / 2) / color.A, 0, 255)
        );
    }

    public static XnaMatrix CurrentTransform() {
        try {
            SpriteBatch spriteBatch = Monocle.Draw.SpriteBatch;
            if ((bool?)SpriteBatchBeginCalledField.GetValue(spriteBatch) == true
                && SpriteBatchTransformMatrixField.GetValue(spriteBatch) is XnaMatrix transform)
                return transform;
        } catch {
            // Fall through to the normal high-resolution UI transform.
        }
        return HiresRenderer.DrawToBuffer ? XnaMatrix.Identity : Engine.ScreenMatrix;
    }

    private static FieldInfo RequiredSpriteBatchField(params string[] names) {
        Type type = typeof(SpriteBatch);
        foreach (string name in names) {
            FieldInfo? field = type.GetField(name, SpriteBatchFields);
            if (field is not null) return field;
        }
        throw new MissingFieldException(type.FullName, string.Join(" or ", names));
    }

    public readonly record struct BaseColor(byte Red, byte Green, byte Blue);
}
