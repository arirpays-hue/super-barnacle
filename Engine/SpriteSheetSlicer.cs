using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace MetalSlugCSharp.Engine;

/// <summary>
/// V5 High-Density Modular Sprite Sheet Slicer:
/// - Automatically cleans opaque white backgrounds to transparent.
/// - Slices dense 100+ model sheets into clean rows & individual tight sprite rects.
/// - Supports Sub-Cell vertical splitting for stacked modular vehicle parts (Tank treads/wheels, Heli rotors, Boss turrets/cores).
/// - Supports 3-Band Parallax Background slicing.
/// </summary>
public static class SpriteSheetSlicer
{
    public static void CleanBackgroundInPlace(Color[] pixels, int w, int h)
    {
        if (pixels.Length < w * h) return;

        Color c0 = pixels[0];
        Color c1 = pixels[w - 1];
        Color c2 = pixels[(h - 1) * w];
        Color c3 = pixels[h * w - 1];

        bool hasTransparency = c0.A < 20 || c1.A < 20 || c2.A < 20 || c3.A < 20;
        if (hasTransparency) return;

        bool isLightBg = IsNearWhite(c0) && IsNearWhite(c1);
        if (!isLightBg) return;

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
    }

    private static bool IsNearWhite(Color c) => c.R > 235 && c.G > 235 && c.B > 235;

    public static List<Rectangle> SliceParallaxBands(Color[] pixels, int w, int h)
    {
        int[] rowCounts = new int[h];
        for (int y = 0; y < h; y++)
        {
            int rowStart = y * w;
            int count = 0;
            for (int x = 0; x < w; x++)
                if (pixels[rowStart + x].A > 24) count++;
            rowCounts[y] = count;
        }

        List<Rectangle> bands = new();
        int start = -1;
        for (int y = 0; y < h; y++)
        {
            if (rowCounts[y] > 4 && start == -1) start = y;
            else if (rowCounts[y] <= 4 && start != -1)
            {
                if (y - start >= 40) bands.Add(new Rectangle(0, start, w, y - start));
                start = -1;
            }
        }
        if (start != -1 && h - start >= 40)
            bands.Add(new Rectangle(0, start, w, h - start));

        if (bands.Count < 3)
        {
            bands.Clear();
            int bh = h / 3;
            for (int i = 0; i < 3; i++)
                bands.Add(new Rectangle(0, i * bh, w, bh));
        }
        return bands;
    }

    public static List<List<Rectangle>> SliceIntoRows(Color[] pixels, int w, int h, int minFrameWidth = 10, int minRowHeight = 14)
    {
        int[] rowCounts = new int[h];
        for (int y = 0; y < h; y++)
        {
            int rowStart = y * w;
            int count = 0;
            for (int x = 0; x < w; x++)
                if (pixels[rowStart + x].A > 24) count++;
            rowCounts[y] = count;
        }

        List<(int top, int bottom)> rowBands = new();
        int inBandStart = -1;
        for (int y = 0; y < h; y++)
        {
            if (rowCounts[y] > 2 && inBandStart == -1)
                inBandStart = y;
            else if (rowCounts[y] <= 2 && inBandStart != -1)
            {
                if (y - inBandStart >= minRowHeight)
                    rowBands.Add((inBandStart, y - 1));
                inBandStart = -1;
            }
        }
        if (inBandStart != -1 && h - inBandStart >= minRowHeight)
            rowBands.Add((inBandStart, h - 1));

        const int gapBridge = 3;
        List<List<Rectangle>> result = new();
        foreach (var (top, bottom) in rowBands)
        {
            bool[] colHasPixels = new bool[w];
            for (int x = 0; x < w; x++)
            {
                for (int y = top; y <= bottom; y++)
                {
                    if (pixels[y * w + x].A > 24) { colHasPixels[x] = true; break; }
                }
            }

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
                        if (pixels[y * w + x].A > 24)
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

    /// <summary>
    /// Splits every cell in a row vertically into sub-parts when a column contains 2+ stacked modular parts
    /// (such as top/bottom tank treads, spinning helicopter rotors, or boss turrets/cores).
    /// </summary>
    public static List<List<List<Rectangle>>> SliceIntoSubCells(Color[] pixels, int w, int h, List<List<Rectangle>> rows)
    {
        List<List<List<Rectangle>>> result = new();
        foreach (var row in rows)
        {
            List<List<Rectangle>> rowCells = new();
            foreach (var cell in row)
            {
                List<Rectangle> subParts = new();
                int subStart = -1;
                int emptyStreak = 0;

                for (int y = cell.Top; y < cell.Bottom; y++)
                {
                    bool any = false;
                    int rowBase = y * w;
                    for (int x = cell.Left; x < cell.Right; x++)
                    {
                        if (pixels[rowBase + x].A > 24) { any = true; break; }
                    }

                    if (any)
                    {
                        if (subStart == -1) subStart = y;
                        emptyStreak = 0;
                    }
                    else if (subStart != -1)
                    {
                        emptyStreak++;
                        if (emptyStreak > 4)
                        {
                            int subEnd = y - emptyStreak;
                            if (subEnd - subStart >= 12)
                                subParts.Add(TightenHorizontal(pixels, w, cell.Left, cell.Right - 1, subStart, subEnd));
                            subStart = -1;
                            emptyStreak = 0;
                        }
                    }
                }
                if (subStart != -1)
                {
                    int subEnd = cell.Bottom - 1 - emptyStreak;
                    if (subEnd - subStart >= 12)
                        subParts.Add(TightenHorizontal(pixels, w, cell.Left, cell.Right - 1, subStart, subEnd));
                }

                if (subParts.Count == 0) subParts.Add(cell);
                rowCells.Add(subParts);
            }
            result.Add(rowCells);
        }
        return result;
    }

    private static Rectangle TightenHorizontal(Color[] pixels, int w, int left, int right, int top, int bottom)
    {
        int minX = right, maxX = left;
        for (int y = top; y <= bottom; y++)
        {
            int rowBase = y * w;
            for (int x = left; x <= right; x++)
            {
                if (pixels[rowBase + x].A > 24)
                {
                    if (x < minX) minX = x;
                    if (x > maxX) maxX = x;
                }
            }
        }
        if (maxX < minX) return new Rectangle(left, top, right - left + 1, bottom - top + 1);
        return new Rectangle(minX, top, maxX - minX + 1, bottom - top + 1);
    }
}
