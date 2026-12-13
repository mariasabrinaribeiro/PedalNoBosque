using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace FlorestaBicicleta
{
    public enum DayPeriod
    {
        Manha,
        Tarde,
        PorDoSol,
        Noite,
        Madrugada
    }

    /// <summary>
    /// Etapa 6 — Ciclo Completo de Dia e Noite em 5 Períodos (PEDAL NO BOSQUE):
    /// Manhã -> Tarde -> Pôr do Sol -> Noite (lua, estrelas, vaga-lumes, farol na bicicleta) -> Madrugada (encontros raros).
    /// Mantém sempre alta legibilidade para crianças e famílias, com transições suaves de livro ilustrado.
    /// </summary>
    public class DayNightCycleController : MonoBehaviour
    {
        private class FireflyItem
        {
            public Transform tr;
            public SpriteRenderer sr;
            public float offsetX;
            public float baseY;
            public float phase;
            public float speed;
        }

        private class SkyStarItem
        {
            public Transform tr;
            public SpriteRenderer sr;
            public float offsetX;
            public float y;
            public float phase;
        }

        [Header("Duração de cada período (segundos)")]
        public float secondsPerPeriod = 32f;

        public DayPeriod CurrentPeriod { get; private set; } = DayPeriod.Manha;
        public static float CurrentNightStrength { get; private set; } = 0f;
        public float MorningLight { get; private set; } = 1f;
        public float SunsetLight { get; private set; }
        public bool IsNightOrDawn => CurrentPeriod == DayPeriod.Noite || CurrentPeriod == DayPeriod.Madrugada;
        public event System.Action<DayPeriod> OnPeriodChanged;

        private Camera cam;
        private float skyOriginX;
        private Transform bikeTransform;
        private BikeGirlController rider;
        private Material tintMaterial;
        private static readonly int HeadlightId = Shader.PropertyToID("_Headlight");
        private static readonly int LightStrengthId = Shader.PropertyToID("_LightStrength");
        private Image screenTintOverlay;
        private BiomeType currentBiome = BiomeType.CampoFlorido;

        private GameObject bikeHeadlightObj;
        private SpriteRenderer headlightSR;
        private Transform moonTransform;
        private SpriteRenderer moonSR;

        private readonly List<FireflyItem> fireflies = new List<FireflyItem>();
        private readonly List<SkyStarItem> skyStars = new List<SkyStarItem>();

        private float cycleTimer = 0f;
        private float nightStrength = 0f; // 0 = dia pleno, 1 = noite/Bosque da Lua
        private Color currentOverlayColor = Color.clear;

        public void Initialize(Camera targetCamera, Transform playerBike, Image overlayImage)
        {
            cam = targetCamera;
            skyOriginX = cam != null ? cam.transform.position.x : 0f;
            bikeTransform = playerBike;
            screenTintOverlay = overlayImage;
            rider = playerBike != null ? playerBike.GetComponent<BikeGirlController>() : null;
            Shader tintShader = Resources.Load<Shader>("Floresta/WorldLightTint");
            if (screenTintOverlay != null && tintShader != null && tintShader.isSupported)
            {
                tintMaterial = new Material(tintShader);
                screenTintOverlay.material = tintMaterial;
            }

            BuildMoonAndStars();
            BuildBikeHeadlight();
            BuildFireflies();
        }

        public void SetBiome(BiomeType biome)
        {
            currentBiome = biome;
        }

        public static string GetPeriodDisplayName(DayPeriod period)
        {
            switch (period)
            {
                case DayPeriod.Manha:     return "Manhã fresca";
                case DayPeriod.Tarde:     return "Tarde ensolarada";
                case DayPeriod.PorDoSol:  return "Pôr do sol dourado";
                case DayPeriod.Noite:     return "Noite estrelada";
                case DayPeriod.Madrugada: return "Madrugada serena";
                default:                  return "Dia ensolarado";
            }
        }

        public static string GetPeriodNotification(DayPeriod period)
        {
            switch (period)
            {
                case DayPeriod.Manha:
                    return "Bom dia! A manhã clareou no bosque com brisa fresca!";
                case DayPeriod.Tarde:
                    return "Tarde ensolarada! Um ótimo momento para explorar novas trilhas!";
                case DayPeriod.PorDoSol:
                    return "Pôr do Sol dourado pintando as montanhas do bosque!";
                case DayPeriod.Noite:
                    return "Anoiteceu! O farol da bicicleta acendeu e os vaga-lumes apareceram!";
                case DayPeriod.Madrugada:
                    return "Madrugada mágica! Hora de encontros raros e estrelas brilhantes!";
                default:
                    return "";
            }
        }

        private void BuildMoonAndStars()
        {
            GameObject moonObj = new GameObject("LuaBosque");
            moonObj.transform.SetParent(transform, false);
            moonTransform = moonObj.transform;
            moonSR = moonObj.AddComponent<SpriteRenderer>();
            moonSR.sprite = CreateCrescentMoonSprite();
            moonSR.sortingOrder = WorldDepth.BgMountains + 1;
            moonSR.color = new Color(1f, 0.98f, 0.86f, 0f);

            Sprite starSp = CreateTwinkleStarSprite();
            for (int i = 0; i < 18; i++)
            {
                GameObject sObj = new GameObject($"EstrelaCeu_{i}");
                sObj.transform.SetParent(transform, false);
                float sc = Random.Range(0.28f, 0.56f);
                sObj.transform.localScale = new Vector3(sc, sc, 1f);
                SpriteRenderer sr = sObj.AddComponent<SpriteRenderer>();
                sr.sprite = starSp;
                sr.sortingOrder = WorldDepth.SkyStars;
                sr.color = new Color(1f, 0.98f, 0.88f, 0f);

                skyStars.Add(new SkyStarItem
                {
                    tr = sObj.transform,
                    sr = sr,
                    offsetX = Random.Range(-11.5f, 11.5f),
                    y = Random.Range(2.4f, 5.2f),
                    phase = Random.Range(0f, Mathf.PI * 2f)
                });
            }
        }

        private void BuildBikeHeadlight()
        {
            if (bikeTransform == null) return;
            bikeHeadlightObj = new GameObject("FarolBicicleta");
            bikeHeadlightObj.transform.SetParent(bikeTransform, false);
            bikeHeadlightObj.transform.localPosition = new Vector3(.77f, 1.25f, 0f);
            headlightSR = bikeHeadlightObj.AddComponent<SpriteRenderer>();
            headlightSR.sprite = CreateHeadlightBeamSprite();
            headlightSR.sortingOrder = WorldDepth.PlayerSortingGroup - 1;
            headlightSR.color = new Color(1f, 0.95f, 0.68f, 0f);
        }

        private void BuildFireflies()
        {
            Sprite glowSp = CreateFireflySprite();
            for (int i = 0; i < 16; i++)
            {
                GameObject fObj = new GameObject($"VagaLume_{i}");
                fObj.transform.SetParent(transform, false);
                float sc = Random.Range(0.32f, 0.58f);
                fObj.transform.localScale = new Vector3(sc, sc, 1f);
                SpriteRenderer sr = fObj.AddComponent<SpriteRenderer>();
                sr.sprite = glowSp;
                sr.sortingOrder = WorldDepth.FirefliesAndSunMotes;
                sr.color = new Color(1f, 0.96f, 0.46f, 0f);

                fireflies.Add(new FireflyItem
                {
                    tr = fObj.transform,
                    sr = sr,
                    offsetX = Random.Range(-11f, 11f),
                    baseY = Random.Range(-2.6f, 1.8f),
                    phase = Random.Range(0f, Mathf.PI * 2f),
                    speed = Random.Range(0.8f, 1.8f)
                });
            }
        }

        private void LateUpdate()
        {
            cycleTimer += Time.deltaTime;
            float totalDay = secondsPerPeriod * 5f;
            float wrapped = Mathf.Repeat(cycleTimer, totalDay);
            DayPeriod nextPeriod = (DayPeriod)Mathf.Clamp(Mathf.FloorToInt(wrapped / secondsPerPeriod), 0, 4);

            if (nextPeriod != CurrentPeriod)
            {
                CurrentPeriod = nextPeriod;
                OnPeriodChanged?.Invoke(CurrentPeriod);
            }

            // Iluminação alvo (Bosque da Lua traz um toque noturno mágico mesmo de dia!)
            bool inMoonForest = (currentBiome == BiomeType.BosqueDaLua);
            // Blend the visual palette during the last quarter of each period.
            // Gameplay still receives period changes at the original boundaries.
            DayPeriod followingPeriod = (DayPeriod)(((int)CurrentPeriod + 1) % 5);
            float periodProgress = Mathf.Repeat(wrapped, secondsPerPeriod) / secondsPerPeriod;
            float transition = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.75f, 1f, periodProgress));
            MorningLight = Mathf.Lerp(CurrentPeriod == DayPeriod.Manha ? 1f : 0f,
                followingPeriod == DayPeriod.Manha ? 1f : 0f, transition);
            SunsetLight = Mathf.Lerp(CurrentPeriod == DayPeriod.PorDoSol ? 1f : 0f,
                followingPeriod == DayPeriod.PorDoSol ? 1f : 0f, transition);

            Color targetOverlay = Color.Lerp(
                GetTargetOverlayColor(CurrentPeriod, inMoonForest),
                GetTargetOverlayColor(followingPeriod, inMoonForest),
                transition);
            float lightingResponse = 1f - Mathf.Exp(-1.6f * Time.deltaTime);
            currentOverlayColor = Color.Lerp(currentOverlayColor, targetOverlay, lightingResponse);
            if (screenTintOverlay != null) screenTintOverlay.color = currentOverlayColor;

            float targetNight = (CurrentPeriod == DayPeriod.Noite) ? 1f
                              : (CurrentPeriod == DayPeriod.Madrugada ? 0.86f
                              : (inMoonForest ? 0.85f : 0f));
            nightStrength = Mathf.Lerp(nightStrength, targetNight, 1.8f * Time.deltaTime);
            CurrentNightStrength = nightStrength;

            float camX = cam != null ? cam.transform.position.x : 0f;
            float skyTravel = (camX - skyOriginX) * WorldDepth.ParallaxSkyClouds;
            float skySpan = cam != null ? Mathf.Max(28f, 2f * cam.orthographicSize * cam.aspect + 6f) : 28f;

            // Lua e estrelas no céu noturno
            if (moonTransform != null && moonSR != null)
            {
                float halfHeight = cam != null ? cam.orthographicSize : 4.25f;
                float halfWidth = cam != null ? halfHeight * cam.aspect : 7.5f;
                float moonSize = Mathf.Min(1.08f, Mathf.Min(halfHeight * .34f, halfWidth * .6f));
                moonTransform.localScale = Vector3.one * (moonSize / moonSR.sprite.bounds.size.x);
                float moonOffset = halfWidth * (-.46f - .18f * Mathf.Sin(skyTravel / Mathf.Max(halfWidth, 1f)));
                float moonY = (cam != null ? cam.transform.position.y : 1f) + halfHeight * .67f;
                moonTransform.position = new Vector3(camX + moonOffset, moonY, 1f);
                moonSR.color = new Color(1f, 0.98f, 0.86f, nightStrength * 0.92f);
            }

            for (int i = 0; i < skyStars.Count; i++)
            {
                SkyStarItem s = skyStars[i];
                float starOffset = Mathf.Repeat(s.offsetX - skyTravel + skySpan * 0.5f, skySpan) - skySpan * 0.5f;
                s.tr.position = new Vector3(camX + starOffset, s.y, 1f);
                float twinkle = 0.45f + 0.55f * Mathf.Abs(Mathf.Sin(Time.time * 2.2f + s.phase));
                s.sr.color = new Color(1f, 0.98f, 0.88f, nightStrength * twinkle * 0.88f);
            }

            // Farol acolhedor da bicicleta acende à noite/madrugada ou no Bosque da Lua
            if (headlightSR != null)
            {
                bool riding = rider == null || !rider.isOnFoot;
                float direction = rider != null ? rider.FacingDirection : 1f;
                headlightSR.transform.localPosition = new Vector3(.77f * direction, 1.22f, 0f);
                bool hasGoldLantern = PlayerProgressManager.Instance != null && PlayerProgressManager.Instance.GetEquippedId(CustomizationCategory.Acessorios) == "acc_lanterna"; float beamLen = hasGoldLantern ? 1.38f : 1f; headlightSR.transform.localScale = new Vector3(direction * beamLen, hasGoldLantern ? 0.92f : .76f, 1f);
                headlightSR.transform.localRotation = Quaternion.Euler(0f, 0f, -8f * direction);
                headlightSR.color = new Color(1f, .91f, .66f, riding ? nightStrength * .58f : 0f);

                if (tintMaterial != null && cam != null)
                {
                    Vector3 lampFocus = bikeTransform.position + new Vector3(1.85f * direction, .77f, 0f);
                    Vector3 viewport = cam.WorldToViewportPoint(lampFocus);
                    float height = cam.orthographicSize * 2f;
                    tintMaterial.SetVector(HeadlightId, new Vector4(viewport.x, viewport.y,
                        3.05f / (height * cam.aspect), 1.45f / height));
                    tintMaterial.SetFloat(LightStrengthId, riding ? nightStrength * .68f : 0f);
                }
            }

            // Vaga-lumes piscando suavemente
            for (int i = 0; i < fireflies.Count; i++)
            {
                FireflyItem f = fireflies[i];
                f.offsetX += Mathf.Sin(Time.time * 0.5f + f.phase) * f.speed * 0.55f * Time.deltaTime;
                float x = camX + Mathf.Repeat(f.offsetX + 12f, 24f) - 12f;
                float y = f.baseY + Mathf.Sin(Time.time * 2.4f + f.phase) * 0.42f;
                f.tr.position = new Vector3(x, y, 0f);
                float blink = 0.25f + 0.75f * Mathf.Abs(Mathf.Sin(Time.time * 3.1f + f.phase));
                Color col = (i % 3 == 0) ? new Color(0.56f, 0.95f, 1f, 1f) : new Color(1f, 0.95f, 0.45f, 1f);
                col.a = nightStrength * blink * 0.90f;
                if (inMoonForest)
                {
                    Color lunarGlow = new Color32(123, 239, 239, 255);
                    lunarGlow.a = col.a;
                    col = lunarGlow;
                }
                f.sr.color = col;
            }
        }

        private void OnDestroy()
        {
            if (tintMaterial != null) Destroy(tintMaterial);
        }

        private static Color GetTargetOverlayColor(DayPeriod period, bool inMoonForest)
        {
            if (inMoonForest && period != DayPeriod.Noite && period != DayPeriod.Madrugada)
                return new Color32(22, 33, 65, 130);

            switch (period)
            {
                // Iluminação atmosférica sutil: preserva contraste da menina, bicicleta, cachorrinho e animais marrons!
                case DayPeriod.Manha:     return new Color(0.95f, 0.84f, 0.66f, 0.035f);
                case DayPeriod.Tarde:     return new Color(0.95f, 0.84f, 0.66f, 0f);
                case DayPeriod.PorDoSol:  return new Color(0.98f, 0.54f, 0.32f, 0.13f);
                case DayPeriod.Noite:     return new Color32(17, 25, 54, 164);
                case DayPeriod.Madrugada: return new Color32(36, 43, 75, 125);
                default:                  return Color.clear;
            }
        }

        // ─── Sprites Procedurais Noturnos ────────────────────────────

        private static Texture2D Blank(int w, int h)
        {
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;
            Color[] clear = new Color[w * h];
            for (int i = 0; i < clear.Length; i++) clear[i] = Color.clear;
            tex.SetPixels(clear);
            return tex;
        }

        private static Sprite CreateCrescentMoonSprite()
        {
            int s = 80;
            Texture2D tex = Blank(s, s);
            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    float dMain = Mathf.Sqrt((x - 40f) * (x - 40f) + (y - 40f) * (y - 40f));
                    float dCut = Mathf.Sqrt((x - 52f) * (x - 52f) + (y - 46f) * (y - 46f));
                    if (dMain <= 28f && dCut >= 23f)
                        tex.SetPixel(x, y, new Color(1f, 0.98f, 0.82f, 1f));
                    else if (dMain >= 28f && dMain <= 38f)
                    {
                        float halo = Mathf.Clamp01(1f - (dMain - 28f) / 10f) * 0.10f;
                        tex.SetPixel(x, y, new Color(1f, 0.98f, 0.82f, halo));
                    }
                }
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 42f);
        }

        private static Sprite CreateTwinkleStarSprite()
        {
            int s = 24;
            Texture2D tex = Blank(s, s);
            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    float dx = Mathf.Abs(x - 12f);
                    float dy = Mathf.Abs(y - 12f);
                    if (dx + dy <= 4.5f || (dx <= 1.2f && dy <= 9f) || (dy <= 1.2f && dx <= 9f))
                        tex.SetPixel(x, y, Color.white);
                }
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 32f);
        }

        private static Sprite CreateFireflySprite()
        {
            int s = 28;
            Texture2D tex = Blank(s, s);
            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    float d = Mathf.Sqrt((x - 14f) * (x - 14f) + (y - 14f) * (y - 14f)) / 13f;
                    if (d <= 1f)
                    {
                        float a = Mathf.SmoothStep(1f, 0f, d * d);
                        tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                    }
                }
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 40f);
        }

        private static Sprite CreateHeadlightBeamSprite()
        {
            int w = 160, h = 72;
            Texture2D tex = Blank(w, h);
            for (int x = 0; x < w; x++)
            {
                float t = x / (float)(w - 1);
                float halfCone = Mathf.Lerp(6f, 34f, t);
                float falloffX = Mathf.SmoothStep(1f, 0f, t * t);
                for (int y = 0; y < h; y++)
                {
                    float dy = Mathf.Abs(y - h * 0.5f);
                    if (dy <= halfCone)
                    {
                        float falloffY = Mathf.SmoothStep(1f, 0f, (dy / halfCone) * (dy / halfCone));
                        tex.SetPixel(x, y, new Color(1f, 0.96f, 0.72f, falloffX * falloffY));
                    }
                }
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0f, 0.5f), 28f);
        }
    }
}
