using UnityEngine;

namespace Hotel1.Notebook
{
    /// <summary>
    /// Shared editorial color palette and lightweight procedural sprites/textures
    /// for the detective casebook, typed documents, HUD, and anonymous dossier portraits.
    /// </summary>
    public static class NotebookVisualSkin
    {
        // Cohesive indie mystery palette (matching GameFlowView)
        public static readonly Color LeatherDark = new Color32(34, 26, 21, 255);
        public static readonly Color LeatherEdge = new Color32(58, 45, 34, 255);
        public static readonly Color Brass = new Color32(206, 174, 108, 255);
        public static readonly Color BrassMuted = new Color32(150, 125, 78, 255);
        public static readonly Color PaperLeft = new Color32(236, 229, 213, 255);
        public static readonly Color PaperRight = new Color32(244, 238, 224, 255);
        public static readonly Color PaperCard = new Color32(226, 217, 198, 255);
        public static readonly Color PaperSelected = new Color32(211, 196, 166, 255);
        public static readonly Color PaperRule = new Color32(178, 165, 141, 220);

        public static readonly Color InkDark = new Color32(30, 26, 22, 255);
        public static readonly Color InkMuted = new Color32(94, 82, 68, 255);
        public static readonly Color InkCrimson = new Color32(146, 48, 36, 255);
        public static readonly Color InkForest = new Color32(42, 92, 70, 255);
        public static readonly Color InkSlate = new Color32(52, 72, 92, 255);
        public static readonly Color InkAmber = new Color32(148, 98, 28, 255);

        public static readonly Color DarkCharcoal = new Color32(20, 19, 18, 240);
        public static readonly Color DarkPanel = new Color32(29, 27, 25, 248);
        public static readonly Color Ivory = new Color32(238, 233, 219, 255);
        public static readonly Color MutedLight = new Color32(168, 162, 150, 255);

        private static Sprite _solidSprite;
        private static Sprite _paperSprite;
        private static Sprite _spineShadowSprite;
        private static Sprite _suspectSilhouetteSprite;
        private static Sprite _witnessSilhouetteSprite;

        public static Sprite SolidSprite
        {
            get
            {
                if (_solidSprite == null)
                {
                    var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                    tex.SetPixels(new[] { Color.white, Color.white, Color.white, Color.white });
                    tex.Apply();
                    _solidSprite = Sprite.Create(tex, new Rect(0, 0, 2, 2), new Vector2(0.5f, 0.5f));
                }
                return _solidSprite;
            }
        }

        public static Sprite PaperGrainSprite
        {
            get
            {
                if (_paperSprite == null)
                {
                    const int s = 128;
                    var tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
                    tex.wrapMode = TextureWrapMode.Repeat;
                    var rng = new System.Random(1107);
                    for (int y = 0; y < s; y++)
                    {
                        for (int x = 0; x < s; x++)
                        {
                            // Very subtle low-frequency & fine paper fiber grain (preserves high text readability)
                            float n = (float)(rng.NextDouble() - 0.5) * 0.032f;
                            float fiber = Mathf.Sin((x * 0.14f) + Mathf.Sin(y * 0.09f)) * 0.010f;
                            float v = Mathf.Clamp01(0.985f + n + fiber);
                            tex.SetPixel(x, y, new Color(v, v * 0.992f, v * 0.975f, 1f));
                        }
                    }
                    tex.Apply();
                    _paperSprite = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f));
                }
                return _paperSprite;
            }
        }

        public static Sprite SpineShadowSprite
        {
            get
            {
                if (_spineShadowSprite == null)
                {
                    const int w = 64;
                    var tex = new Texture2D(w, 2, TextureFormat.RGBA32, false);
                    tex.wrapMode = TextureWrapMode.Clamp;
                    for (int x = 0; x < w; x++)
                    {
                        float t = x / (float)(w - 1); // 0..1 across center gutter
                        float dist = Mathf.Abs(t - 0.5f) * 2f; // 0 at center, 1 at edges
                        float a = Mathf.Pow(1f - dist, 2.2f) * 0.34f;
                        Color c = new Color(0.11f, 0.08f, 0.05f, a);
                        tex.SetPixel(x, 0, c);
                        tex.SetPixel(x, 1, c);
                    }
                    tex.Apply();
                    _spineShadowSprite = Sprite.Create(tex, new Rect(0, 0, w, 2), new Vector2(0.5f, 0.5f));
                }
                return _spineShadowSprite;
            }
        }

        public static Sprite GetPortraitSilhouette(bool isSuspect)
        {
            if (isSuspect)
            {
                if (_suspectSilhouetteSprite == null)
                    _suspectSilhouetteSprite = BuildSilhouetteSprite(
                        new Color(0.84f, 0.80f, 0.72f, 1f),
                        new Color(0.24f, 0.20f, 0.17f, 1f));
                return _suspectSilhouetteSprite;
            }
            if (_witnessSilhouetteSprite == null)
                _witnessSilhouetteSprite = BuildSilhouetteSprite(
                    new Color(0.83f, 0.82f, 0.77f, 1f),
                    new Color(0.26f, 0.30f, 0.32f, 1f));
            return _witnessSilhouetteSprite;
        }

        private static Sprite BuildSilhouetteSprite(Color bg, Color fg)
        {
            const int w = 128, h = 152;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;

            for (int py = 0; py < h; py++)
            {
                float v = py / (float)(h - 1);
                for (int px = 0; px < w; px++)
                {
                    float u = px / (float)(w - 1);

                    // Subtle vintage photographic vignette
                    float dx = (u - 0.5f) * 1.4f;
                    float dy = (v - 0.5f) * 1.3f;
                    float vig = Mathf.Clamp01(1f - (dx * dx + dy * dy) * 0.25f);
                    Color c = bg * vig;
                    c.a = 1f;

                    // Anonymous bust silhouette (head + neck + shoulders)
                    float hd = Mathf.Sqrt(Mathf.Pow((u - 0.5f) / 0.19f, 2f) + Mathf.Pow((v - 0.66f) / 0.17f, 2f));
                    float head = 1f - SmoothEdge(0.90f, 1.05f, hd);

                    float nd = Mathf.Sqrt(Mathf.Pow((u - 0.5f) / 0.085f, 2f) + Mathf.Pow((v - 0.48f) / 0.09f, 2f));
                    float neck = 1f - SmoothEdge(0.88f, 1.06f, nd);

                    float sd = Mathf.Sqrt(Mathf.Pow((u - 0.5f) / 0.44f, 2f) + Mathf.Pow((v - 0.12f) / 0.31f, 2f));
                    float shoulders = 1f - SmoothEdge(0.92f, 1.05f, sd);

                    float fig = Mathf.Max(head, Mathf.Max(neck, shoulders));
                    c = Color.Lerp(c, fg, fig);

                    // Fine inner archival border
                    if (px < 3 || px >= w - 3 || py < 3 || py >= h - 3)
                    {
                        c = Color.Lerp(c, fg, 0.35f);
                    }

                    tex.SetPixel(px, py, c);
                }
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f));
        }

        private static float SmoothEdge(float edge0, float edge1, float x)
        {
            float t = Mathf.Clamp01((x - edge0) / (edge1 - edge0));
            return t * t * (3f - 2f * t);
        }
    }
}
