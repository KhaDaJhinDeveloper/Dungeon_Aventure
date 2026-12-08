using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace PixelEditor
{
    public partial class PixelArtEditorWindow
    {
        #region GUI Layout & Tool Buttons
        private void OnGUI()
        {
            InitStyles();
            HandleKeyboardShortcuts();
            HandleSplitterResizing();

            EditorGUILayout.BeginVertical();
            DrawTopToolbar();

            float totalCenterHeight = position.height - 22f /* top toolbar */ - 22f /* bottom status bar */;

            EditorGUILayout.BeginHorizontal();

            // 1. Left Tool Panel (Resizable with vertical scrollbar)
            DrawLeftToolPanel(totalCenterHeight);

            // Splitter 1 (Left)
            DrawSplitter(ref isResizingLeft, true);

            // 2. Center Column: Canvas (Top) + Aseprite Timeline & Layers (Bottom)
            DrawCenterColumn();

            // Splitter 2 (Right)
            DrawSplitter(ref isResizingRight, false);

            // 3. Right Panel (Preview & Transforms)
            DrawRightPanel(totalCenterHeight);

            EditorGUILayout.EndHorizontal();

            DrawBottomStatusBar();
            EditorGUILayout.EndVertical();
        }

        private void DrawSplitter(ref bool isResizing, bool isLeft)
        {
            Rect splitterRect = GUILayoutUtility.GetRect(SplitterWidth, Screen.height, GUILayout.Width(SplitterWidth), GUILayout.ExpandHeight(true));
            EditorGUI.DrawRect(splitterRect, new Color(0.12f, 0.12f, 0.12f, 0.8f));
            EditorGUIUtility.AddCursorRect(splitterRect, MouseCursor.ResizeHorizontal);

            Event e = Event.current;
            if (e.type == EventType.MouseDown && splitterRect.Contains(e.mousePosition) && e.button == 0)
            {
                isResizing = true;
                e.Use();
            }
        }

        private void DrawTimelineSplitter()
        {
            Rect splitterRect = GUILayoutUtility.GetRect(Screen.width, 5f, GUILayout.ExpandWidth(true), GUILayout.Height(5f));
            EditorGUI.DrawRect(splitterRect, new Color(0.1f, 0.11f, 0.13f, 1f));
            EditorGUIUtility.AddCursorRect(splitterRect, MouseCursor.ResizeVertical);

            Event e = Event.current;
            if (e.type == EventType.MouseDown && splitterRect.Contains(e.mousePosition) && e.button == 0)
            {
                isResizingTimeline = true;
                e.Use();
            }
        }

        private void HandleSplitterResizing()
        {
            Event e = Event.current;
            if (e.type == EventType.MouseUp)
            {
                if (isResizingLeft || isResizingRight || isResizingTimeline)
                {
                    isResizingLeft = false;
                    isResizingRight = false;
                    isResizingTimeline = false;
                    Repaint();
                }
            }
            else if (e.type == EventType.MouseDrag)
            {
                if (isResizingLeft)
                {
                    leftPanelWidth = Mathf.Clamp(e.mousePosition.x, MinPanelWidth, MaxPanelWidth);
                    Repaint();
                }
                else if (isResizingRight)
                {
                    float rightDist = position.width - e.mousePosition.x;
                    rightPanelWidth = Mathf.Clamp(rightDist, MinPanelWidth, MaxPanelWidth);
                    Repaint();
                }
                else if (isResizingTimeline)
                {
                    float bottomDist = position.height - e.mousePosition.y - 25f;
                    timelineHeight = Mathf.Clamp(bottomDist, 120f, 450f);
                    Repaint();
                }
            }
        }

        private void DrawTopToolbar()
        {
            EditorGUILayout.BeginHorizontal(EditorStyles.toolbar, GUILayout.ExpandWidth(true));

            // Language Toggle Dropdown
            GUIContent langContent = new GUIContent($" 🌐 {(currentLang == EditorLanguage.Vietnamese ? "VN" : "EN")}", Tr("Chuyển đổi ngôn ngữ Tiếng Việt / English", "Switch language Vietnamese / English"));
            if (GUILayout.Button(langContent, EditorStyles.toolbarDropDown, GUILayout.Width(68)))
            {
                GenericMenu langMenu = new GenericMenu();
                langMenu.AddItem(new GUIContent("🇻🇳 Tiếng Việt"), currentLang == EditorLanguage.Vietnamese, () => { currentLang = EditorLanguage.Vietnamese; EditorPrefs.SetInt(PREF_LANG_KEY, (int)currentLang); });
                langMenu.AddItem(new GUIContent("🇬🇧 English"), currentLang == EditorLanguage.English, () => { currentLang = EditorLanguage.English; EditorPrefs.SetInt(PREF_LANG_KEY, (int)currentLang); });
                langMenu.ShowAsContext();
            }

            GUILayout.Space(6);

            // New Canvas
            GUIContent newBtnContent = new GUIContent(Tr("Tạo mới", "New Canvas"), SafeGetIcon("CreateAddNew", "d_CreateAddNew"), Tr("Tạo canvas mới với kích thước bên cạnh", "Create a new blank canvas with specified size"));
            if (GUILayout.Button(newBtnContent, EditorStyles.toolbarButton, GUILayout.Width(78)))
            {
                if (EditorUtility.DisplayDialog(Tr("Tạo Canvas Mới", "New Canvas"),
                    Tr($"Tạo canvas mới kích thước {newWidthInput}x{newHeightInput}?", $"Create new {newWidthInput}x{newHeightInput} canvas?"),
                    Tr("Tạo", "Create"), Tr("Hủy", "Cancel")))
                {
                    CreateNewCanvas(newWidthInput, newHeightInput);
                    targetAsset = null;
                    targetAssetPath = "";
                }
            }

            newWidthInput = EditorGUILayout.IntField(newWidthInput, EditorStyles.toolbarTextField, GUILayout.Width(35));
            GUILayout.Label("x", EditorStyles.miniLabel, GUILayout.Width(10));
            newHeightInput = EditorGUILayout.IntField(newHeightInput, EditorStyles.toolbarTextField, GUILayout.Width(35));

            GUILayout.Space(6);
            if (GUILayout.Button("16", EditorStyles.toolbarButton, GUILayout.Width(26))) { newWidthInput = 16; newHeightInput = 16; CreateNewCanvas(16, 16); }
            if (GUILayout.Button("32", EditorStyles.toolbarButton, GUILayout.Width(26))) { newWidthInput = 32; newHeightInput = 32; CreateNewCanvas(32, 32); }
            if (GUILayout.Button("64", EditorStyles.toolbarButton, GUILayout.Width(26))) { newWidthInput = 64; newHeightInput = 64; CreateNewCanvas(64, 64); }

            GUILayout.Space(8);
            EditorGUI.BeginDisabledGroup(undoStack.Count == 0);
            GUIContent undoContent = new GUIContent($"↩️ Undo ({undoStack.Count})", Tr("Hoàn tác (Ctrl+Z)", "Undo (Ctrl+Z)"));
            if (GUILayout.Button(undoContent, EditorStyles.toolbarButton, GUILayout.Width(75))) PerformUndo();
            EditorGUI.EndDisabledGroup();

            EditorGUI.BeginDisabledGroup(redoStack.Count == 0);
            GUIContent redoContent = new GUIContent($"↪️ Redo ({redoStack.Count})", Tr("Làm lại (Ctrl+Y)", "Redo (Ctrl+Y)"));
            if (GUILayout.Button(redoContent, EditorStyles.toolbarButton, GUILayout.Width(75))) PerformRedo();
            EditorGUI.EndDisabledGroup();

            GUILayout.Space(6);
            showGrid = GUILayout.Toggle(showGrid, Tr("Lưới", "Grid"), EditorStyles.toolbarButton, GUILayout.Width(42));

            // Timeline Toggle
            GUI.backgroundColor = showTimeline ? new Color(0.35f, 0.85f, 1f) : Color.white;
            GUIContent animToggleContent = new GUIContent(Tr($"🎞️ Timeline ({frames.Count}f, {layers.Count}L)", $"🎞️ Timeline ({frames.Count}f, {layers.Count}L)"), Tr("Bật/Tắt thanh Aseprite Timeline", "Toggle Aseprite Timeline"));
            if (GUILayout.Button(animToggleContent, EditorStyles.toolbarButton, GUILayout.Width(130)))
            {
                showTimeline = !showTimeline;
            }
            GUI.backgroundColor = Color.white;

            GUILayout.FlexibleSpace();

            // Texture asset binding & Load/Save
            GUILayout.Label(Tr("Asset:", "Asset:"), EditorStyles.miniLabel, GUILayout.Width(38));
            var prevAsset = targetAsset;
            targetAsset = (Texture2D)EditorGUILayout.ObjectField(targetAsset, typeof(Texture2D), false, GUILayout.Width(100));
            if (targetAsset != prevAsset && targetAsset != null)
            {
                LoadFromTexture(targetAsset);
            }

            GUIContent loadContent = new GUIContent(Tr("Tải Asset Đang Chọn", "Load Selection"), SafeGetIcon("d_Project", "Project"), Tr("Đọc ảnh từ Texture/Sprite đang được chọn trong Project", "Load image from currently selected Texture/Sprite"));
            if (GUILayout.Button(loadContent, EditorStyles.toolbarButton, GUILayout.Width(125)))
            {
                if (Selection.activeObject is Texture2D tex)
                {
                    targetAsset = tex;
                    LoadFromTexture(tex);
                }
                else if (Selection.activeObject is Sprite sp)
                {
                    targetAsset = sp.texture;
                    LoadFromTexture(sp.texture);
                }
                else
                {
                    EditorUtility.DisplayDialog(Tr("Pixel Editor", "Pixel Editor"),
                        Tr("Vui lòng chọn một Texture2D hoặc Sprite trong cửa sổ Project.", "Please select a Texture2D or Sprite in the Project window."), "OK");
                }
            }

            GUI.backgroundColor = new Color(0.55f, 1f, 0.55f);
            GUIContent saveOverContent = new GUIContent(Tr("Lưu Đè", "Save Overwrite"), SafeGetIcon("d_SaveAs", "SaveAs"), Tr("Lưu đè file Texture gốc (Ctrl+S)", "Overwrite current texture file directly (Ctrl+S)"));
            if (GUILayout.Button(saveOverContent, EditorStyles.toolbarButton, GUILayout.Width(80)))
            {
                SaveOverwrite();
            }
            GUI.backgroundColor = Color.white;

            GUIContent saveAsContent = new GUIContent(Tr("Lưu Mới...", "Save As..."), SafeGetIcon("d_Prefab Icon", "Prefab Icon"), Tr("Lưu thành file ảnh PNG mới vào Project", "Save as a new PNG asset file into Project"));
            if (GUILayout.Button(saveAsContent, EditorStyles.toolbarButton, GUILayout.Width(75)))
            {
                SaveAsNewAsset();
            }

            GUIContent exportSheetContent = new GUIContent(Tr("Xuất Sheet", "Export Sheet"), SafeGetIcon("d_TextureImporter Icon", "TextureImporter Icon"), Tr("Xuất toàn bộ các animation frames thành Sprite Sheet PNG", "Export all animation frames into a single Sprite Sheet PNG"));
            if (GUILayout.Button(exportSheetContent, EditorStyles.toolbarButton, GUILayout.Width(95)))
            {
                ExportSpriteSheet();
            }

            EditorGUILayout.EndHorizontal();
        }

        private void DrawLeftToolPanel(float totalHeight)
        {
            EditorGUILayout.BeginVertical(EditorStyles.helpBox, GUILayout.Width(leftPanelWidth), GUILayout.Height(totalHeight));
            leftScroll = EditorGUILayout.BeginScrollView(leftScroll, false, true, GUILayout.Width(leftPanelWidth), GUILayout.Height(totalHeight));

            GUILayout.Label(Tr("CÔNG CỤ (TOOLS)", "TOOLS"), headerStyle);
            EditorGUILayout.Space(2);

            DrawToolButton(PixelTool.Selection);
            DrawToolButton(PixelTool.MagicWand);
            EditorGUILayout.Space(2);
            DrawToolButton(PixelTool.Pen);
            DrawToolButton(PixelTool.MirrorPen);
            DrawToolButton(PixelTool.Eraser);
            DrawToolButton(PixelTool.PaintBucket);
            DrawToolButton(PixelTool.ColorPicker);
            DrawToolButton(PixelTool.Line);
            DrawToolButton(PixelTool.Curve);
            DrawToolButton(PixelTool.Rectangle);
            DrawToolButton(PixelTool.FilledRectangle);
            DrawToolButton(PixelTool.Circle);
            DrawToolButton(PixelTool.FilledCircle);
            DrawToolButton(PixelTool.LightenDarken);

            EditorGUILayout.Space(6);
            GUILayout.Label(Tr("KÍCH THƯỚC CỌ", "BRUSH SIZE"), headerStyle);
            brushSize = EditorGUILayout.IntSlider(brushSize, 1, 16);

            if (currentTool == PixelTool.Selection)
            {
                EditorGUILayout.Space(4);
                GUILayout.Label(Tr("VÙNG CHỌN (SELECTION)", "SELECTION"), headerStyle);

                GUILayout.Label(Tr("Kéo chuột trong vùng chọn:", "Drag action inside box:"), EditorStyles.miniLabel);
                EditorGUILayout.BeginHorizontal();
                bool isMoveMarquee = selBehaviorMode == SelectionBehaviorMode.MoveMarquee;
                if (GUILayout.Toggle(isMoveMarquee, Tr("🔲 Dời khung", "🔲 Move Frame"), EditorStyles.miniButtonLeft))
                {
                    selBehaviorMode = SelectionBehaviorMode.MoveMarquee;
                }
                if (GUILayout.Toggle(!isMoveMarquee, Tr("✂️ Cắt pixel", "✂️ Cut & Move"), EditorStyles.miniButtonRight))
                {
                    selBehaviorMode = SelectionBehaviorMode.CutAndMove;
                }
                EditorGUILayout.EndHorizontal();

                // Clipboard operations
                EditorGUILayout.BeginHorizontal();
                EditorGUI.BeginDisabledGroup(!hasSelection);
                if (GUILayout.Button(new GUIContent(Tr("📋 Copy", "📋 Copy"), "Ctrl+C"), EditorStyles.miniButton))
                {
                    CopySelection();
                }
                if (GUILayout.Button(new GUIContent(Tr("✂️ Cắt", "✂️ Cut"), "Ctrl+X"), EditorStyles.miniButton))
                {
                    CutSelection();
                }
                EditorGUI.EndDisabledGroup();

                EditorGUI.BeginDisabledGroup(clipboardPixels == null || clipboardPixels.Length == 0);
                if (GUILayout.Button(new GUIContent(Tr("📥 Dán", "📥 Paste"), "Ctrl+V"), EditorStyles.miniButton))
                {
                    PasteSelection();
                }
                EditorGUI.EndDisabledGroup();
                EditorGUILayout.EndHorizontal();

                EditorGUI.BeginDisabledGroup(!hasSelection);
                if (GUILayout.Button(new GUIContent(Tr("📑 Nhân bản (Ctrl+J)", "📑 Duplicate (Ctrl+J)"), Tr("Tạo bản sao ngay lập tức", "Duplicate selection immediately")), EditorStyles.miniButton))
                {
                    DuplicateSelection();
                }
                EditorGUI.EndDisabledGroup();

                EditorGUILayout.Space(2);

                if (hasSelection && isFloatingSelection)
                {
                    EditorGUILayout.HelpBox(Tr(
                        $"Vùng chọn đang nổi: {selectionBox.width}x{selectionBox.height}px\nGóc xoay: {selectionRotation:F1}° | Dịch: ({floatingOffset.x:F0}, {floatingOffset.y:F0})",
                        $"Floating Selection: {selectionBox.width}x{selectionBox.height}px\nRotation: {selectionRotation:F1}° | Offset: ({floatingOffset.x:F0}, {floatingOffset.y:F0})"), MessageType.Info);

                    GUILayout.Label(Tr("Góc xoay 360°", "Rotation 360°"), EditorStyles.miniBoldLabel);
                    float prevRot = selectionRotation;
                    selectionRotation = EditorGUILayout.Slider(selectionRotation, 0f, 360f);
                    if (Mathf.Abs(prevRot - selectionRotation) > 0.01f) RebuildPreviewTexture();

                    EditorGUILayout.BeginHorizontal();
                    if (GUILayout.Button("-90°", EditorStyles.miniButton)) { RotateSelectionBy(-90f); }
                    if (GUILayout.Button("+90°", EditorStyles.miniButton)) { RotateSelectionBy(90f); }
                    if (GUILayout.Button("+45°", EditorStyles.miniButton)) { RotateSelectionBy(45f); }
                    if (GUILayout.Button("180°", EditorStyles.miniButton)) { RotateSelectionBy(180f); }
                    if (GUILayout.Button("0°", EditorStyles.miniButton)) { selectionRotation = 0f; RebuildPreviewTexture(); Repaint(); }
                    EditorGUILayout.EndHorizontal();

                    EditorGUILayout.Space(2);
                    GUILayout.Label(Tr("Dịch chuyển Pixel", "Nudge Position"), EditorStyles.miniBoldLabel);
                    EditorGUILayout.BeginHorizontal();
                    if (GUILayout.Button("←", EditorStyles.miniButton)) { ShiftFloatingSelection(-1, 0); }
                    if (GUILayout.Button("→", EditorStyles.miniButton)) { ShiftFloatingSelection(1, 0); }
                    if (GUILayout.Button("↑", EditorStyles.miniButton)) { ShiftFloatingSelection(0, 1); }
                    if (GUILayout.Button("↓", EditorStyles.miniButton)) { ShiftFloatingSelection(0, -1); }
                    EditorGUILayout.EndHorizontal();

                    EditorGUILayout.Space(4);
                    GUI.backgroundColor = new Color(0.4f, 1f, 0.5f);
                    if (GUILayout.Button(Tr("✅ Chốt (Enter)", "✅ Commit (Enter)"), EditorStyles.miniButton))
                    {
                        CommitFloatingSelection();
                    }
                    GUI.backgroundColor = Color.white;

                    GUI.backgroundColor = new Color(1f, 0.5f, 0.5f);
                    if (GUILayout.Button(Tr("❌ Hủy (Esc)", "❌ Cancel (Esc)"), EditorStyles.miniButton))
                    {
                        CancelSelection();
                    }
                    GUI.backgroundColor = Color.white;

                    if (GUILayout.Button(Tr("🗑 Xóa vùng chọn (Delete)", "🗑 Delete Selection (Del)"), EditorStyles.miniButton))
                    {
                        DeleteSelectionContent();
                    }
                }
                else if (hasSelection && !isFloatingSelection)
                {
                    EditorGUILayout.HelpBox(Tr(
                        $"Đã chọn: {selectionBox.width}x{selectionBox.height}px\n- Kéo bên trong để dời khung chọn sang vùng khác\n- Giữ Ctrl để cắt và di chuyển pixel",
                        $"Selected: {selectionBox.width}x{selectionBox.height}px\n- Drag inside to move frame to another area\n- Hold Ctrl to cut & move pixels"), MessageType.Info);

                    GUILayout.Label(Tr("Dời khung vùng chọn:", "Nudge Frame:"), EditorStyles.miniBoldLabel);
                    EditorGUILayout.BeginHorizontal();
                    if (GUILayout.Button("←", EditorStyles.miniButton)) { ShiftMarquee(-1, 0); }
                    if (GUILayout.Button("→", EditorStyles.miniButton)) { ShiftMarquee(1, 0); }
                    if (GUILayout.Button("↑", EditorStyles.miniButton)) { ShiftMarquee(0, 1); }
                    if (GUILayout.Button("↓", EditorStyles.miniButton)) { ShiftMarquee(0, -1); }
                    EditorGUILayout.EndHorizontal();

                    EditorGUILayout.Space(2);
                    if (GUILayout.Button(Tr("✋ Nâng pixel để Di chuyển/Xoay", "✋ Lift Pixels to Move/Rotate"), EditorStyles.miniButton))
                    {
                        LiftSelectionPixels();
                    }

                    EditorGUILayout.BeginHorizontal();
                    if (GUILayout.Button(Tr("❌ Bỏ chọn (Ctrl+D)", "❌ Deselect (Ctrl+D)"), EditorStyles.miniButton))
                    {
                        ClearSelectionState();
                        Repaint();
                    }
                    if (GUILayout.Button(Tr("🗑 Xóa (Del)", "🗑 Del"), EditorStyles.miniButton, GUILayout.Width(60)))
                    {
                        DeleteSelectionContent();
                    }
                    EditorGUILayout.EndHorizontal();
                }
                else
                {
                    EditorGUILayout.HelpBox(Tr(
                        "Kéo chuột trên canvas để tạo vùng chọn.\nNhấp 1 điểm để bỏ chọn.",
                        "Drag on canvas to select area.\nSingle click to deselect."), MessageType.Info);
                }

                EditorGUILayout.Space(2);
                if (GUILayout.Button(Tr("Ctrl+A: Chọn tất cả", "Ctrl+A: Select All"), EditorStyles.miniButton))
                {
                    SelectAllPixels();
                }
            }

            if (currentTool == PixelTool.MagicWand)
            {
                EditorGUILayout.Space(4);
                GUILayout.Label(Tr("CÂY ĐŨA PHÉP (MAGIC WAND)", "MAGIC WAND"), headerStyle);

                EditorGUILayout.HelpBox(Tr(
                    "🪄 Nhấp vào điểm ảnh trên canvas để xóa hoặc tạo vùng chọn mảng cùng màu như Photoshop.",
                    "🪄 Click pixel on canvas to erase or select matching color areas like Photoshop."), MessageType.Info);

                GUILayout.Label(Tr("Hành động khi click:", "Action on click:"), EditorStyles.miniBoldLabel);
                EditorGUILayout.BeginHorizontal();
                bool isErase = magicWandMode == MagicWandActionMode.EraseDirectly;
                if (GUILayout.Toggle(isErase, Tr("🧹 Xóa ngay", "🧹 Erase"), EditorStyles.miniButtonLeft))
                {
                    magicWandMode = MagicWandActionMode.EraseDirectly;
                }
                if (GUILayout.Toggle(!isErase, Tr("🔲 Vùng chọn", "🔲 Select"), EditorStyles.miniButtonRight))
                {
                    magicWandMode = MagicWandActionMode.CreateSelection;
                }
                EditorGUILayout.EndHorizontal();

                EditorGUILayout.Space(3);
                magicWandContiguous = EditorGUILayout.Toggle(Tr("Liền kề (Contiguous)", "Contiguous Only"), magicWandContiguous);
                if (!magicWandContiguous)
                {
                    EditorGUILayout.HelpBox(Tr("Chế độ toàn thể: Sẽ xóa/chọn TẤT CẢ pixel cùng màu trên toàn bộ Layer!", "Global mode: Will affect ALL matching pixels on the entire layer!"), MessageType.Warning);
                }

                EditorGUILayout.Space(2);
                GUILayout.Label(Tr($"Độ lệch màu (Tolerance): {magicWandTolerance:F0}%", $"Tolerance: {magicWandTolerance:F0}%"), EditorStyles.miniLabel);
                magicWandTolerance = EditorGUILayout.Slider(magicWandTolerance, 0f, 100f);

                EditorGUILayout.Space(4);
                if (GUILayout.Button(Tr("🧹 Xóa màu chính khỏi Layer", "🧹 Erase Primary Color Globally"), EditorStyles.miniButton))
                {
                    EraseColorGlobally((Color32)primaryColor);
                }
            }

            if (currentTool == PixelTool.MirrorPen)
            {
                EditorGUILayout.Space(4);
                GUILayout.Label(Tr("Trục đối xứng", "Symmetry Axis"), EditorStyles.miniBoldLabel);
                mirrorHorizontal = EditorGUILayout.Toggle(Tr("Ngang (Horiz)", "Horizontal"), mirrorHorizontal);
                mirrorVertical = EditorGUILayout.Toggle(Tr("Dọc (Vert)", "Vertical"), mirrorVertical);
            }

            if (currentTool == PixelTool.Curve)
            {
                EditorGUILayout.Space(4);
                string stepDesc = curveStep == 0
                    ? Tr("Bước 1: Kéo đường thẳng nối 2 đầu", "Step 1: Drag baseline")
                    : (curveStep == 1
                        ? Tr("Bước 2: Kéo uốn cong vòng 1", "Step 2: Drag 1st bend arch")
                        : Tr("Bước 3: Kéo uốn cong vòng 2 (chốt)", "Step 3: Drag 2nd bend arch"));
                EditorGUILayout.HelpBox($"〰️ {stepDesc}\n({Tr("Nhấn Esc hoặc chuột phải để hủy", "Press Esc or Right-click to cancel")})", MessageType.Info);
            }

            if (currentTool == PixelTool.LightenDarken)
            {
                EditorGUILayout.Space(4);
                GUILayout.Label(Tr("Độ sáng/tối", "Adjust Step"), EditorStyles.miniBoldLabel);
                lightenDarkenAmount = EditorGUILayout.Slider(lightenDarkenAmount, 0.02f, 0.5f);
                EditorGUILayout.HelpBox(Tr("Chuột trái: Tăng sáng\nChuột phải / Shift: Giảm sáng", "Left Click: Lighten\nRight Click / Shift: Darken"), MessageType.None);
            }

            EditorGUILayout.Space(8);
            GUILayout.Label(Tr("MÀU SẮC (COLORS)", "COLORS"), headerStyle);

            EditorGUILayout.BeginHorizontal();
            GUILayout.Label(Tr("Chính:", "Pri:"), GUILayout.Width(45));
            primaryColor = EditorGUILayout.ColorField(GUIContent.none, primaryColor, false, true, false, GUILayout.Height(22));
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.BeginHorizontal();
            GUILayout.Label(Tr("Phụ:", "Sec:"), GUILayout.Width(45));
            secondaryColor = EditorGUILayout.ColorField(GUIContent.none, secondaryColor, false, true, false, GUILayout.Height(22));
            EditorGUILayout.EndHorizontal();

            GUIContent swapContent = new GUIContent(Tr("Hoán Đổi Màu (X)", "Swap Colors (X)"), Tr("Đổi chỗ màu chính và màu phụ (Phím X)", "Swap primary and secondary color (Key X)"));
            if (GUILayout.Button(swapContent, EditorStyles.miniButton))
            {
                SwapColors();
            }

            EditorGUILayout.Space(6);
            GUILayout.Label(Tr("BẢNG MÀU MẪU", "COLOR PALETTE"), headerStyle);

            DrawUniformPaletteSwatches();

            EditorGUILayout.Space(4);
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button(Tr("+ Thêm màu", "+ Add Color"), EditorStyles.miniButton, GUILayout.ExpandWidth(true)))
            {
                if (!customPalette.Contains(primaryColor)) customPalette.Add(primaryColor);
            }
            if (GUILayout.Button(Tr("Đặt lại", "Reset"), EditorStyles.miniButton, GUILayout.Width(45)))
            {
                ResetDefaultPalette();
            }
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.Space(2);
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button(Tr("🎨 Lấy màu Sprite (+)", "🎨 Get Sprite Colors (+)"), EditorStyles.miniButton, GUILayout.ExpandWidth(true)))
            {
                ExtractPaletteFromCanvas(false);
            }
            if (GUILayout.Button(Tr("🔄 Thay thế", "🔄 Replace"), EditorStyles.miniButton, GUILayout.Width(75)))
            {
                ExtractPaletteFromCanvas(true);
            }
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.EndScrollView();
            EditorGUILayout.EndVertical();
        }

        private void DrawToolButton(PixelTool tool)
        {
            bool isSelected = currentTool == tool;
            var style = isSelected ? activeToolButtonStyle : toolButtonStyle;
            var content = GetToolContent(tool);

            if (GUILayout.Button(content, style))
            {
                if (currentTool == PixelTool.Selection && tool != PixelTool.Selection && hasSelection && isFloatingSelection)
                {
                    CommitFloatingSelection();
                }
                currentTool = tool;
                curveStep = 0;
            }
        }

        private void DrawUniformPaletteSwatches()
        {
            const float swatchSize = 22f;
            const float spacing = 4f;

            float availableWidth = Mathf.Max(leftPanelWidth - 28f, swatchSize);
            int cols = Mathf.Max(1, Mathf.FloorToInt((availableWidth + spacing) / (swatchSize + spacing)));
            int count = customPalette.Count;
            int rows = Mathf.CeilToInt((float)count / cols);

            for (int r = 0; r < rows; r++)
            {
                EditorGUILayout.BeginHorizontal();
                for (int c = 0; c < cols; c++)
                {
                    int index = r * cols + c;
                    if (index < count)
                    {
                        var col = customPalette[index];
                        Rect rRect = GUILayoutUtility.GetRect(swatchSize, swatchSize, GUILayout.Width(swatchSize), GUILayout.Height(swatchSize));
                        EditorGUI.DrawRect(rRect, col);

                        Handles.DrawSolidRectangleWithOutline(rRect, Color.clear, new Color(0.15f, 0.15f, 0.15f, 0.9f));

                        if (ColorsMatch(col, primaryColor))
                        {
                            Handles.DrawSolidRectangleWithOutline(rRect, Color.clear, Color.yellow);
                        }

                        if (Event.current.type == EventType.MouseDown && rRect.Contains(Event.current.mousePosition))
                        {
                            if (Event.current.button == 0)
                            {
                                primaryColor = col;
                            }
                            else if (Event.current.button == 1)
                            {
                                GenericMenu swatchMenu = new GenericMenu();
                                swatchMenu.AddItem(new GUIContent(Tr("Chọn làm màu phụ", "Set as Secondary Color")), false, () => { secondaryColor = col; Repaint(); });
                                swatchMenu.AddItem(new GUIContent(Tr("Xóa màu này khỏi bảng", "Remove from Palette")), false, () => { customPalette.RemoveAt(index); Repaint(); });
                                swatchMenu.ShowAsContext();
                            }
                            Event.current.Use();
                            Repaint();
                        }
                    }
                    else
                    {
                        GUILayout.Space(swatchSize);
                    }
                    GUILayout.Space(spacing);
                }
                EditorGUILayout.EndHorizontal();
                GUILayout.Space(spacing);
            }
        }

        private GUIContent GetToolContent(PixelTool tool)
        {
            Texture icon = null;
            string text = "";
            string tooltip = "";

            switch (tool)
            {
                case PixelTool.Selection:
                    icon = SafeGetIcon("RectTool On", "RectTool");
                    text = Tr("🔲 Vùng chọn (S)", "🔲 Selection (S)");
                    tooltip = Tr("Kéo để tạo vùng chọn hình chữ nhật.\n- Di chuyển khung: Kéo bên trong vùng chọn\n- Cắt & Di chuyển pixel: Giữ Ctrl khi kéo\n- Xoay 360°: Kéo nút xoay phía trên\n- Chốt (Commit): Enter\n- Bỏ chọn: Ctrl+D hoặc Esc\n- Chọn tất cả: Ctrl+A\nPhím tắt: S",
                                 "Drag to create rectangular selection.\n- Move marquee: Drag inside selection\n- Cut & Move pixels: Hold Ctrl while dragging\n- Rotate 360°: Drag rotation handle\n- Commit: Enter\n- Deselect: Ctrl+D or Esc\n- Select All: Ctrl+A\nShortcut: S");
                    break;
                case PixelTool.MagicWand:
                    icon = SafeGetIcon("EyeDropper.Large", "d_EyeDropper.Large", "Animation.Record");
                    text = Tr("🪄 Đũa phép (W)", "🪄 Magic Wand (W)");
                    tooltip = Tr("Cây đũa phép (Magic Wand Tool):\nXóa hoặc tạo vùng chọn các mảng cùng màu như Photoshop.\n- Chuột trái: Xóa/chọn vùng cùng màu liền kề\n- Shift: Mở rộng vùng chọn/xóa tất cả pixel màu này trên Layer\nPhím tắt: W",
                                 "Magic Wand Tool:\nSelect or erase areas of matching color like Photoshop.\n- Left Click: Erase/select contiguous color\n- Shift: Erase/select all matching color on layer\nShortcut: W");
                    break;
                case PixelTool.Pen:
                    icon = SafeGetIcon("d_EditCollider", "CustomTool");
                    text = Tr("✏️ Bút vẽ (P)", "✏️ Pencil (P)");
                    tooltip = Tr("Bút vẽ pixel tự do (Pencil Tool)\nPhím tắt: P\n- Chuột trái: Màu chính\n- Chuột phải: Màu phụ",
                                 "Freehand pixel pen tool.\nShortcut: P\n- Left Click: Primary Color\n- Right Click: Secondary Color");
                    break;
                case PixelTool.MirrorPen:
                    icon = SafeGetIcon("AvatarPivot", "d_Mirror");
                    text = Tr("🪞 Bút đối xứng (M)", "🪞 Symmetry Pen (M)");
                    tooltip = Tr("Vẽ đối xứng qua trục dọc hoặc ngang theo thời gian thực.\nPhím tắt: M",
                                 "Draw symmetry over vertical/horizontal axis.\nShortcut: M");
                    break;
                case PixelTool.Eraser:
                    icon = SafeGetIcon("Grid.EraserTool", "d_TreeEditor.Trash");
                    text = Tr("🧹 Cục tẩy (E)", "🧹 Eraser (E)");
                    tooltip = Tr("Tẩy pixel về trong suốt (Alpha = 0).\nPhím tắt: E",
                                 "Erase pixels to transparent.\nShortcut: E");
                    break;
                case PixelTool.PaintBucket:
                    icon = SafeGetIcon("Grid.PaintTool", "d_Color");
                    text = Tr("🪣 Đổ màu (B)", "🪣 Paint Bucket (B)");
                    tooltip = Tr("Đổ màu toàn bộ vùng cùng màu liền kề (Flood Fill).\nPhím tắt: B",
                                 "Fill contiguous area of same color.\nShortcut: B");
                    break;
                case PixelTool.ColorPicker:
                    icon = SafeGetIcon("EyeDropper.Large", "d_EyeDropper.Large");
                    text = Tr("🎯 Lấy màu (I)", "🎯 Eyedropper (I)");
                    tooltip = Tr("Hút màu từ pixel trên canvas.\nPhím tắt: I\n- Chuột trái: Gán màu chính\n- Chuột phải: Gán màu phụ",
                                 "Pick color from canvas pixel.\nShortcut: I");
                    break;
                case PixelTool.Line:
                    icon = SafeGetIcon("LineRenderer Icon", "d_LineRenderer Icon", "animationvisibilitytoggleon");
                    text = Tr("📏 Đường thẳng (L)", "📏 Line Tool (L)");
                    tooltip = Tr("Vẽ đường thẳng pixel chính xác (Bresenham).\nPhím tắt: L",
                                 "Draw a straight pixel line.\nShortcut: L");
                    break;
                case PixelTool.Curve:
                    icon = SafeGetIcon("Animation.AddKeyframe", "d_Curve");
                    text = Tr("〰️ Đường cong MS (K)", "〰️ Curve Tool (K)");
                    tooltip = Tr("Vẽ nét cong Bezier 3 bước giống MS Paint:\n1. Kéo đường thẳng nối 2 đầu\n2. Nhấp/kéo chuột lần 1 để uốn cong vòng 1\n3. Nhấp/kéo chuột lần 2 để uốn lượn vòng 2 (chốt nét)\nPhím tắt: K",
                                 "MS Paint 3-step Bezier Curve:\n1. Drag baseline\n2. Click/drag to bend arch 1\n3. Click/drag to bend arch 2 & finalize\nShortcut: K");
                    break;
                case PixelTool.Rectangle:
                    icon = SafeGetIcon("RectTool", "d_RectTool");
                    text = Tr("🔲 Hình chữ nhật (R)", "🔲 Rectangle (R)");
                    tooltip = Tr("Vẽ khung hình chữ nhật rỗng viền pixel.\nPhím tắt: R",
                                 "Draw an outlined rectangle.\nShortcut: R");
                    break;
                case PixelTool.FilledRectangle:
                    icon = SafeGetIcon("RectTool", "d_RectTool");
                    text = Tr("⬛ Chữ nhật đặc", "⬛ Filled Rect");
                    tooltip = Tr("Vẽ hình chữ nhật tô đặc kín màu pixel.", "Draw a solid filled rectangle.");
                    break;
                case PixelTool.Circle:
                    icon = SafeGetIcon("d_WheelJoint2D Icon", "d_SphereCollider Icon");
                    text = Tr("⭕ Hình tròn (C)", "⭕ Circle (C)");
                    tooltip = Tr("Vẽ viền đường tròn pixel.\nPhím tắt: C", "Draw an outlined pixel circle.\nShortcut: C");
                    break;
                case PixelTool.FilledCircle:
                    icon = SafeGetIcon("d_WheelJoint2D Icon", "d_SphereCollider Icon");
                    text = Tr("🟢 Hình tròn đặc", "🟢 Filled Circle");
                    tooltip = Tr("Vẽ hình tròn tô đặc kín màu pixel.", "Draw a solid filled circle.");
                    break;
                case PixelTool.LightenDarken:
                    icon = SafeGetIcon("DirectionalLight Icon", "d_DirectionalLight Icon", "LightmapEditor.ActiveLight");
                    text = Tr("💡 Tăng/Giảm sáng (U)", "💡 Lighten/Dark (U)");
                    tooltip = Tr("Tăng hoặc giảm độ sáng của pixel (Dodge/Burn).\nPhím tắt: U\n- Chuột trái: Làm sáng\n- Chuột phải / Giữ Shift: Làm tối",
                                 "Adjust pixel brightness (Dodge/Burn).\nShortcut: U");
                    break;
            }

            return new GUIContent(text, icon, tooltip);
        }
        #endregion

        #region Canvas & Column Layout
        private void DrawCenterColumn()
        {
            float totalCenterHeight = position.height - 22f /* top toolbar */ - 22f /* bottom status bar */;
            float currentTimelineH = showTimeline ? Mathf.Clamp(timelineHeight, 130f, totalCenterHeight - 120f) : 0f;
            float canvasAllocatedH = totalCenterHeight - currentTimelineH - (showTimeline ? 5f : 0f);

            EditorGUILayout.BeginVertical(GUILayout.ExpandWidth(true), GUILayout.Height(totalCenterHeight));

            // 1. Center Canvas with calculated height
            Rect canvasArea = GUILayoutUtility.GetRect(50, canvasAllocatedH, GUILayout.ExpandWidth(true), GUILayout.Height(canvasAllocatedH));
            canvasScreenRect = canvasArea;

            EditorGUI.DrawRect(canvasArea, new Color(0.12f, 0.12f, 0.14f, 1f));

            if (Event.current.type == EventType.Repaint)
            {
                RenderCanvasContent(canvasArea);
            }

            HandleCanvasInput(canvasArea);

            // 2. Timeline with guaranteed height
            if (showTimeline)
            {
                DrawTimelineSplitter();
                DrawAsepriteTimeline(currentTimelineH);
            }

            EditorGUILayout.EndVertical();
        }

        private void RenderCanvasContent(Rect canvasArea)
        {
            GUI.BeginClip(canvasArea);

            float w = canvasWidth * zoomLevel;
            float h = canvasHeight * zoomLevel;
            Rect drawRect = new Rect(panOffset.x, panOffset.y, w, h);

            // 1. Checkerboard background
            if (checkerTexture != null)
            {
                float checkerTileSize = 16f;
                Rect uvRect = new Rect(0, 0, w / checkerTileSize, h / checkerTileSize);
                GUI.DrawTextureWithTexCoords(drawRect, checkerTexture, uvRect, false);
            }

            // 2. Aseprite-Style Onion Skinning
            if (onionSkinning && frames.Count > 1 && !isPlaying)
            {
                if (onionPrevTexture != null) GUI.DrawTexture(drawRect, onionPrevTexture, ScaleMode.StretchToFill, true);
                if (onionNextTexture != null) GUI.DrawTexture(drawRect, onionNextTexture, ScaleMode.StretchToFill, true);
            }

            // 3. Current Texture Buffer
            Texture2D activeTex = (isPlaying && frames.Count > 1 && playbackFrame >= 0 && playbackFrame < frames.Count)
                ? frames[playbackFrame].compositeThumbnail
                : previewTexture;

            if (activeTex != null)
            {
                GUI.DrawTexture(drawRect, activeTex, ScaleMode.StretchToFill, true);
            }

            // 4. Grid lines
            if (showGrid && zoomLevel >= 4f)
            {
                Handles.color = new Color(0.5f, 0.5f, 0.5f, Mathf.Clamp01((zoomLevel - 4f) / 10f) * 0.35f);
                for (int x = 0; x <= canvasWidth; x++)
                {
                    float px = panOffset.x + x * zoomLevel;
                    Handles.DrawLine(new Vector3(px, panOffset.y, 0), new Vector3(px, panOffset.y + h, 0));
                }
                for (int y = 0; y <= canvasHeight; y++)
                {
                    float py = panOffset.y + y * zoomLevel;
                    Handles.DrawLine(new Vector3(panOffset.x, py, 0), new Vector3(panOffset.x + w, py, 0));
                }
            }

            // 5. Border around canvas
            Handles.color = new Color(0.85f, 0.85f, 0.85f, 0.9f);
            Handles.DrawPolyLine(
                new Vector3(panOffset.x, panOffset.y, 0),
                new Vector3(panOffset.x + w, panOffset.y, 0),
                new Vector3(panOffset.x + w, panOffset.y + h, 0),
                new Vector3(panOffset.x, panOffset.y + h, 0),
                new Vector3(panOffset.x, panOffset.y, 0)
            );

            // 6. Symmetry Axis Guide
            if (currentTool == PixelTool.MirrorPen)
            {
                Handles.color = new Color(0.2f, 0.85f, 1f, 0.7f);
                if (mirrorHorizontal)
                {
                    float midX = panOffset.x + (canvasWidth * 0.5f) * zoomLevel;
                    Handles.DrawLine(new Vector3(midX, panOffset.y, 0), new Vector3(midX, panOffset.y + h, 0));
                }
                if (mirrorVertical)
                {
                    float midY = panOffset.y + (canvasHeight * 0.5f) * zoomLevel;
                    Handles.DrawLine(new Vector3(panOffset.x, midY, 0), new Vector3(panOffset.x + w, midY, 0));
                }
            }

            // 7. MS Paint Curve Control Points Guide
            if (currentTool == PixelTool.Curve && curveStep > 0)
            {
                Handles.color = new Color(0.1f, 1f, 0.5f, 0.8f);
                Vector2 s0 = PixelToScreen(curveP0);
                Vector2 s3 = PixelToScreen(curveP3);
                Handles.DrawWireDisc(s0, Vector3.forward, 4f);
                Handles.DrawWireDisc(s3, Vector3.forward, 4f);

                if (curveStep >= 1)
                {
                    Vector2 s1 = PixelToScreen(curveP1);
                    Handles.color = Color.magenta;
                    Handles.DrawWireDisc(s1, Vector3.forward, 5f);
                    Handles.DrawLine(s0, s1);
                }
                if (curveStep >= 2)
                {
                    Vector2 s2 = PixelToScreen(curveP2);
                    Handles.color = Color.cyan;
                    Handles.DrawWireDisc(s2, Vector3.forward, 5f);
                    Handles.DrawLine(s3, s2);
                }
            }

            // 8. Selection Gizmo (Marching Ants + Rotation Handle)
            if (hasSelection && currentTool == PixelTool.Selection && selectionDragMode != SelectionDragMode.CreatingBox && selectionBox.width > 0 && selectionBox.height > 0)
            {
                float selCenterPX = selectionBox.x + floatingOffset.x + selectionBox.width * 0.5f;
                float selCenterPY = selectionBox.y + floatingOffset.y + selectionBox.height * 0.5f;

                float radians = selectionRotation * Mathf.Deg2Rad;
                float cosA = Mathf.Cos(radians);
                float sinA = Mathf.Sin(radians);

                float halfW = selectionBox.width * 0.5f;
                float halfH = selectionBox.height * 0.5f;

                Vector2[] localCorners = new Vector2[]
                {
                    new Vector2(-halfW, -halfH), // 0: Bottom-Left
                    new Vector2(halfW, -halfH),  // 1: Bottom-Right
                    new Vector2(halfW, halfH),   // 2: Top-Right (top on screen)
                    new Vector2(-halfW, halfH)   // 3: Top-Left (top on screen)
                };

                Vector3[] screenCorners = new Vector3[4];
                for (int i = 0; i < 4; i++)
                {
                    float rx = cosA * localCorners[i].x - sinA * localCorners[i].y;
                    float ry = sinA * localCorners[i].x + cosA * localCorners[i].y;

                    float px = selCenterPX + rx;
                    float py = selCenterPY + ry;

                    screenCorners[i] = new Vector3(
                        panOffset.x + px * zoomLevel,
                        panOffset.y + (canvasHeight - py) * zoomLevel,
                        0f
                    );
                }

                if (Mathf.Abs(selectionRotation) < 0.01f)
                {
                    float minSX = Mathf.Min(screenCorners[0].x, screenCorners[1].x);
                    float minSY = Mathf.Min(screenCorners[2].y, screenCorners[3].y);
                    float boxW = Mathf.Abs(screenCorners[1].x - screenCorners[0].x);
                    float boxH = Mathf.Abs(screenCorners[0].y - screenCorners[3].y);
                    Handles.DrawSolidRectangleWithOutline(new Rect(minSX, minSY, boxW, boxH), new Color(0.2f, 0.6f, 1f, 0.15f), Color.clear);
                }

                // Marching Ants outline
                Handles.color = Color.white;
                Handles.DrawDottedLine(screenCorners[0], screenCorners[1], 4f);
                Handles.DrawDottedLine(screenCorners[1], screenCorners[2], 4f);
                Handles.DrawDottedLine(screenCorners[2], screenCorners[3], 4f);
                Handles.DrawDottedLine(screenCorners[3], screenCorners[0], 4f);

                Handles.color = new Color(0f, 0f, 0f, 0.7f);
                Handles.DrawDottedLine(screenCorners[0] + new Vector3(1, 1, 0), screenCorners[1] + new Vector3(1, 1, 0), 4f);
                Handles.DrawDottedLine(screenCorners[1] + new Vector3(1, 1, 0), screenCorners[2] + new Vector3(1, 1, 0), 4f);
                Handles.DrawDottedLine(screenCorners[2] + new Vector3(1, 1, 0), screenCorners[3] + new Vector3(1, 1, 0), 4f);
                Handles.DrawDottedLine(screenCorners[3] + new Vector3(1, 1, 0), screenCorners[0] + new Vector3(1, 1, 0), 4f);

                Handles.color = Color.cyan;
                for (int i = 0; i < 4; i++)
                {
                    Handles.DrawSolidDisc(screenCorners[i], Vector3.forward, 4f);
                }

                // Center Move Handle
                Vector2 screenCenter = new Vector2(
                    panOffset.x + selCenterPX * zoomLevel,
                    panOffset.y + (canvasHeight - selCenterPY) * zoomLevel
                );
                Handles.color = new Color(0.2f, 0.7f, 1f, 0.9f);
                Handles.DrawSolidDisc(screenCenter, Vector3.forward, 5f);
                Handles.color = Color.white;
                Handles.DrawWireDisc(screenCenter, Vector3.forward, 5f);

                // Rotation Handle
                Vector2 topMid = ((Vector2)screenCorners[2] + (Vector2)screenCorners[3]) * 0.5f;
                Vector2 handleDir = (topMid - screenCenter).normalized;
                if (handleDir.sqrMagnitude < 0.001f) handleDir = new Vector2(0, -1);
                Vector2 rotHandle = topMid + handleDir * 24f;

                Handles.color = new Color(0.3f, 1f, 0.3f, 0.9f);
                Handles.DrawLine(topMid, (Vector3)rotHandle);
                Handles.DrawSolidDisc(rotHandle, Vector3.forward, 6f);
                Handles.color = new Color(0f, 0.5f, 0f, 1f);
                Handles.DrawWireDisc(rotHandle, Vector3.forward, 6f);
            }

            // 9. Selection drag box preview (while creating)
            if (currentTool == PixelTool.Selection && selectionDragMode == SelectionDragMode.CreatingBox && isDrawing)
            {
                int x0 = Mathf.Clamp(Mathf.Min(strokeStartPixel.x, currentHoverPixel.x), 0, canvasWidth - 1);
                int y0 = Mathf.Clamp(Mathf.Min(strokeStartPixel.y, currentHoverPixel.y), 0, canvasHeight - 1);
                int x1 = Mathf.Clamp(Mathf.Max(strokeStartPixel.x, currentHoverPixel.x), 0, canvasWidth - 1);
                int y1 = Mathf.Clamp(Mathf.Max(strokeStartPixel.y, currentHoverPixel.y), 0, canvasHeight - 1);
                int w1 = x1 - x0 + 1;
                int h1 = y1 - y0 + 1;

                float sx = panOffset.x + x0 * zoomLevel;
                float sy = panOffset.y + (canvasHeight - (y0 + h1)) * zoomLevel;
                float sw = w1 * zoomLevel;
                float sh = h1 * zoomLevel;

                Handles.DrawSolidRectangleWithOutline(new Rect(sx, sy, sw, sh), new Color(0.3f, 0.6f, 1f, 0.2f), Color.clear);

                Handles.color = Color.white;
                Handles.DrawDottedLine(new Vector3(sx, sy, 0), new Vector3(sx + sw, sy, 0), 3f);
                Handles.DrawDottedLine(new Vector3(sx + sw, sy, 0), new Vector3(sx + sw, sy + sh, 0), 3f);
                Handles.DrawDottedLine(new Vector3(sx + sw, sy + sh, 0), new Vector3(sx, sy + sh, 0), 3f);
                Handles.DrawDottedLine(new Vector3(sx, sy + sh, 0), new Vector3(sx, sy, 0), 3f);
            }

            // 10. Hover Brush cursor outline
            if (!isPlaying && currentTool != PixelTool.Selection &&
                currentHoverPixel.x >= 0 && currentHoverPixel.x < canvasWidth &&
                currentHoverPixel.y >= 0 && currentHoverPixel.y < canvasHeight)
            {
                int bHalf = brushSize / 2;
                int minX = Mathf.Max(0, currentHoverPixel.x - bHalf);
                int maxX = Mathf.Min(canvasWidth - 1, minX + brushSize - 1);
                int minY = Mathf.Max(0, currentHoverPixel.y - bHalf);
                int maxY = Mathf.Min(canvasHeight - 1, minY + brushSize - 1);

                float cursorX = panOffset.x + minX * zoomLevel;
                float cursorY = panOffset.y + (canvasHeight - 1 - maxY) * zoomLevel;
                float cursorW = (maxX - minX + 1) * zoomLevel;
                float cursorH = (maxY - minY + 1) * zoomLevel;

                Rect cursorRect = new Rect(cursorX, cursorY, cursorW, cursorH);
                Handles.DrawSolidRectangleWithOutline(cursorRect, Color.clear, Color.yellow);
            }

            GUI.EndClip();
        }

        private void DrawRightPanel(float totalHeight)
        {
            EditorGUILayout.BeginVertical(EditorStyles.helpBox, GUILayout.Width(rightPanelWidth), GUILayout.Height(totalHeight));
            rightScroll = EditorGUILayout.BeginScrollView(rightScroll, false, true, GUILayout.Width(rightPanelWidth), GUILayout.Height(totalHeight));

            GUILayout.Label(Tr("XEM TRƯỚC (PREVIEW)", "PREVIEW (1:1 & Scaled)"), headerStyle);
            EditorGUILayout.Space(2);

            Texture2D displayTex = previewTexture;
            if (isPlaying && frames.Count > 1 && playbackFrame >= 0 && playbackFrame < frames.Count)
            {
                displayTex = frames[playbackFrame].compositeThumbnail;
            }

            if (displayTex != null)
            {
                // 1:1 Preview
                Rect r1 = GUILayoutUtility.GetRect(canvasWidth, canvasHeight, GUILayout.ExpandWidth(false), GUILayout.ExpandHeight(false));
                GUI.DrawTexture(r1, displayTex, ScaleMode.ScaleToFit, true);
                GUILayout.Label(Tr($"Gốc: {canvasWidth}x{canvasHeight}px", $"Original: {canvasWidth}x{canvasHeight}px"), EditorStyles.miniLabel);

                EditorGUILayout.Space(6);

                // Scaled Preview
                float previewBoxSize = Mathf.Min(rightPanelWidth - 25f, 160f);
                Rect rScaled = GUILayoutUtility.GetRect(previewBoxSize, previewBoxSize);
                EditorGUI.DrawRect(rScaled, new Color(0.1f, 0.1f, 0.1f, 1f));
                if (checkerTexture != null) GUI.DrawTexture(rScaled, checkerTexture, ScaleMode.StretchToFill);
                GUI.DrawTexture(rScaled, displayTex, ScaleMode.ScaleToFit, true);
            }

            EditorGUILayout.Space(10);
            GUILayout.Label(Tr("LAYER ĐANG CHỌN", "ACTIVE LAYER"), headerStyle);

            if (currentLayerIndex >= 0 && currentLayerIndex < layers.Count)
            {
                var curL = layers[currentLayerIndex];
                curL.name = EditorGUILayout.TextField(curL.name);

                EditorGUILayout.BeginHorizontal();
                curL.isVisible = EditorGUILayout.ToggleLeft("Hiện (Eye)", curL.isVisible, GUILayout.Width(85));
                curL.isLocked = EditorGUILayout.ToggleLeft("Khóa (Lock)", curL.isLocked, GUILayout.Width(85));
                EditorGUILayout.EndHorizontal();

                EditorGUILayout.BeginHorizontal();
                GUILayout.Label("Opacity:", GUILayout.Width(50));
                float prevOp = curL.opacity;
                curL.opacity = EditorGUILayout.Slider(curL.opacity, 0f, 1f);
                if (Mathf.Abs(prevOp - curL.opacity) > 0.01f) RebuildPreviewTexture();
                EditorGUILayout.EndHorizontal();
            }

            EditorGUILayout.Space(8);
            GUILayout.Label(Tr("BIẾN ĐỔI (TRANSFORM)", "TRANSFORM"), headerStyle);

            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button(Tr("Lật Ngang", "Flip X"), EditorStyles.miniButton)) FlipHorizontal();
            if (GUILayout.Button(Tr("Lật Dọc", "Flip Y"), EditorStyles.miniButton)) FlipVertical();
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button(Tr("Xoay 90° CW", "Rot 90° CW"), EditorStyles.miniButton)) Rotate90CW();
            if (GUILayout.Button(Tr("Xoay 90° CCW", "Rot 90° CCW"), EditorStyles.miniButton)) Rotate90CCW();
            EditorGUILayout.EndHorizontal();

            if (hasSelection && isFloatingSelection)
            {
                EditorGUILayout.Space(2);
                GUILayout.Label(Tr($"Vùng chọn đang nổi ({selectionRotation:F0}°)", $"Floating Selection ({selectionRotation:F0}°)"), EditorStyles.miniBoldLabel);
                EditorGUILayout.BeginHorizontal();
                if (GUILayout.Button("-90°", EditorStyles.miniButton)) RotateSelectionBy(-90f);
                if (GUILayout.Button("+90°", EditorStyles.miniButton)) RotateSelectionBy(90f);
                if (GUILayout.Button(Tr("Chốt", "Commit"), EditorStyles.miniButton)) CommitFloatingSelection();
                EditorGUILayout.EndHorizontal();
            }

            EditorGUILayout.Space(4);
            GUILayout.Label(Tr("Dịch chuyển Pixel (Layer này)", "Shift Pixels (Layer)"), EditorStyles.miniBoldLabel);
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("←", EditorStyles.miniButton)) ShiftCanvas(-1, 0);
            if (GUILayout.Button("→", EditorStyles.miniButton)) ShiftCanvas(1, 0);
            if (GUILayout.Button("↑", EditorStyles.miniButton)) ShiftCanvas(0, 1);
            if (GUILayout.Button("↓", EditorStyles.miniButton)) ShiftCanvas(0, -1);
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.Space(8);
            GUILayout.Label(Tr("THAO TÁC KHÁC", "CANVAS ACTIONS"), headerStyle);
            if (GUILayout.Button(Tr("Xóa Cel này (Trong suốt)", "Clear Cel (Transparent)"), EditorStyles.miniButton))
            {
                RecordUndo();
                var buf = CurrentActiveCelPixels;
                for (int i = 0; i < buf.Length; i++) buf[i] = new Color32(0, 0, 0, 0);
                RebuildPreviewTexture();
            }

            if (GUILayout.Button(Tr("Đảo màu Cel (Invert)", "Invert Cel Colors"), EditorStyles.miniButton))
            {
                InvertColors();
            }

            EditorGUILayout.EndScrollView();
            EditorGUILayout.EndVertical();
        }

        private void DrawBottomStatusBar()
        {
            EditorGUILayout.BeginHorizontal(EditorStyles.helpBox, GUILayout.Height(22));

            string coordsText = (currentHoverPixel.x >= 0 && currentHoverPixel.x < canvasWidth && currentHoverPixel.y >= 0 && currentHoverPixel.y < canvasHeight)
                ? $"X: {currentHoverPixel.x}, Y: {currentHoverPixel.y}"
                : "X: --, Y: --";

            GUILayout.Label(coordsText, infoLabelStyle, GUILayout.Width(100));
            GUILayout.Label(Tr($"Kích thước: {canvasWidth}x{canvasHeight}px", $"Size: {canvasWidth}x{canvasHeight}px"), infoLabelStyle, GUILayout.Width(120));
            GUILayout.Label(Tr($"Frame: {currentFrameIndex + 1}/{frames.Count}", $"Frame: {currentFrameIndex + 1}/{frames.Count}"), infoLabelStyle, GUILayout.Width(90));

            string layerInfo = (currentLayerIndex >= 0 && currentLayerIndex < layers.Count) ? layers[currentLayerIndex].name : "--";
            GUILayout.Label(Tr($"Layer: {layerInfo}", $"Layer: {layerInfo}"), infoLabelStyle, GUILayout.Width(110));

            if (!string.IsNullOrEmpty(targetAssetPath))
            {
                GUILayout.Label($"{Tr("Tệp:", "File:")} {Path.GetFileName(targetAssetPath)}", infoLabelStyle);
            }

            GUILayout.FlexibleSpace();
            GUILayout.Label(Tr("Phím tắt: [Shift+N] Layer mới [Alt+N] Frame mới [Alt+D] Nhân bản [Del] Xóa [Space] Phát [W] Đũa phép",
                               "Keys: [Shift+N] New Layer [Alt+N] New Frame [Alt+D] Duplicate [Del] Delete [Space] Play [W] Wand"), EditorStyles.miniLabel);

            EditorGUILayout.EndHorizontal();
        }

        private Vector2 PixelToScreen(Vector2Int p)
        {
            return new Vector2(
                panOffset.x + (p.x + 0.5f) * zoomLevel,
                panOffset.y + (canvasHeight - 1 - p.y + 0.5f) * zoomLevel
            );
        }

        private Vector2Int ScreenToPixelCoords(Vector2 localMouse)
        {
            float normX = (localMouse.x - panOffset.x) / zoomLevel;
            float normY = (localMouse.y - panOffset.y) / zoomLevel;

            int px = Mathf.FloorToInt(normX);
            int py = canvasHeight - 1 - Mathf.FloorToInt(normY);

            return new Vector2Int(px, py);
        }
        #endregion
    }
}
