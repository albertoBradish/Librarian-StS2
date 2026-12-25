using Godot;
using Librarian.LibrarianCode.Cards;
using Librarian.LibrarianCode.Cards.NativeBatch;
using Librarian.LibrarianCode.Cards.OrbAdvancedBasics;
using Librarian.LibrarianCode.Cards.OrbBasics;
using Librarian.LibrarianCode.Cards.OrbUtility;
using MegaCrit.Sts2.Core.Models;

namespace Librarian.Mechanics;

internal enum FolioAction { None, Fire, Needles, Tide, Music }
internal enum FolioMark { Quill, Needle, Crest, Scorch, Page, Cover, Leaf, Shoot }

internal static class LibrarianFolioInk
{
    internal static FolioAction ActionFor(CardModel card) => card switch
    {
        FlameStrike => FolioAction.Fire, NeedleFlurry => FolioAction.Needles, TidalErosion => FolioAction.Tide,
        LifeSymphony => FolioAction.Music, _ => FolioAction.None
    };

    internal static readonly Color Ink = new("243237"), Brass = new("d6a662"), Ivory = new("fff0bc"),
        Flame = new("f57936"), Carmine = new("983e39"), Sea = new("32929b"), Foam = new("d7f4df"),
        ThreadRed = new("be6447"), Leaf = new("a9c67b");
    private static Texture2D? _marks;

    // One owned transparent atlas, uploaded once on the main ThreadRed. No file or resource from the reference mods.
    internal static void Stamp(Node2D canvas, FolioMark mark, Vector2 position, Vector2 size, float angle,
        float opacity, Color? tint = null)
    {
        if (opacity < .009f || Math.Abs(size.X) < .05f || Math.Abs(size.Y) < .05f) return;
        if (_marks is null)
        {
            using var stream = typeof(LibrarianFolioInk).Assembly.GetManifestResourceStream("Librarian.FolioMarks.svg")
                ?? throw new InvalidDataException("Missing folio effect atlas");
            using var reader = new StreamReader(stream);
            using var image = new Image();
            if (image.LoadSvgFromString(reader.ReadToEnd()) != Error.Ok || image.GetSize() != new Vector2I(1024, 512))
                throw new InvalidDataException("Unreadable folio effect atlas");
            _marks = ImageTexture.CreateFromImage(image);
        }
        int i = (int)mark;
        canvas.DrawSetTransform(position, angle, new Vector2(Math.Sign(size.X), Math.Sign(size.Y)));
        Vector2 box = size.Abs();
        canvas.DrawTextureRectRegion(_marks, new Rect2(-box / 2, box), new Rect2(i % 4 * 256, i / 4 * 256, 256, 256),
            new Color(tint ?? Colors.White, Mathf.Clamp(opacity, 0, 1)));
        canvas.DrawSetTransform(Vector2.Zero, 0, Vector2.One);
    }

    internal static float Ease(float n) => Mathf.SmoothStep(0, 1, Mathf.Clamp(n, 0, 1));
    internal static float Out(float n) => 1 - Mathf.Pow(1 - Mathf.Clamp(n, 0, 1), 3);
    internal static Vector2 Bezier(Vector2 a, Vector2 b, Vector2 c, Vector2 d, float t) => a.BezierInterpolate(b,c,d,t);

    // Use round joins with a taper to keep calligraphic lines legible without a blur or screen copy.
    internal static void Stroke(Node2D canvas, Vector2[] points, Color color, float width, float opacity)
    {
        if (opacity < .009f) return;
        color.A *= Mathf.Clamp(opacity, 0, 1);
        for (int i = 1; i < points.Length; i++)
        {
            if (points[i].DistanceSquaredTo(points[i-1]) < .03f) continue;
            float t = (i - .5f) / (points.Length - 1);
            canvas.DrawLine(points[i-1], points[i], color, Math.Max(.55f, width * (.12f + .88f * Mathf.Sin(t * Mathf.Pi))), true);
        }
    }

    internal static void Glint(Node2D canvas, Vector2 where, float size, Color color, float opacity)
    {
        if (size < .6f || opacity < .01f) return;
        color.A *= Mathf.Clamp(opacity, 0, 1);
        Vector2 x = Vector2.Right * size, y = Vector2.Down * size;
        canvas.DrawLine(where - y, where + y, color, Math.Max(.7f, size * .26f), true);
        canvas.DrawLine(where - x * .66f, where + x * .66f, color, Math.Max(.7f, size * .19f), true);
    }
}
