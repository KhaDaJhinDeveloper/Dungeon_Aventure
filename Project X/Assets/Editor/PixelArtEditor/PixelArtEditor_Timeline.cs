using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace PixelEditor
{
    public partial class PixelArtEditorWindow
    {
        #region Aseprite Timeline & Track GUI
        private void DrawAsepriteTimeline(float height)
        {
            EditorGUILayout.BeginVertical(EditorStyles.helpBox, GUILayout.Height(height), GUILayout.MinHeight(120));

            // 1. Aseprite Control Bar
            DrawAsepriteControlBar();

            // 2. Aseprite Grid Track (Layers Column on Left, Frames Matrix on Right)
            DrawAsepriteMultiLayerTrack();

            EditorGUILayout.EndVertical();
        }

        private void DrawAsepriteControlBar()
        {
            EditorGUILayout.BeginHorizontal(EditorStyles.toolbar, GUILayout.Height(24));

            // Play / Stop Button
            GUI.backgroundColor = isPlaying ? new Color(1f, 0.4f, 0.4f) : new Color(0.4f, 0.9f, 0.5f);
            string playIconName = isPlaying ? "d_PauseButton" : "d_PlayButton";
            GUIContent playBtnContent = new GUIContent(isPlaying ? Tr("⏹ Dừng", "⏹ Stop") : Tr("▶ Phát", "▶ Play"),
                SafeGetIcon(playIconName, isPlaying ? "PauseButton" : "PlayButton"), Tr("Phát/dừng animation (Phím Space)", "Play/stop animation (Space)"));
            if (GUILayout.Button(playBtnContent, EditorStyles.toolbarButton, GUILayout.Width(75)))
            {
                isPlaying = !isPlaying;
                lastAnimTick = EditorApplication.timeSinceStartup;
            }
            GUI.backgroundColor = Color.white;

            // Navigation Track Buttons
            if (GUILayout.Button(new GUIContent("⏮", Tr("Đến Frame đầu tiên (Home)", "Go to First Frame (Home)")), EditorStyles.toolbarButton, GUILayout.Width(24))) SwitchToFrame(0);
            if (GUILayout.Button(new GUIContent("◀", Tr("Frame trước (,)", "Previous Frame (,)")), EditorStyles.toolbarButton, GUILayout.Width(24))) SwitchToFrame(currentFrameIndex - 1);
            if (GUILayout.Button(new GUIContent("▶", Tr("Frame kế tiếp (.)", "Next Frame (.)")), EditorStyles.toolbarButton, GUILayout.Width(24))) SwitchToFrame(currentFrameIndex + 1);
            if (GUILayout.Button(new GUIContent("⏭", Tr("Đến Frame cuối cùng (End)", "Go to Last Frame (End)")), EditorStyles.toolbarButton, GUILayout.Width(24))) SwitchToFrame(frames.Count - 1);

            // Loop Toggle
            isLooping = GUILayout.Toggle(isLooping, new GUIContent("🔁", Tr("Lặp lại Animation", "Loop Animation")), EditorStyles.toolbarButton, GUILayout.Width(28));

            GUILayout.Space(6);

            // Onion Skinning Toggle
            GUI.backgroundColor = onionSkinning ? new Color(0.4f, 0.8f, 1f) : Color.white;
            onionSkinning = GUILayout.Toggle(onionSkinning, new GUIContent(Tr("🧅 Onion Skin", "🧅 Onion Skin"), Tr("Bật/tắt hiển thị bóng mờ Frame trước/sau (Phím O)", "Toggle Onion Skinning (Key O)")), EditorStyles.toolbarButton, GUILayout.Width(95));
            GUI.backgroundColor = Color.white;
            if (onionSkinning) UpdateOnionSkinTextures();

            GUILayout.Space(6);

            // FPS Settings
            GUILayout.Label(Tr("FPS:", "FPS:"), EditorStyles.miniLabel, GUILayout.Width(28));
            globalFps = EditorGUILayout.Slider(globalFps, 1f, 30f, GUILayout.Width(80));
            GUILayout.Label($"{Mathf.RoundToInt(globalFps)}", EditorStyles.miniBoldLabel, GUILayout.Width(18));

            GUILayout.FlexibleSpace();

            // Layer Management Buttons
            GUIContent addLayerContent = new GUIContent(Tr("+ Layer (Shift+N)", "+ Layer (Shift+N)"), SafeGetIcon("d_Toolbar Plus", "Toolbar Plus"), Tr("Thêm một layer mới", "Add new layer"));
            if (GUILayout.Button(addLayerContent, EditorStyles.toolbarButton, GUILayout.Width(115)))
            {
                AddNewLayer();
            }

            // Frame Management Buttons
            GUIContent addFrameContent = new GUIContent(Tr("+ Frame (Alt+N)", "+ Frame (Alt+N)"), SafeGetIcon("CreateAddNew", "d_CreateAddNew"), Tr("Thêm frame mới trống (Alt+N)", "Add empty frame (Alt+N)"));
            if (GUILayout.Button(addFrameContent, EditorStyles.toolbarButton, GUILayout.Width(110)))
            {
                AddNewEmptyFrame();
            }

            GUIContent dupFrameContent = new GUIContent(Tr("📋 (Alt+D)", "📋 (Alt+D)"), SafeGetIcon("d_TreeEditor.Duplicate", "TreeEditor.Duplicate"), Tr("Nhân bản frame đang chọn (Alt+D)", "Duplicate current frame (Alt+D)"));
            if (GUILayout.Button(dupFrameContent, EditorStyles.toolbarButton, GUILayout.Width(80)))
            {
                DuplicateFrame();
            }

            GUI.backgroundColor = new Color(1f, 0.6f, 0.6f);
            GUIContent delFrameContent = new GUIContent(Tr("🗑️ (Del)", "🗑️ (Del)"), SafeGetIcon("d_TreeEditor.Trash", "TreeEditor.Trash"), Tr("Xóa frame đang chọn", "Delete current frame"));
            if (GUILayout.Button(delFrameContent, EditorStyles.toolbarButton, GUILayout.Width(65)))
            {
                DeleteCurrentFrame();
            }
            GUI.backgroundColor = Color.white;

            EditorGUILayout.EndHorizontal();
        }

        private void DrawAsepriteMultiLayerTrack()
        {
            const float layerColWidth = 145f;
            const float celWidth = 46f;
            const float headerHeight = 22f;
            const float rowHeight = 30f;

            timelineScroll = EditorGUILayout.BeginScrollView(timelineScroll, GUILayout.ExpandHeight(true));
            EditorGUILayout.BeginHorizontal();

            // ================= 1. LEFT COLUMN: LAYERS LIST =================
            EditorGUILayout.BeginVertical(GUILayout.Width(layerColWidth));

            // Layer Title Box
            Rect layerHeaderRect = GUILayoutUtility.GetRect(layerColWidth, headerHeight);
            EditorGUI.DrawRect(layerHeaderRect, new Color(0.16f, 0.17f, 0.2f, 1f));
            Handles.DrawSolidRectangleWithOutline(layerHeaderRect, Color.clear, new Color(0.1f, 0.1f, 0.12f, 1f));

            Rect lTitleRect = new Rect(layerHeaderRect.x + 4, layerHeaderRect.y + 2, 80, 18);
            GUI.Label(lTitleRect, Tr("LỚP (LAYERS)", "LAYERS"), EditorStyles.miniBoldLabel);

            // Quick Add Layer button inside header
            Rect addLBtnRect = new Rect(layerHeaderRect.x + layerColWidth - 24, layerHeaderRect.y + 2, 20, 18);
            if (GUI.Button(addLBtnRect, "+", EditorStyles.miniButton))
            {
                AddNewLayer();
            }

            // Draw Layers from Top Layer (index N-1) to Bottom Layer (index 0) - Aseprite / Photoshop style
            for (int l = layers.Count - 1; l >= 0; l--)
            {
                int layerIdx = l;
                bool isLayerSelected = (currentLayerIndex == layerIdx);
                var layerObj = layers[layerIdx];

                Rect layerRowRect = GUILayoutUtility.GetRect(layerColWidth, rowHeight);
                Color rowBg = isLayerSelected ? new Color(0.25f, 0.32f, 0.45f, 1f) : new Color(0.18f, 0.2f, 0.24f, 1f);
                EditorGUI.DrawRect(layerRowRect, rowBg);
                Handles.DrawSolidRectangleWithOutline(layerRowRect, Color.clear, new Color(0.1f, 0.1f, 0.12f, 1f));

                // Visibility Eye toggle
                Rect eyeRect = new Rect(layerRowRect.x + 3, layerRowRect.y + 5, 20, 20);
                string eyeIcon = layerObj.isVisible ? "👁️" : "⎯";
                if (GUI.Button(eyeRect, new GUIContent(eyeIcon, Tr("Bật/tắt hiển thị layer này", "Toggle visibility")), EditorStyles.label))
                {
                    layerObj.isVisible = !layerObj.isVisible;
                    RebuildPreviewTexture();
                }

                // Lock toggle
                Rect lockRect = new Rect(layerRowRect.x + 23, layerRowRect.y + 5, 20, 20);
                string lockIcon = layerObj.isLocked ? "🔒" : "🔓";
                if (GUI.Button(lockRect, new GUIContent(lockIcon, Tr("Khóa/mở khóa chỉnh sửa layer", "Lock/unlock layer")), EditorStyles.label))
                {
                    layerObj.isLocked = !layerObj.isLocked;
                }

                // Layer Name (Click to select)
                Rect nameRect = new Rect(layerRowRect.x + 44, layerRowRect.y + 6, layerColWidth - 48, 20);
                GUI.Label(nameRect, layerObj.name, isLayerSelected ? EditorStyles.boldLabel : EditorStyles.label);

                // Right click on Layer opens Context Menu
                if (Event.current.type == EventType.MouseDown && layerRowRect.Contains(Event.current.mousePosition))
                {
                    if (Event.current.button == 0)
                    {
                        currentLayerIndex = layerIdx;
                        undoStack.Clear();
                        redoStack.Clear();
                        Repaint();
                    }
                    else if (Event.current.button == 1)
                    {
                        ShowLayerContextMenu(layerIdx);
                        Event.current.Use();
                    }
                }
            }

            EditorGUILayout.EndVertical();

            // ================= 2. RIGHT COLUMNS: FRAME NUMBERS & CELS MATRIX =================
            for (int f = 0; f < frames.Count; f++)
            {
                int frameIdx = f;
                bool isFrameSelected = (currentFrameIndex == frameIdx);
                bool isPlaybackActive = (isPlaying && playbackFrame == frameIdx);
                var curFrame = frames[frameIdx];

                EditorGUILayout.BeginVertical(GUILayout.Width(celWidth));

                // --- 1. Frame Header Cell ---
                Rect fHeaderRect = GUILayoutUtility.GetRect(celWidth, headerHeight);
                Color headerBg = isPlaybackActive
                    ? new Color(0.9f, 0.3f, 0.3f, 1f)
                    : (isFrameSelected ? new Color(0.85f, 0.55f, 0.2f, 1f) : new Color(0.22f, 0.24f, 0.28f, 1f));

                EditorGUI.DrawRect(fHeaderRect, headerBg);
                Handles.DrawSolidRectangleWithOutline(fHeaderRect, Color.clear, new Color(0.1f, 0.1f, 0.12f, 1f));

                GUIStyle numStyle = (isFrameSelected || isPlaybackActive) ? asepriteActiveHeaderStyle : asepriteHeaderStyle;
                GUI.Label(fHeaderRect, $"{frameIdx + 1}", numStyle);

                // Click Header to Switch Frame
                if (Event.current.type == EventType.MouseDown && fHeaderRect.Contains(Event.current.mousePosition))
                {
                    if (Event.current.button == 0)
                    {
                        SwitchToFrame(frameIdx);
                        Event.current.Use();
                    }
                    else if (Event.current.button == 1)
                    {
                        ShowFrameContextMenu(frameIdx);
                        Event.current.Use();
                    }
                }

                // --- 2. Cels for each Layer (Top to Bottom) ---
                for (int l = layers.Count - 1; l >= 0; l--)
                {
                    int layerIdx = l;
                    bool isCelActive = (isFrameSelected && currentLayerIndex == layerIdx);

                    while (curFrame.cels.Count <= layerIdx)
                    {
                        curFrame.cels.Add(new LayerCel(canvasWidth, canvasHeight));
                    }
                    var cel = curFrame.cels[layerIdx];

                    Rect celRect = GUILayoutUtility.GetRect(celWidth, rowHeight);
                    Color celBg = isCelActive ? new Color(0.3f, 0.38f, 0.52f, 1f) : new Color(0.16f, 0.18f, 0.22f, 1f);
                    EditorGUI.DrawRect(celRect, celBg);

                    // Cel thumbnail
                    if (cel.thumbnail != null)
                    {
                        Rect thumbRect = new Rect(celRect.x + 3, celRect.y + 2, celWidth - 6, rowHeight - 4);
                        if (checkerTexture != null) GUI.DrawTexture(thumbRect, checkerTexture, ScaleMode.StretchToFill);
                        GUI.DrawTexture(thumbRect, cel.thumbnail, ScaleMode.ScaleToFit, true);
                    }

                    // Content Dot indicator
                    bool hasContent = cel.HasContent();
                    Rect dotRect = new Rect(celRect.x + (celWidth - 6) * 0.5f, celRect.y + rowHeight - 8, 6, 6);
                    if (hasContent)
                    {
                        EditorGUI.DrawRect(dotRect, new Color(1f, 1f, 1f, 0.9f));
                    }
                    else
                    {
                        Handles.DrawSolidRectangleWithOutline(dotRect, Color.clear, new Color(0.5f, 0.5f, 0.5f, 0.5f));
                    }

                    // Cel Outline
                    Color borderCol = isCelActive ? Color.yellow : new Color(0.1f, 0.1f, 0.12f, 1f);
                    Handles.DrawSolidRectangleWithOutline(celRect, Color.clear, borderCol);

                    // Click Cel to Select BOTH Frame and Layer!
                    if (Event.current.type == EventType.MouseDown && celRect.Contains(Event.current.mousePosition))
                    {
                        if (Event.current.button == 0)
                        {
                            currentFrameIndex = frameIdx;
                            currentLayerIndex = layerIdx;
                            playbackFrame = frameIdx;
                            undoStack.Clear();
                            redoStack.Clear();
                            RebuildPreviewTexture();
                            Event.current.Use();
                            Repaint();
                        }
                        else if (Event.current.button == 1)
                        {
                            ShowCelContextMenu(frameIdx, layerIdx);
                            Event.current.Use();
                        }
                    }
                }

                EditorGUILayout.EndVertical();
            }

            // Quick '+' Button to add new frame at end
            EditorGUILayout.BeginVertical(GUILayout.Width(28));
            Rect addBtnRect = GUILayoutUtility.GetRect(28, headerHeight);
            if (GUI.Button(addBtnRect, "+", EditorStyles.miniButton))
            {
                AddNewEmptyFrame();
            }
            EditorGUILayout.EndVertical();

            GUILayout.FlexibleSpace();
            EditorGUILayout.EndHorizontal();
            EditorGUILayout.EndScrollView();
        }

        private void ShowLayerContextMenu(int layerIdx)
        {
            var l = layers[layerIdx];
            GenericMenu menu = new GenericMenu();
            menu.AddItem(new GUIContent(Tr($"Layer: {l.name}", $"Layer: {l.name}")), false, null);
            menu.AddSeparator("");
            menu.AddItem(new GUIContent(Tr("➕ Thêm Layer mới (Shift+N)", "➕ Add New Layer (Shift+N)")), false, () => AddNewLayer());
            menu.AddItem(new GUIContent(Tr("📋 Nhân bản Layer này", "📋 Duplicate Layer")), false, DuplicateCurrentLayer);
            menu.AddItem(new GUIContent(Tr("✏️ Đổi tên Layer...", "✏️ Rename Layer...")), false, () => PromptRenameLayer(layerIdx));
            menu.AddSeparator("");
            menu.AddItem(new GUIContent(Tr("▲ Di chuyển Layer lên trên", "▲ Move Layer Up")), layerIdx < layers.Count - 1, () => { currentLayerIndex = layerIdx; MoveLayer(1); });
            menu.AddItem(new GUIContent(Tr("▼ Di chuyển Layer xuống dưới", "▼ Move Layer Down")), layerIdx > 0, () => { currentLayerIndex = layerIdx; MoveLayer(-1); });
            menu.AddItem(new GUIContent(Tr("🔗 Gộp xuống Layer dưới (Merge Down)", "🔗 Merge Down")), layerIdx > 0, () => MergeLayerDown(layerIdx));
            menu.AddSeparator("");
            menu.AddItem(new GUIContent(Tr("🗑️ Xóa Layer này", "🗑️ Delete Layer")), layers.Count > 1, DeleteCurrentLayer);
            menu.ShowAsContext();
        }

        private void PromptRenameLayer(int layerIdx)
        {
            var l = layers[layerIdx];
            string res = EditorUtility.DisplayDialogComplex(Tr("Đổi Tên Layer", "Rename Layer"),
                Tr($"Nhập tên mới cho {l.name}:", $"New name for {l.name}:"),
                "Body", "Cancel", "Head") == 0 ? "Body" : "Head";
            l.name = res;
            Repaint();
        }

        private void ShowFrameContextMenu(int frameIdx)
        {
            GenericMenu menu = new GenericMenu();
            menu.AddItem(new GUIContent(Tr($"Frame #{frameIdx + 1}", $"Frame #{frameIdx + 1}")), false, null);
            menu.AddSeparator("");
            menu.AddItem(new GUIContent(Tr("📋 Nhân bản Frame này (Alt+D)", "📋 Duplicate Frame (Alt+D)")), false, () => { currentFrameIndex = frameIdx; DuplicateFrame(); });
            menu.AddItem(new GUIContent(Tr("➕ Thêm Frame trống mới (Alt+N)", "➕ New Empty Frame (Alt+N)")), false, () => { currentFrameIndex = frameIdx; AddNewEmptyFrame(); });
            menu.AddSeparator("");
            menu.AddItem(new GUIContent(Tr("◀ Di chuyển Frame sang trái", "◀ Move Frame Left")), frameIdx > 0, () => { currentFrameIndex = frameIdx; MoveFrame(-1); });
            menu.AddItem(new GUIContent(Tr("Di chuyển Frame sang phải ▶", "Move Frame Right ▶")), frameIdx < frames.Count - 1, () => { currentFrameIndex = frameIdx; MoveFrame(1); });
            menu.AddItem(new GUIContent(Tr("🔄 Đảo ngược thứ tự toàn bộ Frames", "🔄 Reverse All Frames")), frames.Count > 1, ReverseAllFrames);
            menu.AddSeparator("");
            menu.AddItem(new GUIContent(Tr("🗑️ Xóa Frame này (Del)", "🗑️ Delete Frame (Del)")), frames.Count > 1, () => { currentFrameIndex = frameIdx; DeleteCurrentFrame(); });
            menu.ShowAsContext();
        }

        private void ShowCelContextMenu(int frameIdx, int layerIdx)
        {
            GenericMenu menu = new GenericMenu();
            menu.AddItem(new GUIContent(Tr($"Cel [{layers[layerIdx].name}, Frame #{frameIdx + 1}]", $"Cel [{layers[layerIdx].name}, Frame #{frameIdx + 1}]")), false, null);
            menu.AddSeparator("");
            menu.AddItem(new GUIContent(Tr("🧹 Xóa sạch Cel này (Trong suốt)", "🧹 Clear Cel (Transparent)")), false, () =>
            {
                var cel = frames[frameIdx].cels[layerIdx];
                for (int i = 0; i < cel.pixels.Length; i++) cel.pixels[i] = new Color32(0, 0, 0, 0);
                RebuildPreviewTexture();
                Repaint();
            });
            menu.ShowAsContext();
        }
        #endregion

        #region Layer Operations
        private void AddNewLayer(string customName = null)
        {
            string newLayerName = customName ?? $"Layer {layers.Count + 1}";
            layers.Add(new PixelLayer(newLayerName));
            int newLayerIdx = layers.Count - 1;

            foreach (var f in frames)
            {
                f.cels.Add(new LayerCel(canvasWidth, canvasHeight));
            }

            currentLayerIndex = newLayerIdx;
            undoStack.Clear();
            redoStack.Clear();
            RebuildPreviewTexture();
            Repaint();
        }

        private void DuplicateCurrentLayer()
        {
            if (layers.Count == 0) return;
            int srcIdx = currentLayerIndex;
            string newName = $"{layers[srcIdx].name} (Copy)";
            var newLayer = new PixelLayer(newName)
            {
                isVisible = layers[srcIdx].isVisible,
                isLocked = layers[srcIdx].isLocked,
                opacity = layers[srcIdx].opacity
            };
            layers.Insert(srcIdx + 1, newLayer);

            foreach (var f in frames)
            {
                var srcCel = f.cels[srcIdx];
                var dupCel = new LayerCel(canvasWidth, canvasHeight, srcCel.pixels);
                f.cels.Insert(srcIdx + 1, dupCel);
            }

            currentLayerIndex = srcIdx + 1;
            undoStack.Clear();
            redoStack.Clear();
            RebuildPreviewTexture();
            Repaint();
        }

        private void DeleteCurrentLayer()
        {
            if (layers.Count <= 1)
            {
                EditorUtility.DisplayDialog(Tr("Xóa Layer", "Delete Layer"),
                    Tr("Không thể xóa layer duy nhất còn lại!", "Cannot delete the only remaining layer!"), "OK");
                return;
            }

            int delIdx = currentLayerIndex;
            layers.RemoveAt(delIdx);

            foreach (var f in frames)
            {
                f.cels[delIdx].Dispose();
                f.cels.RemoveAt(delIdx);
            }

            if (currentLayerIndex >= layers.Count) currentLayerIndex = layers.Count - 1;
            undoStack.Clear();
            redoStack.Clear();
            RebuildPreviewTexture();
            Repaint();
        }

        private void MoveLayer(int delta)
        {
            int targetIdx = currentLayerIndex + delta;
            if (targetIdx < 0 || targetIdx >= layers.Count) return;

            var l = layers[currentLayerIndex];
            layers.RemoveAt(currentLayerIndex);
            layers.Insert(targetIdx, l);

            foreach (var f in frames)
            {
                var c = f.cels[currentLayerIndex];
                f.cels.RemoveAt(currentLayerIndex);
                f.cels.Insert(targetIdx, c);
            }

            currentLayerIndex = targetIdx;
            RebuildPreviewTexture();
            Repaint();
        }

        private void MergeLayerDown(int topLayerIdx)
        {
            if (topLayerIdx <= 0 || topLayerIdx >= layers.Count) return;
            int botLayerIdx = topLayerIdx - 1;

            foreach (var f in frames)
            {
                var topCel = f.cels[topLayerIdx];
                var botCel = f.cels[botLayerIdx];

                for (int i = 0; i < botCel.pixels.Length; i++)
                {
                    Color32 top = topCel.pixels[i];
                    if (top.a == 0) continue;

                    float topA = (top.a / 255f) * layers[topLayerIdx].opacity;
                    float botA = (botCel.pixels[i].a / 255f) * layers[botLayerIdx].opacity;
                    float outA = topA + botA * (1f - topA);

                    if (outA > 0f)
                    {
                        float r = (top.r * topA + botCel.pixels[i].r * botA * (1f - topA)) / outA;
                        float g = (top.g * topA + botCel.pixels[i].g * botA * (1f - topA)) / outA;
                        float b = (top.b * topA + botCel.pixels[i].b * botA * (1f - topA)) / outA;

                        botCel.pixels[i] = new Color32((byte)Mathf.Clamp(Mathf.RoundToInt(r), 0, 255),
                                                       (byte)Mathf.Clamp(Mathf.RoundToInt(g), 0, 255),
                                                       (byte)Mathf.Clamp(Mathf.RoundToInt(b), 0, 255),
                                                       (byte)Mathf.Clamp(Mathf.RoundToInt(outA * 255f), 0, 255));
                    }
                }
                botCel.UpdateThumbnail(canvasWidth, canvasHeight);

                topCel.Dispose();
                f.cels.RemoveAt(topLayerIdx);
            }

            layers.RemoveAt(topLayerIdx);
            currentLayerIndex = botLayerIdx;
            undoStack.Clear();
            redoStack.Clear();
            RebuildPreviewTexture();
            Repaint();
        }
        #endregion

        #region Frame Management & Onion Skinning
        private void AddNewEmptyFrame()
        {
            var newF = new AnimationFrame(layers.Count, canvasWidth, canvasHeight, frames[currentFrameIndex].durationMs);
            frames.Insert(currentFrameIndex + 1, newF);
            currentFrameIndex++;
            playbackFrame = currentFrameIndex;
            undoStack.Clear();
            redoStack.Clear();
            RebuildPreviewTexture();
            Repaint();
        }

        private void DuplicateFrame()
        {
            var newF = new AnimationFrame(layers.Count, canvasWidth, canvasHeight, frames[currentFrameIndex].durationMs);
            var srcFrame = frames[currentFrameIndex];

            for (int l = 0; l < layers.Count; l++)
            {
                if (l < srcFrame.cels.Count)
                {
                    Array.Copy(srcFrame.cels[l].pixels, newF.cels[l].pixels, newF.cels[l].pixels.Length);
                    newF.cels[l].UpdateThumbnail(canvasWidth, canvasHeight);
                }
            }

            frames.Insert(currentFrameIndex + 1, newF);
            currentFrameIndex++;
            playbackFrame = currentFrameIndex;
            undoStack.Clear();
            redoStack.Clear();
            RebuildPreviewTexture();
            Repaint();
        }

        private void DeleteCurrentFrame()
        {
            if (frames.Count <= 1)
            {
                EditorUtility.DisplayDialog(Tr("Xóa Frame", "Delete Frame"),
                    Tr("Không thể xóa frame duy nhất còn lại!", "Cannot delete the only remaining frame!"), "OK");
                return;
            }

            frames[currentFrameIndex].Dispose();
            frames.RemoveAt(currentFrameIndex);
            if (currentFrameIndex >= frames.Count) currentFrameIndex = frames.Count - 1;
            playbackFrame = currentFrameIndex;

            undoStack.Clear();
            redoStack.Clear();
            RebuildPreviewTexture();
            Repaint();
        }

        private void MoveFrame(int delta)
        {
            int targetIdx = currentFrameIndex + delta;
            if (targetIdx < 0 || targetIdx >= frames.Count) return;

            var f = frames[currentFrameIndex];
            frames.RemoveAt(currentFrameIndex);
            frames.Insert(targetIdx, f);
            currentFrameIndex = targetIdx;
            playbackFrame = targetIdx;
            RebuildPreviewTexture();
            Repaint();
        }

        private void SwitchToFrame(int idx)
        {
            if (idx < 0 || idx >= frames.Count || idx == currentFrameIndex) return;
            currentFrameIndex = idx;
            playbackFrame = idx;
            curveStep = 0;
            undoStack.Clear();
            redoStack.Clear();
            RebuildPreviewTexture();
            Repaint();
        }

        private void ReverseAllFrames()
        {
            if (frames.Count <= 1) return;
            frames.Reverse();
            currentFrameIndex = 0;
            playbackFrame = 0;
            RebuildPreviewTexture();
            Repaint();
        }

        private void UpdateOnionSkinTextures()
        {
            if (!onionSkinning || frames.Count <= 1) return;

            // Past frames (Blue tint)
            int pastIdx = (currentFrameIndex - 1 + frames.Count) % frames.Count;
            if (pastIdx != currentFrameIndex)
            {
                if (onionPrevTexture == null || onionPrevTexture.width != canvasWidth || onionPrevTexture.height != canvasHeight)
                {
                    if (onionPrevTexture != null) DestroyImmediate(onionPrevTexture);
                    onionPrevTexture = new Texture2D(canvasWidth, canvasHeight, TextureFormat.RGBA32, false)
                    {
                        filterMode = FilterMode.Point
                    };
                }
                var pBuf = frames[pastIdx].CompositePixels(canvasWidth, canvasHeight, layers);
                var tinted = new Color32[pBuf.Length];
                byte aByte = (byte)Mathf.Clamp(Mathf.RoundToInt(onionAlpha * 255f), 10, 255);
                for (int i = 0; i < pBuf.Length; i++)
                {
                    if (pBuf[i].a > 10)
                        tinted[i] = new Color32(60, 140, 255, aByte);
                    else
                        tinted[i] = new Color32(0, 0, 0, 0);
                }
                onionPrevTexture.SetPixels32(tinted);
                onionPrevTexture.Apply();
            }

            // Future frames (Red tint)
            int futureIdx = (currentFrameIndex + 1) % frames.Count;
            if (futureIdx != currentFrameIndex)
            {
                if (onionNextTexture == null || onionNextTexture.width != canvasWidth || onionNextTexture.height != canvasHeight)
                {
                    if (onionNextTexture != null) DestroyImmediate(onionNextTexture);
                    onionNextTexture = new Texture2D(canvasWidth, canvasHeight, TextureFormat.RGBA32, false)
                    {
                        filterMode = FilterMode.Point
                    };
                }
                var nBuf = frames[futureIdx].CompositePixels(canvasWidth, canvasHeight, layers);
                var tinted = new Color32[nBuf.Length];
                byte aByte = (byte)Mathf.Clamp(Mathf.RoundToInt(onionAlpha * 255f), 10, 255);
                for (int i = 0; i < nBuf.Length; i++)
                {
                    if (nBuf[i].a > 10)
                        tinted[i] = new Color32(255, 75, 60, aByte);
                    else
                        tinted[i] = new Color32(0, 0, 0, 0);
                }
                onionNextTexture.SetPixels32(tinted);
                onionNextTexture.Apply();
            }
        }
        #endregion
    }
}
