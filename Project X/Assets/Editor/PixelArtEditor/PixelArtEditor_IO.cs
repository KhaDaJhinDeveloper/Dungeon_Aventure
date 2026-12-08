using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace PixelEditor
{
    public partial class PixelArtEditorWindow
    {
        #region Undo / Redo System
        private void RecordUndo()
        {
            var target = CurrentActiveCelPixels;
            if (target == null) return;
            var copy = new Color32[target.Length];
            Array.Copy(target, copy, target.Length);
            undoStack.Push(copy);
            if (undoStack.Count > MaxUndoSteps)
            {
                var list = new List<Color32[]>(undoStack);
                list.RemoveAt(0);
                undoStack.Clear();
                for (int i = list.Count - 1; i >= 0; i--) undoStack.Push(list[i]);
            }
            redoStack.Clear();
        }

        private void PerformUndo()
        {
            if (undoStack.Count == 0) return;
            var target = CurrentActiveCelPixels;
            var currentCopy = new Color32[target.Length];
            Array.Copy(target, currentCopy, target.Length);
            redoStack.Push(currentCopy);

            var popped = undoStack.Pop();
            Array.Copy(popped, target, popped.Length);
            curveStep = 0;
            RebuildPreviewTexture();
            Repaint();
        }

        private void PerformRedo()
        {
            if (redoStack.Count == 0) return;
            var target = CurrentActiveCelPixels;
            var currentCopy = new Color32[target.Length];
            Array.Copy(target, currentCopy, target.Length);
            undoStack.Push(currentCopy);

            var popped = redoStack.Pop();
            Array.Copy(popped, target, popped.Length);
            curveStep = 0;
            RebuildPreviewTexture();
            Repaint();
        }
        #endregion

        #region Keyboard Shortcuts & Palette Helpers
        private void HandleKeyboardShortcuts()
        {
            var e = Event.current;
            if (e.type == EventType.KeyDown)
            {
                // Escape: Cancel selection first, then cancel curve
                if (e.keyCode == KeyCode.Escape)
                {
                    if (hasSelection)
                    {
                        CancelSelection();
                        e.Use();
                        Repaint();
                        return;
                    }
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

                // Enter / Return: Commit floating selection
                if (e.keyCode == KeyCode.Return || e.keyCode == KeyCode.KeypadEnter)
                {
                    if (hasSelection && isFloatingSelection)
                    {
                        CommitFloatingSelection();
                        e.Use();
                        Repaint();
                        return;
                    }
                }

                // Shift + N -> New Layer
                if (e.shift && e.keyCode == KeyCode.N)
                {
                    AddNewLayer();
                    e.Use();
                    return;
                }

                // Alt Shortcuts
                if (e.alt)
                {
                    if (e.keyCode == KeyCode.N)
                    {
                        AddNewEmptyFrame();
                        e.Use();
                        return;
                    }
                    if (e.keyCode == KeyCode.D)
                    {
                        DuplicateFrame();
                        e.Use();
                        return;
                    }
                }

                // Delete: delete selection content if active, else delete frame
                if (e.keyCode == KeyCode.Delete)
                {
                    if (hasSelection && currentTool == PixelTool.Selection)
                    {
                        DeleteSelectionContent();
                        e.Use();
                        return;
                    }
                    DeleteCurrentFrame();
                    e.Use();
                    return;
                }

                if (e.control || e.command)
                {
                    if (e.keyCode == KeyCode.Z)
                    {
                        if (e.shift) PerformRedo();
                        else PerformUndo();
                        e.Use();
                    }
                    else if (e.keyCode == KeyCode.Y)
                    {
                        PerformRedo();
                        e.Use();
                    }
                    else if (e.keyCode == KeyCode.S)
                    {
                        SaveOverwrite();
                        e.Use();
                    }
                    else if (e.keyCode == KeyCode.A)
                    {
                        SelectAllPixels();
                        e.Use();
                        Repaint();
                    }
                    else if (e.keyCode == KeyCode.D)
                    {
                        if (hasSelection)
                        {
                            if (isFloatingSelection) CommitFloatingSelection();
                            else ClearSelectionState();
                            e.Use();
                            Repaint();
                        }
                    }
                    else if (e.keyCode == KeyCode.C)
                    {
                        CopySelection();
                        e.Use();
                    }
                    else if (e.keyCode == KeyCode.X)
                    {
                        CutSelection();
                        e.Use();
                    }
                    else if (e.keyCode == KeyCode.V)
                    {
                        PasteSelection();
                        e.Use();
                    }
                    else if (e.keyCode == KeyCode.J)
                    {
                        DuplicateSelection();
                        e.Use();
                    }
                }
                else
                {
                    switch (e.keyCode)
                    {
                        case KeyCode.Space:
                            isPlaying = !isPlaying;
                            lastAnimTick = EditorApplication.timeSinceStartup;
                            e.Use();
                            Repaint();
                            break;
                        case KeyCode.Comma:
                        case KeyCode.LeftBracket:
                            SwitchToFrame(currentFrameIndex - 1);
                            e.Use();
                            break;
                        case KeyCode.Period:
                        case KeyCode.RightBracket:
                            SwitchToFrame(currentFrameIndex + 1);
                            e.Use();
                            break;
                        case KeyCode.Home:
                            SwitchToFrame(0);
                            e.Use();
                            break;
                        case KeyCode.End:
                            SwitchToFrame(frames.Count - 1);
                            e.Use();
                            break;
                        case KeyCode.O:
                            onionSkinning = !onionSkinning;
                            if (onionSkinning) UpdateOnionSkinTextures();
                            e.Use();
                            Repaint();
                            break;
                        case KeyCode.S: currentTool = PixelTool.Selection; curveStep = 0; Repaint(); break;
                        case KeyCode.W: currentTool = PixelTool.MagicWand; curveStep = 0; Repaint(); break;
                        case KeyCode.P: currentTool = PixelTool.Pen; curveStep = 0; Repaint(); break;
                        case KeyCode.M: currentTool = PixelTool.MirrorPen; curveStep = 0; Repaint(); break;
                        case KeyCode.E: currentTool = PixelTool.Eraser; curveStep = 0; Repaint(); break;
                        case KeyCode.B: currentTool = PixelTool.PaintBucket; curveStep = 0; Repaint(); break;
                        case KeyCode.I: currentTool = PixelTool.ColorPicker; curveStep = 0; Repaint(); break;
                        case KeyCode.L: currentTool = PixelTool.Line; curveStep = 0; Repaint(); break;
                        case KeyCode.K: currentTool = PixelTool.Curve; curveStep = 0; Repaint(); break;
                        case KeyCode.R: currentTool = PixelTool.Rectangle; curveStep = 0; Repaint(); break;
                        case KeyCode.C: currentTool = PixelTool.Circle; curveStep = 0; Repaint(); break;
                        case KeyCode.U: currentTool = PixelTool.LightenDarken; curveStep = 0; Repaint(); break;
                        case KeyCode.X: SwapColors(); Repaint(); break;
                    }
                }
            }
        }

        private void SwapColors()
        {
            var tmp = primaryColor;
            primaryColor = secondaryColor;
            secondaryColor = tmp;
        }

        private bool ColorsMatch(Color a, Color b)
        {
            return Mathf.Abs(a.r - b.r) < 0.01f && Mathf.Abs(a.g - b.g) < 0.01f && Mathf.Abs(a.b - b.b) < 0.01f && Mathf.Abs(a.a - b.a) < 0.01f;
        }

        private void ResetDefaultPalette()
        {
            customPalette = new List<Color>()
            {
                Color.black, Color.white, new Color(0.2f, 0.2f, 0.2f), new Color(0.5f, 0.5f, 0.5f),
                new Color(0.85f, 0.85f, 0.85f), new Color(0.85f, 0.15f, 0.15f), new Color(1f, 0.45f, 0.45f),
                new Color(1f, 0.6f, 0f), new Color(1f, 0.92f, 0.05f), new Color(0.2f, 0.8f, 0.2f),
                new Color(0.08f, 0.48f, 0.15f), new Color(0.1f, 0.8f, 1f), new Color(0.15f, 0.4f, 0.95f),
                new Color(0.55f, 0.15f, 0.85f), new Color(0.95f, 0.35f, 0.75f), new Color(0.55f, 0.3f, 0.1f)
            };
        }

        private void ExtractPaletteFromCanvas(bool replaceExisting)
        {
            var uniqueColors = new List<Color>();
            var activePixels = CurrentActiveCelPixels;
            if (activePixels == null || activePixels.Length == 0) return;

            int addedCount = 0;
            for (int i = 0; i < activePixels.Length; i++)
            {
                Color32 c32 = activePixels[i];
                if (c32.a < 15) continue; // Skip transparent pixels

                Color c = c32;
                bool exists = false;
                for (int u = 0; u < uniqueColors.Count; u++)
                {
                    if (ColorsMatch(uniqueColors[u], c))
                    {
                        exists = true;
                        break;
                    }
                }
                if (!exists)
                {
                    uniqueColors.Add(c);
                }
            }

            if (uniqueColors.Count == 0)
            {
                ShowNotification(new GUIContent(Tr("Không tìm thấy màu nào trong sprite!", "No colors found in sprite!")));
                return;
            }

            if (replaceExisting)
            {
                customPalette.Clear();
                customPalette.AddRange(uniqueColors);
                addedCount = uniqueColors.Count;
            }
            else
            {
                for (int u = 0; u < uniqueColors.Count; u++)
                {
                    bool inPalette = false;
                    for (int p = 0; p < customPalette.Count; p++)
                    {
                        if (ColorsMatch(customPalette[p], uniqueColors[u]))
                        {
                            inPalette = true;
                            break;
                        }
                    }
                    if (!inPalette)
                    {
                        customPalette.Add(uniqueColors[u]);
                        addedCount++;
                    }
                }
            }

            ShowNotification(new GUIContent(Tr($"Đã trích xuất {addedCount} màu từ Sprite!", $"Extracted {addedCount} colors from Sprite!")));
            Repaint();
        }
        #endregion

        #region Transformations
        private void RebuildPreviewTexture()
        {
            if (previewTexture == null || previewTexture.width != canvasWidth || previewTexture.height != canvasHeight)
            {
                if (previewTexture != null) DestroyImmediate(previewTexture);
                previewTexture = new Texture2D(canvasWidth, canvasHeight, TextureFormat.RGBA32, false)
                {
                    filterMode = FilterMode.Point,
                    wrapMode = TextureWrapMode.Clamp
                };
            }

            if (frames.Count > 0 && currentFrameIndex >= 0 && currentFrameIndex < frames.Count)
            {
                var curFrame = frames[currentFrameIndex];
                Color32[] comp = curFrame.CompositePixels(canvasWidth, canvasHeight, layers);

                if (hasSelection && isFloatingSelection && floatingPixels != null && selectionBox.width > 0 && selectionBox.height > 0)
                {
                    comp = CompositeFloatingSelection(comp);
                }

                previewTexture.SetPixels32(comp);
                previewTexture.Apply();

                if (currentLayerIndex >= 0 && currentLayerIndex < curFrame.cels.Count)
                {
                    curFrame.cels[currentLayerIndex].UpdateThumbnail(canvasWidth, canvasHeight);
                }
                curFrame.UpdateCompositeThumbnail(canvasWidth, canvasHeight, layers);
            }

            UpdateOnionSkinTextures();
        }

        private void FlipHorizontal()
        {
            RecordUndo();
            var buf = CurrentActiveCelPixels;
            var newBuf = new Color32[buf.Length];
            for (int y = 0; y < canvasHeight; y++)
            {
                for (int x = 0; x < canvasWidth; x++)
                {
                    newBuf[y * canvasWidth + x] = buf[y * canvasWidth + (canvasWidth - 1 - x)];
                }
            }
            Array.Copy(newBuf, buf, buf.Length);
            RebuildPreviewTexture();
        }

        private void FlipVertical()
        {
            RecordUndo();
            var buf = CurrentActiveCelPixels;
            var newBuf = new Color32[buf.Length];
            for (int y = 0; y < canvasHeight; y++)
            {
                for (int x = 0; x < canvasWidth; x++)
                {
                    newBuf[y * canvasWidth + x] = buf[(canvasHeight - 1 - y) * canvasWidth + x];
                }
            }
            Array.Copy(newBuf, buf, buf.Length);
            RebuildPreviewTexture();
        }

        private void Rotate90CW()
        {
            RecordUndo();
            int newW = canvasHeight;
            int newH = canvasWidth;

            foreach (var f in frames)
            {
                foreach (var cel in f.cels)
                {
                    var oldBuf = cel.pixels;
                    var newBuf = new Color32[newW * newH];
                    for (int y = 0; y < canvasHeight; y++)
                    {
                        for (int x = 0; x < canvasWidth; x++)
                        {
                            int nx = y;
                            int ny = newH - 1 - x;
                            newBuf[ny * newW + nx] = oldBuf[y * canvasWidth + x];
                        }
                    }
                    cel.pixels = newBuf;
                    cel.UpdateThumbnail(newW, newH);
                }
            }

            canvasWidth = newW;
            canvasHeight = newH;
            newWidthInput = newW;
            newHeightInput = newH;
            RebuildPreviewTexture();
        }

        private void Rotate90CCW()
        {
            RecordUndo();
            int newW = canvasHeight;
            int newH = canvasWidth;

            foreach (var f in frames)
            {
                foreach (var cel in f.cels)
                {
                    var oldBuf = cel.pixels;
                    var newBuf = new Color32[newW * newH];
                    for (int y = 0; y < canvasHeight; y++)
                    {
                        for (int x = 0; x < canvasWidth; x++)
                        {
                            int nx = newW - 1 - y;
                            int ny = x;
                            newBuf[ny * newW + nx] = oldBuf[y * canvasWidth + x];
                        }
                    }
                    cel.pixels = newBuf;
                    cel.UpdateThumbnail(newW, newH);
                }
            }

            canvasWidth = newW;
            canvasHeight = newH;
            newWidthInput = newW;
            newHeightInput = newH;
            RebuildPreviewTexture();
        }

        private void ShiftCanvas(int dx, int dy)
        {
            RecordUndo();
            var buf = CurrentActiveCelPixels;
            var newBuf = new Color32[buf.Length];
            for (int y = 0; y < canvasHeight; y++)
            {
                for (int x = 0; x < canvasWidth; x++)
                {
                    int sx = (x - dx + canvasWidth) % canvasWidth;
                    int sy = (y - dy + canvasHeight) % canvasHeight;
                    newBuf[y * canvasWidth + x] = buf[sy * canvasWidth + sx];
                }
            }
            Array.Copy(newBuf, buf, buf.Length);
            RebuildPreviewTexture();
        }

        private void InvertColors()
        {
            RecordUndo();
            var buf = CurrentActiveCelPixels;
            for (int i = 0; i < buf.Length; i++)
            {
                var c = buf[i];
                if (c.a > 0)
                {
                    buf[i] = new Color32((byte)(255 - c.r), (byte)(255 - c.g), (byte)(255 - c.b), c.a);
                }
            }
            RebuildPreviewTexture();
        }
        #endregion

        #region File Load, Save & Export Sprite Sheet
        public void LoadFromTexture(Texture2D sourceTex)
        {
            if (sourceTex == null) return;

            string assetPath = AssetDatabase.GetAssetPath(sourceTex);
            targetAssetPath = assetPath;
            targetAsset = sourceTex;

            RenderTexture rt = RenderTexture.GetTemporary(sourceTex.width, sourceTex.height, 0, RenderTextureFormat.ARGB32);
            Graphics.Blit(sourceTex, rt);

            RenderTexture prevRt = RenderTexture.active;
            RenderTexture.active = rt;

            Texture2D readableCopy = new Texture2D(sourceTex.width, sourceTex.height, TextureFormat.RGBA32, false);
            readableCopy.ReadPixels(new Rect(0, 0, sourceTex.width, sourceTex.height), 0, 0);
            readableCopy.Apply();

            RenderTexture.active = prevRt;
            RenderTexture.ReleaseTemporary(rt);

            canvasWidth = readableCopy.width;
            canvasHeight = readableCopy.height;
            newWidthInput = canvasWidth;
            newHeightInput = canvasHeight;

            foreach (var f in frames) f.Dispose();
            frames.Clear();
            layers.Clear();

            layers.Add(new PixelLayer("Layer 1"));
            currentLayerIndex = 0;

            var f1 = new AnimationFrame(1, canvasWidth, canvasHeight);
            Array.Copy(readableCopy.GetPixels32(), f1.cels[0].pixels, f1.cels[0].pixels.Length);
            f1.cels[0].UpdateThumbnail(canvasWidth, canvasHeight);
            frames.Add(f1);

            currentFrameIndex = 0;
            playbackFrame = 0;
            curveStep = 0;

            DestroyImmediate(readableCopy);

            undoStack.Clear();
            redoStack.Clear();

            RebuildPreviewTexture();
            CenterCanvas();
            ExtractPaletteFromCanvas(false);
            Repaint();
        }

        public void SaveOverwrite()
        {
            if (string.IsNullOrEmpty(targetAssetPath) || !File.Exists(targetAssetPath))
            {
                SaveAsNewAsset();
                return;
            }

            try
            {
                byte[] pngData = previewTexture.EncodeToPNG();
                File.WriteAllBytes(targetAssetPath, pngData);
                AssetDatabase.ImportAsset(targetAssetPath, ImportAssetOptions.ForceUpdate);

                TextureImporter importer = AssetImporter.GetAtPath(targetAssetPath) as TextureImporter;
                if (importer != null)
                {
                    bool changed = false;
                    if (importer.filterMode != FilterMode.Point) { importer.filterMode = FilterMode.Point; changed = true; }
                    if (importer.textureCompression != TextureImporterCompression.Uncompressed) { importer.textureCompression = TextureImporterCompression.Uncompressed; changed = true; }
                    if (!importer.isReadable) { importer.isReadable = true; changed = true; }
                    if (changed) importer.SaveAndReimport();
                }

                EditorUtility.DisplayDialog(Tr("Lưu Thành Công", "Save Success"),
                    Tr($"Đã lưu thay đổi vào:\n{targetAssetPath}", $"Saved changes to:\n{targetAssetPath}"), "OK");
            }
            catch (Exception ex)
            {
                EditorUtility.DisplayDialog(Tr("Lỗi Khi Lưu", "Save Error"),
                    Tr($"Không thể lưu file: {ex.Message}", $"Failed to save: {ex.Message}"), "OK");
            }
        }

        public void SaveAsNewAsset()
        {
            string defaultDir = "Assets";
            if (!string.IsNullOrEmpty(targetAssetPath))
            {
                defaultDir = Path.GetDirectoryName(targetAssetPath);
            }

            string defaultName = string.IsNullOrEmpty(targetAssetPath) ? "NewPixelArt.png" : Path.GetFileNameWithoutExtension(targetAssetPath) + "_edited.png";
            string path = EditorUtility.SaveFilePanelInProject(
                Tr("Lưu Ảnh Pixel Art PNG", "Save Pixel Art As PNG"),
                defaultName,
                "png",
                Tr("Nhập tên tệp PNG để lưu:", "Please enter a file name to save the texture to:"),
                defaultDir);

            if (string.IsNullOrEmpty(path)) return;

            try
            {
                byte[] pngData = previewTexture.EncodeToPNG();
                File.WriteAllBytes(path, pngData);
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);

                TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer != null)
                {
                    importer.textureType = TextureImporterType.Sprite;
                    importer.spritePixelsPerUnit = Mathf.Max(canvasWidth, canvasHeight);
                    importer.filterMode = FilterMode.Point;
                    importer.textureCompression = TextureImporterCompression.Uncompressed;
                    importer.isReadable = true;
                    importer.SaveAndReimport();
                }

                targetAssetPath = path;
                targetAsset = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
                EditorUtility.DisplayDialog(Tr("Lưu Thành Công", "Save Success"),
                    Tr($"Đã tạo file pixel art mới tại:\n{path}", $"Created new pixel art asset at:\n{path}"), "OK");
            }
            catch (Exception ex)
            {
                EditorUtility.DisplayDialog(Tr("Lỗi Khi Lưu", "Save Error"),
                    Tr($"Không thể lưu file: {ex.Message}", $"Failed to save new file: {ex.Message}"), "OK");
            }
        }

        public void ExportSpriteSheet()
        {
            if (frames.Count == 0) return;

            string defaultDir = "Assets";
            if (!string.IsNullOrEmpty(targetAssetPath))
            {
                defaultDir = Path.GetDirectoryName(targetAssetPath);
            }

            string defaultName = string.IsNullOrEmpty(targetAssetPath) ? "SpriteSheet.png" : Path.GetFileNameWithoutExtension(targetAssetPath) + "_sheet.png";
            string path = EditorUtility.SaveFilePanelInProject(
                Tr("Xuất Sprite Sheet PNG", "Export Sprite Sheet PNG"),
                defaultName,
                "png",
                Tr("Nhập tên file Sprite Sheet:", "Enter Sprite Sheet file name:"),
                defaultDir);

            if (string.IsNullOrEmpty(path)) return;

            try
            {
                int totalFrames = frames.Count;
                int sheetWidth = canvasWidth * totalFrames;
                int sheetHeight = canvasHeight;

                Texture2D sheetTex = new Texture2D(sheetWidth, sheetHeight, TextureFormat.RGBA32, false);
                Color32[] sheetPixels = new Color32[sheetWidth * sheetHeight];

                for (int f = 0; f < totalFrames; f++)
                {
                    var fPixels = frames[f].CompositePixels(canvasWidth, canvasHeight, layers);
                    int xOffset = f * canvasWidth;

                    for (int y = 0; y < canvasHeight; y++)
                    {
                        for (int x = 0; x < canvasWidth; x++)
                        {
                            int sheetIdx = y * sheetWidth + (xOffset + x);
                            int frameIdx = y * canvasWidth + x;
                            sheetPixels[sheetIdx] = fPixels[frameIdx];
                        }
                    }
                }

                sheetTex.SetPixels32(sheetPixels);
                sheetTex.Apply();

                byte[] pngData = sheetTex.EncodeToPNG();
                DestroyImmediate(sheetTex);
                File.WriteAllBytes(path, pngData);
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);

                TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer != null)
                {
                    importer.textureType = TextureImporterType.Sprite;
                    importer.spriteImportMode = SpriteImportMode.Multiple;
                    importer.spritePixelsPerUnit = Mathf.Max(canvasWidth, canvasHeight);
                    importer.filterMode = FilterMode.Point;
                    importer.textureCompression = TextureImporterCompression.Uncompressed;
                    importer.isReadable = true;

                    var sheetMeta = new List<SpriteMetaData>();
                    for (int f = 0; f < totalFrames; f++)
                    {
                        var meta = new SpriteMetaData
                        {
                            name = $"{Path.GetFileNameWithoutExtension(path)}_{f}",
                            rect = new Rect(f * canvasWidth, 0, canvasWidth, canvasHeight),
                            alignment = (int)SpriteAlignment.Center,
                            pivot = new Vector2(0.5f, 0.5f)
                        };
                        sheetMeta.Add(meta);
                    }
                    importer.spritesheet = sheetMeta.ToArray();
                    importer.SaveAndReimport();
                }

                EditorUtility.DisplayDialog(Tr("Xuất Sprite Sheet Thành Công", "Export Sheet Success"),
                    Tr($"Đã xuất Sprite Sheet ({totalFrames} frames) tại:\n{path}\n(Tự động gộp các layer và cắt Sprite Multiple sẵn sàng cho Animator!)",
                       $"Exported Sprite Sheet ({totalFrames} frames) to:\n{path}"), "OK");
            }
            catch (Exception ex)
            {
                EditorUtility.DisplayDialog(Tr("Lỗi Xuất Sheet", "Export Error"),
                    Tr($"Không thể xuất Sprite Sheet: {ex.Message}", $"Failed to export sheet: {ex.Message}"), "OK");
            }
        }
        #endregion
    }
}
