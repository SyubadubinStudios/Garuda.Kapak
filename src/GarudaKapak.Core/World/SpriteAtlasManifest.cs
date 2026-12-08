using System.Text.Json;
using Blitz.Net.Graphics;
using Blitz.Net.Mathematics;

namespace GarudaKapak.Core.World;

/// <summary>
/// Runtime animation track loaded from an aldegad/sprite-gen manifest.json file.
/// Stores exact pixel rectangles per frame, native playback FPS, and loop behavior.
/// </summary>
public sealed class SpriteAtlasTrack
{
    public string State { get; init; } = "";
    public RectI[] Frames { get; init; } = [];
    public float Fps { get; init; } = 10f;
    public bool Loop { get; init; } = true;

    public int SampleFrameIndex(float timeSec, float normalizedProgress = -1f)
    {
        if (Frames.Length <= 1) return 0;
        if (!Loop && normalizedProgress >= 0f)
        {
            int idx = (int)(Math.Clamp(normalizedProgress, 0f, 0.9999f) * Frames.Length);
            return Math.Clamp(idx, 0, Frames.Length - 1);
        }

        int frame = (int)MathF.Floor(MathF.Max(0f, timeSec) * Fps);
        return Loop ? frame % Frames.Length : Math.Min(frame, Frames.Length - 1);
    }
}

/// <summary>
/// Machine-readable sprite atlas manifest compatible with aldegad/sprite-gen v4+
/// (<c>manifest.json.frame_layout</c> and <c>manifest.json.animation</c>).
/// Eliminates hardcoded grid guessing and supports variable frame counts &amp; rectangular cells.
/// </summary>
public sealed class SpriteAtlasManifest
{
    public int CellWidth { get; init; }
    public int CellHeight { get; init; }
    public Dictionary<string, SpriteAtlasTrack> Tracks { get; } = new(StringComparer.OrdinalIgnoreCase);

    public bool TryGetTrack(string state, out SpriteAtlasTrack track)
        => Tracks.TryGetValue(state, out track!);

    public TextureRegion GetRegion(Texture2D sheet, string state, float timeSec, float normalizedProgress = -1f)
    {
        if (!Tracks.TryGetValue(state, out var track) || track.Frames.Length == 0)
        {
            foreach (var fallback in Tracks.Values)
            {
                if (fallback.Frames.Length > 0)
                {
                    track = fallback;
                    break;
                }
            }
        }

        if (track == null || track.Frames.Length == 0)
            return new TextureRegion(sheet, new RectI(0, 0, sheet.Width, sheet.Height));

        int idx = track.SampleFrameIndex(timeSec, normalizedProgress);
        return new TextureRegion(sheet, track.Frames[idx]);
    }

    public static SpriteAtlasManifest? TryLoad(string jsonPath)
    {
        if (!File.Exists(jsonPath)) return null;
        try
        {
            using var doc = JsonDocument.Parse(File.ReadAllText(jsonPath));
            var root = doc.RootElement;
            if (!root.TryGetProperty("frame_layout", out var layout)) return null;

            int cw = layout.TryGetProperty("cellWidth", out var cwp) ? cwp.GetInt32() : 256;
            int ch = layout.TryGetProperty("cellHeight", out var chp) ? chp.GetInt32() : 256;
            var manifest = new SpriteAtlasManifest { CellWidth = cw, CellHeight = ch };

            var fpsMap = new Dictionary<string, (float Fps, bool Loop)>(StringComparer.OrdinalIgnoreCase);
            if (root.TryGetProperty("animation", out var anim) && anim.TryGetProperty("rows", out var animRows))
            {
                foreach (var prop in animRows.EnumerateObject())
                {
                    float fps = prop.Value.TryGetProperty("fps", out var fp) ? (float)fp.GetDouble() : 10f;
                    bool loop = !prop.Value.TryGetProperty("loop", out var lp) || lp.GetBoolean();
                    fpsMap[prop.Name] = (fps, loop);
                }
            }

            if (layout.TryGetProperty("rows", out var rows))
            {
                foreach (var prop in rows.EnumerateObject())
                {
                    var rects = new List<RectI>();
                    foreach (var item in prop.Value.EnumerateArray())
                    {
                        int x = item.GetProperty("x").GetInt32();
                        int y = item.GetProperty("y").GetInt32();
                        int w = item.GetProperty("w").GetInt32();
                        int h = item.GetProperty("h").GetInt32();
                        rects.Add(new RectI(x, y, w, h));
                    }

                    (float Fps, bool Loop) meta = fpsMap.TryGetValue(prop.Name, out var m) ? m : (10f, true);
                    manifest.Tracks[prop.Name] = new SpriteAtlasTrack
                    {
                        State = prop.Name,
                        Frames = rects.ToArray(),
                        Fps = meta.Fps,
                        Loop = meta.Loop
                    };
                }
            }

            return manifest.Tracks.Count > 0 ? manifest : null;
        }
        catch
        {
            return null;
        }
    }
}
