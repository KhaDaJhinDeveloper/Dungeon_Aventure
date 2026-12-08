using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace PixelEditor
{
    public partial class PixelArtEditorWindow : EditorWindow
    {
        [MenuItem("Tools/Pixel Art Editor (Piskel & Aseprite) %#p")]
        [MenuItem("Window/2D/Pixel Art Editor (Aseprite Style)")]
        public static void OpenWindow()
        {
            var window = GetWindow<PixelArtEditorWindow>("Pixel Art Editor");
            window.minSize = new Vector2(920, 640);
            window.Show();
        }

        // --- Preferences Keys ---
        private const string PREF_LANG_KEY = "PixelArtEditor_Lang";
        private const string PREF_LEFT_WIDTH = "PixelArtEditor_LeftWidth";
        private const string PREF_RIGHT_WIDTH = "PixelArtEditor_RightWidth";
        private const string PREF_TIMELINE_HEIGHT = "PixelArtEditor_TimelineHeight";

        private EditorLanguage currentLang = EditorLanguage.Vietnamese;

        // --- Canvas & Texture Data ---
        private int canvasWidth = 32;
        private int canvasHeight = 32;
        private Texture2D previewTexture;
        private Texture2D checkerTexture;
        private Texture2D onionPrevTexture;
        private Texture2D onionNextTexture;
        private Texture2D targetAsset;
        private string targetAssetPath = "";

        // --- Multi-Layer & Frame Animation System ---
        private readonly List<PixelLayer> layers = new List<PixelLayer>();
        private readonly List<AnimationFrame> frames = new List<AnimationFrame>();
        private int currentLayerIndex = 0;
        private int currentFrameIndex = 0;
        private bool isPlaying = false;
        private bool isLooping = true;
        private float globalFps = 8f;
        private double lastAnimTick = 0;
        private int playbackFrame = 0;

        // --- Onion Skinning (Aseprite Style) ---
        private bool onionSkinning = false;
        private float onionAlpha = 0.35f;

        // --- Layout & Panels ---
        private bool showTimeline = true;
        private float timelineHeight = 180f;
        private float leftPanelWidth = 190f;
        private float rightPanelWidth = 220f;
        private bool isResizingLeft = false;
        private bool isResizingRight = false;
        private bool isResizingTimeline = false;
        private const float MinPanelWidth = 140f;
        private const float MaxPanelWidth = 380f;
        private const float SplitterWidth = 5f;
        private Vector2 timelineScroll;

        // --- View / Pan & Zoom ---
        private Vector2 panOffset = Vector2.zero;
        private float zoomLevel = 16f;
        private bool isPanning = false;
        private Vector2 lastMousePanPos;
        private Rect canvasScreenRect;

        // --- Tool Settings ---
        private PixelTool currentTool = PixelTool.Pen;
        private int brushSize = 1;
        private Color primaryColor = Color.black;
        private Color secondaryColor = Color.white;
        private bool mirrorHorizontal = true;
        private bool mirrorVertical = false;
        private bool showGrid = true;
        private float lightenDarkenAmount = 0.1f;

        // --- Undo / Redo System ---
        private readonly Stack<Color32[]> undoStack = new Stack<Color32[]>();
        private readonly Stack<Color32[]> redoStack = new Stack<Color32[]>();
        private const int MaxUndoSteps = 50;

        // --- Drawing States ---
        private bool isDrawing = false;
        private Vector2Int lastDrawnPixel = new Vector2Int(-1, -1);
        private Vector2Int strokeStartPixel = new Vector2Int(-1, -1);
        private Vector2Int currentHoverPixel = new Vector2Int(-1, -1);

        // --- MS Paint Curve Tool State Machine ---
        private int curveStep = 0;
        private Vector2Int curveP0, curveP1, curveP2, curveP3;

        // --- Selection & 360° Transform System ---
        private enum SelectionDragMode
        {
            None,
            CreatingBox,
            MovingMarquee,
            MovingSelection,
            RotatingSelection
        }

        public enum SelectionBehaviorMode
        {
            MoveMarquee,
            CutAndMove
        }

        public enum MagicWandActionMode
        {
            EraseDirectly,
            CreateSelection
        }

        private SelectionBehaviorMode selBehaviorMode = SelectionBehaviorMode.MoveMarquee;
        private MagicWandActionMode magicWandMode = MagicWandActionMode.EraseDirectly;
        private bool magicWandContiguous = true;
        private float magicWandTolerance = 0f;

        private bool hasSelection = false;
        private bool isFloatingSelection = false;
        private RectInt selectionBox = new RectInt(0, 0, 0, 0);
        private Color32[] floatingPixels = null;
        private Vector2 floatingOffset = Vector2.zero;
        private float selectionRotation = 0f; // 0° - 360°
        private SelectionDragMode selectionDragMode = SelectionDragMode.None;
        private Vector2Int selDragStartPixel = new Vector2Int(-1, -1);
        private Vector2 selDragStartOffset = Vector2.zero;
        private float selDragStartAngle = 0f;
        private float selDragStartRotation = 0f;

        // --- Clipboard (Copy / Cut / Paste) ---
        private static Color32[] clipboardPixels = null;
        private static int clipboardWidth = 0;
        private static int clipboardHeight = 0;

        // --- Color Palette ---
        private List<Color> customPalette = new List<Color>()
        {
            Color.black, Color.white, new Color(0.2f, 0.2f, 0.2f), new Color(0.5f, 0.5f, 0.5f),
            new Color(0.85f, 0.85f, 0.85f), new Color(0.85f, 0.15f, 0.15f), new Color(1f, 0.45f, 0.45f),
            new Color(1f, 0.6f, 0f), new Color(1f, 0.92f, 0.05f), new Color(0.2f, 0.8f, 0.2f),
            new Color(0.08f, 0.48f, 0.15f), new Color(0.1f, 0.8f, 1f), new Color(0.15f, 0.4f, 0.95f),
            new Color(0.55f, 0.15f, 0.85f), new Color(0.95f, 0.35f, 0.75f), new Color(0.55f, 0.3f, 0.1f)
        };

        // --- GUI Styles ---
        private GUIStyle headerStyle;
        private GUIStyle toolButtonStyle;
        private GUIStyle activeToolButtonStyle;
        private GUIStyle infoLabelStyle;
        private GUIStyle asepriteHeaderStyle;
        private GUIStyle asepriteActiveHeaderStyle;
        private Vector2 leftScroll;
        private Vector2 rightScroll;
        private int newWidthInput = 32;
        private int newHeightInput = 32;

        public Color32[] CurrentActiveCelPixels
        {
            get
            {
                if (layers.Count == 0 || frames.Count == 0)
                {
                    CreateNewCanvas(canvasWidth, canvasHeight);
                }
                currentFrameIndex = Mathf.Clamp(currentFrameIndex, 0, frames.Count - 1);
                currentLayerIndex = Mathf.Clamp(currentLayerIndex, 0, layers.Count - 1);

                var frame = frames[currentFrameIndex];
                while (frame.cels.Count <= currentLayerIndex)
                {
                    frame.cels.Add(new LayerCel(canvasWidth, canvasHeight));
                }

                return frame.cels[currentLayerIndex].pixels;
            }
        }

        private void OnEnable()
        {
            currentLang = (EditorLanguage)EditorPrefs.GetInt(PREF_LANG_KEY, (int)EditorLanguage.Vietnamese);
            leftPanelWidth = EditorPrefs.GetFloat(PREF_LEFT_WIDTH, 190f);
            rightPanelWidth = EditorPrefs.GetFloat(PREF_RIGHT_WIDTH, 220f);
            timelineHeight = Mathf.Max(EditorPrefs.GetFloat(PREF_TIMELINE_HEIGHT, 180f), 140f);
            showTimeline = true;

            InitCheckerTexture();
            if (layers.Count == 0 || frames.Count == 0)
            {
                CreateNewCanvas(32, 32);
            }
            else
            {
                RebuildPreviewTexture();
            }
            CenterCanvas();
        }

        private void OnDisable()
        {
            EditorPrefs.SetInt(PREF_LANG_KEY, (int)currentLang);
            EditorPrefs.SetFloat(PREF_LEFT_WIDTH, leftPanelWidth);
            EditorPrefs.SetFloat(PREF_RIGHT_WIDTH, rightPanelWidth);
            EditorPrefs.SetFloat(PREF_TIMELINE_HEIGHT, timelineHeight);

            if (previewTexture != null) DestroyImmediate(previewTexture);
            if (checkerTexture != null) DestroyImmediate(checkerTexture);
            if (onionPrevTexture != null) DestroyImmediate(onionPrevTexture);
            if (onionNextTexture != null) DestroyImmediate(onionNextTexture);

            foreach (var f in frames) f.Dispose();
        }

        private void Update()
        {
            if (isPlaying && frames.Count > 1)
            {
                double now = EditorApplication.timeSinceStartup;
                float interval = 1.0f / Mathf.Max(globalFps, 1f);

                if (now - lastAnimTick >= interval)
                {
                    lastAnimTick = now;
                    if (isLooping)
                    {
                        playbackFrame = (playbackFrame + 1) % frames.Count;
                    }
                    else
                    {
                        if (playbackFrame + 1 < frames.Count) playbackFrame++;
                        else isPlaying = false;
                    }
                    Repaint();
                }
            }
        }

        private void InitStyles()
        {
            if (headerStyle == null)
            {
                headerStyle = new GUIStyle(EditorStyles.boldLabel)
                {
                    fontSize = 11,
                    alignment = TextAnchor.MiddleLeft
                };
            }

            if (toolButtonStyle == null)
            {
                toolButtonStyle = new GUIStyle(GUI.skin.button)
                {
                    fontSize = 11,
                    fixedHeight = 28,
                    alignment = TextAnchor.MiddleLeft,
                    imagePosition = ImagePosition.ImageLeft,
                    padding = new RectOffset(6, 6, 2, 2)
                };
            }

            if (activeToolButtonStyle == null)
            {
                activeToolButtonStyle = new GUIStyle(GUI.skin.button)
                {
                    fontSize = 11,
                    fixedHeight = 28,
                    alignment = TextAnchor.MiddleLeft,
                    imagePosition = ImagePosition.ImageLeft,
                    fontStyle = FontStyle.Bold,
                    padding = new RectOffset(6, 6, 2, 2)
                };
                activeToolButtonStyle.normal.textColor = new Color(1f, 0.85f, 0.1f);
            }

            if (infoLabelStyle == null)
            {
                infoLabelStyle = new GUIStyle(EditorStyles.miniLabel)
                {
                    alignment = TextAnchor.MiddleLeft
                };
            }

            if (asepriteHeaderStyle == null)
            {
                asepriteHeaderStyle = new GUIStyle(GUI.skin.box)
                {
                    fontSize = 10,
                    fontStyle = FontStyle.Bold,
                    alignment = TextAnchor.MiddleCenter,
                    padding = new RectOffset(2, 2, 2, 2)
                };
            }

            if (asepriteActiveHeaderStyle == null)
            {
                asepriteActiveHeaderStyle = new GUIStyle(GUI.skin.box)
                {
                    fontSize = 10,
                    fontStyle = FontStyle.Bold,
                    alignment = TextAnchor.MiddleCenter,
                    padding = new RectOffset(2, 2, 2, 2)
                };
                asepriteActiveHeaderStyle.normal.textColor = new Color(1f, 0.85f, 0.2f);
            }
        }

        private void InitCheckerTexture()
        {
            if (checkerTexture != null) return;
            checkerTexture = new Texture2D(16, 16, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Repeat
            };

            Color32 c1 = new Color32(195, 195, 195, 255);
            Color32 c2 = new Color32(240, 240, 240, 255);
            Color32[] cols = new Color32[16 * 16];

            for (int y = 0; y < 16; y++)
            {
                for (int x = 0; x < 16; x++)
                {
                    bool isEven = ((x / 8) + (y / 8)) % 2 == 0;
                    cols[y * 16 + x] = isEven ? c1 : c2;
                }
            }
            checkerTexture.SetPixels32(cols);
            checkerTexture.Apply();
        }

        private void CreateNewCanvas(int width, int height, bool fillTransparent = true)
        {
            width = Mathf.Clamp(width, 1, 512);
            height = Mathf.Clamp(height, 1, 512);

            canvasWidth = width;
            canvasHeight = height;
            newWidthInput = width;
            newHeightInput = height;

            foreach (var f in frames) f.Dispose();
            frames.Clear();
            layers.Clear();

            // Default Layer 1
            layers.Add(new PixelLayer("Layer 1"));
            currentLayerIndex = 0;

            var f1 = new AnimationFrame(1, width, height);
            if (!fillTransparent)
            {
                for (int i = 0; i < f1.cels[0].pixels.Length; i++) f1.cels[0].pixels[i] = new Color32(255, 255, 255, 255);
                f1.cels[0].UpdateThumbnail(width, height);
            }

            frames.Add(f1);
            currentFrameIndex = 0;
            playbackFrame = 0;
            curveStep = 0;

            hasSelection = false;
            isFloatingSelection = false;
            floatingPixels = null;
            floatingOffset = Vector2.zero;
            selectionRotation = 0f;
            selectionDragMode = SelectionDragMode.None;
            selectionBox = new RectInt(0, 0, 0, 0);

            undoStack.Clear();
            redoStack.Clear();

            RebuildPreviewTexture();
            CenterCanvas();
            Repaint();
        }

        private void CenterCanvas()
        {
            if (canvasScreenRect.width <= 0) return;
            float availableWidth = canvasScreenRect.width;
            float availableHeight = canvasScreenRect.height;

            float fitZoomX = (availableWidth * 0.85f) / canvasWidth;
            float fitZoomY = (availableHeight * 0.85f) / canvasHeight;
            zoomLevel = Mathf.Max(1f, Mathf.Min(fitZoomX, fitZoomY));

            float renderedW = canvasWidth * zoomLevel;
            float renderedH = canvasHeight * zoomLevel;

            panOffset = new Vector2(
                (availableWidth - renderedW) * 0.5f,
                (availableHeight - renderedH) * 0.5f
            );
        }

        #region Localization & Icon Helper
        private string Tr(string keyVi, string keyEn)
        {
            return currentLang == EditorLanguage.Vietnamese ? keyVi : keyEn;
        }

        private static Texture SafeGetIcon(params string[] candidateNames)
        {
            if (candidateNames == null) return null;
            foreach (var name in candidateNames)
            {
                if (string.IsNullOrEmpty(name)) continue;
                try
                {
                    var tex = EditorGUIUtility.FindTexture(name);
                    if (tex != null) return tex;
                }
                catch { }
            }
            return null;
        }
        #endregion
    }
}
