using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace MetalSlugCSharp.Engine;

/// <summary>
/// Smart Sprite Sheet Slicer built specifically to consume Nano Banana PNG/JPG sprite sheets.
/// 1. Flood-fills solid white backgrounds to transparent automatically if saved without alpha.
/// 2. Detects horizontal sprite rows and tight bounding rectangles for each frame automatically.
/// </summary>
public static class SpriteSheetSlicer
{
    public static Texture2D CleanBackgroundIfOpaque(GraphicsDevice gd, Texture2D source)
    {
        int w = source.Width;
        int h = source.Height;
        Color[] pixels = new Color[w * h];
        source.GetData(pixels);

        Color c0 = pixels[0];
        Color c1 = pixels[w - 1];
        Color c2 = pixels[(h - 1) * w];
        Color c3 = pixels[h * w - 1];

        bool hasTransparency = c0.A < 20 || c1.A < 20 || c2.A < 20 || c3.A < 20;
        if (hasTransparency)
            return source;

        bool isLightBg = IsNearWhite(c0) && IsNearWhite(c1);
        if (!isLightBg)
            return source;

        bool[] visited = new bool[w * h];
        Queue<int> queue = new();

        void TryEnqueue(int x, int y)
        {
            int idx = y * w + x;
            if (!visited[idx] && IsNearWhite(pixels[idx]))
            {
                visited[idx] = true;
                queue.Enqueue(idx);
            }
        }

        for (int x = 0; x < w; x++) { TryEnqueue(x, 0); TryEnqueue(x, h - 1); }
        for (int y = 0; y < h; y++) { TryEnqueue(0, y); TryEnqueue(w - 1, y); }

        while (queue.Count > 0)
        {
            int idx = queue.Dequeue();
            pixels[idx] = Color.Transparent;
            int x = idx % w;
            int y = idx / w;

            if (x > 0) TryEnqueue(x - 1, y);
            if (x < w - 1) TryEnqueue(x + 1, y);
            if (y > 0) TryEnqueue(x, y - 1);
            if (y < h - 1) TryEnqueue(x, y + 1);
        }

        Texture2D cleaned = new(gd, w, h);
        cleaned.SetData(pixels);
        return cleaned;
    }

    private static bool IsNearWhite(Color c) => c.R > 235 && c.G > 235 && c.B > 235;

    public static List<List<Rectangle>> SliceIntoRows(Texture2D sheet, int expectedRows = 0, int minFrameWidth = 14, int minRowHeight = 16)
    {
        int w = sheet.Width;
        int h = sheet.Height;
        Color[] pixels = new Color[w * h];
        sheet.GetData(pixels);

        bool[] rowHasPixels = new bool[h];
        for (int y = 0; y < h; y++)
        {
            int rowStart = y * w;
            for (int x = 0; x < w; x++)
            {
                if (pixels[rowStart + x].A > 28)
                {
                    rowHasPixels[y] = true;
                    break;
                }
            }
        }

        List<(int top, int bottom)> rowBands = new();
        int inBandStart = -1;
        for (int y = 0; y < h; y++)
        {
            if (rowHasPixels[y] && inBandStart == -1)
                inBandStart = y;
            else if (!rowHasPixels[y] && inBandStart != -1)
            {
                if (y - inBandStart >= minRowHeight)
                    rowBands.Add((inBandStart, y - 1));
                inBandStart = -1;
            }
        }
        if (inBandStart != -1 && h - inBandStart >= minRowHeight)
            rowBands.Add((inBandStart, h - 1));

        if (expectedRows > 0 && rowBands.Count == 0)
        {
            int rh = h / expectedRows;
            for (int r = 0; r < expectedRows; r++)
                rowBands.Add((r * rh, Math.Min(h - 1, (r + 1) * rh - 1)));
        }

        List<List<Rectangle>> result = new();
        foreach (var (top, bottom) in rowBands)
        {
            bool[] colHasPixels = new bool[w];
            for (int x = 0; x < w; x++)
            {
                for (int y = top; y <= bottom; y++)
                {
                    if (pixels[y * w + x].A > 28)
                    {
                        colHasPixels[x] = true;
                        break;
                    }
                }
            }

            const int gapBridge = 4;
            int gapCount = 0;
            bool inside = false;
            List<(int left, int right)> segments = new();
            int segStart = 0;

            for (int x = 0; x < w; x++)
            {
                if (colHasPixels[x])
                {
                    if (!inside) { segStart = x; inside = true; }
                    gapCount = 0;
                }
                else if (inside)
                {
                    gapCount++;
                    if (gapCount > gapBridge)
                    {
                        int segEnd = x - gapCount;
                        if (segEnd - segStart >= minFrameWidth)
                            segments.Add((segStart, segEnd));
                        inside = false;
                        gapCount = 0;
                    }
                }
            }
            if (inside)
            {
                int segEnd = w - 1 - gapCount;
                if (segEnd - segStart >= minFrameWidth)
                    segments.Add((segStart, segEnd));
            }

            List<Rectangle> rowFrames = new();
            foreach (var (left, right) in segments)
            {
                int minY = bottom, maxY = top;
                for (int y = top; y <= bottom; y++)
                {
                    for (int x = left; x <= right; x++)
                    {
                        if (pixels[y * w + x].A > 28)
                        {
                            if (y < minY) minY = y;
                            if (y > maxY) maxY = y;
                        }
                    }
                }
                if (maxY >= minY)
                    rowFrames.Add(new Rectangle(left, minY, right - left + 1, maxY - minY + 1));
            }

            if (rowFrames.Count > 0)
                result.Add(rowFrames);
        }

        return result;
    }
}
