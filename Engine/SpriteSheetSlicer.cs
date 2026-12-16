using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace MetalSlugCSharp.Engine;

/// <summary>
/// Smart Sprite Sheet Slicer built specifically to consume Nano Banana PNG/JPG/WebP sprite sheets.
/// 1. Flood-fills solid white backgrounds to transparent automatically if saved without alpha.
/// 2. Detects horizontal sprite rows (including valley-splitting when muzzle flashes overlap rows).
/// 3. Extracts tight bounding rectangles for each animation frame.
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
        if (hasTransparency)
            return;

        bool isLightBg = IsNearWhite(c0) && IsNearWhite(c1);
        if (!isLightBg)
            return;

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

    public static List<List<Rectangle>> SliceIntoRows(Color[] pixels, int w, int h, int expectedRows = 0, int minFrameWidth = 14, int minRowHeight = 16)
    {
        int[] rowCounts = new int[h];
        for (int y = 0; y < h; y++)
        {
            int rowStart = y * w;
            int count = 0;
            for (int x = 0; x < w; x++)
            {
                if (pixels[rowStart + x].A > 28)
                    count++;
            }
            rowCounts[y] = count;
        }

        List<(int top, int bottom)> rowBands = new();
        int inBandStart = -1;
        for (int y = 0; y < h; y++)
        {
            if (rowCounts[y] > 0 && inBandStart == -1)
                inBandStart = y;
            else if (rowCounts[y] == 0 && inBandStart != -1)
            {
                if (y - inBandStart >= minRowHeight)
                    rowBands.Add((inBandStart, y - 1));
                inBandStart = -1;
            }
        }
        if (inBandStart != -1 && h - inBandStart >= minRowHeight)
            rowBands.Add((inBandStart, h - 1));

        // Smart valley split: if two rows touched vertically (e.g. upward muzzle flash touching feet above),
        // split the tallest merged band at its minimum-density horizontal trough.
        while (expectedRows > 0 && rowBands.Count < expectedRows && rowBands.Count > 0)
        {
            int tallestIdx = 0;
            int tallestH = -1;
            for (int i = 0; i < rowBands.Count; i++)
            {
                int bh = rowBands[i].bottom - rowBands[i].top + 1;
                if (bh > tallestH) { tallestH = bh; tallestIdx = i; }
            }

            var (top, bottom) = rowBands[tallestIdx];
            int bandH = bottom - top + 1;
            if (bandH < minRowHeight * 2 + 4) break;

            int searchStart = top + (int)(bandH * 0.32f);
            int searchEnd = top + (int)(bandH * 0.68f);
            int splitY = (searchStart + searchEnd) / 2;
            int minDensity = int.MaxValue;
            for (int y = searchStart; y <= searchEnd; y++)
            {
                if (rowCounts[y] < minDensity)
                {
                    minDensity = rowCounts[y];
                    splitY = y;
                }
            }

            rowBands.RemoveAt(tallestIdx);
            rowBands.Insert(tallestIdx, (top, Math.Max(top, splitY - 1)));
            rowBands.Insert(tallestIdx + 1, (Math.Min(bottom, splitY + 1), bottom));
        }

        if (expectedRows > 0 && rowBands.Count == 0)
        {
            int rh = h / expectedRows;
            for (int r = 0; r < expectedRows; r++)
                rowBands.Add((r * rh, Math.Min(h - 1, (r + 1) * rh - 1)));
        }

        const int gapBridge = 3;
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
