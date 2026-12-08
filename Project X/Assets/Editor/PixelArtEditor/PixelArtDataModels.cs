using System;
using System.Collections.Generic;
using UnityEngine;

namespace PixelEditor
{
    public enum PixelTool
    {
        Selection,
        MagicWand,
        Pen,
        MirrorPen,
        Eraser,
        PaintBucket,
        ColorPicker,
        Line,
        Curve,
        Rectangle,
        FilledRectangle,
        Circle,
        FilledCircle,
        LightenDarken
    }

    public enum EditorLanguage
    {
        Vietnamese,
        English
    }

    [System.Serializable]
    public class PixelLayer
    {
        public string name = "Layer 1";
        public bool isVisible = true;
        public bool isLocked = false;
        public float opacity = 1.0f;

        public PixelLayer(string name = "Layer 1")
        {
            this.name = name;
            this.isVisible = true;
            this.isLocked = false;
            this.opacity = 1.0f;
        }
    }

    [System.Serializable]
    public class LayerCel
    {
        public Color32[] pixels;
        public Texture2D thumbnail;

        public LayerCel(int width, int height, Color32[] initialPixels = null)
        {
            pixels = new Color32[width * height];
            if (initialPixels != null && initialPixels.Length == pixels.Length)
            {
                Array.Copy(initialPixels, pixels, pixels.Length);
            }
            else
            {
                for (int i = 0; i < pixels.Length; i++) pixels[i] = new Color32(0, 0, 0, 0);
            }
            UpdateThumbnail(width, height);
        }

        public bool HasContent()
        {
            if (pixels == null) return false;
            for (int i = 0; i < pixels.Length; i++)
            {
                if (pixels[i].a > 0) return true;
            }
            return false;
        }

        public void UpdateThumbnail(int width, int height)
        {
            if (thumbnail == null || thumbnail.width != width || thumbnail.height != height)
            {
                if (thumbnail != null) UnityEngine.Object.DestroyImmediate(thumbnail);
                thumbnail = new Texture2D(width, height, TextureFormat.RGBA32, false)
                {
                    filterMode = FilterMode.Point,
                    wrapMode = TextureWrapMode.Clamp
                };
            }
            thumbnail.SetPixels32(pixels);
            thumbnail.Apply();
        }

        public void Dispose()
        {
            if (thumbnail != null)
            {
                UnityEngine.Object.DestroyImmediate(thumbnail);
                thumbnail = null;
            }
        }
    }

    [System.Serializable]
    public class AnimationFrame
    {
        public List<LayerCel> cels = new List<LayerCel>();
        public Texture2D compositeThumbnail;
        public int durationMs = 125; // Default 125ms (~8 FPS)

        public AnimationFrame(int layerCount, int width, int height, int duration = 125)
        {
            durationMs = duration;
            cels = new List<LayerCel>();
            for (int i = 0; i < layerCount; i++)
            {
                cels.Add(new LayerCel(width, height));
            }
        }

        public void UpdateCompositeThumbnail(int width, int height, List<PixelLayer> layersList)
        {
            if (compositeThumbnail == null || compositeThumbnail.width != width || compositeThumbnail.height != height)
            {
                if (compositeThumbnail != null) UnityEngine.Object.DestroyImmediate(compositeThumbnail);
                compositeThumbnail = new Texture2D(width, height, TextureFormat.RGBA32, false)
                {
                    filterMode = FilterMode.Point,
                    wrapMode = TextureWrapMode.Clamp
                };
            }

            Color32[] comp = CompositePixels(width, height, layersList);
            compositeThumbnail.SetPixels32(comp);
            compositeThumbnail.Apply();
        }

        public Color32[] CompositePixels(int width, int height, List<PixelLayer> layersList)
        {
            Color32[] output = new Color32[width * height];
            for (int i = 0; i < output.Length; i++) output[i] = new Color32(0, 0, 0, 0);

            // Composite bottom to top (layer 0 is bottom, layer N-1 is top)
            for (int l = 0; l < layersList.Count; l++)
            {
                if (!layersList[l].isVisible) continue;
                if (l >= cels.Count) continue;

                var celPixels = cels[l].pixels;
                float layerOp = layersList[l].opacity;

                for (int i = 0; i < output.Length; i++)
                {
                    Color32 top = celPixels[i];
                    if (top.a == 0) continue;

                    float topA = (top.a / 255f) * layerOp;
                    if (topA <= 0f) continue;

                    Color32 bot = output[i];
                    float botA = bot.a / 255f;

                    float outA = topA + botA * (1f - topA);
                    if (outA > 0f)
                    {
                        float r = (top.r * topA + bot.r * botA * (1f - topA)) / outA;
                        float g = (top.g * topA + bot.g * botA * (1f - topA)) / outA;
                        float b = (top.b * topA + bot.b * botA * (1f - topA)) / outA;

                        output[i] = new Color32((byte)Mathf.Clamp(Mathf.RoundToInt(r), 0, 255),
                                                (byte)Mathf.Clamp(Mathf.RoundToInt(g), 0, 255),
                                                (byte)Mathf.Clamp(Mathf.RoundToInt(b), 0, 255),
                                                (byte)Mathf.Clamp(Mathf.RoundToInt(outA * 255f), 0, 255));
                    }
                }
            }
            return output;
        }

        public void Dispose()
        {
            if (compositeThumbnail != null)
            {
                UnityEngine.Object.DestroyImmediate(compositeThumbnail);
                compositeThumbnail = null;
            }
            foreach (var c in cels) c.Dispose();
        }
    }
}
