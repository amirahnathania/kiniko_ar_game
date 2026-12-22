using System;
using System.IO;
using UnityEditor;
using UnityEngine;

public static class SpriteGenerator
{
    const string Dir = "Assets/KINIKO/Sprites/";
    static readonly Color Clear = new Color(1, 1, 1, 0);

    [MenuItem("KINIKO/Buat Sprite")]
    public static void Generate()
    {
        Directory.CreateDirectory(Dir);

        Save("ui_rounded", 128, 128, (x, y) =>
            In(x, y, Mathf.Clamp(x, 48, 80), Mathf.Clamp(y, 48, 80), 48) ? Color.white : Clear);

        Save("ui_circle", 256, 256, (x, y) => In(x, y, 128, 128, 127) ? Color.white : Clear);

        Save("ui_play", 256, 256, (x, y) =>
            x >= 88 && Mathf.Abs(y - 128) <= 66f * (198 - x) / 110f ? Color.white : Clear);

        Save("icon_bubble", 256, 256, (x, y) =>
        {
            Color c = Clear;
            Bubble(ref c, x, y, 97, 104, 85, new Color32(120, 220, 255, 255));
            Bubble(ref c, x, y, 190, 171, 52, new Color32(255, 120, 180, 255));
            Bubble(ref c, x, y, 200, 56, 37, new Color32(255, 205, 40, 255));
            return c;
        });

        Save("icon_jump", 256, 256, (x, y) =>
        {
            var p = new Vector2(x, y);
            bool hit = In(x, y, 128, 205, 28)
                || Line(p, 128, 156, 128, 106)
                || Line(p, 55, 201, 85, 148) || Line(p, 85, 148, 171, 148) || Line(p, 171, 148, 201, 201)
                || Line(p, 128, 106, 85, 81) || Line(p, 85, 81, 92, 41)
                || Line(p, 128, 106, 171, 81) || Line(p, 171, 81, 164, 41);
            return hit ? (Color)new Color32(98, 52, 180, 255) : Clear;
        });

        Vector3[] dots = {
            new Vector3(70, 450, 55), new Vector3(150, 110, 30), new Vector3(890, 420, 38),
            new Vector3(860, 120, 70), new Vector3(40, 240, 18), new Vector3(925, 260, 16) };

        Save("bg_menu", 960, 540, (x, y) =>
        {
            Color c = Color.Lerp(new Color32(255, 244, 214, 255),
                                 new Color32(190, 232, 255, 255), y / 540f);
            foreach (var d in dots)
                if (In(x, y, d.x, d.y, d.z)) c = Color.Lerp(c, Color.white, 0.43f);
            if (Oval(x, y, 160, -75, 360, 145)) c = new Color32(150, 220, 130, 255);
            if (Oval(x, y, 770, -95, 390, 145)) c = new Color32(120, 205, 115, 255);
            return c;
        });

        AssetDatabase.Refresh();
        Debug.Log("KINIKO: sprite selesai dibuat.");
    }

    static bool In(float x, float y, float cx, float cy, float r) =>
        (x - cx) * (x - cx) + (y - cy) * (y - cy) <= r * r;

    static bool Oval(float x, float y, float cx, float cy, float rx, float ry) =>
        In((x - cx) / rx, (y - cy) / ry, 0, 0, 1);

    static bool Line(Vector2 p, float ax, float ay, float bx, float by)
    {
        Vector2 a = new Vector2(ax, ay), ab = new Vector2(bx, by) - a;
        float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
        return Vector2.Distance(p, a + ab * t) <= 13;
    }

    static void Bubble(ref Color c, float x, float y, float cx, float cy, float r, Color color)
    {
        if (In(x, y, cx, cy, r)) c = color;
        if (In(x, y, cx - r * 0.385f, cy + r * 0.385f, r * 0.235f)) c = Color.white;
    }

    static void Save(string name, int w, int h, Func<float, float, Color> draw)
    {
        string path = Dir + name + ".png";
        if (File.Exists(path)) return; // tidak menimpa file yang sudah ada

        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        for (int y = 0; y < h; y++)
        for (int x = 0; x < w; x++)
        {
            Vector3 rgb = Vector3.zero;
            float a = 0;
            for (int i = 0; i < 4; i++) // penghalus tepi
            {
                Color c = draw(x + 0.25f + (i % 2) * 0.5f, y + 0.25f + (i / 2) * 0.5f);
                rgb += new Vector3(c.r, c.g, c.b) * c.a;
                a += c.a;
            }
            if (a > 0) rgb /= a;
            else rgb = Vector3.one;
            tex.SetPixel(x, y, new Color(rgb.x, rgb.y, rgb.z, a / 4));
        }
        File.WriteAllBytes(path, tex.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(tex);
    }
}