using System.Collections.Generic;
using UnityEngine;

namespace FlorestaBicicleta
{
    /// <summary>
    /// Obstáculo físico natural na trilha (Pedra, Raiz ou Tronco) em Y = WorldDepth.PlayableGroundY.
    /// Possui colisão física real contra penetração: a bicicleta NÃO atravessa o obstáculo pelo chão —
    /// é bloqueada/recuada suavemente até que a menina salte por cima (W / Pular)!
    /// </summary>
    public class TrailObstacle : MonoBehaviour
    {
        public static readonly List<TrailObstacle> ActiveObstacles = new List<TrailObstacle>();

        public enum ObstacleKind { Pedra, Tronco, Raiz }
        public ObstacleKind kind;
        public string DisplayName => kind == ObstacleKind.Pedra ? "pedra" : (kind == ObstacleKind.Tronco ? "tronco" : "raiz");
        public float HalfBlockWidth => kind == ObstacleKind.Tronco ? 0.68f : 0.56f;
        public float JumpClearanceHeight => 0.48f;

        private float lastHitTime = -3f;
        private bool rewardedJumpOver = false;

        private void OnEnable()
        {
            if (!ActiveObstacles.Contains(this)) ActiveObstacles.Add(this);
        }

        private void OnDisable()
        {
            ActiveObstacles.Remove(this);
        }

        private void OnDestroy()
        {
            ActiveObstacles.Remove(this);
        }

        public void Setup(ObstacleKind obstacleKind)
        {
            kind = obstacleKind;
            SpriteRenderer sr = gameObject.AddComponent<SpriteRenderer>();
            sr.sprite = CreateObstacleSprite(kind);
            sr.sortingOrder = WorldDepth.PlayableObstacle;

            BoxCollider2D col = gameObject.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = new Vector2(HalfBlockWidth * 2f, 0.72f);
            col.offset = new Vector2(0f, 0.36f);
        }

        public bool TryHit()
        {
            if (Time.time - lastHitTime < 1.5f) return false;
            lastHitTime = Time.time;
            return true;
        }

        public bool TryRewardJumpOver()
        {
            if (rewardedJumpOver) return false;
            rewardedJumpOver = true;
            return true;
        }

        private static Sprite CreateObstacleSprite(ObstacleKind kind)
        {
            if (kind == ObstacleKind.Tronco)
            {
                Sprite storybookLog = BiomePropsFactory.CreateTrailLogSprite();
                if (storybookLog != null) return storybookLog;
            }

            int w = 160, h = 96;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;
            Color[] clear = new Color[w * h];
            for (int i = 0; i < clear.Length; i++) clear[i] = Color.clear;
            tex.SetPixels(clear);

            void Ellipse(int cx, int cy, int rx, int ry, Color c)
            {
                for (int y = cy - ry; y <= cy + ry; y++)
                {
                    if (y < 0 || y >= h) continue;
                    for (int x = cx - rx; x <= cx + rx; x++)
                    {
                        if (x < 0 || x >= w) continue;
                        float nx = (x - cx) / (float)Mathf.Max(1, rx);
                        float ny = (y - cy) / (float)Mathf.Max(1, ry);
                        if (nx * nx + ny * ny <= 1f) tex.SetPixel(x, y, c);
                    }
                }
            }

            void Circle(int cx, int cy, int r, Color c) => Ellipse(cx, cy, r, r, c);

            void Rect(int x0, int y0, int x1, int y1, Color c)
            {
                int minX = Mathf.Max(0, x0), maxX = Mathf.Min(w - 1, x1);
                int minY = Mathf.Max(0, y0), maxY = Mathf.Min(h - 1, y1);
                for (int y = minY; y <= maxY; y++)
                    for (int x = minX; x <= maxX; x++)
                        tex.SetPixel(x, y, c);
            }

            Color ink = new Color(0.22f, 0.10f, 0.07f, 1f);
            Color mossDark = new Color(0.22f, 0.48f, 0.16f, 1f);
            Color mossLight = new Color(0.46f, 0.72f, 0.24f, 1f);
            Color contactShadow = new Color(0.06f, 0.12f, 0.08f, 0.34f);

            // Sombra elíptica suave na base (sem barra retangular dura!)
            Ellipse(80, 10, 56, 7, contactShadow);

            if (kind == ObstacleKind.Pedra)
            {
                Color stoneDark = new Color(0.46f, 0.44f, 0.42f, 1f);
                Color stoneMid = new Color(0.64f, 0.61f, 0.57f, 1f);
                Color stoneLight = new Color(0.82f, 0.79f, 0.74f, 1f);

                // Rocha principal esculpida com contorno #381A12 e musgo no topo
                Ellipse(76, 34, 42, 26, ink);
                Ellipse(76, 34, 38, 22, stoneDark);
                Ellipse(72, 37, 31, 17, stoneMid);
                Ellipse(66, 42, 20, 10, stoneLight);

                // Segunda pedra menor apoiada à direita
                Ellipse(112, 24, 24, 16, ink);
                Ellipse(112, 24, 20, 12, stoneDark);
                Ellipse(109, 26, 14, 8, stoneMid);

                // Tufos de musgo e florzinha silvestre na base da rocha
                Ellipse(52, 18, 20, 9, ink);
                Ellipse(52, 18, 17, 6, mossDark);
                Ellipse(50, 20, 11, 4, mossLight);
                Circle(44, 23, 5, ink);
                Circle(44, 23, 3, new Color(1f, 0.88f, 0.26f, 1f));
            }
            else if (kind == ObstacleKind.Tronco)
            {
                Color softInk = new Color(0.24f, 0.14f, 0.09f, 0.86f);
                Color barkShadow = new Color(0.32f, 0.17f, 0.09f, 1f);
                Color barkDark = new Color(0.45f, 0.25f, 0.13f, 1f);
                Color barkMid = new Color(0.62f, 0.38f, 0.19f, 1f);
                Color barkLight = new Color(0.77f, 0.53f, 0.28f, 1f);
                Color ringLight = new Color(0.92f, 0.77f, 0.52f, 1f);
                Color ringMid = new Color(0.76f, 0.54f, 0.30f, 1f);

                // Sombra de contato em camadas suaves integrando o tronco à terra
                Ellipse(80, 11, 62, 9, new Color(0.14f, 0.12f, 0.07f, 0.14f));
                Ellipse(80, 11, 52, 6, new Color(0.12f, 0.10f, 0.06f, 0.26f));

                // Corpo do tronco com leve curvatura orgânica, sombreamento cilíndrico e veios naturais da casca
                for (int x = 28; x <= 130; x++)
                {
                    float t = (x - 28f) / 102f;
                    int curve = Mathf.RoundToInt(Mathf.Sin(t * Mathf.PI) * 2.2f);
                    int yBot = 13 + curve;
                    int yTop = 51 + curve - Mathf.RoundToInt(t * 2.0f);
                    tex.SetPixel(x, yBot - 1, softInk);
                    tex.SetPixel(x, yTop + 1, softInk);
                    for (int y = yBot; y <= yTop; y++)
                    {
                        float ny = (y - yBot) / (float)Mathf.Max(1, yTop - yBot);
                        float grain = Mathf.Sin(x * 0.11f + y * 0.42f) + Mathf.Sin(x * 0.05f - y * 0.24f) * 0.5f;
                        Color c = Color.Lerp(barkShadow, barkMid, Mathf.SmoothStep(0.05f, 0.52f, ny));
                        if (ny > 0.62f)
                            c = Color.Lerp(c, barkLight, Mathf.SmoothStep(0.62f, 0.94f, ny));
                        if (grain < -0.78f && ny > 0.16f && ny < 0.86f)
                            c = Color.Lerp(c, barkDark, 0.65f);
                        tex.SetPixel(x, y, c);
                    }
                }

                // Extremidade direita arredondada e levemente sombreada
                Ellipse(129, 31, 13, 19, softInk);
                Ellipse(128, 31, 11, 17, barkDark);
                Ellipse(126, 33, 8, 14, barkMid);

                // Corte transversal da madeira à esquerda com anéis suaves
                Ellipse(30, 32, 14, 19, softInk);
                Ellipse(30, 32, 12, 17, ringLight);
                Ellipse(30, 32, 9, 12, ringMid);
                Ellipse(30, 32, 6, 8, ringLight);
                Ellipse(30, 32, 3, 4, barkDark);

                // Musgo suave sobre o dorso do tronco e pequeno cogumelo silvestre
                Ellipse(84, 50, 21, 6, mossDark);
                Ellipse(81, 52, 14, 4, mossLight);
                Ellipse(69, 49, 8, 4, mossDark);
                Rect(92, 52, 95, 58, new Color(0.94f, 0.89f, 0.78f, 1f));
                Ellipse(94, 59, 6, 4, softInk);
                Ellipse(94, 59, 5, 3, new Color(0.86f, 0.30f, 0.25f, 1f));
                tex.SetPixel(92, 60, new Color(1f, 0.97f, 0.90f, 1f));
                tex.SetPixel(96, 59, new Color(1f, 0.97f, 0.90f, 1f));

                // Pequenos tufos de relva ancorando as pontas do tronco ao chão
                Ellipse(42, 14, 7, 3, mossDark);
                Ellipse(41, 15, 4, 2, mossLight);
                Ellipse(118, 14, 8, 3, mossDark);
                Ellipse(117, 15, 5, 2, mossLight);
            }
            else // Raiz
            {
                Color rootDark = new Color(0.46f, 0.24f, 0.11f, 1f);
                Color rootMid = new Color(0.68f, 0.40f, 0.19f, 1f);
                Color rootLight = new Color(0.84f, 0.56f, 0.29f, 1f);

                // Raízes arqueadas entrelaçadas com contorno #381A12 e brotos floridos
                Ellipse(52, 24, 28, 15, ink);
                Ellipse(52, 24, 24, 11, rootDark);
                Ellipse(50, 26, 18, 7, rootMid);

                Ellipse(84, 30, 30, 18, ink);
                Ellipse(84, 30, 26, 14, rootMid);
                Ellipse(82, 34, 18, 8, rootLight);

                Ellipse(112, 22, 24, 13, ink);
                Ellipse(112, 22, 20, 9, rootDark);
                Ellipse(110, 24, 14, 6, rootMid);

                // Folhinhas e flor silvestre brotando da raiz
                Ellipse(78, 46, 12, 7, ink);
                Ellipse(78, 46, 9, 4, mossLight);
                Circle(84, 50, 6, ink);
                Circle(84, 50, 4, new Color(1f, 0.52f, 0.70f, 1f));
                Circle(84, 50, 1, Color.white);
            }

            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 10f / (float)h), 92f);
        }
    }
}
