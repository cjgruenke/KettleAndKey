using System.Collections.Generic;
using UnityEngine;

// Draws all of the game's art in code, so no image files are needed.
public static class TileArt {
    const int SIZE = 128;
    static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();

    static readonly Color Ink = new Color32(74, 50, 36, 255);
    static readonly Color PipeEmpty = new Color32(196, 186, 170, 255);
    static readonly Color Tea = new Color32(201, 122, 44, 255);
    static readonly Color TileColor = new Color32(240, 225, 198, 255);
    static readonly Color TileLocked = new Color32(204, 184, 156, 255);
    static readonly Color TileEdge = new Color32(214, 192, 160, 255);
    static readonly Color KettleColor = new Color32(70, 140, 138, 255);
    static readonly Color CupColor = new Color32(252, 248, 240, 255);
    static readonly Color CupInside = new Color32(228, 216, 198, 255);
    static readonly Color Shine = new Color(1f, 1f, 1f, 0.35f);

    public static Sprite Background(bool locked) {
        return Get("bg" + locked, (u, v) => DrawBackground(u, v, locked));
    }

    public static Sprite Pipe(TileKind kind, bool filled) {
        return Get("pipe" + kind + filled, (u, v) => DrawPipe(u, v, kind, filled));
    }

    public static Sprite Square() {
        return Get("square", (u, v) => Color.white);
    }

    static Sprite Get(string key, System.Func<float, float, Color> draw) {
        Sprite s;
        if (cache.TryGetValue(key, out s)) return s;

        Texture2D tex = new Texture2D(SIZE, SIZE, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;
        Color[] px = new Color[SIZE * SIZE];
        for (int j = 0; j < SIZE; j++) {
            for (int i = 0; i < SIZE; i++) {
                float u = (i + 0.5f) / SIZE - 0.5f;   // -0.5 (left) to 0.5 (right)
                float v = (j + 0.5f) / SIZE - 0.5f;   // -0.5 (bottom) to 0.5 (top)
                px[j * SIZE + i] = draw(u, v);
            }
        }
        tex.SetPixels(px);
        tex.Apply();

        s = Sprite.Create(tex, new Rect(0, 0, SIZE, SIZE), new Vector2(0.5f, 0.5f), SIZE);
        cache[key] = s;
        return s;
    }

    // ---------- Shapes ----------

    static Color DrawBackground(float u, float v, bool locked) {
        Color c = Color.clear;
        c = Over(c, TileEdge, Cov(RoundBox(u, v, 0.47f, 0.47f, 0.12f)));
        c = Over(c, locked ? TileLocked : TileColor, Cov(RoundBox(u, v, 0.43f, 0.43f, 0.10f)));
        if (locked) {
            // Rivets in the corners mark a pipe that can't turn
            c = Over(c, Ink, Cov(Circle(u, v, -0.33f, -0.33f, 0.035f)));
            c = Over(c, Ink, Cov(Circle(u, v, 0.33f, -0.33f, 0.035f)));
            c = Over(c, Ink, Cov(Circle(u, v, -0.33f, 0.33f, 0.035f)));
            c = Over(c, Ink, Cov(Circle(u, v, 0.33f, 0.33f, 0.035f)));
        }
        return c;
    }

    static Color DrawPipe(float u, float v, TileKind kind, bool filled) {
        int mask = PipeTile.BaseMask(kind);
        Color fill = filled ? Tea : PipeEmpty;
        Color c = Color.clear;

        if (mask != 0) {
            float d = PipeDistance(u, v, mask);
            c = Over(c, Ink, Cov(d - 0.15f));
            c = Over(c, fill, Cov(d - 0.105f));
        }

        if (kind == TileKind.Kettle) {
            c = Over(c, Ink, Cov(Circle(u, v, -0.06f, -0.02f, 0.33f)));
            c = Over(c, KettleColor, Cov(Circle(u, v, -0.06f, -0.02f, 0.30f)));
            c = Over(c, Shine, Cov(Circle(u, v, -0.16f, 0.08f, 0.07f)));
            c = Over(c, Ink, Cov(Circle(u, v, -0.06f, 0.33f, 0.065f)));
            c = Over(c, KettleColor, Cov(Circle(u, v, -0.06f, 0.33f, 0.04f)));
        }

        if (kind == TileKind.Cup) {
            float ring = Mathf.Abs(Circle(u, v, 0.27f, 0f, 0.10f)) - 0.035f;
            c = Over(c, Ink, Cov(ring));
            c = Over(c, Ink, Cov(Circle(u, v, 0f, 0f, 0.29f)));
            c = Over(c, CupColor, Cov(Circle(u, v, 0f, 0f, 0.26f)));
            c = Over(c, filled ? Tea : CupInside, Cov(Circle(u, v, 0f, 0f, 0.19f)));
            if (filled) c = Over(c, Shine, Cov(Circle(u, v, -0.06f, 0.06f, 0.05f)));
        }
        return c;
    }

    // Distance from a point to the nearest pipe arm
    static float PipeDistance(float u, float v, int mask) {
        float d = 99f;
        if ((mask & PipeTile.N) != 0) d = Mathf.Min(d, Segment(u, v, 0f, 0.75f));
        if ((mask & PipeTile.E) != 0) d = Mathf.Min(d, Segment(u, v, 0.75f, 0f));
        if ((mask & PipeTile.S) != 0) d = Mathf.Min(d, Segment(u, v, 0f, -0.75f));
        if ((mask & PipeTile.W) != 0) d = Mathf.Min(d, Segment(u, v, -0.75f, 0f));
        return d;
    }

    // ---------- Math helpers ----------

    // Coverage of a shape from its signed distance (negative = inside), with anti-aliasing
    static float Cov(float d) {
        return Mathf.Clamp01(0.5f - d * SIZE);
    }

    static float Circle(float u, float v, float cx, float cy, float r) {
        float dx = u - cx, dy = v - cy;
        return Mathf.Sqrt(dx * dx + dy * dy) - r;
    }

    static float RoundBox(float u, float v, float hx, float hy, float r) {
        float qx = Mathf.Abs(u) - (hx - r);
        float qy = Mathf.Abs(v) - (hy - r);
        float ox = Mathf.Max(qx, 0f), oy = Mathf.Max(qy, 0f);
        return Mathf.Sqrt(ox * ox + oy * oy) + Mathf.Min(Mathf.Max(qx, qy), 0f) - r;
    }

    // Distance from a point to the line segment from the center to (bx, by)
    static float Segment(float u, float v, float bx, float by) {
        float t = Mathf.Clamp01((u * bx + v * by) / (bx * bx + by * by));
        float dx = u - bx * t, dy = v - by * t;
        return Mathf.Sqrt(dx * dx + dy * dy);
    }

    // Paints 'top' over 'under' with the given coverage
    static Color Over(Color under, Color top, float coverage) {
        float ta = top.a * coverage;
        if (ta <= 0f) return under;
        float outA = ta + under.a * (1f - ta);
        float r = (top.r * ta + under.r * under.a * (1f - ta)) / outA;
        float g = (top.g * ta + under.g * under.a * (1f - ta)) / outA;
        float b = (top.b * ta + under.b * under.a * (1f - ta)) / outA;
        return new Color(r, g, b, outA);
    }
}
