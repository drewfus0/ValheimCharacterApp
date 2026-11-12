using System;
using Avalonia;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using ValheimCharacterApp.Models;

namespace ValheimCharacterApp.Services;

/// <summary>
/// High-performance renderer for Valheim's 2048x2048 fog-of-war exploration masks.
/// Generates a circular disc-shaped bitmap showing explored territories, cartography sharing,
/// world edge boundaries, and coordinate mapping for pins.
/// </summary>
public static class WorldMapRenderer
{
    public const float WorldRadiusMeters = 10500f; // WorldGenerator.waterEdge
    public const float PixelSize = 12f;            // Minimap.m_pixelSize
    public const float WorldRadiusPixels = WorldRadiusMeters / PixelSize; // 875 pixels
    public const int DefaultTextureSize = 2048;

    // BGRA8888 Color constants (uint literal 0xAARRGGBB on little-endian maps to B, G, R, A bytes)
    // Outside boundary: Fully transparent
    private const uint OutsideColor = 0x00000000;

    // Subtle golden rim at the edge of the world (Premultiplied: A=0xA0, R=0x88, G=0x58, B=0x30)
    private const uint WorldRimColor = 0xA055371E;

    // Unexplored Fog of War: Dark atmospheric Norse obsidian / charcoal (#131518)
    private const uint UnexploredFogColor = 0xFF131518;

    // Explored by Player: Warm illuminated parchment-gold (#D8A04D)
    // Priority: Always rendered on top of cartography table exploration
    private const uint ExploredOwnColor = 0xFFD8A04D;

    // Explored via Cartography Table (Shared): Runic cyan / sea blue (#3898D8)
    // Rendered as base layer underneath personal exploration
    private const uint ExploredOthersColor = 0xFF3898D8;

    /// <summary>
    /// Renders the fog-of-war exploration mask into an Avalonia WriteableBitmap.
    /// </summary>
    public static WriteableBitmap Render(WorldMapData map, bool includeOthers)
    {
        int size = map.TextureSize > 0 ? map.TextureSize : DefaultTextureSize;
        float center = size / 2f;
        float maxRadius = WorldRadiusPixels;
        float maxRadiusSq = maxRadius * maxRadius;
        float rimMinSq = (maxRadius - 2.5f) * (maxRadius - 2.5f);

        var bitmap = new WriteableBitmap(
            new PixelSize(size, size),
            new Vector(96, 96),
            PixelFormat.Bgra8888,
            AlphaFormat.Premul);

        byte[] explored = map.Explored;
        byte[] exploredOthers = map.ExploredOthers;
        bool hasOthers = includeOthers && exploredOthers != null && exploredOthers.Length > 0;

        using (var buffer = bitmap.Lock())
        {
            unsafe
            {
                uint* basePtr = (uint*)buffer.Address.ToPointer();
                int stride = buffer.RowBytes / 4;

                for (int y = 0; y < size; y++)
                {
                    // Valheim stores row 0 at the southern (-Z) edge; flip to image space (0 = top/North)
                    int imageRow = size - 1 - y;
                    uint* rowPtr = basePtr + (imageRow * stride);
                    int mapRowOffset = y * size;

                    float dy = y - center;
                    float dy2 = dy * dy;

                    if (dy2 > maxRadiusSq)
                    {
                        // Entire row is outside the world circle
                        for (int x = 0; x < size; x++)
                        {
                            rowPtr[x] = OutsideColor;
                        }
                        continue;
                    }

                    for (int x = 0; x < size; x++)
                    {
                        float dx = x - center;
                        float distSq = dx * dx + dy2;

                        if (distSq > maxRadiusSq)
                        {
                            rowPtr[x] = OutsideColor;
                        }
                        else if (distSq >= rimMinSq)
                        {
                            rowPtr[x] = WorldRimColor;
                        }
                        else
                        {
                            int idx = mapRowOffset + x;
                            if (explored != null && idx < explored.Length && explored[idx] != 0)
                            {
                                rowPtr[x] = ExploredOwnColor;
                            }
                            else if (hasOthers && exploredOthers != null && idx < exploredOthers.Length && exploredOthers[idx] != 0)
                            {
                                rowPtr[x] = ExploredOthersColor;
                            }
                            else
                            {
                                rowPtr[x] = UnexploredFogColor;
                            }
                        }
                    }
                }
            }
        }

        return bitmap;
    }

    /// <summary>
    /// Converts a 3D in-game world position (X, Y, Z) to normalized [0.0, 1.0] coordinates
    /// on the rendered map image (where 0,0 is Top-Left / North-West and 1,1 is Bottom-Right / South-East).
    /// </summary>
    public static (double NormX, double NormY) WorldToNormalized(float worldX, float worldZ, int textureSize = DefaultTextureSize)
    {
        float center = textureSize / 2f;
        // World to texture pixel coordinates
        float px = (worldX / PixelSize) + center;
        // Invert Z because image coordinate 0 is top (North, +Z)
        float py = (textureSize - 1) - ((worldZ / PixelSize) + center);

        double normX = Math.Clamp(px / textureSize, 0.0, 1.0);
        double normY = Math.Clamp(py / textureSize, 0.0, 1.0);
        return (normX, normY);
    }

    /// <summary>
    /// Converts a 3D in-game position to canvas pixel coordinates based on a square canvas display size.
    /// </summary>
    public static (double CanvasX, double CanvasY) WorldToCanvas(float worldX, float worldZ, double canvasSize, int textureSize = DefaultTextureSize)
    {
        var (normX, normY) = WorldToNormalized(worldX, worldZ, textureSize);
        return (normX * canvasSize, normY * canvasSize);
    }

    /// <summary>
    /// Converts normalized [0.0, 1.0] map coordinates back to 3D world coordinates (X, Z).
    /// </summary>
    public static (float WorldX, float WorldZ) NormalizedToWorld(double normX, double normY, int textureSize = DefaultTextureSize)
    {
        float center = textureSize / 2f;
        float px = (float)(normX * textureSize);
        float py = (float)(normY * textureSize);

        float worldX = (px - center) * PixelSize;
        float worldZ = ((textureSize - 1 - py) - center) * PixelSize;
        return (worldX, worldZ);
    }

    /// <summary>
    /// Converts canvas pixel coordinates of a square canvas back to 3D world coordinates (X, Z).
    /// </summary>
    public static (float WorldX, float WorldZ) CanvasToWorld(double canvasX, double canvasY, double canvasSize, int textureSize = DefaultTextureSize)
    {
        if (canvasSize <= 0) return (0f, 0f);
        double normX = Math.Clamp(canvasX / canvasSize, 0.0, 1.0);
        double normY = Math.Clamp(canvasY / canvasSize, 0.0, 1.0);
        return NormalizedToWorld(normX, normY, textureSize);
    }
}
