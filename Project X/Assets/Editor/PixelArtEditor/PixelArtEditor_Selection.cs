using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace PixelEditor
{
    public partial class PixelArtEditorWindow
    {
        #region Selection System
        private void HandleSelectionToolInput(Event e, Rect canvasArea, Vector2 localMouse)
        {
            // --- Right Click Context Menu ---
            if (e.type == EventType.MouseDown && e.button == 1 && canvasArea.Contains(e.mousePosition))
            {
                GenericMenu selMenu = new GenericMenu();
                if (hasSelection)
                {
                    selMenu.AddItem(new GUIContent(Tr("📋 Sao chép (Ctrl+C)", "📋 Copy (Ctrl+C)")), false, () => CopySelection());
                    selMenu.AddItem(new GUIContent(Tr("✂️ Cắt (Ctrl+X)", "✂️ Cut (Ctrl+X)")), false, () => CutSelection());
                    selMenu.AddItem(new GUIContent(Tr("📑 Nhân bản (Duplicate)", "📑 Duplicate")), false, () => DuplicateSelection());
                    selMenu.AddSeparator("");
                    if (isFloatingSelection)
                    {
                        selMenu.AddItem(new GUIContent(Tr("✅ Chốt vùng chọn (Enter)", "✅ Commit (Enter)")), false, () => CommitFloatingSelection());
                        selMenu.AddItem(new GUIContent(Tr("❌ Hủy thay đổi (Esc)", "❌ Cancel (Esc)")), false, () => CancelSelection());
                    }
                    else
                    {
                        selMenu.AddItem(new GUIContent(Tr("✋ Nâng pixel để di chuyển", "✋ Lift Pixels")), false, () => LiftSelectionPixels());
                        selMenu.AddItem(new GUIContent(Tr("❌ Bỏ chọn (Ctrl+D)", "❌ Deselect (Ctrl+D)")), false, () => { ClearSelectionState(); Repaint(); });
                    }
                    selMenu.AddItem(new GUIContent(Tr("🗑 Xóa nội dung (Del)", "🗑 Delete Content (Del)")), false, () => DeleteSelectionContent());
                }
                else
                {
                    selMenu.AddDisabledItem(new GUIContent(Tr("📋 Sao chép (Ctrl+C)", "📋 Copy (Ctrl+C)")));
                    selMenu.AddDisabledItem(new GUIContent(Tr("✂️ Cắt (Ctrl+X)", "✂️ Cut (Ctrl+X)")));
                }

                if (clipboardPixels != null && clipboardWidth > 0 && clipboardHeight > 0)
                {
                    selMenu.AddItem(new GUIContent(Tr("📥 Dán (Ctrl+V)", "📥 Paste (Ctrl+V)")), false, () => PasteSelection());
                }
                else
                {
                    selMenu.AddDisabledItem(new GUIContent(Tr("📥 Dán (Ctrl+V)", "📥 Paste (Ctrl+V)")));
                }

                selMenu.AddItem(new GUIContent(Tr("🔲 Chọn tất cả (Ctrl+A)", "🔲 Select All (Ctrl+A)")), false, () => SelectAllPixels());

                selMenu.ShowAsContext();
                e.Use();
                return;
            }

            // --- MouseDown ---
            if (e.type == EventType.MouseDown && e.button == 0 && canvasArea.Contains(e.mousePosition))
            {
                if (hasSelection && selectionBox.width > 0 && selectionBox.height > 0)
                {
                    float selCenterPX = selectionBox.x + floatingOffset.x + selectionBox.width * 0.5f;
                    float selCenterPY = selectionBox.y + floatingOffset.y + selectionBox.height * 0.5f;

                    float radians = selectionRotation * Mathf.Deg2Rad;
                    float cosA = Mathf.Cos(radians);
                    float sinA = Mathf.Sin(radians);
                    float halfW = selectionBox.width * 0.5f;
                    float halfH = selectionBox.height * 0.5f;

                    // 4 corners in pixel space
                    Vector2 c2Local = new Vector2(halfW, halfH);   // Top-Right
                    Vector2 c3Local = new Vector2(-halfW, halfH);  // Top-Left

                    Vector2 c2Screen = new Vector2(
                        panOffset.x + (selCenterPX + cosA * c2Local.x - sinA * c2Local.y) * zoomLevel,
                        panOffset.y + (canvasHeight - (selCenterPY + sinA * c2Local.x + cosA * c2Local.y)) * zoomLevel
                    );
                    Vector2 c3Screen = new Vector2(
                        panOffset.x + (selCenterPX + cosA * c3Local.x - sinA * c3Local.y) * zoomLevel,
                        panOffset.y + (canvasHeight - (selCenterPY + sinA * c3Local.x + cosA * c3Local.y)) * zoomLevel
                    );

                    Vector2 screenCenter = new Vector2(
                        panOffset.x + selCenterPX * zoomLevel,
                        panOffset.y + (canvasHeight - selCenterPY) * zoomLevel
                    );

                    // Rotation handle is 24px above the top-mid of the selection box
                    Vector2 topMidScreen = (c2Screen + c3Screen) * 0.5f;
                    Vector2 handleDir = (topMidScreen - screenCenter).normalized;
                    if (handleDir.sqrMagnitude < 0.001f) handleDir = new Vector2(0, -1);
                    Vector2 rotHandleScreen = topMidScreen + handleDir * 24f;

                    // 1. Check Rotation Handle click
                    if (Vector2.Distance(localMouse, rotHandleScreen) <= 16f)
                    {
                        if (!isFloatingSelection) LiftSelectionPixels();
                        selectionDragMode = SelectionDragMode.RotatingSelection;
                        selDragStartAngle = Mathf.Atan2(localMouse.y - screenCenter.y, localMouse.x - screenCenter.x) * Mathf.Rad2Deg;
                        selDragStartRotation = selectionRotation;
                        isDrawing = true;
                        e.Use();
                        return;
                    }

                    // 2. Check Center Move Handle click
                    if (Vector2.Distance(localMouse, screenCenter) <= 14f)
                    {
                        if (!isFloatingSelection) LiftSelectionPixels();
                        selectionDragMode = SelectionDragMode.MovingSelection;
                        selDragStartPixel = currentHoverPixel;
                        selDragStartOffset = floatingOffset;
                        isDrawing = true;
                        e.Use();
                        return;
                    }

                    // 3. If already floating, clicking anywhere inside moves it
                    if (isFloatingSelection && IsPointInsideSelection(currentHoverPixel))
                    {
                        selectionDragMode = SelectionDragMode.MovingSelection;
                        selDragStartPixel = currentHoverPixel;
                        selDragStartOffset = floatingOffset;
                        isDrawing = true;
                        e.Use();
                        return;
                    }

                    // 4. Click inside un-floated selection: Move marquee or Cut & Move
                    if (!isFloatingSelection && IsPointInSelectionBox(currentHoverPixel))
                    {
                        if (e.control || e.alt || e.command || selBehaviorMode == SelectionBehaviorMode.CutAndMove)
                        {
                            LiftSelectionPixels();
                            selectionDragMode = SelectionDragMode.MovingSelection;
                            selDragStartPixel = currentHoverPixel;
                            selDragStartOffset = floatingOffset;
                        }
                        else
                        {
                            selectionDragMode = SelectionDragMode.MovingMarquee;
                            selDragStartPixel = currentHoverPixel;
                            selDragStartOffset = new Vector2(selectionBox.x, selectionBox.y);
                        }
                        isDrawing = true;
                        e.Use();
                        return;
                    }

                    // If floating and clicked outside -> commit current floating selection
                    if (isFloatingSelection)
                    {
                        CommitFloatingSelection();
                    }
                }

                // If not dragging a handle or selection, start creating a brand new selection box!
                ClearSelectionState();
                selectionDragMode = SelectionDragMode.CreatingBox;
                strokeStartPixel = new Vector2Int(
                    Mathf.Clamp(currentHoverPixel.x, 0, canvasWidth - 1),
                    Mathf.Clamp(currentHoverPixel.y, 0, canvasHeight - 1)
                );
                isDrawing = true;
                e.Use();
                Repaint();
                return;
            }

            // --- MouseDrag ---
            if (e.type == EventType.MouseDrag && isDrawing)
            {
                if (selectionDragMode == SelectionDragMode.CreatingBox)
                {
                    e.Use();
                    Repaint();
                }
                else if (selectionDragMode == SelectionDragMode.MovingMarquee)
                {
                    Vector2Int delta = currentHoverPixel - selDragStartPixel;
                    int newX = Mathf.Clamp((int)selDragStartOffset.x + delta.x, 0, Mathf.Max(0, canvasWidth - selectionBox.width));
                    int newY = Mathf.Clamp((int)selDragStartOffset.y + delta.y, 0, Mathf.Max(0, canvasHeight - selectionBox.height));
                    selectionBox.x = newX;
                    selectionBox.y = newY;
                    e.Use();
                    Repaint();
                }
                else if (selectionDragMode == SelectionDragMode.MovingSelection && isFloatingSelection)
                {
                    Vector2Int delta = currentHoverPixel - selDragStartPixel;
                    floatingOffset = selDragStartOffset + new Vector2(delta.x, delta.y);
                    RebuildPreviewTexture();
                    e.Use();
                    Repaint();
                }
                else if (selectionDragMode == SelectionDragMode.RotatingSelection && isFloatingSelection)
                {
                    float selCenterPX = selectionBox.x + floatingOffset.x + selectionBox.width * 0.5f;
                    float selCenterPY = selectionBox.y + floatingOffset.y + selectionBox.height * 0.5f;
                    Vector2 centerScreen = new Vector2(
                        panOffset.x + selCenterPX * zoomLevel,
                        panOffset.y + (canvasHeight - selCenterPY) * zoomLevel
                    );

                    float currentAngle = Mathf.Atan2(localMouse.y - centerScreen.y, localMouse.x - centerScreen.x) * Mathf.Rad2Deg;
                    float angleDelta = currentAngle - selDragStartAngle;
                    selectionRotation = (selDragStartRotation + angleDelta) % 360f;
                    if (selectionRotation < 0f) selectionRotation += 360f;

                    RebuildPreviewTexture();
                    e.Use();
                    Repaint();
                }
                return;
            }

            // --- MouseUp ---
            if (e.type == EventType.MouseUp && isDrawing)
            {
                if (selectionDragMode == SelectionDragMode.CreatingBox)
                {
                    int clampedCurX = Mathf.Clamp(currentHoverPixel.x, 0, canvasWidth - 1);
                    int clampedCurY = Mathf.Clamp(currentHoverPixel.y, 0, canvasHeight - 1);

                    int x0 = Mathf.Min(strokeStartPixel.x, clampedCurX);
                    int y0 = Mathf.Min(strokeStartPixel.y, clampedCurY);
                    int x1 = Mathf.Max(strokeStartPixel.x, clampedCurX);
                    int y1 = Mathf.Max(strokeStartPixel.y, clampedCurY);

                    int selW = x1 - x0 + 1;
                    int selH = y1 - y0 + 1;

                    // If user merely clicked a single pixel without dragging, deselect
                    if (strokeStartPixel.x == clampedCurX && strokeStartPixel.y == clampedCurY)
                    {
                        ClearSelectionState();
                    }
                    else if (selW > 0 && selH > 0)
                    {
                        selectionBox = new RectInt(x0, y0, selW, selH);
                        hasSelection = true;
                        isFloatingSelection = false;
                        floatingOffset = Vector2.zero;
                        selectionRotation = 0f;
                        floatingPixels = null;
                    }
                }
                else if (selectionDragMode == SelectionDragMode.MovingMarquee)
                {
                    // Frame moved
                }

                selectionDragMode = SelectionDragMode.None;
                isDrawing = false;
                e.Use();
                Repaint();
            }
        }

        private bool IsPointInSelectionBox(Vector2Int p)
        {
            return p.x >= selectionBox.x && p.x < selectionBox.x + selectionBox.width &&
                   p.y >= selectionBox.y && p.y < selectionBox.y + selectionBox.height;
        }

        private bool IsPointInsideSelection(Vector2Int p)
        {
            if (!hasSelection || selectionBox.width <= 0 || selectionBox.height <= 0) return false;

            float selCenterPX = selectionBox.x + floatingOffset.x + selectionBox.width * 0.5f;
            float selCenterPY = selectionBox.y + floatingOffset.y + selectionBox.height * 0.5f;

            float dx = p.x - selCenterPX + 0.5f;
            float dy = p.y - selCenterPY + 0.5f;

            float radians = -selectionRotation * Mathf.Deg2Rad;
            float cosA = Mathf.Cos(radians);
            float sinA = Mathf.Sin(radians);

            float localX = cosA * dx + sinA * dy;
            float localY = -sinA * dx + cosA * dy;

            float halfW = selectionBox.width * 0.5f;
            float halfH = selectionBox.height * 0.5f;

            return localX >= -halfW && localX <= halfW && localY >= -halfH && localY <= halfH;
        }

        private void LiftSelectionPixels()
        {
            if (!hasSelection || selectionBox.width <= 0 || selectionBox.height <= 0) return;

            RecordUndo();

            int selW = selectionBox.width;
            int selH = selectionBox.height;
            floatingPixels = new Color32[selW * selH];
            var celPixels = CurrentActiveCelPixels;

            for (int ly = 0; ly < selH; ly++)
            {
                for (int lx = 0; lx < selW; lx++)
                {
                    int cx = selectionBox.x + lx;
                    int cy = selectionBox.y + ly;

                    if (cx >= 0 && cx < canvasWidth && cy >= 0 && cy < canvasHeight)
                    {
                        int celIdx = cy * canvasWidth + cx;
                        floatingPixels[ly * selW + lx] = celPixels[celIdx];
                        celPixels[celIdx] = new Color32(0, 0, 0, 0); // Clear original
                    }
                    else
                    {
                        floatingPixels[ly * selW + lx] = new Color32(0, 0, 0, 0);
                    }
                }
            }

            isFloatingSelection = true;
            floatingOffset = Vector2.zero;
            selectionRotation = 0f;
            RebuildPreviewTexture();
        }

        private Color32[] CompositeFloatingSelection(Color32[] basePixels)
        {
            Color32[] result = new Color32[basePixels.Length];
            Array.Copy(basePixels, result, basePixels.Length);

            if (floatingPixels == null || selectionBox.width <= 0 || selectionBox.height <= 0) return result;

            int selW = selectionBox.width;
            int selH = selectionBox.height;

            float pivotX = selectionBox.x + floatingOffset.x + selW * 0.5f;
            float pivotY = selectionBox.y + floatingOffset.y + selH * 0.5f;

            float radians = -selectionRotation * Mathf.Deg2Rad;
            float cosA = Mathf.Cos(radians);
            float sinA = Mathf.Sin(radians);

            int radius = Mathf.CeilToInt(Mathf.Sqrt(selW * selW + selH * selH) * 0.5f) + 2;
            int scanMinX = Mathf.Max(0, Mathf.FloorToInt(pivotX - radius));
            int scanMaxX = Mathf.Min(canvasWidth - 1, Mathf.CeilToInt(pivotX + radius));
            int scanMinY = Mathf.Max(0, Mathf.FloorToInt(pivotY - radius));
            int scanMaxY = Mathf.Min(canvasHeight - 1, Mathf.CeilToInt(pivotY + radius));

            float halfW = selW * 0.5f;
            float halfH = selH * 0.5f;

            for (int y = scanMinY; y <= scanMaxY; y++)
            {
                for (int x = scanMinX; x <= scanMaxX; x++)
                {
                    float dx = x - pivotX + 0.5f;
                    float dy = y - pivotY + 0.5f;

                    float srcX = cosA * dx + sinA * dy + halfW;
                    float srcY = -sinA * dx + cosA * dy + halfH;

                    int sx = Mathf.FloorToInt(srcX);
                    int sy = Mathf.FloorToInt(srcY);

                    if (sx >= 0 && sx < selW && sy >= 0 && sy < selH)
                    {
                        Color32 srcCol = floatingPixels[sy * selW + sx];
                        if (srcCol.a > 0)
                        {
                            int dstIdx = y * canvasWidth + x;
                            Color32 dstCol = result[dstIdx];

                            float srcA = srcCol.a / 255f;
                            float dstA = dstCol.a / 255f;
                            float outA = srcA + dstA * (1f - srcA);

                            if (outA > 0f)
                            {
                                float r = (srcCol.r * srcA + dstCol.r * dstA * (1f - srcA)) / outA;
                                float g = (srcCol.g * srcA + dstCol.g * dstA * (1f - srcA)) / outA;
                                float b = (srcCol.b * srcA + dstCol.b * dstA * (1f - srcA)) / outA;
                                result[dstIdx] = new Color32(
                                    (byte)Mathf.Clamp(Mathf.RoundToInt(r), 0, 255),
                                    (byte)Mathf.Clamp(Mathf.RoundToInt(g), 0, 255),
                                    (byte)Mathf.Clamp(Mathf.RoundToInt(b), 0, 255),
                                    (byte)Mathf.Clamp(Mathf.RoundToInt(outA * 255f), 0, 255)
                                );
                            }
                        }
                    }
                }
            }

            return result;
        }

        private void CommitFloatingSelection()
        {
            if (!hasSelection || !isFloatingSelection || floatingPixels == null)
            {
                ClearSelectionState();
                return;
            }

            var celPixels = CurrentActiveCelPixels;
            int selW = selectionBox.width;
            int selH = selectionBox.height;

            float pivotX = selectionBox.x + floatingOffset.x + selW * 0.5f;
            float pivotY = selectionBox.y + floatingOffset.y + selH * 0.5f;

            float radians = -selectionRotation * Mathf.Deg2Rad;
            float cosA = Mathf.Cos(radians);
            float sinA = Mathf.Sin(radians);

            int radius = Mathf.CeilToInt(Mathf.Sqrt(selW * selW + selH * selH) * 0.5f) + 2;
            int scanMinX = Mathf.Max(0, Mathf.FloorToInt(pivotX - radius));
            int scanMaxX = Mathf.Min(canvasWidth - 1, Mathf.CeilToInt(pivotX + radius));
            int scanMinY = Mathf.Max(0, Mathf.FloorToInt(pivotY - radius));
            int scanMaxY = Mathf.Min(canvasHeight - 1, Mathf.CeilToInt(pivotY + radius));

            float halfW = selW * 0.5f;
            float halfH = selH * 0.5f;

            for (int y = scanMinY; y <= scanMaxY; y++)
            {
                for (int x = scanMinX; x <= scanMaxX; x++)
                {
                    float dx = x - pivotX + 0.5f;
                    float dy = y - pivotY + 0.5f;

                    float srcX = cosA * dx + sinA * dy + halfW;
                    float srcY = -sinA * dx + cosA * dy + halfH;

                    int sx = Mathf.FloorToInt(srcX);
                    int sy = Mathf.FloorToInt(srcY);

                    if (sx >= 0 && sx < selW && sy >= 0 && sy < selH)
                    {
                        Color32 srcCol = floatingPixels[sy * selW + sx];
                        if (srcCol.a > 0)
                        {
                            int dstIdx = y * canvasWidth + x;
                            Color32 dstCol = celPixels[dstIdx];

                            float srcA = srcCol.a / 255f;
                            float dstA = dstCol.a / 255f;
                            float outA = srcA + dstA * (1f - srcA);

                            if (outA > 0f)
                            {
                                float r = (srcCol.r * srcA + dstCol.r * dstA * (1f - srcA)) / outA;
                                float g = (srcCol.g * srcA + dstCol.g * dstA * (1f - srcA)) / outA;
                                float b = (srcCol.b * srcA + dstCol.b * dstA * (1f - srcA)) / outA;
                                celPixels[dstIdx] = new Color32(
                                    (byte)Mathf.Clamp(Mathf.RoundToInt(r), 0, 255),
                                    (byte)Mathf.Clamp(Mathf.RoundToInt(g), 0, 255),
                                    (byte)Mathf.Clamp(Mathf.RoundToInt(b), 0, 255),
                                    (byte)Mathf.Clamp(Mathf.RoundToInt(outA * 255f), 0, 255)
                                );
                            }
                        }
                    }
                }
            }

            ClearSelectionState();
            RebuildPreviewTexture();
            Repaint();
        }

        private void CancelSelection()
        {
            if (hasSelection && isFloatingSelection && floatingPixels != null)
            {
                var celPixels = CurrentActiveCelPixels;
                int selW = selectionBox.width;
                int selH = selectionBox.height;

                for (int ly = 0; ly < selH; ly++)
                {
                    for (int lx = 0; lx < selW; lx++)
                    {
                        int cx = selectionBox.x + lx;
                        int cy = selectionBox.y + ly;

                        if (cx >= 0 && cx < canvasWidth && cy >= 0 && cy < canvasHeight)
                        {
                            Color32 srcCol = floatingPixels[ly * selW + lx];
                            if (srcCol.a > 0)
                            {
                                celPixels[cy * canvasWidth + cx] = srcCol;
                            }
                        }
                    }
                }
            }

            ClearSelectionState();
            RebuildPreviewTexture();
            Repaint();
        }

        private void ClearSelectionState()
        {
            hasSelection = false;
            isFloatingSelection = false;
            floatingPixels = null;
            floatingOffset = Vector2.zero;
            selectionRotation = 0f;
            selectionDragMode = SelectionDragMode.None;
            selectionBox = new RectInt(0, 0, 0, 0);
        }

        private void DeleteSelectionContent()
        {
            if (!hasSelection) return;

            if (isFloatingSelection)
            {
                ClearSelectionState();
                RebuildPreviewTexture();
                Repaint();
                return;
            }

            RecordUndo();
            var celPixels = CurrentActiveCelPixels;
            int selW = selectionBox.width;
            int selH = selectionBox.height;

            for (int ly = 0; ly < selH; ly++)
            {
                for (int lx = 0; lx < selW; lx++)
                {
                    int cx = selectionBox.x + lx;
                    int cy = selectionBox.y + ly;

                    if (cx >= 0 && cx < canvasWidth && cy >= 0 && cy < canvasHeight)
                    {
                        celPixels[cy * canvasWidth + cx] = new Color32(0, 0, 0, 0);
                    }
                }
            }

            ClearSelectionState();
            RebuildPreviewTexture();
            Repaint();
        }

        private void SelectAllPixels()
        {
            if (hasSelection && isFloatingSelection)
            {
                CommitFloatingSelection();
            }

            currentTool = PixelTool.Selection;
            selectionBox = new RectInt(0, 0, canvasWidth, canvasHeight);
            hasSelection = true;
            isFloatingSelection = false;
            floatingPixels = null;
            floatingOffset = Vector2.zero;
            selectionRotation = 0f;
            selectionDragMode = SelectionDragMode.None;
            Repaint();
        }

        private void CopySelection()
        {
            if (!hasSelection || selectionBox.width <= 0 || selectionBox.height <= 0)
            {
                ShowNotification(new GUIContent(Tr("Chưa chọn vùng để copy!", "No selection to copy!")));
                return;
            }

            clipboardWidth = selectionBox.width;
            clipboardHeight = selectionBox.height;
            clipboardPixels = new Color32[clipboardWidth * clipboardHeight];

            if (isFloatingSelection && floatingPixels != null)
            {
                Array.Copy(floatingPixels, clipboardPixels, floatingPixels.Length);
            }
            else
            {
                var celPixels = CurrentActiveCelPixels;
                for (int ly = 0; ly < clipboardHeight; ly++)
                {
                    for (int lx = 0; lx < clipboardWidth; lx++)
                    {
                        int cx = selectionBox.x + lx;
                        int cy = selectionBox.y + ly;
                        if (cx >= 0 && cx < canvasWidth && cy >= 0 && cy < canvasHeight)
                        {
                            clipboardPixels[ly * clipboardWidth + lx] = celPixels[cy * canvasWidth + cx];
                        }
                        else
                        {
                            clipboardPixels[ly * clipboardWidth + lx] = new Color32(0, 0, 0, 0);
                        }
                    }
                }
            }

            ShowNotification(new GUIContent(Tr($"Đã sao chép {clipboardWidth}x{clipboardHeight}px (Ctrl+C)", $"Copied {clipboardWidth}x{clipboardHeight}px (Ctrl+C)")));
        }

        private void CutSelection()
        {
            if (!hasSelection || selectionBox.width <= 0 || selectionBox.height <= 0) return;
            CopySelection();
            RecordUndo();
            DeleteSelectionContent();
            ShowNotification(new GUIContent(Tr("Đã cắt vùng chọn (Ctrl+X)", "Cut selection (Ctrl+X)")));
        }

        private void PasteSelection()
        {
            if (clipboardPixels == null || clipboardWidth <= 0 || clipboardHeight <= 0)
            {
                ShowNotification(new GUIContent(Tr("Clipboard trống!", "Clipboard is empty!")));
                return;
            }

            if (hasSelection && isFloatingSelection)
            {
                CommitFloatingSelection();
            }

            RecordUndo();
            currentTool = PixelTool.Selection;

            int pasteX = hasSelection ? selectionBox.x : Mathf.Clamp((canvasWidth - clipboardWidth) / 2, 0, canvasWidth - 1);
            int pasteY = hasSelection ? selectionBox.y : Mathf.Clamp((canvasHeight - clipboardHeight) / 2, 0, canvasHeight - 1);

            if (hasSelection && !isFloatingSelection && pasteX == selectionBox.x && pasteY == selectionBox.y)
            {
                pasteX = Mathf.Clamp(pasteX + 2, 0, Mathf.Max(0, canvasWidth - clipboardWidth));
                pasteY = Mathf.Clamp(pasteY - 2, 0, Mathf.Max(0, canvasHeight - clipboardHeight));
            }

            selectionBox = new RectInt(pasteX, pasteY, clipboardWidth, clipboardHeight);
            floatingPixels = new Color32[clipboardWidth * clipboardHeight];
            Array.Copy(clipboardPixels, floatingPixels, clipboardPixels.Length);

            isFloatingSelection = true;
            hasSelection = true;
            floatingOffset = Vector2.zero;
            selectionRotation = 0f;
            selectionDragMode = SelectionDragMode.None;

            RebuildPreviewTexture();
            Repaint();
            ShowNotification(new GUIContent(Tr($"Đã dán {clipboardWidth}x{clipboardHeight}px (Ctrl+V)", $"Pasted {clipboardWidth}x{clipboardHeight}px (Ctrl+V)")));
        }

        private void DuplicateSelection()
        {
            if (!hasSelection || selectionBox.width <= 0 || selectionBox.height <= 0) return;
            CopySelection();
            PasteSelection();
        }

        private void RotateSelectionBy(float degrees)
        {
            if (!hasSelection) return;
            if (!isFloatingSelection) LiftSelectionPixels();
            selectionRotation = (selectionRotation + degrees) % 360f;
            if (selectionRotation < 0f) selectionRotation += 360f;
            RebuildPreviewTexture();
            Repaint();
        }

        private void ShiftFloatingSelection(int dx, int dy)
        {
            if (!hasSelection) return;
            if (!isFloatingSelection) LiftSelectionPixels();
            floatingOffset += new Vector2(dx, dy);
            RebuildPreviewTexture();
            Repaint();
        }

        private void ShiftMarquee(int dx, int dy)
        {
            if (!hasSelection) return;
            int newX = Mathf.Clamp(selectionBox.x + dx, 0, Mathf.Max(0, canvasWidth - selectionBox.width));
            int newY = Mathf.Clamp(selectionBox.y + dy, 0, Mathf.Max(0, canvasHeight - selectionBox.height));
            selectionBox.x = newX;
            selectionBox.y = newY;
            Repaint();
        }
        #endregion

        #region Magic Wand Operations (Photoshop Style)
        private void HandleMagicWandInput(Event e, Rect canvasArea)
        {
            if (canvasArea.Contains(e.mousePosition))
            {
                if (e.type == EventType.MouseDown && (e.button == 0 || e.button == 1))
                {
                    ExecuteMagicWand(currentHoverPixel.x, currentHoverPixel.y, e.shift);
                    e.Use();
                }
            }
        }

        private void ExecuteMagicWand(int startX, int startY, bool forceGlobal)
        {
            if (startX < 0 || startX >= canvasWidth || startY < 0 || startY >= canvasHeight) return;

            // Check if active layer is locked or hidden
            if (currentLayerIndex >= 0 && currentLayerIndex < layers.Count)
            {
                if (layers[currentLayerIndex].isLocked || !layers[currentLayerIndex].isVisible)
                {
                    ShowNotification(new GUIContent(Tr("Layer đang bị khóa hoặc ẩn!", "Layer is locked or hidden!")));
                    return;
                }
            }

            Color32 targetColor = GetPixelRaw(startX, startY);
            bool contiguous = magicWandContiguous && !forceGlobal;
            var matchedIndices = new List<int>();

            if (contiguous)
            {
                var queue = new Queue<Vector2Int>();
                var visited = new bool[canvasWidth * canvasHeight];

                queue.Enqueue(new Vector2Int(startX, startY));
                visited[startY * canvasWidth + startX] = true;

                while (queue.Count > 0)
                {
                    var pt = queue.Dequeue();
                    matchedIndices.Add(pt.y * canvasWidth + pt.x);

                    CheckMagicWandNeighbor(pt.x + 1, pt.y, targetColor, visited, queue);
                    CheckMagicWandNeighbor(pt.x - 1, pt.y, targetColor, visited, queue);
                    CheckMagicWandNeighbor(pt.x, pt.y + 1, targetColor, visited, queue);
                    CheckMagicWandNeighbor(pt.x, pt.y - 1, targetColor, visited, queue);
                }
            }
            else
            {
                var celPixels = CurrentActiveCelPixels;
                for (int y = 0; y < canvasHeight; y++)
                {
                    for (int x = 0; x < canvasWidth; x++)
                    {
                        int idx = y * canvasWidth + x;
                        if (ColorMatchesTolerance(celPixels[idx], targetColor, magicWandTolerance))
                        {
                            matchedIndices.Add(idx);
                        }
                    }
                }
            }

            if (matchedIndices.Count == 0) return;

            if (magicWandMode == MagicWandActionMode.EraseDirectly)
            {
                RecordUndo();
                var celPixels = CurrentActiveCelPixels;
                for (int i = 0; i < matchedIndices.Count; i++)
                {
                    celPixels[matchedIndices[i]] = new Color32(0, 0, 0, 0);
                }
                RebuildPreviewTexture();
                Repaint();
                ShowNotification(new GUIContent(Tr($"🪄 Đã xóa {matchedIndices.Count} pixel cùng màu!", $"🪄 Erased {matchedIndices.Count} pixels!")));
            }
            else // CreateSelection
            {
                int minX = canvasWidth, maxX = -1, minY = canvasHeight, maxY = -1;
                for (int i = 0; i < matchedIndices.Count; i++)
                {
                    int idx = matchedIndices[i];
                    int x = idx % canvasWidth;
                    int y = idx / canvasWidth;
                    if (x < minX) minX = x;
                    if (x > maxX) maxX = x;
                    if (y < minY) minY = y;
                    if (y > maxY) maxY = y;
                }

                if (minX <= maxX && minY <= maxY)
                {
                    selectionBox = new RectInt(minX, minY, maxX - minX + 1, maxY - minY + 1);
                    hasSelection = true;
                    isFloatingSelection = false;
                    floatingPixels = null;
                    floatingOffset = Vector2.zero;
                    selectionRotation = 0f;
                    currentTool = PixelTool.Selection;
                    RebuildPreviewTexture();
                    Repaint();
                    ShowNotification(new GUIContent(Tr($"🪄 Đã tạo vùng chọn {selectionBox.width}x{selectionBox.height}px ({matchedIndices.Count} pixel)!", $"🪄 Selected {selectionBox.width}x{selectionBox.height}px!")));
                }
            }
        }

        private void CheckMagicWandNeighbor(int x, int y, Color32 targetColor, bool[] visited, Queue<Vector2Int> queue)
        {
            if (x < 0 || x >= canvasWidth || y < 0 || y >= canvasHeight) return;
            int idx = y * canvasWidth + x;
            if (visited[idx]) return;

            if (ColorMatchesTolerance(GetPixelRaw(x, y), targetColor, magicWandTolerance))
            {
                visited[idx] = true;
                queue.Enqueue(new Vector2Int(x, y));
            }
        }

        private bool ColorMatchesTolerance(Color32 c1, Color32 c2, float tolerance)
        {
            if (tolerance <= 0.001f)
            {
                return ColorsEqual(c1, c2);
            }

            float diffR = c1.r - c2.r;
            float diffG = c1.g - c2.g;
            float diffB = c1.b - c2.b;
            float diffA = c1.a - c2.a;

            float dist = Mathf.Sqrt(diffR * diffR + diffG * diffG + diffB * diffB + diffA * diffA);
            float distPercent = (dist / 510f) * 100f;
            return distPercent <= tolerance;
        }

        private void EraseColorGlobally(Color32 col)
        {
            RecordUndo();
            var cel = CurrentActiveCelPixels;
            int count = 0;
            for (int i = 0; i < cel.Length; i++)
            {
                if (ColorMatchesTolerance(cel[i], col, magicWandTolerance))
                {
                    cel[i] = new Color32(0, 0, 0, 0);
                    count++;
                }
            }
            RebuildPreviewTexture();
            Repaint();
            ShowNotification(new GUIContent(Tr($"🪄 Đã xóa {count} pixel!", $"🪄 Erased {count} pixels!")));
        }
        #endregion
    }
}
