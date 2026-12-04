using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

/// <summary>
/// Painel modal simples e legível para escolher o sabor da casquinha ao interagir com o carrinho parado.
/// </summary>
public class FlavorSelectionUI : MonoBehaviour
{
    private GameObject modalRoot;
    private Action<IceCreamFlavor> onSelected;
    private SorvetePlayerController activePlayer;

    public bool IsOpen => modalRoot != null && modalRoot.activeSelf;

    public void Open(SorvetePlayerController player, Action<IceCreamFlavor> callback)
    {
        activePlayer = player;
        onSelected = callback;

        EnsureEventSystem();
        if (modalRoot == null) BuildModal();

        if (activePlayer != null) activePlayer.CanMove = false;
        modalRoot.SetActive(true);
    }

    public void Close()
    {
        if (modalRoot != null) modalRoot.SetActive(false);
        if (activePlayer != null) activePlayer.CanMove = true;
    }

    private void Update()
    {
        if (IsOpen && Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            Close();
        }
    }

    private void EnsureEventSystem()
    {
        EventSystem es = FindObjectOfType<EventSystem>();
        if (es == null)
        {
            GameObject esObj = new GameObject("EventSystem");
            es = esObj.AddComponent<EventSystem>();
            esObj.AddComponent<InputSystemUIInputModule>();
            return;
        }

        StandaloneInputModule oldMod = es.GetComponent<StandaloneInputModule>();
        if (oldMod != null)
        {
            Destroy(oldMod);
            if (es.GetComponent<InputSystemUIInputModule>() == null)
                es.gameObject.AddComponent<InputSystemUIInputModule>();
        }
    }

    private void BuildModal()
    {
        Canvas canvas = FindObjectOfType<Canvas>();
        if (canvas == null)
        {
            GameObject canvasObj = new GameObject("Canvas");
            canvas = canvasObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280, 720);
            scaler.matchWidthOrHeight = 0.5f;
            canvasObj.AddComponent<GraphicRaycaster>();
        }

        modalRoot = new GameObject("FlavorSelectionModal");
        modalRoot.transform.SetParent(canvas.transform, false);
        RectTransform rootRect = modalRoot.AddComponent<RectTransform>();
        rootRect.anchorMin = Vector2.zero;
        rootRect.anchorMax = Vector2.one;
        rootRect.offsetMin = Vector2.zero;
        rootRect.offsetMax = Vector2.zero;

        Image dimBg = modalRoot.AddComponent<Image>();
        dimBg.color = new Color(0.12f, 0.06f, 0.18f, 0.55f);

        GameObject card = new GameObject("Card");
        card.transform.SetParent(modalRoot.transform, false);
        RectTransform cardRect = card.AddComponent<RectTransform>();
        cardRect.anchorMin = new Vector2(0.5f, 0.5f);
        cardRect.anchorMax = new Vector2(0.5f, 0.5f);
        cardRect.sizeDelta = new Vector2(460f, 340f);

        Image cardBg = card.AddComponent<Image>();
        cardBg.color = new Color(1f, 0.96f, 0.98f, 0.98f);

        CreateLabel(card.transform, "Title", "Escolha o sabor da casquinha", new Vector2(0f, 128f), new Vector2(420f, 44f), 24, new Color(0.28f, 0.14f, 0.36f, 1f));

        IceCreamFlavor[] flavors = (IceCreamFlavor[])Enum.GetValues(typeof(IceCreamFlavor));
        Vector2[] offsets =
        {
            new Vector2(-105f, 42f),
            new Vector2(105f, 42f),
            new Vector2(-105f, -44f),
            new Vector2(105f, -44f)
        };

        for (int i = 0; i < flavors.Length && i < offsets.Length; i++)
        {
            IceCreamFlavor flavor = flavors[i];
            CreateFlavorButton(card.transform, flavor, offsets[i]);
        }

        CreateActionButton(card.transform, "Cancelar", new Vector2(0f, -126f), new Vector2(180f, 42f), new Color(0.75f, 0.70f, 0.78f, 1f), Close);
        modalRoot.SetActive(false);
    }

    private void CreateFlavorButton(Transform parent, IceCreamFlavor flavor, Vector2 anchoredPos)
    {
        CreateActionButton(
            parent,
            flavor.ToDisplayName(),
            anchoredPos,
            new Vector2(190f, 68f),
            flavor.ToColor(),
            () =>
            {
                Close();
                onSelected?.Invoke(flavor);
            });
    }

    private static void CreateActionButton(Transform parent, string label, Vector2 anchoredPos, Vector2 size, Color bgColor, Action onClick)
    {
        GameObject btnObj = new GameObject("Btn_" + label);
        btnObj.transform.SetParent(parent, false);
        RectTransform rect = btnObj.AddComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = anchoredPos;
        rect.sizeDelta = size;

        Image img = btnObj.AddComponent<Image>();
        img.color = bgColor;

        Button btn = btnObj.AddComponent<Button>();
        btn.onClick.AddListener(() => onClick?.Invoke());

        Sprite coneSprite = Resources.Load<Sprite>("Blender3D/Cone_" + label);
        if (coneSprite != null)
        {
            GameObject iconObj = new GameObject("Icon");
            iconObj.transform.SetParent(btnObj.transform, false);
            RectTransform iconRect = iconObj.AddComponent<RectTransform>();
            iconRect.anchorMin = new Vector2(0f, 0.5f);
            iconRect.anchorMax = new Vector2(0f, 0.5f);
            iconRect.anchoredPosition = new Vector2(30f, 0f);
            iconRect.sizeDelta = new Vector2(44f, 44f);
            Image iconImg = iconObj.AddComponent<Image>();
            iconImg.sprite = coneSprite;
            iconImg.preserveAspect = true;
            iconImg.raycastTarget = false;
        }

        Color textColor = (bgColor.r + bgColor.g + bgColor.b) / 3f < 0.45f
            ? Color.white
            : new Color(0.22f, 0.10f, 0.28f, 1f);

        Vector2 labelOffset = coneSprite != null ? new Vector2(18f, 0f) : Vector2.zero;
        Vector2 labelSize = coneSprite != null ? new Vector2(size.x - 46f, size.y) : size;
        CreateLabel(btnObj.transform, "Label", label, labelOffset, labelSize, 19, textColor);
    }

    private static void CreateLabel(Transform parent, string name, string text, Vector2 pos, Vector2 size, int fontSize, Color color)
    {
        GameObject obj = new GameObject(name);
        obj.transform.SetParent(parent, false);
        RectTransform rect = obj.AddComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = pos;
        rect.sizeDelta = size;

        Text txt = obj.AddComponent<Text>();
        txt.text = text;
        txt.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        txt.fontSize = fontSize;
        txt.fontStyle = FontStyle.Bold;
        txt.alignment = TextAnchor.MiddleCenter;
        txt.color = color;
        txt.raycastTarget = false;
    }
}
