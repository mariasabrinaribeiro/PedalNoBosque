using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// HUD alinhado ao estado real do jogo de carrinho de sorvete:
/// - Pedido atual da florista (com cor do sabor)
/// - Casquinha na mão da jogadora
/// - Entregas concluídas e pontuação real
/// - Feedback temporário de ações e dica discreta de controles
/// </summary>
public class SorveteHUDController : MonoBehaviour
{
    [Header("Toast")]
    [SerializeField] private float feedbackDuration = 3.2f;

    private Text orderText;
    private Image orderSwatch;
    private Text heldText;
    private Image heldSwatch;
    private Text scoreText;
    private GameObject feedbackRoot;
    private Image feedbackBg;
    private Text feedbackText;
    private float feedbackHideTime;

    private void Start()
    {
        BuildHUD();
        BindEvents();
        RefreshAll();
    }

    private void Update()
    {
        if (feedbackRoot != null && feedbackRoot.activeSelf && Time.unscaledTime >= feedbackHideTime)
        {
            feedbackRoot.SetActive(false);
        }
    }

    private void BindEvents()
    {
        SorveteOrderManager mgr = SorveteOrderManager.Instance;
        if (mgr == null) return;

        mgr.OnOrderChanged += _ => RefreshAll();
        mgr.OnHeldConeChanged += (_, __) => RefreshAll();
        mgr.OnScoreChanged += (_, __) => RefreshAll();
        mgr.OnDeliveryFeedback += ShowFeedback;
    }

    private void RefreshAll()
    {
        SorveteOrderManager mgr = SorveteOrderManager.Instance;
        if (mgr == null) return;

        if (orderText != null)
        {
            orderText.text = mgr.HasOrder
                ? $"Pedido da Florista: {mgr.RequestedFlavor.ToDisplayName()}"
                : "Pedido da Florista: --";
        }
        if (orderSwatch != null)
        {
            Sprite orderCone = mgr.HasOrder ? Resources.Load<Sprite>("Blender3D/Cone_" + mgr.RequestedFlavor.ToDisplayName()) : null;
            orderSwatch.sprite = orderCone;
            orderSwatch.color = mgr.HasOrder ? (orderCone != null ? Color.white : mgr.RequestedFlavor.ToColor()) : Color.clear;
        }

        if (heldText != null)
        {
            heldText.text = mgr.HasCone
                ? $"Na mão: Casquinha de {mgr.HeldFlavor.ToDisplayName()}"
                : "Na mão: Vazio (vá ao carrinho)";
        }
        if (heldSwatch != null)
        {
            Sprite heldCone = mgr.HasCone ? Resources.Load<Sprite>("Blender3D/Cone_" + mgr.HeldFlavor.ToDisplayName()) : null;
            heldSwatch.sprite = heldCone;
            heldSwatch.color = mgr.HasCone ? (heldCone != null ? Color.white : mgr.HeldFlavor.ToColor()) : new Color(0.85f, 0.85f, 0.88f, 0.5f);
        }

        if (scoreText != null)
        {
            scoreText.text = $"Entregas: {mgr.DeliveriesCompleted}  |  Pontos: {mgr.Score}";
        }
    }

    private void ShowFeedback(string message, bool isPositive)
    {
        if (feedbackRoot == null || feedbackText == null || feedbackBg == null) return;

        feedbackText.text = message;
        feedbackBg.color = isPositive
            ? new Color(0.24f, 0.62f, 0.44f, 0.92f)
            : new Color(0.76f, 0.30f, 0.40f, 0.92f);

        feedbackHideTime = Time.unscaledTime + feedbackDuration;
        feedbackRoot.SetActive(true);
    }

    private void BuildHUD()
    {
        Canvas canvas = FindObjectOfType<Canvas>();
        if (canvas == null)
        {
            GameObject canvasObj = new GameObject("Canvas");
            canvas = canvasObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvasObj.AddComponent<CanvasScaler>();
            canvasObj.AddComponent<GraphicRaycaster>();
        }

        CanvasScaler scaler = canvas.GetComponent<CanvasScaler>();
        if (scaler != null)
        {
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
        }

        // Desativa elementos antigos herdados da cena arcade para evitar sobreposição
        string[] legacyNames = { "Panel", "Pause", "Play", "Exit", "Button" };
        foreach (string legacy in legacyNames)
        {
            Transform t = canvas.transform.Find(legacy);
            if (t != null) t.gameObject.SetActive(false);
        }

        Transform oldHud = canvas.transform.Find("SorveteHUD");
        if (oldHud != null) Destroy(oldHud.gameObject);

        GameObject hudRoot = new GameObject("SorveteHUD");
        hudRoot.transform.SetParent(canvas.transform, false);
        RectTransform hudRect = hudRoot.AddComponent<RectTransform>();
        hudRect.anchorMin = Vector2.zero;
        hudRect.anchorMax = Vector2.one;
        hudRect.offsetMin = Vector2.zero;
        hudRect.offsetMax = Vector2.zero;

        // Top-Left: Pedido + Item na mão
        GameObject leftCard = CreateCard(hudRoot.transform, "OrderCard",
            new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
            new Vector2(20f, -18f), new Vector2(390f, 84f),
            new Color(1f, 0.96f, 0.98f, 0.92f));

        orderSwatch = CreateSwatch(leftCard.transform, "OrderSwatch", new Vector2(24f, -24f));
        orderText = CreateText(leftCard.transform, "OrderText", "Pedido da Florista: --",
            new Vector2(44f, -10f), new Vector2(330f, 28f), 18, TextAnchor.MiddleLeft, new Color(0.28f, 0.14f, 0.36f, 1f));

        heldSwatch = CreateSwatch(leftCard.transform, "HeldSwatch", new Vector2(24f, -58f));
        heldText = CreateText(leftCard.transform, "HeldText", "Na mão: Vazio",
            new Vector2(44f, -44f), new Vector2(330f, 28f), 16, TextAnchor.MiddleLeft, new Color(0.38f, 0.24f, 0.44f, 1f));

        // Top-Right: Entregas e Pontos
        GameObject rightCard = CreateCard(hudRoot.transform, "ScoreCard",
            new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f),
            new Vector2(-20f, -18f), new Vector2(290f, 52f),
            new Color(1f, 0.96f, 0.98f, 0.92f));

        scoreText = CreateText(rightCard.transform, "ScoreText", "Entregas: 0  |  Pontos: 0",
            new Vector2(16f, -10f), new Vector2(258f, 32f), 18, TextAnchor.MiddleCenter, new Color(0.28f, 0.14f, 0.36f, 1f));

        // Bottom-Center: Feedback Banner
        feedbackRoot = CreateCard(hudRoot.transform, "FeedbackBanner",
            new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
            new Vector2(0f, 54f), new Vector2(560f, 44f),
            new Color(0.24f, 0.62f, 0.44f, 0.92f));
        feedbackBg = feedbackRoot.GetComponent<Image>();
        feedbackText = CreateText(feedbackRoot.transform, "FeedbackText", "",
            new Vector2(16f, -6f), new Vector2(528f, 32f), 17, TextAnchor.MiddleCenter, Color.white);
        feedbackRoot.SetActive(false);

        // Bottom-Left: Dica discreta de controles
        GameObject hintCard = CreateCard(hudRoot.transform, "ControlsHint",
            new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f),
            new Vector2(20f, 14f), new Vector2(400f, 30f),
            new Color(0.20f, 0.12f, 0.28f, 0.68f));
        CreateText(hintCard.transform, "HintText", "WASD/Setas: Mover   |   Shift: Correr   |   E: Interagir",
            new Vector2(10f, -3f), new Vector2(380f, 24f), 13, TextAnchor.MiddleCenter, Color.white);
    }

    private static GameObject CreateCard(
        Transform parent,
        string name,
        Vector2 anchorMin,
        Vector2 anchorMax,
        Vector2 pivot,
        Vector2 anchoredPos,
        Vector2 size,
        Color bgColor)
    {
        GameObject obj = new GameObject(name);
        obj.transform.SetParent(parent, false);
        RectTransform rect = obj.AddComponent<RectTransform>();
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.pivot = pivot;
        rect.anchoredPosition = anchoredPos;
        rect.sizeDelta = size;

        Image img = obj.AddComponent<Image>();
        img.color = bgColor;
        img.raycastTarget = false;
        return obj;
    }

    private static Image CreateSwatch(Transform parent, string name, Vector2 pos)
    {
        GameObject obj = new GameObject(name);
        obj.transform.SetParent(parent, false);
        RectTransform rect = obj.AddComponent<RectTransform>();
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = new Vector2(0f, 1f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = pos;
        rect.sizeDelta = new Vector2(26f, 26f);

        Image img = obj.AddComponent<Image>();
        img.color = Color.white;
        img.preserveAspect = true;
        img.raycastTarget = false;
        return img;
    }

    private static Text CreateText(
        Transform parent,
        string name,
        string content,
        Vector2 topLeftOffset,
        Vector2 size,
        int fontSize,
        TextAnchor alignment,
        Color color)
    {
        GameObject obj = new GameObject(name);
        obj.transform.SetParent(parent, false);
        RectTransform rect = obj.AddComponent<RectTransform>();
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = new Vector2(0f, 1f);
        rect.pivot = new Vector2(0f, 1f);
        rect.anchoredPosition = topLeftOffset;
        rect.sizeDelta = size;

        Text txt = obj.AddComponent<Text>();
        txt.text = content;
        txt.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        txt.fontSize = fontSize;
        txt.fontStyle = FontStyle.Bold;
        txt.alignment = alignment;
        txt.color = color;
        txt.raycastTarget = false;
        return txt;
    }
}
