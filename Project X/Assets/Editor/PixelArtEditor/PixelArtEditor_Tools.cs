using System;
using System.Collections.Generic;
using UnityEngine;

namespace PixelEditor
{
    public partial class PixelArtEditorWindow
    {
        #region Canvas Input Handling
        private void HandleCanvasInput(Rect canvasArea)
        {
            Event e = Event.current;
            Vector2 localMouse = e.mousePosition - canvasArea.position;

            currentHoverPixel = ScreenToPixelCoords(localMouse);

            // Zooming
            if (e.type == EventType.ScrollWheel && canvasArea.Contains(e.mousePosition))
            {
                float zoomDelta = -e.delta.y * (zoomLevel > 10 ? 2f : 1f);
                float oldZoom = zoomLevel;
                zoomLevel = Mathf.Clamp(zoomLevel + zoomDelta, 1f, 64f);

                Vector2 mouseCanvasPos = localMouse - panOffset;
                panOffset -= mouseCanvasPos * (zoomLevel / oldZoom - 1f);

                e.Use();
                Repaint();
                return;
            }

            // Panning
            if (e.type == EventType.MouseDown && (e.button == 2 || (e.button == 0 && e.alt)))
            {
                isPanning = true;
                lastMousePanPos = e.mousePosition;
                e.Use();
                return;
            }

            if (e.type == EventType.MouseDrag && isPanning)
            {
                panOffset += e.mousePosition - lastMousePanPos;
                lastMousePanPos = e.mousePosition;
                e.Use();
                Repaint();
                return;
            }

            if (e.type == EventType.MouseUp && isPanning)
            {
                isPanning = false;
                e.Use();
                return;
            }

            // Check if active layer is locked or hidden
            if (currentLayerIndex >= 0 && currentLayerIndex < layers.Count)
            {
                if (layers[currentLayerIndex].isLocked || !layers[currentLayerIndex].isVisible)
                {
                    return; // Prevent drawing on locked/hidden layer
                }
            }

            // ======== Selection Tool Input ========
            if (currentTool == PixelTool.Selection)
            {
                HandleSelectionToolInput(e, canvasArea, localMouse);
                if (e.type == EventType.MouseMove) Repaint();
                return;
            }

            // ======== Magic Wand Tool Input ========
            if (currentTool == PixelTool.MagicWand)
            {
                HandleMagicWandInput(e, canvasArea);
                if (e.type == EventType.MouseMove) Repaint();
                return;
            }

            // Drawing Tools
            if (canvasArea.Contains(e.mousePosition))
            {
                if (currentTool == PixelTool.Curve)
                {
                    HandleCurveToolInput(e);
                    return;
                }

                if (e.type == EventType.MouseDown && (e.button == 0 || e.button == 1))
                {
                    Color drawCol = (e.button == 0) ? primaryColor : secondaryColor;
                    if (currentTool == PixelTool.Eraser) drawCol = new Color(0, 0, 0, 0);

                    if (currentTool == PixelTool.ColorPicker)
                    {
                        PickColorAt(currentHoverPixel, e.button == 0);
                        e.Use();
                        return;
                    }

                    if (currentTool == PixelTool.PaintBucket)
                    {
                        RecordUndo();
                        FloodFill(currentHoverPixel.x, currentHoverPixel.y, (Color32)drawCol);
                        RebuildPreviewTexture();
                        e.Use();
                        return;
                    }

                    RecordUndo();
                    isDrawing = true;
                    strokeStartPixel = currentHoverPixel;
                    lastDrawnPixel = currentHoverPixel;

                    if (IsDirectDrawTool(currentTool))
                    {
                        ApplyToolAt(currentHoverPixel, drawCol, e.button == 1 || e.shift);
                    }
                    else
                    {
                        CreateShapePreview(strokeStartPixel, currentHoverPixel, drawCol);
                    }

                    RebuildPreviewTexture();
                    e.Use();
                }
                else if (e.type == EventType.MouseDrag && isDrawing)
                {
                    Color drawCol = (e.button == 0) ? primaryColor : secondaryColor;
                    if (currentTool == PixelTool.Eraser) drawCol = new Color(0, 0, 0, 0);

                    if (IsDirectDrawTool(currentTool))
                    {
                        DrawLineContinuous(lastDrawnPixel, currentHoverPixel, drawCol, e.button == 1 || e.shift);
                        lastDrawnPixel = currentHoverPixel;
                        RebuildPreviewTexture();
                    }
                    else
                    {
                        CreateShapePreview(strokeStartPixel, currentHoverPixel, drawCol);
                    }

                    e.Use();
                    Repaint();
                }
                else if (e.type == EventType.MouseUp && isDrawing)
                {
                    Color drawCol = (e.button == 0) ? primaryColor : secondaryColor;
                    if (currentTool == PixelTool.Eraser) drawCol = new Color(0, 0, 0, 0);

                    if (!IsDirectDrawTool(currentTool))
                    {
                        CommitShape(strokeStartPixel, currentHoverPixel, drawCol);
                    }

                    isDrawing = false;
                    RebuildPreviewTexture();
                    e.Use();
                    Repaint();
                }
            }
            else
            {
                if (e.type == EventType.MouseUp && isDrawing)
                {
                    isDrawing = false;
                    RebuildPreviewTexture();
                }
            }

            if (e.type == EventType.MouseMove)
            {
                Repaint();
            }
        }

        private bool IsDirectDrawTool(PixelTool tool)
        {
            return tool == PixelTool.Pen || tool == PixelTool.MirrorPen || tool == PixelTool.Eraser || tool == PixelTool.LightenDarken;
        }
        #endregion

        #region Pixel Drawing & Brush Engine
        private void SetPixelRaw(int x, int y, Color32 color)
        {
            if (x < 0 || x >= canvasWidth || y < 0 || y >= canvasHeight) return;
            CurrentActiveCelPixels[y * canvasWidth + x] = color;
        }

        private Color32 GetPixelRaw(int x, int y)
        {
            if (x < 0 || x >= canvasWidth || y < 0 || y >= canvasHeight) return new Color32(0, 0, 0, 0);
            return CurrentActiveCelPixels[y * canvasWidth + x];
        }

        private void ApplyBrush(int cx, int cy, Color32 color)
        {
            int bHalf = brushSize / 2;
            for (int ox = -bHalf; ox < brushSize - bHalf; ox++)
            {
                for (int oy = -bHalf; oy < brushSize - bHalf; oy++)
                {
                    SetPixelRaw(cx + ox, cy + oy, color);
                }
            }
        }

        private void ApplyToolAt(Vector2Int p, Color drawCol, bool alternateMode)
        {
            if (currentTool == PixelTool.LightenDarken)
            {
                ApplyLightenDarken(p.x, p.y, alternateMode);
                return;
            }

            Color32 c = (Color32)drawCol;
            ApplyBrush(p.x, p.y, c);

            if (currentTool == PixelTool.MirrorPen)
            {
                if (mirrorHorizontal)
                {
                    int mx = canvasWidth - 1 - p.x;
                    ApplyBrush(mx, p.y, c);
                }
                if (mirrorVertical)
                {
                    int my = canvasHeight - 1 - p.y;
                    ApplyBrush(p.x, my, c);
                }
                if (mirrorHorizontal && mirrorVertical)
                {
                    int mx = canvasWidth - 1 - p.x;
                    int my = canvasHeight - 1 - p.y;
                    ApplyBrush(mx, my, c);
                }
            }
        }

        private void ApplyLightenDarken(int cx, int cy, bool darken)
        {
            int bHalf = brushSize / 2;
            for (int ox = -bHalf; ox < brushSize - bHalf; ox++)
            {
                for (int oy = -bHalf; oy < brushSize - bHalf; oy++)
                {
                    int px = cx + ox;
                    int py = cy + oy;
                    if (px < 0 || px >= canvasWidth || py < 0 || py >= canvasHeight) continue;

                    Color32 orig = GetPixelRaw(px, py);
                    if (orig.a == 0) continue;

                    float factor = darken ? (1f - lightenDarkenAmount) : (1f + lightenDarkenAmount);
                    byte r = (byte)Mathf.Clamp(Mathf.RoundToInt(orig.r * factor), 0, 255);
                    byte g = (byte)Mathf.Clamp(Mathf.RoundToInt(orig.g * factor), 0, 255);
                    byte b = (byte)Mathf.Clamp(Mathf.RoundToInt(orig.b * factor), 0, 255);

                    SetPixelRaw(px, py, new Color32(r, g, b, orig.a));
                }
            }
        }

        private void PickColorAt(Vector2Int p, bool setPrimary)
        {
            if (p.x < 0 || p.x >= canvasWidth || p.y < 0 || p.y >= canvasHeight) return;
            // Pick from composite texture
            Color32[] comp = frames[currentFrameIndex].CompositePixels(canvasWidth, canvasHeight, layers);
            Color32 c = comp[p.y * canvasWidth + p.x];
            if (setPrimary) primaryColor = c;
            else secondaryColor = c;
            Repaint();
        }

        private void DrawLineContinuous(Vector2Int from, Vector2Int to, Color drawCol, bool alternateMode)
        {
            int x0 = from.x;
            int y0 = from.y;
            int x1 = to.x;
            int y1 = to.y;

            int dx = Math.Abs(x1 - x0);
            int dy = Math.Abs(y1 - y0);
            int sx = x0 < x1 ? 1 : -1;
            int sy = y0 < y1 ? 1 : -1;
            int err = dx - dy;

            while (true)
            {
                ApplyToolAt(new Vector2Int(x0, y0), drawCol, alternateMode);
                if (x0 == x1 && y0 == y1) break;
                int e2 = 2 * err;
                if (e2 > -dy) { err -= dy; x0 += sx; }
                if (e2 < dx) { err += dx; y0 += sy; }
            }
        }

        private void FloodFill(int startX, int startY, Color32 newColor)
        {
            if (startX < 0 || startX >= canvasWidth || startY < 0 || startY >= canvasHeight) return;

            Color32 targetColor = GetPixelRaw(startX, startY);
            if (ColorsEqual(targetColor, newColor)) return;

            var queue = new Queue<Vector2Int>();
            var visited = new bool[canvasWidth * canvasHeight];

            queue.Enqueue(new Vector2Int(startX, startY));
            visited[startY * canvasWidth + startX] = true;

            while (queue.Count > 0)
            {
                var pt = queue.Dequeue();
                SetPixelRaw(pt.x, pt.y, newColor);

                CheckAndEnqueue(pt.x + 1, pt.y, targetColor, visited, queue);
                CheckAndEnqueue(pt.x - 1, pt.y, targetColor, visited, queue);
                CheckAndEnqueue(pt.x, pt.y + 1, targetColor, visited, queue);
                CheckAndEnqueue(pt.x, pt.y - 1, targetColor, visited, queue);
            }
        }

        private void CheckAndEnqueue(int x, int y, Color32 targetColor, bool[] visited, Queue<Vector2Int> queue)
        {
            if (x < 0 || x >= canvasWidth || y < 0 || y >= canvasHeight) return;
            int index = y * canvasWidth + x;
            if (visited[index]) return;

            if (ColorsEqual(GetPixelRaw(x, y), targetColor))
            {
                visited[index] = true;
                queue.Enqueue(new Vector2Int(x, y));
            }
        }

        private bool ColorsEqual(Color32 c1, Color32 c2)
        {
            return c1.r == c2.r && c1.g == c2.g && c1.b == c2.b && c1.a == c2.a;
        }
        #endregion

        #region Shapes (Bresenham & Bezier)
        private void CreateShapePreview(Vector2Int start, Vector2Int end, Color drawCol)
        {
            if (undoStack.Count > 0)
            {
                var baseBuf = undoStack.Peek();
                Array.Copy(baseBuf, CurrentActiveCelPixels, CurrentActiveCelPixels.Length);
            }

            CommitShape(start, end, drawCol);
            RebuildPreviewTexture();
        }

        private void CommitShape(Vector2Int start, Vector2Int end, Color drawCol)
        {
            Color32 c = (Color32)drawCol;
            switch (currentTool)
            {
                case PixelTool.Line:
                    DrawBresenhamLine(start.x, start.y, end.x, end.y, c);
                    break;
                case PixelTool.Rectangle:
                    DrawRectangle(start.x, start.y, end.x, end.y, c, false);
                    break;
                case PixelTool.FilledRectangle:
                    DrawRectangle(start.x, start.y, end.x, end.y, c, true);
                    break;
                case PixelTool.Circle:
                    DrawCircle(start.x, start.y, end.x, end.y, c, false);
                    break;
                case PixelTool.FilledCircle:
                    DrawCircle(start.x, start.y, end.x, end.y, c, true);
                    break;
            }
        }

        private void DrawBresenhamLine(int x0, int y0, int x1, int y1, Color32 col)
        {
            int dx = Math.Abs(x1 - x0);
            int dy = Math.Abs(y1 - y0);
            int sx = x0 < x1 ? 1 : -1;
            int sy = y0 < y1 ? 1 : -1;
            int err = dx - dy;

            while (true)
            {
                ApplyBrush(x0, y0, col);
                if (x0 == x1 && y0 == y1) break;
                int e2 = 2 * err;
                if (e2 > -dy) { err -= dy; x0 += sx; }
                if (e2 < dx) { err += dx; y0 += sy; }
            }
        }

        private void DrawCubicBezier(Vector2Int p0, Vector2Int p1, Vector2Int p2, Vector2Int p3, Color32 col)
        {
            float approxDist = Vector2.Distance(p0, p1) + Vector2.Distance(p1, p2) + Vector2.Distance(p2, p3);
            int steps = Mathf.Max(20, Mathf.CeilToInt(approxDist * 2.5f));

            Vector2Int prev = p0;
            for (int i = 0; i <= steps; i++)
            {
                float t = (float)i / steps;
                float u = 1f - t;
                float tt = t * t;
                float uu = u * u;
                float uuu = uu * u;
                float ttt = tt * t;

                Vector2 pt = uuu * (Vector2)p0 + 3f * uu * t * (Vector2)p1 + 3f * u * tt * (Vector2)p2 + ttt * (Vector2)p3;
                Vector2Int curr = new Vector2Int(Mathf.RoundToInt(pt.x), Mathf.RoundToInt(pt.y));

                DrawBresenhamLine(prev.x, prev.y, curr.x, curr.y, col);
                prev = curr;
            }
        }

        private void DrawRectangle(int x0, int y0, int x1, int y1, Color32 col, bool filled)
        {
            int minX = Mathf.Min(x0, x1);
            int maxX = Mathf.Max(x0, x1);
            int minY = Mathf.Min(y0, y1);
            int maxY = Mathf.Max(y0, y1);

            if (filled)
            {
                for (int y = minY; y <= maxY; y++)
                {
                    for (int x = minX; x <= maxX; x++)
                    {
                        ApplyBrush(x, y, col);
                    }
                }
            }
            else
            {
                for (int x = minX; x <= maxX; x++) { ApplyBrush(x, minY, col); ApplyBrush(x, maxY, col); }
                for (int y = minY; y <= maxY; y++) { ApplyBrush(minX, y, col); ApplyBrush(maxX, y, col); }
            }
        }

        private void DrawCircle(int x0, int y0, int x1, int y1, Color32 col, bool filled)
        {
            int cx = (x0 + x1) / 2;
            int cy = (y0 + y1) / 2;
            int rx = Math.Abs(x1 - x0) / 2;
            int ry = Math.Abs(y1 - y0) / 2;

            if (rx <= 0 && ry <= 0) { ApplyBrush(cx, cy, col); return; }

            int radius = Mathf.Max(rx, ry);

            if (filled)
            {
                for (int y = -radius; y <= radius; y++)
                {
                    for (int x = -radius; x <= radius; x++)
                    {
                        if (x * x + y * y <= radius * radius)
                        {
                            ApplyBrush(cx + x, cy + y, col);
                        }
                    }
                }
            }
            else
            {
                int x = radius;
                int y = 0;
                int err = 0;

                while (x >= y)
                {
                    ApplyBrush(cx + x, cy + y, col);
                    ApplyBrush(cx + y, cy + x, col);
                    ApplyBrush(cx - y, cy + x, col);
                    ApplyBrush(cx - x, cy + y, col);
                    ApplyBrush(cx - x, cy - y, col);
                    ApplyBrush(cx - y, cy - x, col);
                    ApplyBrush(cx + y, cy - x, col);
                    ApplyBrush(cx + x, cy - y, col);

                    if (err <= 0) { y += 1; err += 2 * y + 1; }
                    if (err > 0) { x -= 1; err -= 2 * x + 1; }
                }
            }
        }

        private void HandleCurveToolInput(Event e)
        {
            Color drawCol = (e.button == 0) ? primaryColor : secondaryColor;

            if (e.type == EventType.MouseDown && e.button == 1)
            {
                if (curveStep > 0)
                {
                    curveStep = 0;
                    if (undoStack.Count > 0)
                    {
                        var b = undoStack.Pop();
                        Array.Copy(b, CurrentActiveCelPixels, b.Length);
                        RebuildPreviewTexture();
                    }
                    e.Use();
                    Repaint();
                    return;
                }
            }

            if (e.type == EventType.MouseDown && e.button == 0)
            {
                if (curveStep == 0)
                {
                    RecordUndo();
                    curveP0 = currentHoverPixel;
                    curveP3 = currentHoverPixel;
                    curveP1 = curveP0;
                    curveP2 = curveP3;
                    isDrawing = true;
                }
                else if (curveStep == 1)
                {
                    curveP1 = currentHoverPixel;
                    curveP2 = currentHoverPixel;
                    isDrawing = true;
                }
                else if (curveStep == 2)
                {
                    curveP2 = currentHoverPixel;
                    isDrawing = true;
                }
                e.Use();
            }
            else if (e.type == EventType.MouseDrag && isDrawing)
            {
                if (curveStep == 0)
                {
                    curveP3 = currentHoverPixel;
                    curveP1 = curveP0;
                    curveP2 = curveP3;
                }
                else if (curveStep == 1)
                {
                    curveP1 = currentHoverPixel;
                    curveP2 = currentHoverPixel;
                }
                else if (curveStep == 2)
                {
                    curveP2 = currentHoverPixel;
                }

                if (undoStack.Count > 0)
                {
                    var baseBuf = undoStack.Peek();
                    Array.Copy(baseBuf, CurrentActiveCelPixels, CurrentActiveCelPixels.Length);
                }

                DrawCubicBezier(curveP0, curveP1, curveP2, curveP3, (Color32)drawCol);
                RebuildPreviewTexture();
                e.Use();
                Repaint();
            }
            else if (e.type == EventType.MouseUp && isDrawing)
            {
                isDrawing = false;
                if (curveStep == 0)
                {
                    curveP3 = currentHoverPixel;
                    curveP1 = curveP0;
                    curveP2 = curveP3;
                    curveStep = 1;
                }
                else if (curveStep == 1)
                {
                    curveP1 = currentHoverPixel;
                    curveStep = 2;
                }
                else if (curveStep == 2)
                {
                    curveP2 = currentHoverPixel;
                    if (undoStack.Count > 0)
                    {
                        var baseBuf = undoStack.Peek();
                        Array.Copy(baseBuf, CurrentActiveCelPixels, CurrentActiveCelPixels.Length);
                    }
                    DrawCubicBezier(curveP0, curveP1, curveP2, curveP3, (Color32)drawCol);
                    curveStep = 0;
                }

                RebuildPreviewTexture();
                e.Use();
                Repaint();
            }
        }
        #endregion
    }
}
