using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Baía do Avesso — 4-Chapter Story Controller, Refined Cozy HUD,
/// Diegetic World Prompts & Waypoint Arrow, and Smart Multiplatform Floating Virtual Joystick.
/// </summary>
public sealed class GirlPowerOrla3DFirstDelivery : MonoBehaviour
{
    private enum StoryPhase
    {
        Ch1_AtCart = 0,
        Ch1_Delivering = 1,
        Ch1_ReturningForUpgrade = 2,
        Ch1_ChooseUpgrade = 3,
        Ch2_HarvestBasil = 4,
        Ch2_CollectCards = 5,
        Ch2_InviteChoice = 6,
        Ch2_DeliverInviteToMarina = 7,
        Ch3_PrepareFestivalTreat = 8,
        Ch3_RestorePavilion = 9,
        Ch4_FestivalFinale = 10
    }

    [Header("Characters & Core Props")]
    public Transform player;
    public Transform playerVisual;
    public GirlPowerOrla3DCharacterAnimator characterAnimator;
    public Transform cart;
    public Transform friendNina;
    public Transform friendBia;
    public Transform florist;
    public Transform sisterMarina;
    public Transform pavilion;
    public Transform basilPot;
    public Transform pedestrianBlue;
    public Transform pedestrianCoral;

    [Header("Visible World Transformations")]
    public GameObject kioskAwningUpgrade;
    public GameObject cartPaintedSignUpgrade;
    public GameObject[] scatteredCards;
    public GameObject pavilionFestivalTable;
    public GameObject pavilionFestivalLights;
    public GameObject pavilionFestivalDishes;
    public TextMeshPro pavilionFadedText;
    public TextMeshPro pavilionRestoredText;
    public Transform customSignboard;
    public TextMeshPro customSignLabel;

    [Header("Systems")]
    public Camera sceneCamera;
    public GirlPowerOrla3DAmbient ambientController;
    public GirlPowerOrla3DAudio audioController;
    public GirlPowerOrla3DDialogue dialogueController;
    public GirlPowerOrla3DPhotoOverlay photoOverlay;
    public GirlPowerOrla3DGameFlow gameFlow;
    public GirlPowerOrla3DLifeActivities lifeActivities;
    public GirlPowerOrla3DMegaSystems megaSystems;
    public GirlPowerOrla3DCardapioUI cardapioUI;
    public GirlPowerOrla3DPetFriendlySystem petFriendlySystem;
    public GirlPowerOrla3DFairBusinesses fairBusinesses;
    public BoxCollider[] blockingObstacles;
    public BoxCollider waterSurfZone;

    [Header("Movement & Feel")]
    public float walkSpeed = 5.2f;
    public float runSpeed = 8.0f;
    public float surfSpeed = 7.9f;
    public float turnSpeed = 7.8f;
    public float angularSpeedDeg = 420f;
    public float interactionRadius = 2.0f;

    [Header("Readable Cozy Diorama Camera (Large Hero, Clear Faces & Silhouettes)")]
    public Vector3 cameraOffset = new Vector3(0f, 6.4f, -9.8f);
    public float cameraPitch = 36.5f;
    public float cameraSmoothTime = 0.15f;
    public float minZoom = 0.68f;
    public float maxZoom = 1.45f;

    [Header("World Exploration Bounds (Wide Promenade, Enterable Cafe & Sunny Dry Beach)")]
    public float minWorldX = -28.0f;
    public float maxWorldX = 40.5f;
    public float minWorldZ = -22.2f;
    public float maxWorldZ = 7.85f;

    private Vector2 currentMoveVel;
    private float actualPlanarSpeed;
    private float lastValidFacingYaw;
    private bool hasValidFacingYaw;
    private Vector3 cameraVelRef;
    private float craftProgressTimer;
    private float craftProgressDuration;
    private string craftProgressLabel = "";
    private System.Action onCraftComplete;

    public int BasilLeavesCount => basilLeaves;
    public int Chapter1DeliveredCount => chapter1DeliveredCount;
    public bool IsInCoreChapter1 => phase <= StoryPhase.Ch1_ChooseUpgrade;
    public bool HasChoiceMenuOpen => cartOpen || freeDecorCartOpen || inviteMenuOpen;
    public bool IsCraftingNow => craftProgressTimer > 0f;
    public bool HasNearbyStoryInteractable => TryGetNearbyInteractable(out _, out _);
    public bool IsAssemblingOrder => phase == StoryPhase.Ch1_AtCart || phase == StoryPhase.Ch3_PrepareFestivalTreat || craftProgressTimer > 0f;

    public bool TryResetMeltedDeliveryOrder()
    {
        if (phase != StoryPhase.Ch1_Delivering) return false;
        phase = StoryPhase.Ch1_AtCart;
        selectedFlavor = "Limão com Manjericão";
        selectedBaseFlavor = "Limão";
        selectedTopping = "Manjericão";
        if (characterAnimator != null) characterAnimator.SetHoldingCone(false);
        SaveProgress();
        if (audioController != null) audioController.PlayFailChime();
        GirlPowerOrla3DJuice.ShakeCamera(0.10f, 0.16f);
        if (cart != null) GirlPowerOrla3DJuice.PopScale(cart, 1.12f, 0.28f);
        Vector3 popPos = player != null ? player.position : (cart != null ? cart.position : Vector3.zero);
        GirlPowerOrla3DUITheme.SpawnFloatingFeedback(
            popPos + Vector3.up * 1.4f,
            GirlPowerOrla3DLocalization.T(
                "O sorvete derreteu! Refaça no carrinho sem perder progresso.",
                "The ice cream melted! Remake it at the cart — progress kept.",
                "¡El helado se derritió! Prepáralo de nuevo en el carrito."),
            new Color(1f, 0.78f, 0.45f), 2.8f);
        return true;
    }

    public void AddBasilLeaves(int amount)
    {
        basilLeaves = Mathf.Max(0, basilLeaves + amount);
        SaveProgress();
    }

    public string GetMatchingTimeoutFailReason(bool english)
    {
        switch (phase)
        {
            case StoryPhase.Ch1_AtCart:
                return english
                    ? "Time ran out before the ice cream was assembled at the cart!"
                    : "O tempo acabou antes de montar o pedido no carrinho!";
            case StoryPhase.Ch1_Delivering:
                return english
                    ? "Sunset arrived and the ice cream melted before you delivered it to Florist Luna!"
                    : "O expediente acabou e o sorvete derreteu antes de você entregar para a Florista Luna!";
            case StoryPhase.Ch1_ReturningForUpgrade:
            case StoryPhase.Ch1_ChooseUpgrade:
                return english
                    ? "Sunset arrived before you chose your kiosk upgrade with Nina!"
                    : "O expediente acabou antes de você escolher a melhoria do seu quiosque com a Nina!";
            case StoryPhase.Ch2_HarvestBasil:
            case StoryPhase.Ch2_CollectCards:
            case StoryPhase.Ch2_InviteChoice:
            case StoryPhase.Ch2_DeliverInviteToMarina:
                return english
                    ? "The coastal gust blew the florist's postcards away before the sisters reunited!"
                    : "A ventania levou os cartões da florista antes do reencontro das irmãs!";
            default:
                return english
                    ? "Night fell over the coast before the Pavilion lights could be restored!"
                    : "A noite chegou antes de você acender o Pavilhão da Orla das Fadas!";
        }
    }

    private StoryPhase phase = StoryPhase.Ch1_AtCart;
    private string selectedFlavor = "";
    private string selectedTreatType = "Sorvete";
    private string selectedBaseFlavor = "";
    private string selectedTopping = "";
    private readonly List<string> selectedExtras = new List<string>();
    private bool freeDecorCartOpen;
    private string chosenUpgrade = "";
    [Header("Core Chapter 1 Vertical Slice")]
    public int chapter1DeliveriesRequired = 3;
    private int chapter1DeliveredCount;
    private int selectedUpgradeIndex;
    private string inviteApproach = "";
    private string routeName = "";
    private int basilLeaves;
    private int collectedCardsMask;
    private bool cartOpen;
    private bool inviteMenuOpen;
    private bool routeChosen;
    private bool biaHintShown;
    private float zoomFactor = 1f;
    private float cameraUserYaw;
    private float targetCameraYaw;
    private bool orbitDragging;
    private Vector2 lastOrbitMousePos;

    // Smart multiplatform touch/keyboard detection & 3-layer mobile tap-to-move / camera pan
    private bool touchDetected;
    private bool keyboardUsedRecently;
    private bool joyDragging;
    private Vector2 joyCenterGui;
    private Vector2 joyVector;
    private bool touchSprint;
    private bool hasTapDest;
    private Vector3 tapDestWorld;
    private System.Action tapArriveCallback;
    private List<Vector3> tapRoute = new List<Vector3>();
    private int tapRouteIndex;
    private Vector2 cameraPanOffsetXZ;
    private Rect topLeftHudRect;
    private Rect topRightHudRect;
    private Rect bottomPanelHudRect;
    private float floristReactionTimer;
    private string floristReactionText = "";
    private float discreteNoticeTimer;
    private string discreteNoticeText = "";

    public void ShowDiscreteNotice(string text, float duration = 2.6f)
    {
        if (string.IsNullOrEmpty(text)) return;
        discreteNoticeText = text;
        discreteNoticeTimer = Mathf.Clamp(duration, 1.2f, 2.2f);
    }

    public float CurrentZoomFactor => zoomFactor;

    public bool SetTapDestination(Vector3 worldPos, System.Action onArrive = null, bool requireReachable = false)
    {
        Vector3 requested = new Vector3(
            Mathf.Clamp(worldPos.x, minWorldX + 0.35f, maxWorldX - 0.35f),
            0f,
            Mathf.Clamp(worldPos.z, minWorldZ + 0.35f, maxWorldZ - 0.35f));
        tapArriveCallback = onArrive;
        tapRoute.Clear();
        GirlPowerOrla3DPathfinder pathfinder = EnsurePathfinder();
        if (pathfinder != null && player != null)
        {
            Vector3 safeRequested = pathfinder.FindNearestWalkablePoint(requested, Vector3.back, PlayerRadius + 0.08f);
            bool reachedGoal = pathfinder.FindPath(player.position, safeRequested, tapRoute, PlayerRadius + 0.06f);
            if (!reachedGoal)
            {
                tapArriveCallback = null;
                if (requireReachable) tapRoute.Clear();
            }
            if (requireReachable && tapRoute.Count > 0)
            {
                Vector3 endPt = tapRoute[tapRoute.Count - 1];
                if (Vector2.Distance(new Vector2(endPt.x, endPt.z), new Vector2(safeRequested.x, safeRequested.z)) > 1.85f)
                {
                    tapRoute.Clear();
                }
            }
        }
        else
        {
            tapRoute.Add(requested);
        }
        tapRouteIndex = 0;
        hasTapDest = tapRoute.Count > 0;
        if (hasTapDest) tapDestWorld = tapRoute[tapRoute.Count - 1];
        else tapArriveCallback = null;
        return hasTapDest;
    }

    private GirlPowerOrla3DPathfinder EnsurePathfinder()
    {
        if (GirlPowerOrla3DPathfinder.Instance != null) return GirlPowerOrla3DPathfinder.Instance;
        var pf = FindObjectOfType<GirlPowerOrla3DPathfinder>();
        if (pf == null)
        {
            pf = gameObject.AddComponent<GirlPowerOrla3DPathfinder>();
            pf.blockingObstacles = blockingObstacles;
            pf.minX = minWorldX;
            pf.maxX = maxWorldX;
            pf.minZ = minWorldZ;
            pf.maxZ = maxWorldZ;
            pf.RebuildGrid();
        }
        return pf;
    }

    public void ClearTapDestination()
    {
        hasTapDest = false;
        tapArriveCallback = null;
        tapRoute.Clear();
        tapRouteIndex = 0;
    }

    public void AddCameraPanOffset(Vector2 deltaXZ)
    {
        cameraPanOffsetXZ += deltaXZ;
        if (player != null)
        {
            float clampedX = Mathf.Clamp(player.position.x + cameraPanOffsetXZ.x, minWorldX + 2.5f, maxWorldX - 2.5f);
            float clampedZ = Mathf.Clamp(player.position.z + cameraPanOffsetXZ.y, minWorldZ + 1.2f, maxWorldZ - 2.0f);
            cameraPanOffsetXZ = new Vector2(clampedX - player.position.x, clampedZ - player.position.z);
        }
    }

    public void AdjustCameraZoom(float deltaZoom)
    {
        zoomFactor = Mathf.Clamp(zoomFactor + deltaZoom, Mathf.Max(0.75f, minZoom), Mathf.Min(1.62f, maxZoom));
    }

    /// <summary>
    /// Computes an explicit walkable service position strictly IN FRONT of the target's counter/NPC
    /// (verified outside all OBB colliders so approaching from beach, fair, or behind the stand always arrives cleanly!).
    /// </summary>
    public Vector3 GetWalkableServicePoint(Transform target)
    {
        if (target == null) return player != null ? player.position : Vector3.zero;
        Vector3 desired;
        Vector3 frontDir = Vector3.back; // Counters face -Z toward camera/promenade

        if (target == cart)
        {
            desired = new Vector3(cart.position.x, 0f, cart.position.z - 1.48f);
            frontDir = Vector3.back;
        }
        else if (target == florist)
        {
            // Luna stands on the customer side (-Z) of FloristStand; stop cleanly in front of her!
            desired = new Vector3(florist.position.x, 0f, florist.position.z - 1.15f);
            frontDir = Vector3.back;
        }
        else if (target == basilPot)
        {
            desired = new Vector3(basilPot.position.x, 0f, basilPot.position.z - 1.05f);
            frontDir = Vector3.back;
        }
        else if (target == pavilion)
        {
            desired = new Vector3(pavilion.position.x, 0f, pavilion.position.z + 2.25f);
            frontDir = Vector3.forward;
        }
        else
        {
            Vector3 f = -target.forward;
            f.y = 0f;
            if (f.sqrMagnitude < 0.01f) f = Vector3.back;
            frontDir = f.normalized;
            desired = target.position + frontDir * 1.45f;
            desired.y = 0f;
        }

        GirlPowerOrla3DPathfinder pf = EnsurePathfinder();
        if (pf != null)
            return pf.FindNearestWalkablePoint(desired, frontDir, PlayerRadius + 0.08f);
        return desired;
    }

    public float GetWaterSurfaceY()
    {
        if (ambientController != null && ambientController.oceanSurface != null)
            return ambientController.oceanSurface.position.y;
        return -0.20f;
    }

    public bool IsPointInWaterZone(Vector3 worldPos)
    {
        // Surf & swimming intentionally removed: ocean is strictly scenic beyond the dry shoreline!
        return false;
    }

    public void GuideAndPerformActiveObjective()
    {
        Transform target = GetActiveObjectiveTarget();
        if (target == null || player == null) return;
        if (NearXZ(target, interactionRadius))
        {
            Interact();
            return;
        }
        Vector3 frontPoint = GetWalkableServicePoint(target);
        if (!SetTapDestination(frontPoint, () => Interact(), true))
        {
            // Retry with a slightly wider front offset so the player still reaches the usable side cleanly
            SetTapDestination(frontPoint + new Vector3(0f, 0f, -0.8f), () => Interact(), false);
        }
    }

    public bool IsUiPointBlocked(Vector2 guiPos)
    {
        bool blockedByHub = GirlPowerOrla3DInteractionHub.Instance != null
            && GirlPowerOrla3DInteractionHub.Instance.ActiveButtonGuiRect.Contains(guiPos);
        return blockedByHub || topLeftHudRect.Contains(guiPos) || topRightHudRect.Contains(guiPos) || bottomPanelHudRect.Contains(guiPos);
    }

    public bool IsTouchPrimary
    {
        get
        {
            if (gameFlow != null)
            {
                if (gameFlow.ControlMode == GirlPowerOrla3DGameFlow.TouchControlMode.AlwaysShow) return true;
                if (gameFlow.ControlMode == GirlPowerOrla3DGameFlow.TouchControlMode.AlwaysHide) return false;
            }
            return (touchDetected || Application.isMobilePlatform) && !keyboardUsedRecently;
        }
    }

    private static Rect GetGuiSafeArea()
    {
        Rect sa = Screen.safeArea;
        if (sa.width < 100f || sa.height < 100f)
            return new Rect(0f, 0f, Screen.width, Screen.height);
        // Convert Unity bottom-left safeArea to OnGUI top-left coordinates
        return new Rect(sa.x, Screen.height - (sa.y + sa.height), sa.width, sa.height);
    }

    // Diegetic 3D Ground Beacon & Invisible Chapter 1 Onboarding Camera Pan
    private Transform groundBeacon;
    private Renderer groundBeaconRend;
    private float onboardingTimer;

    private Vector3 ninaHomePos, biaHomePos, floristHomePos, betoHomePos, claraHomePos;
    private const float ReturnX = 1.2f;
    private const float PlayerRadius = 0.34f;
    private const string SavePrefix = "BaiaDoAvesso_v4_";

    private void Start()
    {
        if (sceneCamera == null) sceneCamera = Camera.main;
        if (gameFlow == null) gameFlow = FindObjectOfType<GirlPowerOrla3DGameFlow>();
        if (lifeActivities == null) lifeActivities = FindObjectOfType<GirlPowerOrla3DLifeActivities>();
        if (megaSystems == null) megaSystems = FindObjectOfType<GirlPowerOrla3DMegaSystems>();
        if (cardapioUI == null) cardapioUI = FindObjectOfType<GirlPowerOrla3DCardapioUI>();
        if (petFriendlySystem == null) petFriendlySystem = FindObjectOfType<GirlPowerOrla3DPetFriendlySystem>();

        touchDetected = Touchscreen.current != null && (Application.isMobilePlatform || SystemInfo.deviceType == DeviceType.Handheld);
        CaptureHomePositions();
        EnsurePathfinder();
        CreateDiegeticWaypointBeacon();
        LoadProgress();
        ApplyWorldStateFromPhase(false);
    }

    private void CaptureHomePositions()
    {
        if (friendNina != null) ninaHomePos = friendNina.position;
        if (friendBia != null) biaHomePos = friendBia.position;
        if (florist != null) floristHomePos = florist.position;
        if (pedestrianBlue != null) betoHomePos = pedestrianBlue.position;
        if (pedestrianCoral != null) claraHomePos = pedestrianCoral.position;
    }

    private void CreateDiegeticWaypointBeacon()
    {
        GameObject ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        ring.name = "Marcador_Objetivo_Diegetico";
        Collider col = ring.GetComponent<Collider>();
        if (col != null) Destroy(col);
        ring.transform.localScale = new Vector3(1.15f, 0.025f, 1.15f);

        Shader sh = Shader.Find("GirlPower/OrlaACNHCozy");
        if (sh == null) sh = Shader.Find("Standard");
        Material mat = new Material(sh);
        mat.SetColor("_Color", new Color(1.0f, 0.85f, 0.32f, 1f));
        if (mat.HasProperty("_EmissionColor")) mat.SetColor("_EmissionColor", new Color(1.0f, 0.78f, 0.25f, 1f) * 0.65f);
        if (mat.HasProperty("_CurveStrength")) mat.SetFloat("_CurveStrength", 0.0008f);

        groundBeaconRend = ring.GetComponent<Renderer>();
        groundBeaconRend.sharedMaterial = mat;
        groundBeaconRend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        groundBeacon = ring.transform;
    }

    public int GetCurrentChapterNumber()
    {
        if (phase <= StoryPhase.Ch1_ChooseUpgrade) return 1;
        if (phase <= StoryPhase.Ch2_DeliverInviteToMarina) return 2;
        if (phase <= StoryPhase.Ch3_RestorePavilion) return 3;
        return 4;
    }

    public bool HasSavedProgress()
    {
        return PlayerPrefs.HasKey(SavePrefix + "Phase") && PlayerPrefs.GetInt(SavePrefix + "Phase", 0) > 0;
    }

    public void JumpToChapter(int chapter)
    {
        currentMoveVel = Vector2.zero;
        craftProgressTimer = 0f;
        onCraftComplete = null;
        if (characterAnimator != null)
        {
            characterAnimator.SetSurfing(false);
            characterAnimator.SetLandMode(GirlPowerOrla3DCharacterAnimator.LandMode.Walk);
        }
        cartOpen = false;
        freeDecorCartOpen = false;
        inviteMenuOpen = false;
        routeChosen = false;
        biaHintShown = false;
        floristReactionTimer = 0f;
        selectedFlavor = "";
        selectedTreatType = "Sorvete";
        selectedBaseFlavor = "";
        selectedTopping = "";
        selectedExtras.Clear();
        if (characterAnimator != null) characterAnimator.SetHoldingCone(false);

        cartOpen = false;
        freeDecorCartOpen = false;
        inviteMenuOpen = false;
        craftProgressTimer = 0f;
        onCraftComplete = null;
        ClearTapDestination();

        if (dialogueController != null) dialogueController.CloseImmediate();
        if (photoOverlay != null) photoOverlay.Close();

        switch (chapter)
        {
            case 1:
                phase = StoryPhase.Ch1_AtCart;
                chapter1DeliveredCount = 0;
                chosenUpgrade = "";
                inviteApproach = "";
                basilLeaves = 0;
                collectedCardsMask = 0;
                onboardingTimer = 1.65f; // Brief focus showing Florista Luna -> Cart
                // Start cleanly in open sunlit corridor facing Cart so BOTH Protagonist & Cart shine in frame!
                if (player != null) player.position = new Vector3(-1.4f, 0f, -2.0f);
                if (ambientController != null) ambientController.ApplyTimePreset(GirlPowerOrla3DAmbient.TimePreset.FimDeTarde);
                break;
            case 2:
                phase = StoryPhase.Ch2_HarvestBasil;
                if (string.IsNullOrEmpty(chosenUpgrade)) chosenUpgrade = "Toldo Listrado";
                collectedCardsMask = 0;
                if (player != null) player.position = new Vector3(1.6f, 0f, -1.8f);
                if (ambientController != null) ambientController.ApplyTimePreset(GirlPowerOrla3DAmbient.TimePreset.ManhaTropical);
                break;
            case 3:
                phase = StoryPhase.Ch3_PrepareFestivalTreat;
                if (string.IsNullOrEmpty(chosenUpgrade)) chosenUpgrade = "Toldo Listrado";
                if (string.IsNullOrEmpty(inviteApproach)) inviteApproach = "Pessoalmente";
                basilLeaves = Mathf.Max(1, basilLeaves);
                if (player != null) player.position = new Vector3(0.4f, 0f, -1.8f);
                if (ambientController != null) ambientController.ApplyTimePreset(GirlPowerOrla3DAmbient.TimePreset.FimDeTarde);
                break;
            default:
                phase = StoryPhase.Ch4_FestivalFinale;
                if (string.IsNullOrEmpty(chosenUpgrade)) chosenUpgrade = "Toldo Listrado";
                if (string.IsNullOrEmpty(inviteApproach)) inviteApproach = "Pessoalmente";
                if (player != null)
                {
                    Vector3 pavBase = pavilion != null ? pavilion.position : new Vector3(26.0f, 0f, -10.0f);
                    player.position = pavBase + new Vector3(0f, 0.36f, 2.2f);
                }
                if (ambientController != null) ambientController.ApplyTimePreset(GirlPowerOrla3DAmbient.TimePreset.FimDeTarde);
                break;
        }

        SaveProgress();
        ApplyWorldStateFromPhase(false);
        if (sceneCamera != null && player != null)
        {
            sceneCamera.transform.position = player.position + cameraOffset * zoomFactor;
            sceneCamera.transform.rotation = Quaternion.Euler(cameraPitch, 0f, 0f);
        }
    }

    private void Update()
    {
        if (player == null) return;
        if (gameFlow != null && !gameFlow.IsPlaying)
        {
            if (groundBeacon != null) groundBeacon.gameObject.SetActive(false);
            return;
        }

        if (fairBusinesses == null) fairBusinesses = FindObjectOfType<GirlPowerOrla3DFairBusinesses>();
        bool talking = dialogueController != null && dialogueController.IsOpen;
        bool viewingPhoto = photoOverlay != null && photoOverlay.IsShowing && !talking;
        bool modalBlocked = (cardapioUI != null && cardapioUI.IsOpen)
            || (lifeActivities != null && lifeActivities.IsShopMenuOpen)
            || (megaSystems != null && megaSystems.IsAnyModalOpen)
            || (fairBusinesses != null && fairBusinesses.IsModalOpen);
        Keyboard keys = Keyboard.current;
        Vector2 input = Vector2.zero;

        // Crafting progress bar update (smooth visual prep before cone appears in hand!)
        if (craftProgressTimer > 0f)
        {
            craftProgressTimer = Mathf.Max(0f, craftProgressTimer - Time.deltaTime);
            if (craftProgressTimer <= 0f)
            {
                System.Action cb = onCraftComplete;
                onCraftComplete = null;
                cb?.Invoke();
            }
            FollowAnimalCrossingCamera(Vector2.zero);
            return;
        }

        // Invisible Onboarding Camera Pan (2.3s silent focus on Florista Luna -> Cart)
        if (onboardingTimer > 0f)
        {
            onboardingTimer = Mathf.Max(0f, onboardingTimer - Time.deltaTime);
            Transform focus = onboardingTimer > 1.0f ? florist : cart;
            if (focus != null && sceneCamera != null)
            {
                Vector3 goal = focus.position + new Vector3(0f, 6.2f, -7.8f);
                sceneCamera.transform.position = Vector3.Lerp(sceneCamera.transform.position, goal, 1f - Mathf.Exp(-3.4f * Time.deltaTime));
                sceneCamera.transform.rotation = Quaternion.Slerp(sceneCamera.transform.rotation, Quaternion.Euler(36f, 0f, 0f), 1f - Mathf.Exp(-3.4f * Time.deltaTime));
            }
            if (keys != null && (keys.spaceKey.wasPressedThisFrame || keys.eKey.wasPressedThisFrame))
                onboardingTimer = 0f;
            return;
        }

        // Dynamic Soundscape proximity + adaptive timer urgency!
        if (audioController != null)
        {
            audioController.UpdateOceanProximity(player.position.z);
            float urgency = (gameFlow != null && gameFlow.HasActiveTimer && gameFlow.ChapterTimeMax > 1f)
                ? Mathf.InverseLerp(0.32f, 0.05f, gameFlow.ChapterTimeRemaining / gameFlow.ChapterTimeMax)
                : 0f;
            audioController.SetTimerUrgency(urgency);
        }

        actualPlanarSpeed = 0f;
        if (characterAnimator != null)
            characterAnimator.SetControlMarkerVisible(false);

        if (!talking && !viewingPhoto && !modalBlocked)
        {
            if (keys != null)
            {
                if (keys.aKey.isPressed || keys.leftArrowKey.isPressed) { input.x -= 1f; keyboardUsedRecently = true; }
                if (keys.dKey.isPressed || keys.rightArrowKey.isPressed) { input.x += 1f; keyboardUsedRecently = true; }
                if (keys.wKey.isPressed || keys.upArrowKey.isPressed) { input.y += 1f; keyboardUsedRecently = true; }
                if (keys.sKey.isPressed || keys.downArrowKey.isPressed) { input.y -= 1f; keyboardUsedRecently = true; }
                if (keys.eKey.wasPressedThisFrame)
                {
                    keyboardUsedRecently = true;
                    if (!cartOpen && !inviteMenuOpen && GirlPowerOrla3DInteractionHub.Instance != null && GirlPowerOrla3DInteractionHub.Instance.HasActiveCandidate)
                        GirlPowerOrla3DInteractionHub.Instance.TryExecuteActiveCandidate();
                    else
                        Interact();
                }
                if (keys.vKey.wasPressedThisFrame && characterAnimator != null)
                {
                    characterAnimator.CycleLandMode();
                    if (audioController != null) audioController.PlayChime();
                    GirlPowerOrla3DUITheme.SpawnFloatingFeedback(player.position, "Modo: " + characterAnimator.GetActiveMobilityName(), new Color(0.64f, 0.96f, 0.90f), 1.2f);
                }
                if (keys.escapeKey.wasPressedThisFrame)
                {
                    cartOpen = false;
                    freeDecorCartOpen = false;
                    inviteMenuOpen = false;
                }

                if ((phase == StoryPhase.Ch1_AtCart && cartOpen) || freeDecorCartOpen)
                {
                    if (keys.digit1Key.wasPressedThisFrame) ToggleBaseIngredient("Limão");
                    if (keys.digit2Key.wasPressedThisFrame) ToggleBaseIngredient("Morango");
                    if (keys.digit3Key.wasPressedThisFrame) ToggleBaseIngredient("Chocolate");
                    if (keys.digit4Key.wasPressedThisFrame) ToggleToppingIngredient("Confete");
                    if (keys.digit5Key.wasPressedThisFrame) ToggleToppingIngredient("Chocolate");
                    if (keys.digit6Key.wasPressedThisFrame) ToggleToppingIngredient("Kit Kat");
                    if (keys.digit7Key.wasPressedThisFrame) ToggleToppingIngredient("Manjericão");
                }
                else if (phase == StoryPhase.Ch1_ChooseUpgrade && cartOpen)
                {
                    if (keys.digit1Key.wasPressedThisFrame) ApplyUpgradeChoice("Toldo Listrado");
                    if (keys.digit2Key.wasPressedThisFrame) ApplyUpgradeChoice("Placa Pintada");
                }
                else if (phase == StoryPhase.Ch2_InviteChoice && inviteMenuOpen)
                {
                    if (keys.digit1Key.wasPressedThisFrame) ChooseInviteApproach("Pessoalmente");
                    if (keys.digit2Key.wasPressedThisFrame) ChooseInviteApproach("Coragem");
                }
            }

            Gamepad pad = Gamepad.current;
            if (pad != null)
            {
                Vector2 stick = pad.leftStick.ReadValue();
                if (stick.sqrMagnitude > 0.04f) input += stick;
                if (pad.buttonSouth.wasPressedThisFrame) Interact();
            }

            Mouse mouse = Mouse.current;
            if (mouse != null)
            {
                float scroll = mouse.scroll.ReadValue().y;
                if (Mathf.Abs(scroll) > 0.01f)
                    zoomFactor = Mathf.Clamp(zoomFactor - Mathf.Sign(scroll) * 0.08f, minZoom, maxZoom);

                // Smooth free horizontal orbit with Right-Click or Middle-Click drag so player can inspect
                // Lanchonete (Café das Fadas) & every commercial alley from any angle!
                bool dragPressed = mouse.rightButton.isPressed || mouse.middleButton.isPressed;
                Vector2 mPos = mouse.position.ReadValue();
                if (dragPressed)
                {
                    if (!orbitDragging)
                    {
                        orbitDragging = true;
                        lastOrbitMousePos = mPos;
                    }
                    else
                    {
                        float dx = mPos.x - lastOrbitMousePos.x;
                        targetCameraYaw = Mathf.Repeat(targetCameraYaw + dx * 0.32f + 180f, 360f) - 180f;
                        lastOrbitMousePos = mPos;
                    }
                }
                else
                {
                    orbitDragging = false;
                }
            }
            if (keys != null)
            {
                if (keys.qKey.isPressed)
                    targetCameraYaw = Mathf.Repeat(targetCameraYaw - 95f * Time.deltaTime + 180f, 360f) - 180f;
                if (keys.zKey.isPressed)
                    targetCameraYaw = Mathf.Repeat(targetCameraYaw + 95f * Time.deltaTime + 180f, 360f) - 180f;
                if (keys.homeKey.wasPressedThisFrame)
                {
                    targetCameraYaw = 0f;
                    zoomFactor = 1f;
                }
                if (keys.iKey.wasPressedThisFrame)
                {
                    GirlPowerOrla3DCafeRoofFade.GlobalShowInteriors = !GirlPowerOrla3DCafeRoofFade.GlobalShowInteriors;
                    if (audioController != null) audioController.PlayChime();
                }
            }

            if (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.isPressed)
            {
                touchDetected = true;
                keyboardUsedRecently = false;
            }
        }

        if (joyDragging && joyVector.sqrMagnitude > 0.01f && !talking && !viewingPhoto)
            input = joyVector;

        // Convert manual stick/keyboard input into camera-relative ground XZ movement
        // so Right/Up ALWAYS move in the exact direction seen on screen!
        Vector2 worldMoveInput = Vector2.zero;
        if (input.sqrMagnitude > 0.01f)
        {
            ClearTapDestination();
            cameraPanOffsetXZ = Vector2.Lerp(cameraPanOffsetXZ, Vector2.zero, 1f - Mathf.Exp(-3.2f * Time.deltaTime));
            Vector3 camFwd = Vector3.forward;
            Vector3 camRight = Vector3.right;
            if (sceneCamera != null)
            {
                camFwd = sceneCamera.transform.forward;
                camFwd.y = 0f;
                if (camFwd.sqrMagnitude > 0.001f) camFwd.Normalize(); else camFwd = Vector3.forward;
                camRight = sceneCamera.transform.right;
                camRight.y = 0f;
                if (camRight.sqrMagnitude > 0.001f) camRight.Normalize(); else camRight = Vector3.right;
            }
            Vector3 wDir = camRight * input.x + camFwd * input.y;
            worldMoveInput = new Vector2(wDir.x, wDir.z);
        }
        else if (hasTapDest && !talking && !viewingPhoto && !modalBlocked)
        {
            int tapGuard = 0;
            while (tapRouteIndex < tapRoute.Count && tapGuard++ < 64)
            {
                bool isFinalWp = tapRouteIndex == tapRoute.Count - 1;
                float reachSq = isFinalWp ? (0.36f * 0.36f) : (0.50f * 0.50f);
                if (DistanceSqXZ(player.position, tapRoute[tapRouteIndex]) <= reachSq)
                    tapRouteIndex++;
                else
                    break;
            }
            if (tapRouteIndex >= tapRoute.Count)
            {
                System.Action cb = tapArriveCallback;
                ClearTapDestination();
                cb?.Invoke();
            }
            else
            {
                Vector3 next = tapRoute[tapRouteIndex];
                Vector2 delta = new Vector2(next.x - player.position.x, next.z - player.position.z);
                float dist = delta.magnitude;
                bool isFinalWp = tapRouteIndex == tapRoute.Count - 1;
                float ease = isFinalWp ? Mathf.Clamp01(dist / 0.85f) : 1f;
                worldMoveInput = dist > 0.001f ? (delta / dist) * Mathf.Max(0.42f, ease) : Vector2.zero;
                cameraPanOffsetXZ = Vector2.Lerp(cameraPanOffsetXZ, Vector2.zero, 1f - Mathf.Exp(-2.0f * Time.deltaTime));
            }
        }

        input = worldMoveInput;
        if (input.sqrMagnitude > 1f) input.Normalize();
        bool running = !talking && !viewingPhoto && (
            (keys != null && (keys.leftShiftKey.isPressed || keys.rightShiftKey.isPressed))
            || (Gamepad.current != null && Gamepad.current.buttonEast.isPressed)
            || (joyDragging && touchSprint));

        if (!talking && !viewingPhoto && !modalBlocked)
        {
            MovePlayer(input, running);
            if (megaSystems != null) megaSystems.UpdateTrayBalance(input.sqrMagnitude > 0.01f, running, Time.deltaTime);
            if (cartOpen && !NearXZ(cart, interactionRadius + 0.8f)) cartOpen = false;
            if (inviteMenuOpen && !NearXZ(florist, interactionRadius + 0.8f)) inviteMenuOpen = false;
            TryAutoPickupNearbyCard();
        }

        UpdateStoryTriggers();
        UpdateDiegeticBeacon();
        SubmitStoryInteractionCandidates();
        if (floristReactionTimer > 0f)
            floristReactionTimer = Mathf.Max(0f, floristReactionTimer - Time.deltaTime);
        if (discreteNoticeTimer > 0f)
            discreteNoticeTimer = Mathf.Max(0f, discreteNoticeTimer - Time.deltaTime);

        if (characterAnimator != null)
            characterAnimator.UpdateAnimation(input, running, talking, player.position, actualPlanarSpeed);

        FollowAnimalCrossingCamera(input);
    }

    private float DistToPlayerXZ(Transform target)
    {
        if (target == null || player == null) return float.MaxValue;
        return Vector2.Distance(new Vector2(player.position.x, player.position.z), new Vector2(target.position.x, target.position.z));
    }

    private void SubmitStoryInteractionCandidates()
    {
        var hub = GirlPowerOrla3DInteractionHub.Instance;
        if (hub == null || player == null || cartOpen || inviteMenuOpen) return;
        Transform activeObj = GetActiveObjectiveTarget();

        if (phase == StoryPhase.Ch2_CollectCards && scatteredCards != null)
        {
            for (int i = 0; i < scatteredCards.Length; i++)
            {
                if (scatteredCards[i] != null && scatteredCards[i].activeSelf)
                {
                    float d = DistToPlayerXZ(scatteredCards[i].transform);
                    if (d <= 2.3f)
                    {
                        int cardIdx = i;
                        hub.SubmitCandidate(new GirlPowerOrla3DInteractionHub.Candidate
                        {
                            id = "story_card_" + cardIdx, target = scatteredCards[cardIdx].transform,
                            buttonLabel = "Recolher Cartão", targetBadgeLabel = "Cartão",
                            distance = d, markerHeight = 1.25f, isPrimaryMission = true,
                            onExecute = () => CollectCard(cardIdx)
                        });
                    }
                }
            }
        }

        if (basilPot != null && basilPot.gameObject.activeSelf)
        {
            float d = DistToPlayerXZ(basilPot);
            if (d <= 2.3f)
            {
                hub.SubmitCandidate(new GirlPowerOrla3DInteractionHub.Candidate
                {
                    id = "story_basil", target = basilPot,
                    buttonLabel = "Colher Manjericão", targetBadgeLabel = "Manjericão",
                    distance = d, markerHeight = 1.35f, isPrimaryMission = (activeObj == basilPot),
                    onExecute = Interact
                });
            }
        }

        if (cart != null)
        {
            float d = DistToPlayerXZ(cart);
            if (d <= interactionRadius)
            {
                string cartLbl = null;
                if (phase == StoryPhase.Ch1_AtCart) cartLbl = "Montar sorvete";
                else if (phase == StoryPhase.Ch1_ReturningForUpgrade || phase == StoryPhase.Ch1_ChooseUpgrade) cartLbl = "Escolher melhoria";
                else if (phase == StoryPhase.Ch3_PrepareFestivalTreat) cartLbl = "Preparar Trio";
                else if (phase != StoryPhase.Ch1_Delivering) cartLbl = "Servir Sorvete / Açaí";
                if (!string.IsNullOrEmpty(cartLbl))
                {
                    hub.SubmitCandidate(new GirlPowerOrla3DInteractionHub.Candidate
                    {
                        id = "story_cart", target = cart,
                        buttonLabel = cartLbl, targetBadgeLabel = "Carrinho",
                        distance = d, markerHeight = 1.85f, isPrimaryMission = (activeObj == cart),
                        onExecute = Interact
                    });
                }
            }
        }

        if (sisterMarina != null && sisterMarina.gameObject.activeSelf)
        {
            float d = DistToPlayerXZ(sisterMarina);
            if (d <= 2.8f)
            {
                hub.SubmitCandidate(new GirlPowerOrla3DInteractionHub.Candidate
                {
                    id = "story_marina", target = sisterMarina,
                    buttonLabel = phase == StoryPhase.Ch2_DeliverInviteToMarina ? "Entregar Convite" : "Conversar com Marina",
                    targetBadgeLabel = "Marina",
                    distance = d, markerHeight = 2.05f, isPrimaryMission = (activeObj == sisterMarina),
                    onExecute = Interact
                });
            }
        }

        if (florist != null)
        {
            float d = DistToPlayerXZ(florist);
            if (d <= interactionRadius)
            {
                string flLbl = phase == StoryPhase.Ch1_Delivering ? "Entregar Sorvete"
                    : (phase == StoryPhase.Ch2_InviteChoice ? "Mostrar Convite" : "Conversar com Luna");
                hub.SubmitCandidate(new GirlPowerOrla3DInteractionHub.Candidate
                {
                    id = "story_luna", target = florist,
                    buttonLabel = flLbl, targetBadgeLabel = "Florista Luna",
                    distance = d, markerHeight = 2.15f, isPrimaryMission = (activeObj == florist),
                    onExecute = Interact
                });
            }
        }

        if (pavilion != null)
        {
            float d = DistToPlayerXZ(pavilion);
            if (d <= 3.6f)
            {
                hub.SubmitCandidate(new GirlPowerOrla3DInteractionHub.Candidate
                {
                    id = "story_pavilion", target = pavilion,
                    buttonLabel = phase == StoryPhase.Ch3_RestorePavilion ? "Acender Pavilhão" : "Ver Pavilhão",
                    targetBadgeLabel = "Pavilhão",
                    distance = d, markerHeight = 2.40f, isPrimaryMission = (activeObj == pavilion),
                    onExecute = Interact
                });
            }
        }

        SubmitNpcCandidate(hub, "story_nina", friendNina, "Falar com Nina", "Nina", 1.85f);
        SubmitNpcCandidate(hub, "story_bia", friendBia, "Falar com Bia", "Bia", 1.85f);
        SubmitNpcCandidate(hub, "story_beto", pedestrianBlue, "Falar com Beto", "Beto", 1.85f);
        SubmitNpcCandidate(hub, "story_clara", pedestrianCoral, "Falar com Clara", "Clara", 1.85f);
    }

    private void SubmitNpcCandidate(GirlPowerOrla3DInteractionHub hub, string id, Transform npc, string btnLabel, string badgeLabel, float maxDist)
    {
        if (npc == null || !npc.gameObject.activeInHierarchy) return;
        float d = DistToPlayerXZ(npc);
        if (d > maxDist) return;
        hub.SubmitCandidate(new GirlPowerOrla3DInteractionHub.Candidate
        {
            id = id, target = npc, buttonLabel = btnLabel, targetBadgeLabel = badgeLabel,
            distance = d, markerHeight = 2.02f, isPrimaryMission = false, onExecute = Interact
        });
    }

    private void UpdateDiegeticBeacon()
    {
        if (groundBeacon == null) return;
        Transform target = GetActiveObjectiveTarget();
        if (target == null || !target.gameObject.activeInHierarchy || NearXZ(target, 2.2f))
        {
            groundBeacon.gameObject.SetActive(false);
            return;
        }

        // Only show the ground ring when the destination itself is visible on screen (no stray yellow blob in screen corners!)
        if (sceneCamera != null)
        {
            Vector3 sp = sceneCamera.WorldToScreenPoint(target.position + Vector3.up * 0.8f);
            bool targetOnScreen = sp.z > 0.3f && sp.z < 36f
                && sp.x > 40f && sp.x < Screen.width - 40f
                && sp.y > 40f && sp.y < Screen.height - 40f;
            if (!targetOnScreen)
            {
                groundBeacon.gameObject.SetActive(false);
                return;
            }
        }

        groundBeacon.gameObject.SetActive(true);
        // Place the ground ring on the walkable FRONT service point (never hidden underneath the Cart or Florist stand!)
        Vector3 tp = GetWalkableServicePoint(target);
        float gy = SampleGroundHeight(tp.x, tp.z);
        float pulse = 1.0f + Mathf.Sin(Time.time * 4.2f) * 0.14f;
        groundBeacon.position = new Vector3(tp.x, gy + 0.05f, tp.z);
        groundBeacon.localScale = new Vector3(1.05f * pulse, 0.025f, 1.05f * pulse);
    }

    private Transform GetActiveObjectiveTarget()
    {
        switch (phase)
        {
            case StoryPhase.Ch1_AtCart:
            case StoryPhase.Ch1_ReturningForUpgrade:
            case StoryPhase.Ch1_ChooseUpgrade:
            case StoryPhase.Ch3_PrepareFestivalTreat:
                return cart;
            case StoryPhase.Ch1_Delivering:
            case StoryPhase.Ch2_InviteChoice:
                return florist;
            case StoryPhase.Ch2_HarvestBasil:
                return basilPot;
            case StoryPhase.Ch2_CollectCards:
                if (scatteredCards != null)
                {
                    Transform best = null;
                    float bestD = float.MaxValue;
                    for (int i = 0; i < scatteredCards.Length; i++)
                    {
                        if (scatteredCards[i] != null && scatteredCards[i].activeSelf)
                        {
                            float d = Vector3.Distance(player.position, scatteredCards[i].transform.position);
                            if (d < bestD) { bestD = d; best = scatteredCards[i].transform; }
                        }
                    }
                    return best;
                }
                return null;
            case StoryPhase.Ch2_DeliverInviteToMarina:
                return sisterMarina;
            case StoryPhase.Ch3_RestorePavilion:
                return pavilion;
            default:
                return null;
        }
    }

    private void MovePlayer(Vector2 input, bool running)
    {
        float dt = Time.deltaTime;
        if (dt <= 0f) return;
        bool isWheeled = characterAnimator != null && characterAnimator.CurrentLandMode != GirlPowerOrla3DCharacterAnimator.LandMode.Walk;

        if (characterAnimator != null)
            characterAnimator.SetSurfing(false);

        float mobMult = characterAnimator != null ? characterAnimator.GetMobilitySpeedMultiplier() : 1f;
        float upgMult = megaSystems != null ? megaSystems.GetSpeedUpgradeMultiplier() : 1f;

        // Terrain physics: Scooter/Skate/Patins are faster on paved promenade/street & drag realistically on soft beach sand!
        bool onSoftSand = player.position.z >= 3.95f;
        float terrainMult = (onSoftSand && isWheeled) ? 0.54f : 1.0f;

        float maxSpeed = (running ? runSpeed : walkSpeed) * mobMult * upgMult * terrainMult;
        Vector2 desiredVel = input * maxSpeed;

        // Smooth acceleration & natural deceleration (no rigid snapping!)
        float accelRate = input.sqrMagnitude > 0.01f ? (isWheeled ? 10.5f : 15f) : (isWheeled ? 6.5f : 14f);
        currentMoveVel = Vector2.MoveTowards(currentMoveVel, desiredVel, maxSpeed * accelRate * dt);

        if (currentMoveVel.sqrMagnitude < 0.0005f)
        {
            actualPlanarSpeed = 0f;
            return;
        }

        Vector3 current = player.position;
        Vector3 move = new Vector3(currentMoveVel.x, 0f, currentMoveVel.y) * dt;

        Vector3 next = TryMoveAxis(current, new Vector3(move.x, 0f, 0f));
        next = TryMoveAxis(next, new Vector3(0f, 0f, move.z));
        next = PushPlayerOutOfObstaclesXZ(next);

        // Keep player strictly on dry land (promenade, plaza, garden & sandy beach — never entering the ocean!)
        next.x = Mathf.Clamp(next.x, minWorldX, maxWorldX);
        next.z = Mathf.Clamp(next.z, minWorldZ, Mathf.Min(maxWorldZ, 7.85f));

        next.y = SampleGroundHeight(next.x, next.z);
        player.position = next;
        Vector3 realDisp = new Vector3(next.x - current.x, 0f, next.z - current.z);
        actualPlanarSpeed = realDisp.magnitude / dt;

        // Rotate visual strictly by REAL post-collision displacement + deadzone tolerance:
        // preserves lastValidFacingYaw whenever stopped or pressed against a wall (zero flipping / zero wall jitter!).
        if (playerVisual != null)
        {
            if (!hasValidFacingYaw)
            {
                lastValidFacingYaw = playerVisual.localEulerAngles.y;
                hasValidFacingYaw = true;
            }

            Vector3 localFwd = characterAnimator != null ? characterAnimator.LocalForwardVector : Vector3.forward;
            if (input.sqrMagnitude > 0.01f && actualPlanarSpeed > 0.12f
                && GirlPowerOrla3DCharacterFacing.TryGetFaceRotation(realDisp, localFwd, 0.00001f, out Quaternion targetRot))
            {
                Quaternion localTarget = Quaternion.Inverse(player.rotation) * targetRot;
                lastValidFacingYaw = localTarget.eulerAngles.y;
            }

            Vector3 curE = playerVisual.localEulerAngles;
            Quaternion flatTarget = Quaternion.Euler(0f, lastValidFacingYaw, 0f);
            Quaternion currentFlat = Quaternion.Euler(0f, curE.y, 0f);
            Quaternion slerpStep = Quaternion.Slerp(currentFlat, flatTarget, 1f - Mathf.Exp(-turnSpeed * dt));
            Quaternion nextFlat = Quaternion.RotateTowards(currentFlat, slerpStep, angularSpeedDeg * dt);
            playerVisual.localRotation = Quaternion.Euler(curE.x, nextFlat.eulerAngles.y, curE.z);
        }
    }

    private float SampleGroundHeight(float x, float z)
    {
        if (IsPointInWaterZone(new Vector3(x, 0f, z)))
        {
            float wave = Mathf.Sin(x * 0.42f + z * 0.34f + Time.time * 1.5f) * 0.035f
                       + Mathf.Cos(z * 0.82f - Time.time * 1.7f) * 0.025f;
            return GetWaterSurfaceY() + wave;
        }
        // Pavilion deck height dynamically synced to PavilionBay terrace & front/back steps!
        Vector3 pavPos = pavilion != null ? pavilion.position : new Vector3(30.8f, -0.02f, -10.8f);
        float pavDx = Mathf.Abs(x - pavPos.x);
        float pavDz = Mathf.Abs(z - pavPos.z);
        if (pavDx <= 2.92f && pavDz <= 2.22f)
        {
            return 0.39f;
        }
        if (pavDx <= 1.58f && pavDz > 2.22f && pavDz <= 3.12f)
        {
            float stepT = Mathf.Clamp01((3.12f - pavDz) / 0.90f);
            return Mathf.Lerp(-0.04f, 0.39f, stepT);
        }
        // Café das Fadas (x=8.6, z=-16.4) & Restaurante Pet (x=16.2, z=-16.4) checkered interior tile decks (y = 0.11)
        if (z >= -18.55f && z <= -14.25f && ((x >= 5.45f && x <= 11.75f) || (x >= 13.05f && x <= 19.35f)))
            return 0.11f;
        if (z < -3.75f) return -0.04f;
        if (z < -3.45f) return Mathf.Lerp(-0.04f, 0f, (z + 3.75f) / 0.30f);
        if (z <= 3.35f) return 0f;
        if (z < 4.00f)
        {
            float t = (z - 3.35f) / 0.65f;
            return Mathf.Lerp(0f, -0.05f, t);
        }
        float beachT = Mathf.Clamp01((z - 4.00f) / 4.50f);
        return Mathf.Lerp(-0.05f, -0.22f, beachT);
    }

    private Vector3 TryMoveAxis(Vector3 origin, Vector3 delta)
    {
        if (delta.sqrMagnitude < 0.000001f) return origin;
        Vector3 candidate = origin + delta;
        Vector3 candProbe = new Vector3(candidate.x, 0.5f, candidate.z);
        Vector3 origProbe = new Vector3(origin.x, 0.5f, origin.z);
        float minSq = PlayerRadius * PlayerRadius;

        if (blockingObstacles != null)
        {
            for (int i = 0; i < blockingObstacles.Length; i++)
            {
                BoxCollider box = blockingObstacles[i];
                if (box == null || !box.enabled || box.isTrigger || !box.gameObject.activeInHierarchy) continue;
                float candDistSq = GirlPowerOrla3DPathfinder.DistanceSqToOrientedBoxXZ(candProbe, box);
                if (candDistSq < minSq)
                {
                    float origDistSq = GirlPowerOrla3DPathfinder.DistanceSqToOrientedBoxXZ(origProbe, box);
                    if (candDistSq == 0f && origDistSq == 0f
                        && PlanarBoxExitDistance(candProbe, box) < PlanarBoxExitDistance(origProbe, box))
                        continue;
                    if (candDistSq <= origDistSq)
                        return origin;
                }
            }
        }
        return candidate;
    }

    private Vector3 PushPlayerOutOfObstaclesXZ(Vector3 pos)
    {
        if (blockingObstacles == null) return pos;
        float minSq = PlayerRadius * PlayerRadius;
        Vector3 cur = pos;
        for (int i = 0; i < blockingObstacles.Length; i++)
        {
            BoxCollider box = blockingObstacles[i];
            if (box == null || !box.enabled || box.isTrigger || !box.gameObject.activeInHierarchy) continue;
            Vector3 probe = new Vector3(cur.x, 0.5f, cur.z);
            float distSq = GirlPowerOrla3DPathfinder.DistanceSqToOrientedBoxXZ(probe, box);
            if (distSq >= minSq) continue;

            Vector3 local = box.transform.InverseTransformPoint(probe) - box.center;
            Vector3 half = box.size * 0.5f;
            Vector3 clamped = new Vector3(
                Mathf.Clamp(local.x, -half.x, half.x),
                0f,
                Mathf.Clamp(local.z, -half.z, half.z));
            Vector3 closestWorld = box.transform.TransformPoint(box.center + clamped);
            Vector2 away = new Vector2(cur.x - closestWorld.x, cur.z - closestWorld.z);
            float len = away.magnitude;
            if (len > 0.0001f)
            {
                float push = (PlayerRadius - len) + 0.005f;
                Vector2 dir = away / len;
                cur.x += dir.x * push;
                cur.z += dir.y * push;
            }
        }
        return cur;
    }

    private static float PlanarBoxExitDistance(Vector3 point, BoxCollider box)
    {
        Transform boxTransform = box.transform;
        Vector3 offset = boxTransform.InverseTransformPoint(point) - box.center;
        Vector3 half = box.size * 0.5f;
        Vector3 scale = boxTransform.lossyScale;
        float x = (half.x - Mathf.Abs(offset.x)) * Mathf.Abs(scale.x);
        float z = (half.z - Mathf.Abs(offset.z)) * Mathf.Abs(scale.z);
        return Mathf.Min(x, z);
    }

    private static float DistanceSqXZ(Vector3 a, Vector3 b)
    {
        float dx = a.x - b.x;
        float dz = a.z - b.z;
        return dx * dx + dz * dz;
    }

    private void FollowAnimalCrossingCamera(Vector2 input)
    {
        if (sceneCamera == null) return;
        bool inWater = characterAnimator != null && characterAnimator.IsInWater;
        bool talking = dialogueController != null && dialogueController.IsOpen;
        bool closeUpFocus = !inWater && (cartOpen || inviteMenuOpen || talking);

        // Contextual Camera Modes:
        // 1. Close-Up Focus when assembling ice cream at Cart or conversing with Luna/NPCs!
        // 2. Commercial Alley / Lanchonete Overlook (z < -6.2): raises angle & FOV smoothly so player always sees
        //    both the Lanchonete (Café das Fadas), neighboring shops & protagonist with wide field of view!
        // 3. Coastal Promenade & Beach framing: keeps protagonist large & expressive while showing sea horizon!
        float coastBlend = !closeUpFocus ? Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-4.5f, 3.0f, player.position.z)) : 0f;
        float shopZoneBlend = !closeUpFocus ? Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-6.2f, -12.5f, player.position.z)) : 0f;

        Vector3 landOff = Vector3.Lerp(cameraOffset, new Vector3(0f, 7.2f, -10.8f), coastBlend);
        float landPitch = Mathf.Lerp(cameraPitch, 35.5f, coastBlend);

        Vector3 shopOverlookOff = new Vector3(0f, cameraOffset.y + 1.35f, cameraOffset.z - 1.15f);
        landOff = Vector3.Lerp(landOff, shopOverlookOff, shopZoneBlend);
        landPitch = Mathf.Lerp(landPitch, 39.5f, shopZoneBlend);

        Vector3 baseOff = closeUpFocus ? new Vector3(0f, 5.5f, -8.0f) : landOff;
        float targetPitch = closeUpFocus ? 27.5f : landPitch;
        float targetFov = closeUpFocus ? 46f : Mathf.Lerp(52.0f, 54.0f, shopZoneBlend);

        // Gentle framing pull when approaching Cart/Florist while keeping protagonist prominently centered!
        float arrivalLiftY = 0f;
        Vector2 servicePullXZ = Vector2.zero;
        if (!inWater)
        {
            Transform focusService = null;
            float cartFocusRange = (phase == StoryPhase.Ch1_AtCart || phase == StoryPhase.Ch1_ChooseUpgrade || phase == StoryPhase.Ch3_PrepareFestivalTreat) ? 7.4f : 4.5f;
            float floristFocusRange = (phase == StoryPhase.Ch1_Delivering || phase == StoryPhase.Ch2_InviteChoice) ? 6.8f : 4.5f;
            float bestRatio = 1f;

            if (cart != null)
            {
                float d = Vector2.Distance(new Vector2(player.position.x, player.position.z), new Vector2(cart.position.x, cart.position.z));
                float r = d / cartFocusRange;
                if (r < bestRatio) { bestRatio = r; focusService = cart; }
            }
            if (florist != null)
            {
                float d = Vector2.Distance(new Vector2(player.position.x, player.position.z), new Vector2(florist.position.x, florist.position.z));
                float r = d / floristFocusRange;
                if (r < bestRatio) { bestRatio = r; focusService = florist; }
            }
            Transform activeObj = GetActiveObjectiveTarget();
            if (activeObj != null && activeObj != cart && activeObj != florist)
            {
                float d = Vector2.Distance(new Vector2(player.position.x, player.position.z), new Vector2(activeObj.position.x, activeObj.position.z));
                float r = d / 11.5f;
                if (r < bestRatio) { bestRatio = r; focusService = activeObj; }
            }
            if (focusService != null)
            {
                float blend = closeUpFocus ? 1f : Mathf.SmoothStep(0f, 1f, 1f - bestRatio);
                arrivalLiftY = closeUpFocus ? 0f : (blend * 0.22f);
                float pullWeight = closeUpFocus ? 0.28f : 0.20f;
                servicePullXZ = new Vector2(focusService.position.x - player.position.x, focusService.position.z - player.position.z) * (blend * pullWeight);
            }
        }

        cameraUserYaw = Mathf.LerpAngle(cameraUserYaw, closeUpFocus ? 0f : targetCameraYaw, 1f - Mathf.Exp(-7.5f * Time.deltaTime));
        Vector3 scaledOffset = baseOff * (closeUpFocus ? 1f : zoomFactor);
        Vector3 rotatedOffset = Quaternion.Euler(0f, cameraUserYaw, 0f) * scaledOffset;
        float lookAheadX = closeUpFocus ? 0f : Mathf.Clamp(currentMoveVel.x * 0.18f, -1.15f, 1.15f);
        float lookAheadZ = closeUpFocus ? 0.12f : (Mathf.Clamp(currentMoveVel.y * 0.14f, -0.70f, 0.70f) + 0.32f);
        float focusX = Mathf.Clamp(player.position.x + lookAheadX + servicePullXZ.x + (closeUpFocus ? 0f : cameraPanOffsetXZ.x), minWorldX + 2.5f, maxWorldX - 2.5f);
        float focusZ = Mathf.Clamp(player.position.z + lookAheadZ + servicePullXZ.y + (closeUpFocus ? 0f : cameraPanOffsetXZ.y), minWorldZ + 1.2f, maxWorldZ - 2.0f);
        float desiredX = focusX + rotatedOffset.x;
        float desiredZ = focusZ + rotatedOffset.z;
        float desiredY = player.position.y + rotatedOffset.y + arrivalLiftY;
        Vector3 shake = GirlPowerOrla3DJuice.Instance != null ? GirlPowerOrla3DJuice.Instance.GetCameraShakeOffset() : Vector3.zero;
        Vector3 target = new Vector3(desiredX, desiredY, desiredZ) + shake;
        sceneCamera.transform.position = Vector3.SmoothDamp(sceneCamera.transform.position, target, ref cameraVelRef, cameraSmoothTime);
        sceneCamera.transform.rotation = Quaternion.Slerp(sceneCamera.transform.rotation, Quaternion.Euler(targetPitch, cameraUserYaw, 0f), 1f - Mathf.Exp(-6.5f * Time.deltaTime));
        sceneCamera.fieldOfView = Mathf.Lerp(sceneCamera.fieldOfView, targetFov, 1f - Mathf.Exp(-5.0f * Time.deltaTime));
    }

    private void TryAutoPickupNearbyCard()
    {
        if (phase != StoryPhase.Ch2_CollectCards || scatteredCards == null) return;
        for (int i = 0; i < scatteredCards.Length; i++)
        {
            GameObject c = scatteredCards[i];
            if (c != null && c.activeSelf && NearXZ(c.transform, 1.35f))
            {
                CollectCard(i);
                return;
            }
        }
    }

    private void CollectCard(int idx)
    {
        if (scatteredCards == null || idx < 0 || idx >= scatteredCards.Length) return;
        if ((collectedCardsMask & (1 << idx)) != 0) return;

        Vector3 cardPos = scatteredCards[idx] != null ? scatteredCards[idx].transform.position : player.position;
        collectedCardsMask |= (1 << idx);
        if (scatteredCards[idx] != null) scatteredCards[idx].SetActive(false);
        if (audioController != null)
        {
            audioController.PlayPaperFlip();
            audioController.PlayCoinClink(1.12f);
        }
        GirlPowerOrla3DJuice.SpawnFlyingCoins(cardPos, 3);

        int count = CountCollectedCards();
        int total = scatteredCards.Length;
        if (lifeActivities != null) lifeActivities.AddCoins(5);
        GirlPowerOrla3DUITheme.SpawnFloatingFeedback(cardPos, "★ Cartão " + count + "/" + total + "  (+5 moedas)", new Color(1f, 0.88f, 0.36f));
        SaveProgress();

        if (count >= total)
        {
            phase = StoryPhase.Ch2_InviteChoice;
            SaveProgress();
            if (characterAnimator != null) characterAnimator.TriggerCelebration();
            if (audioController != null) audioController.PlayFanfare();
            if (dialogueController != null)
            {
                dialogueController.ShowDialogue(
                    "Cartão Especial Encontrado!",
                    new Color(0.76f, 0.44f, 0.72f, 1f),
                    1.15f,
                    new[]
                    {
                        "Espera... este último cartão tem um selo de flor e está endereçado: \"Para Marina — Venha ver o pôr do sol no Pavilhão da Orla das Fadas\".",
                        "A Florista escreveu um convite para a irmã, mas ainda não teve coragem de enviar! Vamos conversar com a Florista Luna!"
                    }
                );
            }
        }
    }

    private int CountCollectedCards()
    {
        int n = 0;
        int len = scatteredCards != null ? scatteredCards.Length : 4;
        for (int i = 0; i < len; i++)
            if ((collectedCardsMask & (1 << i)) != 0) n++;
        return n;
    }

    public void Interact()
    {
        if (gameFlow != null && !gameFlow.IsPlaying) return;

        // 0. Card pickup
        if (phase == StoryPhase.Ch2_CollectCards && scatteredCards != null)
        {
            for (int i = 0; i < scatteredCards.Length; i++)
            {
                if (scatteredCards[i] != null && scatteredCards[i].activeSelf && NearXZ(scatteredCards[i].transform, 1.95f))
                {
                    CollectCard(i);
                    return;
                }
            }
        }

        // 1. Basil Pot harvesting
        if (basilPot != null && basilPot.gameObject.activeSelf && NearXZ(basilPot, 1.95f))
        {
            basilLeaves++;
            if (audioController != null) audioController.PlayChime();
            if (characterAnimator != null)
            {
                characterAnimator.TriggerCelebration();
                characterAnimator.SpawnLeafBurst(basilPot.position);
            }
            GirlPowerOrla3DJuice.PopScale(basilPot, 1.25f, 0.34f);
            GirlPowerOrla3DJuice.ShakeCamera(0.08f, 0.12f);
            GirlPowerOrla3DUITheme.SpawnFloatingFeedback(basilPot.position, "+1 Manjericão Fresco!", new Color(0.54f, 0.96f, 0.56f));

            if (phase == StoryPhase.Ch2_HarvestBasil)
            {
                phase = StoryPhase.Ch2_CollectCards;
                collectedCardsMask = 0;
                ApplyWorldStateFromPhase(true);
                SaveProgress();
                if (dialogueController != null)
                {
                    dialogueController.ShowDialogue(
                        "Capítulo 2 — A Ventania!",
                        new Color(0.32f, 0.66f, 0.78f, 1f),
                        1.05f,
                        new[]
                        {
                            "Você colheu manjericão fresquinho! De repente, uma ventania forte sopra pela Orla das Fadas!",
                            "O vento espalhou 4 cartões da Florista pela orla! Vamos recolher todos antes que se percam!"
                        }
                    );
                }
            }
            else
            {
                SaveProgress();
            }
            return;
        }

        // 2. Cart & Kiosk interactions
        if (NearXZ(cart, interactionRadius))
        {
            if (phase == StoryPhase.Ch1_AtCart)
            {
                if (!cartOpen)
                {
                    cartOpen = true;
                    freeDecorCartOpen = false;
                    if (string.IsNullOrEmpty(selectedTreatType)) selectedTreatType = "Sorvete";
                    if (audioController != null) audioController.PlayChime();
                }
                else
                {
                    ConfirmConeAssembly();
                }
                return;
            }

            if (phase == StoryPhase.Ch1_ChooseUpgrade || phase == StoryPhase.Ch1_ReturningForUpgrade)
            {
                phase = StoryPhase.Ch1_ChooseUpgrade;
                cartOpen = true;
                freeDecorCartOpen = false;
                if (audioController != null) audioController.PlayChime();
                return;
            }

            if (phase == StoryPhase.Ch3_PrepareFestivalTreat)
            {
                if (basilLeaves < 1 && megaSystems != null && megaSystems.Data.organicHerbs > 0)
                {
                    megaSystems.Data.organicHerbs--;
                    megaSystems.SaveJson();
                    basilLeaves++;
                }
                if (basilLeaves < 1)
                {
                    if (audioController != null) audioController.PlayFailChime();
                    GirlPowerOrla3DJuice.ShakeCamera(0.08f, 0.14f);
                    Transform hintTarget = basilPot != null ? basilPot : cart;
                    if (hintTarget != null) GirlPowerOrla3DJuice.PopScale(hintTarget, 1.18f, 0.30f);
                    GirlPowerOrla3DUITheme.SpawnFloatingFeedback(hintTarget != null ? hintTarget.position : player.position, "Colha 1 Manjericão primeiro!", new Color(1f, 0.56f, 0.44f));
                    return;
                }
                basilLeaves--;
                phase = StoryPhase.Ch3_RestorePavilion;
                SaveProgress();
                if (characterAnimator != null)
                {
                    characterAnimator.SetHoldingCone(true);
                    characterAnimator.TriggerCelebration();
                }
                if (audioController != null) audioController.PlayFanfare();
                GirlPowerOrla3DUITheme.SpawnFloatingFeedback(cart.position, "★ Trio da Festa preparado!", new Color(1f, 0.88f, 0.40f));
                if (dialogueController != null)
                {
                    dialogueController.ShowDialogue(
                        "Nina (Quiosque)",
                        new Color(0.24f, 0.70f, 0.62f, 1f),
                        1.18f,
                        new[]
                        {
                            "Que aroma maravilhoso!! Usar o manjericão que a florista nos deu fechou a receita com chave de ouro!",
                            "Agora leve para o Pavilhão da Orla das Fadas na Maré Baixa! Marina já está lá com a chave dourada!"
                        }
                    );
                }
                return;
            }

            // Free creative Ice Cream / Popsicle / Acai serving mode anytime after Chapter 1!
            if (phase != StoryPhase.Ch1_Delivering)
            {
                freeDecorCartOpen = !freeDecorCartOpen;
                if (freeDecorCartOpen && string.IsNullOrEmpty(selectedTreatType))
                    selectedTreatType = "Sorvete";
                if (audioController != null) audioController.PlayChime();
                return;
            }
        }

        // 3. Sister Marina
        if (sisterMarina != null && sisterMarina.gameObject.activeSelf && NearXZ(sisterMarina, 2.8f))
        {
            if (phase == StoryPhase.Ch2_DeliverInviteToMarina)
            {
                CompleteChapter2Reunion("Pessoalmente");
                return;
            }
            if (dialogueController != null)
            {
                string[] mLines = phase == StoryPhase.Ch4_FestivalFinale
                    ? new[]
                    {
                        "Olha só esse letreiro aceso de novo e toda a Orla das Fadas reunida na mesa comprida!",
                        "Obrigada por nos lembrar que esse lugar só precisava de alguém que cuidasse dele com carinho!"
                    }
                    : new[]
                    {
                        "Eu guardei a chave do Pavilhão todos esses anos esperando o dia de acender esse letreiro de novo!",
                        "Prepara o sorvete especial com o manjericão lá no quiosque e traz pro Pavilhão na maré baixa!"
                    };
                dialogueController.ShowDialogue("Marina (Irmã da Florista)", new Color(0.92f, 0.46f, 0.38f, 1f), 1.12f, mLines);
            }
            return;
        }

        // 4. Florista Luna (CORRECT customer for Chapter 1 delivery!)
        if (NearXZ(florist, interactionRadius))
        {
            if (phase == StoryPhase.Ch1_Delivering)
            {
                int targetCount = Mathf.Max(1, chapter1DeliveriesRequired);
                chapter1DeliveredCount = Mathf.Min(targetCount, chapter1DeliveredCount + 1);
                bool completedAll = chapter1DeliveredCount >= targetCount;

                int extraBonus = Mathf.Min(15, selectedExtras.Count * 5);
                int gardenBonus = 0;
                if (megaSystems != null && megaSystems.Data.organicHerbs > 0)
                {
                    megaSystems.Data.organicHerbs--;
                    megaSystems.SaveJson();
                    gardenBonus = 10;
                }
                int totalCoins = 15 + extraBonus + gardenBonus;
                string extrasDesc = selectedExtras.Count > 0 ? (" + " + string.Join(", ", selectedExtras)) : "";
                if (gardenBonus > 0) extrasDesc += " + Horta Orgânica";

                if (completedAll)
                {
                    phase = StoryPhase.Ch1_ReturningForUpgrade;
                }
                else
                {
                    // Return to cart to prepare the next ice cream cleanly (2nd & 3rd deliveries!)
                    phase = StoryPhase.Ch1_AtCart;
                    selectedBaseFlavor = "";
                    selectedTopping = "";
                    selectedExtras.Clear();
                    SyncSelectedFlavorLabel();
                }

                SaveProgress();
                if (megaSystems != null) megaSystems.RecordDelivery(totalCoins, florist.position);
                else if (lifeActivities != null) lifeActivities.AddCoins(totalCoins);
                GirlPowerOrla3DJuice.PopScale(florist, 1.24f, 0.36f);
                string countTag = chapter1DeliveredCount + "/" + targetCount;
                GirlPowerOrla3DUITheme.SpawnFloatingFeedback(
                    florist.position + Vector3.up * 0.45f,
                    extraBonus > 0 ? ("✓ " + countTag + " ENTREGUE! +" + totalCoins + " moedas (bônus decoração!)") : ("✓ " + countTag + " ENTREGUE! +" + totalCoins + " moedas"),
                    new Color(0.54f, 0.98f, 0.56f), 2.8f);
                if (characterAnimator != null)
                {
                    characterAnimator.SetHoldingCone(false);
                    characterAnimator.TriggerCelebration();
                    characterAnimator.SpawnHeartBurst(florist.position);
                }
                if (audioController != null)
                {
                    audioController.PlayFanfare();
                    audioController.PlayCoinClink(1.08f);
                }
                GirlPowerOrla3DJuice.SpawnFlyingCoins(florist.position, Mathf.Clamp(totalCoins / 5, 3, 8));
                if (completedAll && photoOverlay != null) photoOverlay.UnlockSilent();

                if (completedAll)
                {
                    floristReactionText = GirlPowerOrla3DLocalization.T(
                        "✓ " + countTag + " concluídas! Luna amou os 3 sorvetes" + extrasDesc + " (+" + totalCoins + " moedas)! Volte ao carrinho e escolha sua melhoria!",
                        "✓ " + countTag + " complete! Luna loved all 3 ice creams" + extrasDesc + " (+" + totalCoins + " coins)! Return to the cart to pick your upgrade!",
                        "✓ ¡" + countTag + " completadas! ¡Vuelve al carrito para elegir tu mejora!");
                }
                else
                {
                    int remaining = targetCount - chapter1DeliveredCount;
                    floristReactionText = GirlPowerOrla3DLocalization.T(
                        "✓ Entrega " + countTag + " (+" + totalCoins + " moedas)! Volte ao carrinho e prepare " + (remaining == 1 ? "o último sorvete!" : ("mais " + remaining + " sorvetes!")),
                        "✓ Delivery " + countTag + " (+" + totalCoins + " coins)! Return to the cart for " + remaining + " more!",
                        "✓ Entrega " + countTag + " (+" + totalCoins + " monedas)! ¡Vuelve al carrito por " + remaining + " más!");
                }
                floristReactionTimer = 4.5f;
                return;
            }

            if (phase == StoryPhase.Ch2_InviteChoice)
            {
                inviteMenuOpen = true;
                if (audioController != null) audioController.PlayChime();
                return;
            }

            if (dialogueController != null)
            {
                if (phase == StoryPhase.Ch4_FestivalFinale)
                {
                    string how = inviteApproach == "Coragem"
                        ? "Nunca vou esquecer você me ajudando a criar coragem para chamar a Marina!"
                        : "Quando você foi entregar o convite pessoalmente para a Marina, mudou tudo pra nós duas!";
                    dialogueController.ShowDialogue("Florista Luna", new Color(0.76f, 0.44f, 0.72f, 1f), 1.20f, new[]
                    {
                        how,
                        "Trouxe meus vasinhos de flores mais bonitos pra enfeitar a mesa comprida!"
                    });
                }
                else
                {
                    bool isMorning = ambientController != null && ambientController.currentPreset == GirlPowerOrla3DAmbient.TimePreset.ManhaTropical;
                    string routineLine = isMorning
                        ? "De manhã cedinho eu rego todas as mudas aqui na banca antes do sol esquentar."
                        : "No fim da tarde eu trago os vasinhos pra calçada para perfumar toda a Orla das Fadas!";
                    dialogueController.ShowDialogue("Florista Luna", new Color(0.76f, 0.44f, 0.72f, 1f), 1.20f, new[] { routineLine });
                }
            }
            return;
        }

        // 5. Pavilion Restoration
        if (NearXZ(pavilion, 4.0f))
        {
            if (phase == StoryPhase.Ch3_RestorePavilion)
            {
                bool highTide = ambientController != null && ambientController.isHighTide;
                if (highTide)
                {
                    GirlPowerOrla3DUITheme.SpawnFloatingFeedback(pavilion.position, "Abaixe a maré [R] para abrir o Pavilhão!", new Color(0.56f, 0.90f, 1f));
                    if (audioController != null) audioController.PlayChime();
                    return;
                }

                phase = StoryPhase.Ch4_FestivalFinale;
                ApplyWorldStateFromPhase(true);
                SaveProgress();
                if (characterAnimator != null)
                {
                    characterAnimator.SetHoldingCone(false);
                    characterAnimator.TriggerCelebration();
                }
                if (audioController != null)
                {
                    audioController.PlayFanfare();
                    audioController.PlayCoinClink(1.10f);
                }
                GirlPowerOrla3DJuice.SpawnFlyingCoins(pavilion.position, 6);
                GirlPowerOrla3DUITheme.SpawnFloatingFeedback(pavilion.position, "★ Pavilhão Restaurado! (+30 moedas)", new Color(1f, 0.88f, 0.36f));

                if (dialogueController != null)
                {
                    dialogueController.ShowDialogue(
                        "Capítulo Final — A Festa da Orla das Fadas!",
                        new Color(0.95f, 0.64f, 0.28f, 1f),
                        1.14f,
                        new[]
                        {
                            "A chave dourada girou!! As luzes do Pavilhão se acenderam, o letreiro voltou a brilhar e a mesa comprida foi montada!",
                            "Todos os moradores chegaram trazendo pratos, vasinhos e sorrisos. A Orla das Fadas ganhou vida nova!"
                        },
                        () =>
                        {
                            if (gameFlow != null)
                                gameFlow.TriggerChapterVictory(3, "O Pavilhão da Orla das Fadas Restaurado!", 3, 25);
                        }
                    );
                }
                else if (gameFlow != null)
                {
                    gameFlow.TriggerChapterVictory(3, "O Pavilhão da Orla das Fadas Restaurado!", 3, 25);
                }
                return;
            }

            if (dialogueController != null)
            {
                bool highTide = ambientController != null && ambientController.isHighTide;
                string[] lines = phase == StoryPhase.Ch4_FestivalFinale
                    ? new[] { "O Pavilhão da Orla das Fadas brilha com luzes quentes, bandeirinhas e a mesa comprida cheia de quitutes!" }
                    : new[]
                    {
                        "Um pavilhão de telhado baixo com mosaico pastel gasto e um letreiro apagado...",
                        highTide ? "Na maré alta a espuma cobre os degraus. Alterne a maré no topo direito ou aperte R!"
                                 : "Na maré baixa a escadinha de pedra aparece inteira levando ao mosaico!"
                    };
                dialogueController.ShowDialogue("Pavilhão da Orla das Fadas", new Color(0.32f, 0.62f, 0.68f, 1f), 0.96f, lines);
            }
            return;
        }

        // 6. Neighbors — if player tries delivering Luna's order to the WRONG villager, show unmistakable feedback!
        if (NearXZ(friendNina, 2.5f))
        {
            if (TryWarnWrongDeliveryRecipient(friendNina, "Nina")) return;
            if (dialogueController != null)
            {
                string[] lines = phase == StoryPhase.Ch4_FestivalFinale
                    ? new[] { "Nós conseguimos!! Trouxe sorvete de limão com manjericão pra mesa comprida!" }
                    : new[] { "Eu fico cuidando do quiosque enquanto você explora e transforma a Orla das Fadas!" };
                dialogueController.ShowDialogue("Nina (Amiga do Quiosque)", new Color(0.24f, 0.70f, 0.62f, 1f), 1.18f, lines);
            }
            return;
        }

        if (NearXZ(friendBia, 2.7f))
        {
            if (TryWarnWrongDeliveryRecipient(friendBia, "Bia")) return;
            if (dialogueController != null)
            {
                string[] lines = phase == StoryPhase.Ch4_FestivalFinale
                    ? new[] { "Festa no Pavilhão!! Pendurei bandeirinhas coloridas e trouxe bolo de frutas!" }
                    : new[] { "Pela praça da feira aqui em cima o caminho até a florista é mais curto! Pelo calçadão você tem vista aberta pro mar!" };
                dialogueController.ShowDialogue("Bia (Amiga da Praça)", new Color(0.62f, 0.44f, 0.84f, 1f), 1.24f, lines);
            }
            return;
        }

        if (NearXZ(pedestrianBlue, 2.6f))
        {
            if (TryWarnWrongDeliveryRecipient(pedestrianBlue, "Beto")) return;
            if (dialogueController != null)
            {
                string[] lines = phase == StoryPhase.Ch4_FestivalFinale
                    ? new[] { "Trouxe frutas fresquinhas da feirinha pra mesa comprida! Viva a Orla das Fadas!" }
                    : new[] { "E aí, sou o Beto! Na maré baixa a escadinha do Pavilhão aparece inteirinha!" };
                dialogueController.ShowDialogue("Beto Praiano", new Color(0.28f, 0.64f, 0.86f, 1f), 0.88f, lines);
            }
            return;
        }

        if (NearXZ(pedestrianCoral, 2.6f))
        {
            if (TryWarnWrongDeliveryRecipient(pedestrianCoral, "Clara")) return;
            if (dialogueController != null)
            {
                string[] lines = phase == StoryPhase.Ch4_FestivalFinale
                    ? new[] { "Que noite inesquecível!! Trouxe lanterninhas da feira pra iluminar a festa!" }
                    : new[] { "Oiê, sou a Clara! A feirinha da orla está cheia de lojinhas pra comprar presentes!" };
                dialogueController.ShowDialogue("Clara da Feira", new Color(0.92f, 0.48f, 0.38f, 1f), 1.18f, lines);
            }
        }
    }

    private bool TryWarnWrongDeliveryRecipient(Transform wrongNpc, string npcName)
    {
        if (phase != StoryPhase.Ch1_Delivering) return false;
        if (audioController != null) audioController.PlayFailChime();
        GirlPowerOrla3DJuice.ShakeCamera(0.08f, 0.14f);
        if (wrongNpc != null) GirlPowerOrla3DJuice.PopScale(wrongNpc, 1.12f, 0.24f);
        Vector3 pop = wrongNpc != null ? wrongNpc.position + Vector3.up * 0.55f : player.position + Vector3.up * 1.4f;
        GirlPowerOrla3DUITheme.SpawnFloatingFeedback(
            pop,
            GirlPowerOrla3DLocalization.T(
                "✕ Morador errado! Leve para a Florista Luna →",
                "✕ Wrong villager! Deliver to Florist Luna →",
                "✕ ¡Vecino equivocado! Llévalo a Luna →"),
            new Color(1.0f, 0.38f, 0.38f), 2.4f);
        floristReactionText = GirlPowerOrla3DLocalization.T(
            "✕ " + npcName + " não pediu sorvete! Leve o pedido até a Florista Luna na banca de flores (siga a seta →).",
            "✕ " + npcName + " didn't order this! Take it to Florist Luna at the flower stand (follow the arrow →).",
            "✕ ¡" + npcName + " no pidió esto! Llévalo a la Florista Luna (sigue la flecha →).");
        floristReactionTimer = 3.4f;
        return true;
    }

    private void SelectTreatType(string treatType)
    {
        selectedTreatType = treatType;
        if (treatType == "Açaí" && string.IsNullOrEmpty(selectedBaseFlavor))
            selectedBaseFlavor = "Morango";
        SyncSelectedFlavorLabel();
        if (audioController != null) audioController.PlayChime();
    }

    private void ToggleBaseIngredient(string baseName)
    {
        selectedBaseFlavor = (selectedBaseFlavor == baseName) ? "" : baseName;
        SyncSelectedFlavorLabel();
        if (audioController != null) audioController.PlayChime();
    }

    private void ToggleToppingIngredient(string toppingName)
    {
        if (selectedExtras.Contains(toppingName))
            selectedExtras.Remove(toppingName);
        else
            selectedExtras.Add(toppingName);
        selectedTopping = selectedExtras.Count > 0 ? string.Join(", ", selectedExtras) : "";
        SyncSelectedFlavorLabel();
        if (audioController != null) audioController.PlayChime();
    }

    private void SyncSelectedFlavorLabel()
    {
        string treat = string.IsNullOrEmpty(selectedTreatType) ? "Sorvete" : selectedTreatType;
        string extras = selectedExtras.Count > 0 ? (" + " + string.Join(", ", selectedExtras)) : "";
        selectedFlavor = string.IsNullOrEmpty(selectedBaseFlavor)
            ? (treat + extras)
            : (treat + " de " + selectedBaseFlavor + extras);
    }

    private void ConfirmConeAssembly()
    {
        bool isFreeDecorMode = freeDecorCartOpen && phase != StoryPhase.Ch1_AtCart;

        if (isFreeDecorMode)
        {
            if (string.IsNullOrEmpty(selectedBaseFlavor))
            {
                if (audioController != null) audioController.PlayFailChime();
                GirlPowerOrla3DUITheme.SpawnFloatingFeedback(cart != null ? cart.position : player.position,
                    selectedTreatType == "Suco"
                        ? "Escolha o suco (Laranja, Laranja c/ Hortelã ou Limão c/ Hortelã)!"
                        : "Escolha um sabor (Limão, Morango ou Chocolate)!",
                    new Color(1f, 0.72f, 0.40f), 2.0f);
                return;
            }
            if (selectedTreatType == "Suco" && fairBusinesses != null)
            {
                int needO = (selectedBaseFlavor == "Laranja" || selectedBaseFlavor == "Laranja c/ Hortelã") ? 1 : 0;
                int needL = selectedBaseFlavor == "Limão c/ Hortelã" ? 1 : 0;
                int needM = (selectedBaseFlavor == "Laranja c/ Hortelã" || selectedBaseFlavor == "Limão c/ Hortelã") ? 1 : 0;
                if (!fairBusinesses.TryConsumeCartIngredients(needO, needL, needM, out string missingMsg))
                {
                    if (audioController != null) audioController.PlayFailChime();
                    GirlPowerOrla3DUITheme.SpawnFloatingFeedback(cart != null ? cart.position : player.position, missingMsg, new Color(1f, 0.52f, 0.44f), 2.4f);
                    return;
                }
            }
            SyncSelectedFlavorLabel();
            freeDecorCartOpen = false;
            int bonus = (selectedTreatType == "Suco" ? 14 : 10) + Mathf.Min(10, selectedExtras.Count * 3);
            craftProgressDuration = 0.55f;
            craftProgressTimer = craftProgressDuration;
            craftProgressLabel = "Preparando " + selectedFlavor + "...";
            if (audioController != null) audioController.PlayChime();
            onCraftComplete = () =>
            {
                if (lifeActivities != null) lifeActivities.AddCoins(bonus);
                if (characterAnimator != null) characterAnimator.TriggerCelebration();
                if (audioController != null)
                {
                    audioController.PlayFanfare();
                    audioController.PlayCoinClink(1.08f);
                }
                if (cart != null)
                {
                    GirlPowerOrla3DJuice.SpawnFlyingCoins(cart.position, Mathf.Clamp(bonus / 3, 3, 6));
                    GirlPowerOrla3DJuice.PopScale(cart, 1.15f, 0.34f);
                    GirlPowerOrla3DUITheme.SpawnFloatingFeedback(cart.position, "★ " + selectedFlavor + " servido! (+" + bonus + " moedas)", new Color(0.56f, 0.98f, 0.64f), 2.6f);
                }
            };
            return;
        }

        // Chapter 1 Mission Order: Luna asks for Sorvete de Limão, and player can decorate freely with ANY extras (Confete, Chocolate, Kit Kat, Manjericão)!
        bool validTreat = selectedTreatType == "Sorvete";
        bool validBase = selectedBaseFlavor == "Limão";
        if (validTreat && validBase)
        {
            SyncSelectedFlavorLabel();
            cartOpen = false;
            craftProgressDuration = 0.60f;
            craftProgressTimer = craftProgressDuration;
            craftProgressLabel = GirlPowerOrla3DLocalization.T("Montando " + selectedFlavor + "...", "Building " + selectedFlavor + "...", "Preparando " + selectedFlavor + "...");
            if (audioController != null) audioController.PlayChime();
            if (characterAnimator != null && cart != null) characterAnimator.SpawnLeafBurst(cart.position);
            onCraftComplete = () =>
            {
                phase = StoryPhase.Ch1_Delivering;
                SaveProgress();
                if (characterAnimator != null)
                {
                    characterAnimator.SetHoldingCone(true);
                    characterAnimator.TriggerCelebration();
                }
                if (audioController != null) audioController.PlayFanfare();
                if (cart != null)
                {
                    GirlPowerOrla3DJuice.PopScale(cart, 1.16f, 0.34f);
                    GirlPowerOrla3DUITheme.SpawnFloatingFeedback(cart.position, "★ " + selectedFlavor + " pronto! Leve para Luna →", new Color(0.54f, 0.98f, 0.56f), 2.5f);
                }
            };
            return;
        }

        string hint;
        if (!validTreat)
            hint = GirlPowerOrla3DLocalization.T("A Luna pediu SORVETE! Troque o tipo para Sorvete.", "Luna ordered ICE CREAM! Switch type to Sorvete.", "¡Luna pidió HELADO! Cambia a Sorvete.");
        else if (string.IsNullOrEmpty(selectedBaseFlavor))
            hint = GirlPowerOrla3DLocalization.T("Escolha o sabor LIMÃO (e decore com extras como quiser!).", "Pick LEMON flavor (and decorate freely!).", "¡Elige sabor LIMÓN (y decora libremente!).");
        else
            hint = GirlPowerOrla3DLocalization.T("A Luna pediu sabor LIMÃO! Troque para Limão (os adicionais são livres!).", "Luna asked for LEMON! Switch to Lemon (extras are free!).", "¡Luna pidió LIMÓN! Cambia a Limón.");
        if (audioController != null) audioController.PlayFailChime();
        GirlPowerOrla3DJuice.ShakeCamera(0.08f, 0.14f);
        if (cart != null) GirlPowerOrla3DJuice.PopScale(cart, 1.12f, 0.25f);
        GirlPowerOrla3DUITheme.SpawnFloatingFeedback(cart != null ? cart.position : player.position, hint, new Color(1f, 0.52f, 0.44f), 2.4f);
    }

    private void SelectFlavor(string flavor)
    {
        selectedFlavor = flavor;
        if (flavor == "Limão com Manjericão") { selectedBaseFlavor = "Limão"; selectedTopping = "Manjericão"; }
        else { selectedBaseFlavor = flavor; selectedTopping = ""; }
        if (audioController != null) audioController.PlayChime();
    }

    private void ApplyUpgradeChoice(string upgradeName)
    {
        chosenUpgrade = upgradeName;
        cartOpen = false;
        phase = StoryPhase.Ch2_HarvestBasil;
        ApplyWorldStateFromPhase(true);
        SaveProgress();

        if (characterAnimator != null) characterAnimator.TriggerCelebration();
        if (audioController != null) audioController.PlayFanfare();
        GirlPowerOrla3DUITheme.SpawnFloatingFeedback(cart.position, "★ " + upgradeName + " instalado!", new Color(1f, 0.88f, 0.36f));

        if (dialogueController != null)
        {
            dialogueController.ShowDialogue(
                "Nina (Quiosque)",
                new Color(0.24f, 0.70f, 0.62f, 1f),
                1.18f,
                new[]
                {
                    "Uauuu!! O " + upgradeName + " apareceu na hora e deixou o nosso cantinho lindo demais!",
                    "A Florista Luna também mandou um Vaso de Manjericão de presente bem ao lado do carrinho!"
                },
                () =>
                {
                    if (gameFlow != null)
                        gameFlow.TriggerChapterVictory(1, "A Encomenda da Florista", Mathf.Max(1, chapter1DeliveredCount), 15);
                }
            );
        }
        else if (gameFlow != null)
        {
            gameFlow.TriggerChapterVictory(1, "A Encomenda da Florista", 1, 15);
        }
    }

    private void ChooseInviteApproach(string approach)
    {
        inviteApproach = approach;
        inviteMenuOpen = false;
        if (audioController != null) audioController.PlayChime();

        if (approach == "Pessoalmente")
        {
            phase = StoryPhase.Ch2_DeliverInviteToMarina;
            ApplyWorldStateFromPhase(true);
            SaveProgress();
            if (dialogueController != null)
            {
                dialogueController.ShowDialogue(
                    "Florista Luna",
                    new Color(0.90f, 0.34f, 0.56f, 1f),
                    1.20f,
                    new[]
                    {
                        "Leve o convite à Marina. Ela está perto do mirante."
                    }
                );
            }
        }
        else
        {
            CompleteChapter2Reunion("Coragem");
        }
    }

    private void CompleteChapter2Reunion(string approach)
    {
        inviteApproach = approach;
        phase = StoryPhase.Ch3_PrepareFestivalTreat;
        ApplyWorldStateFromPhase(true);
        SaveProgress();
        if (characterAnimator != null) characterAnimator.TriggerCelebration();
        if (audioController != null) audioController.PlayFanfare();
        GirlPowerOrla3DUITheme.SpawnFloatingFeedback(player.position, "♥ Reencontro das Irmãs!", new Color(1f, 0.62f, 0.78f));

        if (dialogueController != null)
        {
            string[] lines = approach == "Coragem"
                ? new[]
                {
                    "Florista Luna respira fundo com o seu apoio e acena para Marina... as duas se abraçam emocionadas!",
                    "Marina mostra a chave dourada do Pavilhão: \"Vamos reabrir o lugar com uma festa!\""
                }
                : new[]
                {
                    "Marina lê o convite com os olhos brilhando: \"Minha irmã lembrou do nosso pôr do sol no Pavilhão!\"",
                    "Ela ergue a chave dourada: \"Vamos juntas reabrir o Pavilhão com o Sorvete Especial de Manjericão!\""
                };
            dialogueController.ShowDialogue("Reencontro das Irmãs!", new Color(0.92f, 0.46f, 0.38f, 1f), 1.14f, lines, () =>
            {
                if (gameFlow != null)
                    gameFlow.TriggerChapterVictory(2, "A Ventania dos Cartões", 4, 20);
            });
        }
        else if (gameFlow != null)
        {
            gameFlow.TriggerChapterVictory(2, "A Ventania dos Cartões", 4, 20);
        }
    }

    private void UpdateStoryTriggers()
    {
        float x = player.position.x;
        float z = player.position.z;

        if (phase == StoryPhase.Ch1_Delivering && !biaHintShown && x >= 4.2f && x <= 8.2f)
        {
            biaHintShown = true;
            if (friendBia != null)
                GirlPowerOrla3DUITheme.SpawnFloatingFeedback(friendBia.position, "Atalho pela Feira ↑ ou Calçadão ↓!", new Color(0.86f, 0.76f, 1f), 2.4f);
        }

        if (phase == StoryPhase.Ch1_Delivering && !routeChosen && x >= 7.2f)
        {
            if (z <= -0.55f) { routeChosen = true; routeName = "Calçadão"; }
            else if (z >= 0.45f) { routeChosen = true; routeName = "Praça da Feira"; }
        }

        if (phase == StoryPhase.Ch1_ReturningForUpgrade && x <= ReturnX + 2.8f)
        {
            phase = StoryPhase.Ch1_ChooseUpgrade;
            cartOpen = true;
            SaveProgress();
        }
    }

    private void ApplyWorldStateFromPhase(bool animateTransition)
    {
        bool hasUpgrade = phase >= StoryPhase.Ch2_HarvestBasil;
        if (kioskAwningUpgrade != null)
            kioskAwningUpgrade.SetActive(hasUpgrade && chosenUpgrade == "Toldo Listrado");
        if (cartPaintedSignUpgrade != null)
            cartPaintedSignUpgrade.SetActive(hasUpgrade && chosenUpgrade == "Placa Pintada");
        if (basilPot != null)
            basilPot.gameObject.SetActive(hasUpgrade);

        bool windActive = phase == StoryPhase.Ch2_CollectCards;
        if (ambientController != null) ambientController.SetWindGust(windActive);

        if (scatteredCards != null)
        {
            for (int i = 0; i < scatteredCards.Length; i++)
            {
                if (scatteredCards[i] == null) continue;
                bool showCard = windActive && ((collectedCardsMask & (1 << i)) == 0);
                scatteredCards[i].SetActive(showCard);
            }
        }

        if (sisterMarina != null)
        {
            Vector3 pavBase = pavilion != null ? pavilion.position : new Vector3(30.8f, -0.02f, -10.8f);
            if (phase == StoryPhase.Ch2_DeliverInviteToMarina)
            {
                sisterMarina.gameObject.SetActive(true);
                sisterMarina.position = new Vector3(-7.6f, 0f, -1.65f);
                sisterMarina.rotation = Quaternion.Euler(0f, 155f, 0f);
            }
            else if (phase == StoryPhase.Ch3_PrepareFestivalTreat || phase == StoryPhase.Ch3_RestorePavilion)
            {
                sisterMarina.gameObject.SetActive(true);
                sisterMarina.position = new Vector3(pavBase.x - 2.05f, 0.39f, pavBase.z - 0.65f);
                sisterMarina.rotation = Quaternion.Euler(0f, 162f, 0f);
            }
            else if (phase == StoryPhase.Ch4_FestivalFinale)
            {
                sisterMarina.gameObject.SetActive(true);
                sisterMarina.position = new Vector3(pavBase.x - 2.05f, 0.39f, pavBase.z + 0.55f);
                sisterMarina.rotation = Quaternion.Euler(0f, 155f, 0f);
            }
            else
            {
                sisterMarina.gameObject.SetActive(false);
            }
        }

        bool finale = phase == StoryPhase.Ch4_FestivalFinale;
        if (pavilionFestivalTable != null) pavilionFestivalTable.SetActive(finale);
        if (pavilionFestivalLights != null) pavilionFestivalLights.SetActive(finale);
        if (pavilionFestivalDishes != null) pavilionFestivalDishes.SetActive(finale);
        if (pavilionFadedText != null) pavilionFadedText.gameObject.SetActive(!finale);
        if (pavilionRestoredText != null) pavilionRestoredText.gameObject.SetActive(finale);
        if (ambientController != null) ambientController.SetFestivalLights(finale);

        if (finale)
        {
            Vector3 pavBase = pavilion != null ? pavilion.position : new Vector3(30.8f, -0.02f, -10.8f);
            // Arrange friends & neighbors cleanly around the Festival Table (all on terrace y=0.39, clear of table/benches, facing camera/table!)
            MoveNpcTo(friendNina, new Vector3(pavBase.x - 2.05f, 0.39f, pavBase.z - 0.85f), 152f);
            MoveNpcTo(friendBia, new Vector3(pavBase.x + 2.08f, 0.39f, pavBase.z - 0.80f), 208f);
            MoveNpcTo(florist, new Vector3(pavBase.x + 2.08f, 0.39f, pavBase.z + 0.45f), 200f);
            MoveNpcTo(pedestrianBlue, new Vector3(pavBase.x - 1.15f, 0.39f, pavBase.z + 1.56f), 178f);
            MoveNpcTo(pedestrianCoral, new Vector3(pavBase.x + 0.95f, 0.39f, pavBase.z + 1.56f), 184f);
            // If the player was standing inside the newly spawned Festival Table footprint, step her cleanly onto the front terrace!
            if (player != null)
            {
                Vector3 pp = player.position;
                if (Mathf.Abs(pp.x - pavBase.x) < 1.85f && Mathf.Abs(pp.z - pavBase.z) < 1.38f)
                    player.position = new Vector3(pavBase.x, 0.39f, pavBase.z - 1.68f);
            }
            if (ambientController != null)
            {
                ambientController.SnapIdleBasePositions();
                if (animateTransition) ambientController.ApplyTimePreset(GirlPowerOrla3DAmbient.TimePreset.FimDeTarde);
            }
        }
        else
        {
            // All characters face forward (-Z, rotY ~ 180°) toward the promenade & camera so their smiling faces are visible!
            MoveNpcTo(friendNina, ninaHomePos, 168f);
            MoveNpcTo(friendBia, biaHomePos, 204f);
            MoveNpcTo(florist, floristHomePos, 186f);
            MoveNpcTo(pedestrianBlue, betoHomePos, 205f);
            MoveNpcTo(pedestrianCoral, claraHomePos, 165f);
            if (ambientController != null) ambientController.SnapIdleBasePositions();
        }

        if (photoOverlay != null && phase >= StoryPhase.Ch1_ReturningForUpgrade && !photoOverlay.IsUnlocked)
        {
            photoOverlay.UnlockAndShow();
            photoOverlay.Close();
        }

        if (characterAnimator != null)
            characterAnimator.SetHoldingCone(phase == StoryPhase.Ch1_Delivering || phase == StoryPhase.Ch3_RestorePavilion);
    }

    private static void MoveNpcTo(Transform npc, Vector3 pos, float rotY)
    {
        if (npc == null || pos == Vector3.zero) return;
        npc.position = pos;
        npc.rotation = Quaternion.Euler(0f, rotY, 0f);
    }

    private void SaveProgress()
    {
        PlayerPrefs.SetInt(SavePrefix + "Phase", (int)phase);
        PlayerPrefs.SetInt(SavePrefix + "Ch1Delivered", chapter1DeliveredCount);
        PlayerPrefs.SetString(SavePrefix + "Upgrade", chosenUpgrade);
        PlayerPrefs.SetString(SavePrefix + "Invite", inviteApproach);
        PlayerPrefs.SetString(SavePrefix + "Route", routeName);
        PlayerPrefs.SetInt(SavePrefix + "Basil", basilLeaves);
        PlayerPrefs.SetInt(SavePrefix + "Cards", collectedCardsMask);
        PlayerPrefs.Save();
    }

    private void LoadProgress()
    {
        phase = (StoryPhase)Mathf.Clamp(PlayerPrefs.GetInt(SavePrefix + "Phase", 0), 0, (int)StoryPhase.Ch4_FestivalFinale);
        chapter1DeliveredCount = Mathf.Clamp(PlayerPrefs.GetInt(SavePrefix + "Ch1Delivered", 0), 0, Mathf.Max(1, chapter1DeliveriesRequired));
        chosenUpgrade = PlayerPrefs.GetString(SavePrefix + "Upgrade", "");
        inviteApproach = PlayerPrefs.GetString(SavePrefix + "Invite", "");
        routeName = PlayerPrefs.GetString(SavePrefix + "Route", "");
        basilLeaves = Mathf.Max(0, PlayerPrefs.GetInt(SavePrefix + "Basil", 0));
        collectedCardsMask = PlayerPrefs.GetInt(SavePrefix + "Cards", 0) & 0xF;

        // Safe fallback: never resume Ch1_Delivering with an empty/unselected cone
        if (phase == StoryPhase.Ch1_Delivering && string.IsNullOrEmpty(selectedBaseFlavor))
            phase = StoryPhase.Ch1_AtCart;
    }

    private bool NearXZ(Transform target, float radius)
    {
        if (target == null || player == null) return false;
        Vector2 a = new Vector2(player.position.x, player.position.z);
        Vector2 b = new Vector2(target.position.x, target.position.z);
        return Vector2.Distance(a, b) <= radius;
    }

    // ------------------------------------------------------------------
    // REFINED COZY GAMEPLAY HUD (Clean, Visual, Illustrated, Diegetic)
    // ------------------------------------------------------------------
    private void OnGUI()
    {
        if (gameFlow != null && !gameFlow.IsPlaying) return;
        GirlPowerOrla3DUITheme.EnsureInitialized();

        float s = Mathf.Clamp(Mathf.Min(Screen.width / 1440f, Screen.height / 810f), 0.68f, 1.15f);

        // Floating diegetic numbers (+10 moedas, +1 Manjericão...)
        GirlPowerOrla3DUITheme.UpdateAndDrawFloatingFeedback(sceneCamera, Time.deltaTime, s);

        // 1. TOP-LEFT: Compact Illustrated Client Order Card (NO static WASD wall of text!)
        DrawCompactOrderCard(s);

        // 2. TOP-RIGHT: Icon-Only Environment Strip (Sun/Moon + Wave + Photo + Pause ||)
        DrawTopRightIconBar(s);

        // 3. STORY CHOICE MODALS (Clean rounded panels when choosing flavor / upgrade / invite)
        DrawStoryChoicePanels(s);

        bool dialogueOpen = dialogueController != null && dialogueController.IsOpen;
        bool photoShowing = photoOverlay != null && photoOverlay.IsShowing;
        bool shopOpen = lifeActivities != null && lifeActivities.IsShopMenuOpen;
        bool megaOpen = megaSystems != null && megaSystems.IsAnyModalOpen;

        // Floating '!' icon over Florista Luna during Invisible Onboarding pan!
        if (onboardingTimer > 1.0f && florist != null && sceneCamera != null)
        {
            Vector3 sp = sceneCamera.WorldToScreenPoint(florist.position + Vector3.up * 2.25f);
            if (sp.z > 0.1f)
            {
                float sz = 44f * s;
                Rect ex = new Rect(sp.x - sz * 0.5f, (Screen.height - sp.y) - sz, sz, sz);
                GUI.DrawTexture(ex, GirlPowerOrla3DUITheme.CircleCoralTex);
                GUI.Label(ex, "!", new GUIStyle(GirlPowerOrla3DUITheme.BadgeTextStyle) { fontSize = Mathf.RoundToInt(24f * s) });
            }
        }

        // 4. Explicit world-space marker on the active mission point (shows where to assemble/deliver & lights up when in reach!)
        if (!dialogueOpen && !photoShowing && !shopOpen && !megaOpen && !cartOpen && !inviteMenuOpen)
            DrawActiveMissionTargetBadge(s);

        if (!dialogueOpen && !photoShowing && !shopOpen && !megaOpen)
        {
            // Preparation progress bar above player while crafting ice cream!
            if (craftProgressTimer > 0f && sceneCamera != null)
            {
                Vector3 sp = sceneCamera.WorldToScreenPoint(player.position + Vector3.up * 2.25f);
                if (sp.z > 0.1f)
                {
                    float pw = 240f * s;
                    float ph = 46f * s;
                    Rect cr = new Rect(Mathf.Clamp(sp.x - pw * 0.5f, 16f, Screen.width - pw - 16f), Mathf.Clamp((Screen.height - sp.y) - ph, 80f, Screen.height - 140f), pw, ph);
                    GUI.Box(cr, GUIContent.none, GirlPowerOrla3DUITheme.CardCreamStyle);
                    GUI.Label(new Rect(cr.x + 10f * s, cr.y + 4f * s, pw - 20f * s, 20f * s), craftProgressLabel, new GUIStyle(GirlPowerOrla3DUITheme.SmallMutedStyle) { alignment = TextAnchor.MiddleCenter });
                    float prog = 1f - (craftProgressTimer / Mathf.Max(0.01f, craftProgressDuration));
                    GirlPowerOrla3DUITheme.DrawProgressBar(new Rect(cr.x + 14f * s, cr.y + 26f * s, pw - 28f * s, 12f * s), prog, new Color(0.32f, 0.84f, 0.62f));
                }
            }
            else
            {
                // 4. DIEGETIC FLOATING [E] PROMPT ABOVE NEARBY OBJECT
                DrawWorldSpaceInteractPrompt(s);
            }

            // 5. SMART FLOATING ANALOG JOYSTICK (Hidden on PC/WebGL with Keyboard!)
            if (ShouldShowVirtualJoystick())
                DrawFloatingAnalogJoystick(s);
        }
    }

    private void DrawCompactOrderCard(float s)
    {
        Rect safe = GetGuiSafeArea();
        float cw = Mathf.Clamp(safe.width * 0.44f, 300f * s, 404f * s);
        bool hasTimer = gameFlow != null && gameFlow.HasActiveTimer;
        GetOrderVisuals(out Texture2D clientIcon, out Texture2D itemIcon, out string headline, out string subline, out string counterBadge);

        GUIStyle subSt = new GUIStyle(GirlPowerOrla3DUITheme.BodyDarkStyle)
        {
            fontSize = Mathf.RoundToInt(13.5f * s),
            fontStyle = FontStyle.Normal,
            wordWrap = true,
            alignment = TextAnchor.UpperLeft
        };
        subSt.normal.textColor = new Color(0.32f, 0.19f, 0.23f, 1f);
        float subW = cw - 74f * s - (!string.IsNullOrEmpty(counterBadge) ? 54f * s : 0f);
        float subH = Mathf.Max(34f * s, subSt.CalcHeight(new GUIContent(subline), Mathf.Max(80f * s, subW)) + 4f * s);
        float ch = Mathf.Max(hasTimer ? 96f * s : 78f * s, 36f * s + subH + (hasTimer ? 22f * s : 10f * s));
        Rect card = new Rect(safe.x + 12f * s, safe.y + 10f * s, cw, ch);
        GUI.Box(card, GUIContent.none, GirlPowerOrla3DUITheme.CardCreamStyle);

        // Order item / portrait visual on left (high clarity on cream card)
        float iconSz = 48f * s;
        GUI.DrawTexture(new Rect(card.x + 10f * s, card.y + 12f * s, iconSz, iconSz), itemIcon);
        float miniSz = 22f * s;
        GUI.DrawTexture(new Rect(card.x + 38f * s, card.y + 38f * s, miniSz, miniSz), clientIcon);

        // Optional 1-tap directional Guide pill ONLY while distant from the active mission target
        Transform objTarget = GetActiveObjectiveTarget();
        float rightReserve = 12f * s;
        if (objTarget != null && !NearXZ(objTarget, interactionRadius))
        {
            string dirArrow = "→";
            if (player != null)
            {
                Vector3 d = objTarget.position - player.position;
                dirArrow = Mathf.Abs(d.x) >= Mathf.Abs(d.z) * 0.45f
                    ? (d.x >= 0f ? "→" : "←")
                    : (d.z >= 0f ? "↑" : "↓");
            }
            float goW = 68f * s;
            Rect goRect = new Rect(card.xMax - goW - 8f * s, card.y + 9f * s, goW, 25f * s);
            string goLbl = GirlPowerOrla3DLocalization.T("Ir ", "Go ", "Ir ") + dirArrow;
            if (GUI.Button(goRect, goLbl, GirlPowerOrla3DUITheme.BtnPrimaryStyle))
                GuideAndPerformActiveObjective();
            rightReserve = goW + 14f * s;
        }

        // LINE 1: Complete, untruncated primary instruction (e.g. "Volte ao carrinho")
        float textX = card.x + 66f * s;
        float textW = cw - 70f * s - rightReserve;
        GUIStyle headSt = new GUIStyle(GirlPowerOrla3DUITheme.BodyDarkStyle)
        {
            fontSize = Mathf.RoundToInt(17f * s),
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleLeft,
            wordWrap = false
        };
        headSt.normal.textColor = new Color(0.20f, 0.09f, 0.13f, 1f);
        GUI.Label(new Rect(textX, card.y + 9f * s, textW, 24f * s), headline, headSt);

        // LINE 2: Short clear subtitle + progress counter pill (0/1 -> 1/1)
        GUI.Label(new Rect(textX, card.y + 35f * s, subW, subH), subline, subSt);

        if (!string.IsNullOrEmpty(counterBadge))
        {
            Rect cntRect = new Rect(card.xMax - 54f * s, card.y + 37f * s, 46f * s, 21f * s);
            bool isDoneBadge = counterBadge == "1/1" || counterBadge == "OK" || counterBadge == (Mathf.Max(1, chapter1DeliveriesRequired) + "/" + Mathf.Max(1, chapter1DeliveriesRequired));
            GUIStyle pillSt = isDoneBadge ? GirlPowerOrla3DUITheme.PillTealStyle : GirlPowerOrla3DUITheme.PillCoralStyle;
            GUI.Box(cntRect, GUIContent.none, pillSt);
            GUIStyle badgeSt = new GUIStyle(GirlPowerOrla3DUITheme.BadgeTextStyle) { fontSize = Mathf.RoundToInt(12.5f * s) };
            GirlPowerOrla3DUITheme.DrawOutlinedLabel(cntRect, counterBadge, badgeSt, Color.white, new Color(0.16f, 0.06f, 0.10f, 0.9f), 1.0f);
        }

        // Countdown timer bar
        if (hasTimer)
        {
            float ratio = Mathf.Clamp01(gameFlow.ChapterTimeRemaining / Mathf.Max(1f, gameFlow.ChapterTimeMax));
            Color barCol = ratio > 0.45f
                ? new Color(0.208f, 0.659f, 0.706f)
                : (ratio > 0.22f ? new Color(0.95f, 0.76f, 0.34f) : new Color(0.925f, 0.353f, 0.557f));
            Rect barRect = new Rect(card.x + 12f * s, card.yMax - 14f * s, cw - 74f * s, 8f * s);
            GirlPowerOrla3DUITheme.DrawProgressBar(barRect, ratio, barCol);

            bool isCritical = ratio <= 0.22f;
            float pulse = isCritical ? (0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 8f)) : 0f;
            GUIStyle tmSt = new GUIStyle(GirlPowerOrla3DUITheme.SmallMutedStyle)
            {
                alignment = TextAnchor.MiddleRight,
                fontSize = Mathf.RoundToInt((isCritical ? 14.5f : 13.5f) * s),
                fontStyle = isCritical ? FontStyle.Bold : FontStyle.Normal,
                normal = { textColor = isCritical ? Color.Lerp(new Color(0.84f, 0.16f, 0.26f), new Color(1f, 0.36f, 0.20f), pulse) : new Color(0.28f, 0.16f, 0.20f) }
            };
            string timeText = (isCritical ? "! " : "") + GirlPowerOrla3DGameFlow.FormatSeconds(gameFlow.ChapterTimeRemaining);
            GUI.Label(new Rect(card.xMax - 64f * s, card.yMax - 20f * s, 54f * s, 19f * s), timeText, tmSt);
        }

        float bottomUsedY = card.yMax;
        // Separate secondary info strip for the kiosk upgrade reward (never crowding or truncating the main mission headline!)
        if (phase == StoryPhase.Ch1_ReturningForUpgrade || phase == StoryPhase.Ch1_ChooseUpgrade)
        {
            Rect upgInfo = new Rect(card.x, bottomUsedY + 6f * s, cw, 28f * s);
            GUI.Box(upgInfo, GUIContent.none, GirlPowerOrla3DUITheme.CardCreamStyle);
            GUIStyle uSt = new GUIStyle(GirlPowerOrla3DUITheme.SmallMutedStyle)
            {
                fontSize = Mathf.RoundToInt(12.5f * s),
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleLeft
            };
            uSt.normal.textColor = new Color(0.16f, 0.48f, 0.50f, 1f);
            string upgHint = GirlPowerOrla3DLocalization.T(
                "★ Recompensa: escolha uma melhoria ao chegar",
                "★ Reward: pick a kiosk upgrade at the cart",
                "★ Recompensa: elige una mejora en el carrito");
            GUI.Label(new Rect(upgInfo.x + 10f * s, upgInfo.y, upgInfo.width - 18f * s, upgInfo.height), upgHint, uSt);
            bottomUsedY = upgInfo.yMax;
        }

        topLeftHudRect = new Rect(card.x - 6f, card.y - 6f, cw + 12f, (bottomUsedY - card.y) + 12f);

        // Short, non-blocking Florist delivery reaction banner
        if (floristReactionTimer > 0f && !string.IsNullOrEmpty(floristReactionText))
        {
            float bw = Mathf.Min(480f * s, safe.width - 28f * s);
            float bh = 62f * s;
            float bx = safe.x + (safe.width - bw) * 0.5f;
            float by = safe.y + 10f * s;
            if (bx < topLeftHudRect.xMax + 8f) by = topLeftHudRect.yMax + 8f;
            Rect toast = new Rect(bx, by, bw, bh);
            GUI.Box(toast, GUIContent.none, GirlPowerOrla3DUITheme.CardCreamStyle);
            GUI.DrawTexture(new Rect(toast.x + 10f * s, toast.y + 8f * s, 44f * s, 44f * s), GirlPowerOrla3DUITheme.IconPortraitLuna);
            GUIStyle reactSt = new GUIStyle(GirlPowerOrla3DUITheme.BodyDarkStyle)
            {
                fontSize = Mathf.RoundToInt(15f * s),
                wordWrap = true,
                alignment = TextAnchor.MiddleLeft
            };
            GUI.Label(new Rect(toast.x + 62f * s, toast.y + 4f * s, bw - 74f * s, bh - 8f * s), floristReactionText, reactSt);
        }
    }

    private void GetOrderVisuals(out Texture2D client, out Texture2D item, out string tag, out string task, out string counter)
    {
        counter = "";
        switch (phase)
        {
            case StoryPhase.Ch1_AtCart:
                client = GirlPowerOrla3DUITheme.IconPortraitLuna;
                item = GirlPowerOrla3DUITheme.IconIceCreamLemonBasil;
                tag = GirlPowerOrla3DLocalization.T("Montar sorvete", "Make the ice cream", "Prepara el helado");
                task = GirlPowerOrla3DLocalization.T("Limão + extras no Carrinho", "Lemon + toppings at Cart", "Limón + extras en Carrito");
                counter = chapter1DeliveredCount + "/" + Mathf.Max(1, chapter1DeliveriesRequired);
                break;
            case StoryPhase.Ch1_Delivering:
                client = GirlPowerOrla3DUITheme.IconPortraitLuna;
                item = GirlPowerOrla3DUITheme.IconIceCreamLemonBasil;
                tag = GirlPowerOrla3DLocalization.T("Entregar para Florista Luna", "Deliver to Florist Luna", "Entrega a Florista Luna");
                task = GirlPowerOrla3DLocalization.T("Leve o sorvete até a Floricultura", "Bring ice cream to Florist", "Lleva el helado a la Floristería");
                counter = chapter1DeliveredCount + "/" + Mathf.Max(1, chapter1DeliveriesRequired);
                break;
            case StoryPhase.Ch1_ReturningForUpgrade:
            case StoryPhase.Ch1_ChooseUpgrade:
                client = GirlPowerOrla3DUITheme.IconPortraitNina;
                item = GirlPowerOrla3DUITheme.IconBrush;
                tag = GirlPowerOrla3DLocalization.T("Volte ao carrinho", "Return to the cart", "Vuelve al carrito");
                task = GirlPowerOrla3DLocalization.T("3 entregas concluídas!", "3 deliveries complete!", "¡3 entregas completadas!");
                counter = Mathf.Max(1, chapter1DeliveriesRequired) + "/" + Mathf.Max(1, chapter1DeliveriesRequired);
                break;
            case StoryPhase.Ch2_HarvestBasil:
                client = GirlPowerOrla3DUITheme.IconPortraitLuna;
                item = GirlPowerOrla3DUITheme.IconBasil;
                tag = GirlPowerOrla3DLocalization.T("Colha manjericão", "Harvest basil", "Cosecha albahaca");
                task = GirlPowerOrla3DLocalization.T("Vaso ao lado do carrinho", "Pot beside the cart", "Maceta junto al carrito");
                counter = "0/1";
                break;
            case StoryPhase.Ch2_CollectCards:
                client = GirlPowerOrla3DUITheme.IconPortraitLuna;
                item = GirlPowerOrla3DUITheme.IconPostcard;
                tag = GirlPowerOrla3DLocalization.T("Recolha os cartões", "Collect postcards", "Recoge las tarjetas");
                task = GirlPowerOrla3DLocalization.T("Espalhados pela orla", "Scattered along the bay", "Esparcidas por la costa");
                counter = CountCollectedCards() + "/4";
                break;
            case StoryPhase.Ch2_InviteChoice:
                client = GirlPowerOrla3DUITheme.IconPortraitLuna;
                item = GirlPowerOrla3DUITheme.IconPostcard;
                tag = GirlPowerOrla3DLocalization.T("Mostre o convite", "Show invitation", "Muestra la invitación");
                task = GirlPowerOrla3DLocalization.T(
                    "Falar com Luna sobre o convite",
                    "Talk to Luna about the invitation",
                    "Hablar con Luna sobre la invitación");
                counter = "4/4";
                break;
            case StoryPhase.Ch2_DeliverInviteToMarina:
                client = GirlPowerOrla3DUITheme.IconPortraitMarina;
                item = GirlPowerOrla3DUITheme.IconPostcard;
                tag = GirlPowerOrla3DLocalization.T("Leve o convite à Marina", "Bring invite to Marina", "Lleva invitación a Marina");
                task = GirlPowerOrla3DLocalization.T(
                    "Perto do mirante — siga o marcador",
                    "Near the lookout — follow the marker",
                    "Cerca del mirador — sigue el marcador");
                counter = "♥";
                break;
            case StoryPhase.Ch3_PrepareFestivalTreat:
                client = GirlPowerOrla3DUITheme.IconPortraitNina;
                item = GirlPowerOrla3DUITheme.IconFestivalTrio;
                tag = GirlPowerOrla3DLocalization.T("CAPÍTULO 3", "CHAPTER 3", "CAPÍTULO 3");
                task = GirlPowerOrla3DLocalization.T(
                    "Preparar Trio da Festa com Manjericão",
                    "Prepare Festival Trio with Basil",
                    "Preparar Trío de Fiesta con Albahaca");
                counter = basilLeaves > 0 ? "OK" : "0/1";
                break;
            case StoryPhase.Ch3_RestorePavilion:
                client = GirlPowerOrla3DUITheme.IconPortraitPavilion;
                item = GirlPowerOrla3DUITheme.IconGoldenKey;
                tag = GirlPowerOrla3DLocalization.T("CAPÍTULO 3", "CHAPTER 3", "CAPÍTULO 3");
                task = GirlPowerOrla3DLocalization.T(
                    "Acender o Pavilhão na Maré Baixa",
                    "Light up the Pavilion at Low Tide",
                    "Encender el Pabellón en Marea Baja");
                counter = (ambientController != null && ambientController.isHighTide)
                    ? GirlPowerOrla3DLocalization.T("MARÉ!", "TIDE!", "¡MAREA!")
                    : GirlPowerOrla3DLocalization.T("PRONTO", "READY", "LISTO");
                break;
            case StoryPhase.Ch4_FestivalFinale:
                client = GirlPowerOrla3DUITheme.IconPortraitPavilion;
                item = GirlPowerOrla3DUITheme.IconFestivalTrio;
                tag = GirlPowerOrla3DLocalization.T("ORLA EM FESTA", "FESTIVAL LIVE", "ORLA EN FIESTA");
                task = GirlPowerOrla3DLocalization.T(
                    "Explore a orla e atenda os visitantes!",
                    "Explore the coast and serve visitors!",
                    "¡Explora la orla y atiende visitantes!");
                counter = "★★★";
                break;
            default:
                client = GirlPowerOrla3DUITheme.IconPortraitLuna;
                item = GirlPowerOrla3DUITheme.IconIceCreamLemonBasil;
                tag = GirlPowerOrla3DLocalization.T("ORLA DAS FADAS", "ORLA DAS FADAS", "ORLA DAS FADAS");
                task = GirlPowerOrla3DLocalization.T(
                    "Siga o objetivo atual na orla.",
                    "Follow your current coastal objective.",
                    "Sigue el objetivo actual en la orla.");
                counter = "";
                break;
        }
    }

    private void DrawTopRightIconBar(float s)
    {
        // Compact Top-Right corner: Coins counter + Menu Book + Pause -> leaves maximum focus for Mission & Scene!
        Rect safe = GetGuiSafeArea();
        float btnSz = 40f * s;
        float gap = 6f * s;
        float coinPillW = 76f * s;
        float barW = coinPillW + gap + 2 * btnSz + gap + 16f * s;
        float barH = btnSz + 12f * s;
        Rect strip = new Rect(safe.xMax - barW - 12f * s, safe.y + 10f * s, barW, barH);
        GUI.Box(strip, GUIContent.none, GirlPowerOrla3DUITheme.CardCreamStyle);
        topRightHudRect = new Rect(strip.x - 6f, strip.y - 6f, strip.width + 12f, strip.height + 16f * s);

        float x = strip.x + 8f * s;
        float y = strip.y + 6f * s;

        // 1. Compact Coins Counter
        int coins = lifeActivities != null ? lifeActivities.Coins : 0;
        GUI.DrawTexture(new Rect(x, y + 8f * s, 24f * s, 24f * s), GirlPowerOrla3DUITheme.IconCoin);
        GUIStyle coinSt = new GUIStyle(GirlPowerOrla3DUITheme.BodyDarkStyle)
        {
            fontSize = Mathf.RoundToInt(17f * s),
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleLeft
        };
        coinSt.normal.textColor = new Color(0.18f, 0.12f, 0.08f, 1f);
        GUI.Label(new Rect(x + 28f * s, y + 2f * s, coinPillW - 28f * s, btnSz - 4f * s), coins.ToString(), coinSt);
        x += coinPillW + gap;

        // 2. Cardápio / Shop Book [TAB]
        if (DrawIconButton(new Rect(x, y, btnSz, btnSz), GirlPowerOrla3DUITheme.IconMenuBook, s))
            if (cardapioUI != null) cardapioUI.Toggle();
        x += btnSz + gap;

        // 3. Pause / Options (||)
        if (DrawIconButton(new Rect(x, y, btnSz, btnSz), GirlPowerOrla3DUITheme.IconPause, s))
            if (gameFlow != null) gameFlow.TogglePause();
    }

    private void DrawActiveMissionTargetBadge(float s)
    {
        if (sceneCamera == null || player == null) return;
        Transform target = GetActiveObjectiveTarget();
        if (target == null) return;

        bool inReach = NearXZ(target, interactionRadius);
        // When in reach, the unified InteractionHub displays the active target marker + "Montar sorvete" / "Entregar Sorvete" button!
        if (inReach && GirlPowerOrla3DInteractionHub.Instance != null) return;

        float heightOffset = (target == cart) ? 1.85f : 2.15f;
        Vector3 sp = sceneCamera.WorldToScreenPoint(target.position + Vector3.up * heightOffset);
        Rect safe = GetGuiSafeArea();

        bool clearlyOnScreen = sp.z > 0.3f && sp.z < 30f
            && sp.x > safe.x + 96f * s && sp.x < safe.xMax - 96f * s
            && (Screen.height - sp.y) > safe.y + 92f * s && (Screen.height - sp.y) < safe.yMax - 92f * s;

        string shortDest;
        switch (phase)
        {
            case StoryPhase.Ch1_AtCart:
            case StoryPhase.Ch1_ReturningForUpgrade:
            case StoryPhase.Ch1_ChooseUpgrade:
            case StoryPhase.Ch3_PrepareFestivalTreat:
                shortDest = GirlPowerOrla3DLocalization.T("Carrinho", "Cart", "Carrito");
                break;
            case StoryPhase.Ch1_Delivering:
            case StoryPhase.Ch2_InviteChoice:
                shortDest = GirlPowerOrla3DLocalization.T("Florista Luna", "Florist Luna", "Florista Luna");
                break;
            case StoryPhase.Ch2_HarvestBasil:
                shortDest = GirlPowerOrla3DLocalization.T("Manjericão", "Basil", "Albahaca");
                break;
            case StoryPhase.Ch2_DeliverInviteToMarina:
                shortDest = GirlPowerOrla3DLocalization.T("Marina", "Marina", "Marina");
                break;
            case StoryPhase.Ch3_RestorePavilion:
                shortDest = GirlPowerOrla3DLocalization.T("Pavilhão", "Pavilion", "Pabellón");
                break;
            default:
                shortDest = GirlPowerOrla3DLocalization.T("Destino", "Target", "Destino");
                break;
        }

        // If the target (e.g. Cart, Luna or Marina) is OFF-SCREEN or near the edge, draw a crisp directional pill with portrait icon!
        if (!clearlyOnScreen)
        {
            Vector3 toTarget = target.position - player.position;
            bool onRight = toTarget.x >= 0f;
            string arrow = Mathf.Abs(toTarget.x) >= Mathf.Abs(toTarget.z) * 0.45f
                ? (onRight ? "→" : "←")
                : (toTarget.z >= 0f ? "↑" : "↓");
            string edgeText = onRight
                ? (shortDest + " " + arrow)
                : (arrow + " " + shortDest);

            Texture2D edgeIcon = (target == cart)
                ? GirlPowerOrla3DUITheme.IconIceCreamLemonBasil
                : (target == florist
                    ? GirlPowerOrla3DUITheme.IconPortraitLuna
                    : (target == sisterMarina ? GirlPowerOrla3DUITheme.IconPortraitMarina : GirlPowerOrla3DUITheme.IconBasil));

            float icSz = 22f * s;
            GUIStyle eSt = new GUIStyle(GirlPowerOrla3DUITheme.BodyDarkStyle)
            {
                fontSize = Mathf.RoundToInt(14.5f * s),
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter,
                wordWrap = false
            };
            eSt.normal.textColor = new Color(0.84f, 0.24f, 0.46f, 1f);
            float txtW = eSt.CalcSize(new GUIContent(edgeText)).x + 10f * s;
            float ew = Mathf.Clamp(txtW + icSz + 26f * s, 122f * s, 210f * s);
            float eh = 38f * s;
            float ex = onRight ? (safe.xMax - ew - 16f * s) : (safe.x + 16f * s);
            float ey = Mathf.Clamp(safe.y + safe.height * 0.44f, safe.y + 112f * s, safe.yMax - 120f * s);
            Rect edgeRect = new Rect(ex, ey, ew, eh);
            if (GUI.Button(edgeRect, GUIContent.none, GirlPowerOrla3DUITheme.CardCreamStyle))
                GuideAndPerformActiveObjective();
            if (onRight)
            {
                if (edgeIcon != null)
                    GUI.DrawTexture(new Rect(edgeRect.x + 10f * s, edgeRect.y + (eh - icSz) * 0.5f, icSz, icSz), edgeIcon);
                GUI.Label(new Rect(edgeRect.x + icSz + 14f * s, edgeRect.y, ew - icSz - 20f * s, eh), edgeText, eSt);
            }
            else
            {
                GUI.Label(new Rect(edgeRect.x + 10f * s, edgeRect.y, ew - icSz - 18f * s, eh), edgeText, eSt);
                if (edgeIcon != null)
                    GUI.DrawTexture(new Rect(edgeRect.xMax - icSz - 10f * s, edgeRect.y + (eh - icSz) * 0.5f, icSz, icSz), edgeIcon);
            }
            return;
        }

        // Target is cleanly visible on screen (still approaching): show a crisp rose-pink anchor tag directly over it!
        float bob = Mathf.Sin(Time.time * 3.0f) * 2.6f * s;
        string onScreenLabel = phase == StoryPhase.Ch1_AtCart
            ? GirlPowerOrla3DLocalization.T("Montar no Carrinho", "Craft at Cart", "Preparar")
            : (phase == StoryPhase.Ch1_Delivering
                ? GirlPowerOrla3DLocalization.T("★ Florista Luna aguarda!", "★ Luna is waiting!", "★ ¡Luna espera!")
                : (phase == StoryPhase.Ch2_DeliverInviteToMarina
                    ? GirlPowerOrla3DLocalization.T("Marina (Convite)", "Marina (Invite)", "Marina (Invitación)")
                    : ("★ " + shortDest)));
        float bw = Mathf.Clamp(44f * s + onScreenLabel.Length * 7.2f * s, 114f * s, 186f * s);
        float bh = 28f * s;
        Rect r = new Rect(sp.x - bw * 0.5f, (Screen.height - sp.y) - bh + bob, bw, bh);
        if (GUI.Button(r, GUIContent.none, GirlPowerOrla3DUITheme.PillCoralStyle))
            GuideAndPerformActiveObjective();
        GUIStyle lbl = new GUIStyle(GirlPowerOrla3DUITheme.BadgeTextStyle) { fontSize = Mathf.RoundToInt(13.5f * s) };
        GirlPowerOrla3DUITheme.DrawOutlinedLabel(r, onScreenLabel, lbl, Color.white, new Color(0.08f, 0.08f, 0.12f, 0.92f), 1.1f);
    }

    private static bool DrawIconButton(Rect r, Texture2D icon, float s)
    {
        bool clicked = GUI.Button(r, GUIContent.none, GirlPowerOrla3DUITheme.BtnGlassIconStyle);
        float pad = 8f * s;
        if (icon != null)
            GUI.DrawTexture(new Rect(r.x + pad, r.y + pad, r.width - pad * 2f, r.height - pad * 2f), icon);
        return clicked;
    }

    private void DrawStoryChoicePanels(float s)
    {
        Rect safe = GetGuiSafeArea();
        bottomPanelHudRect = Rect.zero;

        if ((phase == StoryPhase.Ch1_AtCart && cartOpen) || freeDecorCartOpen)
        {
            bool isFreeMode = freeDecorCartOpen && phase != StoryPhase.Ch1_AtCart;

            // CREATIVE ICE CREAM, POPSICLE & ACAI CART STUDIO (Mobile-first, big touch targets, live decorated preview!)
            float pw = Mathf.Min(820f * s, safe.width - 18f * s);
            float ph = Mathf.Min(480f * s, safe.height - 22f * s);
            float px = safe.x + (safe.width - pw) * 0.5f;
            float py = safe.y + (safe.height - ph) * 0.5f;
            Rect box = new Rect(px, py, pw, ph);
            bottomPanelHudRect = box;
            GUI.Box(box, GUIContent.none, GirlPowerOrla3DUITheme.CardCreamStyle);

            // 1. Header Bar
            Rect orderBar = new Rect(box.x + 14f * s, box.y + 10f * s, pw - 28f * s, 46f * s);
            GUI.Box(orderBar, GUIContent.none, GirlPowerOrla3DUITheme.PillTealStyle);
            GUI.DrawTexture(new Rect(orderBar.x + 8f * s, orderBar.y + 4f * s, 38f * s, 38f * s), GirlPowerOrla3DUITheme.IconPortraitLuna);
            string orderText = isFreeMode
                ? GirlPowerOrla3DLocalization.T(
                    "CARRINHO DA FEIRA  •  Sorvete, Sucos (" + (fairBusinesses != null ? ("Laranja:" + fairBusinesses.OrangesStock + " Limão:" + fairBusinesses.LemonsStock + " Hortelã:" + fairBusinesses.MintStock) : "Horta") + "), Picolé e Açaí!",
                    "FAIR CART  •  Ice Cream, Fresh Juices, Popsicle & Acai!",
                    "CARRITO DE LA FERIA  •  ¡Helado, Jugos, Paleta y Açaí!")
                : GirlPowerOrla3DLocalization.T(
                    "PEDIDO DA LUNA  •  Sorvete de Limão  (decore com cobertura e confeitos!)",
                    "LUNA'S ORDER  •  Lemon Ice Cream  (add toppings & sprinkles freely!)",
                    "PEDIDO DE LUNA  •  Helado de Limón  (¡decora con extras libremente!)");
            GUIStyle orderSt = new GUIStyle(GirlPowerOrla3DUITheme.BadgeTextStyle)
            {
                fontSize = Mathf.RoundToInt(16.5f * s),
                wordWrap = true,
                alignment = TextAnchor.MiddleLeft
            };
            GirlPowerOrla3DUITheme.DrawOutlinedLabel(
                new Rect(orderBar.x + 54f * s, orderBar.y + 2f * s, orderBar.width - 64f * s, orderBar.height - 4f * s),
                orderText, orderSt, Color.white, new Color(0.08f, 0.16f, 0.18f, 0.92f), 1.2f);

            float bodyTop = orderBar.yMax + 10f * s;
            float footerH = 52f * s;
            float bodyH = Mathf.Max(210f * s, box.yMax - footerH - 20f * s - bodyTop);
            float leftW = Mathf.Clamp(pw * 0.31f, 190f * s, 248f * s);
            float rightX = box.x + 14f * s + leftW + 12f * s;
            float rightW = box.xMax - 14f * s - rightX;

            // 2. LEFT COLUMN: Live Decorated Treat Preview (Sorvete / Picolé / Açaí + Live Toppings!)
            Rect previewCard = new Rect(box.x + 14f * s, bodyTop, leftW, bodyH);
            GUI.Box(previewCard, GUIContent.none, GirlPowerOrla3DUITheme.CardGlassStyle);

            bool hasBase = !string.IsNullOrEmpty(selectedBaseFlavor);
            bool matchesOrder = isFreeMode ? hasBase : (selectedTreatType == "Sorvete" && selectedBaseFlavor == "Limão");

            // Dynamic flavor tint
            Color flavorTint = new Color(0.84f, 0.80f, 0.76f, 0.65f);
            if (selectedBaseFlavor == "Limão" || selectedBaseFlavor == "Limão c/ Hortelã") flavorTint = new Color(0.84f, 0.96f, 0.44f, 1f);
            else if (selectedBaseFlavor == "Laranja" || selectedBaseFlavor == "Laranja c/ Hortelã") flavorTint = new Color(1.0f, 0.68f, 0.20f, 1f);
            else if (selectedBaseFlavor == "Morango") flavorTint = new Color(0.98f, 0.46f, 0.66f, 1f);
            else if (selectedBaseFlavor == "Chocolate") flavorTint = new Color(0.48f, 0.28f, 0.16f, 1f);
            else if (selectedTreatType == "Açaí") flavorTint = new Color(0.44f, 0.16f, 0.56f, 1f);

            float prevAreaH = Mathf.Min(138f * s, bodyH * 0.48f);
            Rect prevArea = new Rect(previewCard.x + 10f * s, previewCard.y + 8f * s, leftW - 20f * s, prevAreaH);
            float cx = prevArea.center.x;
            float cy = prevArea.center.y;
            Color prevC = GUI.color;

            // Draw visual treat shape (Sorvete Cone / Picolé Stick / Açaí Bowl / Fresh Juice Cup)
            if (selectedTreatType == "Suco")
            {
                // Straw
                GUI.color = new Color(0.98f, 0.42f, 0.62f, 1f);
                GUI.DrawTexture(new Rect(cx + 8f * s, cy - 56f * s, 9f * s, 44f * s), GirlPowerOrla3DUITheme.PillWhiteTex);
                // Frosted cup + glowing fresh juice fill
                GUI.color = new Color(0.96f, 0.98f, 1f, 0.92f);
                GUI.DrawTexture(new Rect(cx - 32f * s, cy - 28f * s, 64f * s, 72f * s), GirlPowerOrla3DUITheme.PillWhiteTex);
                GUI.color = flavorTint;
                GUI.DrawTexture(new Rect(cx - 26f * s, cy - 18f * s, 52f * s, 56f * s), GirlPowerOrla3DUITheme.PillWhiteTex);
                if (selectedBaseFlavor.Contains("Hortelã"))
                {
                    GUI.color = new Color(0.28f, 0.82f, 0.46f, 1f);
                    GUI.DrawTexture(new Rect(cx - 24f * s, cy - 36f * s, 22f * s, 14f * s), GirlPowerOrla3DUITheme.CircleWhiteTex);
                }
            }
            else if (selectedTreatType == "Picolé")
            {
                // Wooden stick
                GUI.color = new Color(0.84f, 0.64f, 0.40f, 1f);
                GUI.DrawTexture(new Rect(cx - 7f * s, cy + 16f * s, 14f * s, 42f * s), GirlPowerOrla3DUITheme.PillWhiteTex);
                // Popsicle body
                GUI.color = flavorTint;
                GUI.DrawTexture(new Rect(cx - 32f * s, cy - 48f * s, 64f * s, 74f * s), GirlPowerOrla3DUITheme.PillWhiteTex);
            }
            else if (selectedTreatType == "Açaí")
            {
                // Creamy Acai base mound
                GUI.color = new Color(0.42f, 0.14f, 0.54f, 1f);
                GUI.DrawTexture(new Rect(cx - 44f * s, cy - 36f * s, 88f * s, 54f * s), GirlPowerOrla3DUITheme.CircleWhiteTex);
                if (hasBase)
                {
                    GUI.color = flavorTint;
                    GUI.DrawTexture(new Rect(cx - 28f * s, cy - 46f * s, 56f * s, 38f * s), GirlPowerOrla3DUITheme.CircleWhiteTex);
                }
                // Bowl
                GUI.color = new Color(0.96f, 0.90f, 0.80f, 1f);
                GUI.DrawTexture(new Rect(cx - 48f * s, cy + 4f * s, 96f * s, 38f * s), GirlPowerOrla3DUITheme.PillWhiteTex);
            }
            else
            {
                // Sorvete cone
                float coneSz = Mathf.Min(114f * s, prevAreaH * 0.92f);
                GUI.color = flavorTint;
                GUI.DrawTexture(new Rect(cx - coneSz * 0.5f, cy - coneSz * 0.5f, coneSz, coneSz), GirlPowerOrla3DUITheme.IconIceCreamLemonBasil);
            }

            // Draw LIVE selected extra toppings on top of the treat!
            if (selectedExtras.Contains("Chocolate"))
            {
                GUI.color = new Color(0.32f, 0.16f, 0.08f, 0.96f);
                GUI.DrawTexture(new Rect(cx - 26f * s, cy - 34f * s, 52f * s, 14f * s), GirlPowerOrla3DUITheme.PillWhiteTex);
                GUI.DrawTexture(new Rect(cx - 16f * s, cy - 26f * s, 10f * s, 20f * s), GirlPowerOrla3DUITheme.PillWhiteTex);
                GUI.DrawTexture(new Rect(cx + 8f * s, cy - 26f * s, 9f * s, 16f * s), GirlPowerOrla3DUITheme.PillWhiteTex);
            }
            if (selectedExtras.Contains("Kit Kat"))
            {
                GUI.color = new Color(0.42f, 0.20f, 0.10f, 1f);
                GUI.DrawTexture(new Rect(cx + 10f * s, cy - 52f * s, 16f * s, 44f * s), GirlPowerOrla3DUITheme.PillWhiteTex);
                GUI.color = new Color(0.86f, 0.20f, 0.22f, 1f);
                GUI.DrawTexture(new Rect(cx + 12f * s, cy - 36f * s, 12f * s, 10f * s), GirlPowerOrla3DUITheme.PillWhiteTex);
            }
            if (selectedExtras.Contains("Confete"))
            {
                Color[] sprCols = { new Color(1f, 0.36f, 0.64f), new Color(1f, 0.86f, 0.24f), new Color(0.24f, 0.84f, 1f), new Color(0.42f, 0.94f, 0.46f), new Color(1f, 0.58f, 0.22f) };
                Vector2[] sprPos = { new Vector2(-20, -24), new Vector2(-6, -34), new Vector2(10, -28), new Vector2(-14, -10), new Vector2(4, -14), new Vector2(18, -12), new Vector2(-2, -20) };
                for (int k = 0; k < sprPos.Length; k++)
                {
                    GUI.color = sprCols[k % sprCols.Length];
                    GUI.DrawTexture(new Rect(cx + sprPos[k].x * s, cy + sprPos[k].y * s, 8f * s, 8f * s), GirlPowerOrla3DUITheme.CircleWhiteTex);
                }
            }
            if (selectedExtras.Contains("Manjericão"))
            {
                GUI.color = Color.white;
                GUI.DrawTexture(new Rect(cx - 38f * s, cy - 46f * s, 30f * s, 30f * s), GirlPowerOrla3DUITheme.IconBasil);
            }
            GUI.color = prevC;

            // Current Recipe Summary + Clear button (high-contrast dark text on light cream glass card!)
            GUIStyle sumSt = new GUIStyle(GirlPowerOrla3DUITheme.BodyDarkStyle)
            {
                fontSize = Mathf.RoundToInt(13.5f * s),
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.UpperCenter,
                wordWrap = true
            };
            sumSt.normal.textColor = new Color(0.18f, 0.08f, 0.12f, 1f);
            string summaryText = selectedTreatType + (hasBase ? (" de " + selectedBaseFlavor) : " (escolha o sabor)")
                + (selectedExtras.Count > 0 ? ("\n+ " + string.Join(", ", selectedExtras)) : "\n+ Sem adicionais");
            GUI.Label(new Rect(previewCard.x + 8f * s, prevArea.yMax + 4f * s, leftW - 16f * s, 64f * s), summaryText, sumSt);

            if (GUI.Button(new Rect(previewCard.x + 14f * s, previewCard.yMax - 40f * s, leftW - 28f * s, 32f * s),
                GirlPowerOrla3DLocalization.T("Limpar seleção", "Clear", "Limpiar"), GirlPowerOrla3DUITheme.BtnSecondaryStyle))
            {
                selectedBaseFlavor = "";
                selectedTopping = "";
                selectedExtras.Clear();
                SyncSelectedFlavorLabel();
                if (audioController != null) audioController.PlayChime();
            }

            // 3. RIGHT COLUMN: 3 Clean Rows (1. Tipo | 2. Sabor / Suco | 3. Cobertura & Confeitos livres!)
            GUIStyle secHeadSt = new GUIStyle(GirlPowerOrla3DUITheme.BodyDarkStyle)
            {
                fontSize = Mathf.RoundToInt(15f * s),
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleLeft
            };
            secHeadSt.normal.textColor = new Color(0.18f, 0.12f, 0.09f, 1f);

            float gap = 8f * s;
            float rowHeadH = 22f * s;
            float rowBtnH = Mathf.Clamp((bodyH - rowHeadH * 3f - 20f * s) / 3f, 44f * s, 68f * s);

            // Row 1: Tipo (Sorvete | Suco | Picolé | Açaí)
            GUI.Label(new Rect(rightX, bodyTop, rightW, rowHeadH),
                GirlPowerOrla3DLocalization.T("1. O que preparar:", "1. Treat type:", "1. Tipo:"), secHeadSt);
            float r1y = bodyTop + rowHeadH + 2f * s;
            string[] treatTypes = isFreeMode ? new[] { "Sorvete", "Suco", "Picolé", "Açaí" } : new[] { "Sorvete", "Picolé", "Açaí" };
            float wType = (rightW - gap * (treatTypes.Length - 1)) / treatTypes.Length;
            for (int i = 0; i < treatTypes.Length; i++)
            {
                bool active = selectedTreatType == treatTypes[i];
                Rect tr = new Rect(rightX + i * (wType + gap), r1y, wType, rowBtnH);
                GUIStyle st = new GUIStyle(active ? GirlPowerOrla3DUITheme.BtnPrimaryStyle : GirlPowerOrla3DUITheme.BtnTileStyle) { fontSize = Mathf.RoundToInt(15f * s) };
                if (GUI.Button(tr, (active ? "✓ " : "") + treatTypes[i], st))
                {
                    string prevType = selectedTreatType;
                    SelectTreatType(treatTypes[i]);
                    if ((prevType == "Suco") != (treatTypes[i] == "Suco"))
                        selectedBaseFlavor = treatTypes[i] == "Suco" ? "Laranja" : "Limão";
                }
            }

            // Row 2: Sabores (Sucos da Horta OU Sorvetes!)
            float r2HeadY = r1y + rowBtnH + 8f * s;
            float r2y = r2HeadY + rowHeadH + 2f * s;
            float w3 = (rightW - gap * 2f) / 3f;
            if (selectedTreatType == "Suco")
            {
                GUI.Label(new Rect(rightX, r2HeadY, rightW, rowHeadH),
                    GirlPowerOrla3DLocalization.T("2. Escolha o suco (usa colheita da Horta):", "2. Pick fresh juice:", "2. Elige el jugo:"), secHeadSt);
                var juices = new (string key, string label, Color tint)[]
                {
                    ("Laranja",            "Laranja\n(1 Lar)",         new Color(1.0f, 0.72f, 0.24f)),
                    ("Laranja c/ Hortelã", "Laranja+Hort.\n(1L+1H)",   new Color(0.74f, 0.90f, 0.36f)),
                    ("Limão c/ Hortelã",   "Limão+Hort.\n(1Lim+1H)",   new Color(0.84f, 0.96f, 0.44f))
                };
                DrawIngredientTileRow(juices, selectedBaseFlavor, rightX, r2y, w3, rowBtnH, gap, s, GirlPowerOrla3DUITheme.IconIceCreamLemonBasil, ToggleBaseIngredient);
            }
            else
            {
                GUI.Label(new Rect(rightX, r2HeadY, rightW, rowHeadH),
                    GirlPowerOrla3DLocalization.T("2. Escolha o sabor:", "2. Pick flavor:", "2. Sabor:"), secHeadSt);
                var bases = new (string key, string label, Color tint)[]
                {
                    ("Limão",     "Limão",     new Color(0.86f, 0.96f, 0.44f)),
                    ("Morango",   "Morango",   new Color(0.98f, 0.50f, 0.70f)),
                    ("Chocolate", "Chocolate", new Color(0.62f, 0.42f, 0.28f))
                };
                DrawIngredientTileRow(bases, selectedBaseFlavor, rightX, r2y, w3, rowBtnH, gap, s, GirlPowerOrla3DUITheme.IconIceCreamLemonBasil, ToggleBaseIngredient);
            }

            // Row 3: Adicionais & Decoração Livre (múltipla escolha: Confete | Chocolate | Kit Kat | Manjericão)
            float r3HeadY = r2y + rowBtnH + 8f * s;
            GUI.Label(new Rect(rightX, r3HeadY, rightW, rowHeadH),
                GirlPowerOrla3DLocalization.T("3. Adicionais (decore como quiser!):", "3. Free Toppings (decorate freely!):", "3. Adicionales libres:"), secHeadSt);
            float r3y = r3HeadY + rowHeadH + 2f * s;
            string[] extras = { "Confete", "Chocolate", "Kit Kat", "Manjericão" };
            float w4 = (rightW - gap * 3f) / 4f;
            for (int i = 0; i < extras.Length; i++)
            {
                bool active = selectedExtras.Contains(extras[i]);
                Rect er = new Rect(rightX + i * (w4 + gap), r3y, w4, rowBtnH);
                GUIStyle est = new GUIStyle(active ? GirlPowerOrla3DUITheme.BtnPrimaryStyle : GirlPowerOrla3DUITheme.BtnTileStyle) { fontSize = Mathf.RoundToInt(14f * s) };
                if (GUI.Button(er, (active ? "✓ " : "+ ") + extras[i], est))
                    ToggleToppingIngredient(extras[i]);
            }

            // 4. FIXED FOOTER BAR: Voltar + Grande Botão CONFIRMAR
            float btnY = box.yMax - footerH - 10f * s;
            float closeW = Mathf.Min(138f * s, (pw - 36f * s) * 0.26f);
            float confirmW = (pw - 36f * s) - closeW;

            GUIStyle footSecSt = new GUIStyle(GirlPowerOrla3DUITheme.BtnSecondaryStyle) { fontSize = Mathf.RoundToInt(17f * s) };
            if (GUI.Button(new Rect(box.x + 14f * s, btnY, closeW, footerH), GirlPowerOrla3DLocalization.T("Voltar", "Back", "Volver"), footSecSt))
            {
                cartOpen = false;
                freeDecorCartOpen = false;
            }

            string confirmTxt = isFreeMode
                ? (hasBase ? ("✓  SERVIR " + selectedTreatType.ToUpper() + "!") : "Escolha um sabor...")
                : (matchesOrder
                    ? GirlPowerOrla3DLocalization.T("✓  MONTAR PEDIDO DA LUNA", "✓  MAKE LUNA'S ORDER", "✓  PREPARAR PEDIDO")
                    : GirlPowerOrla3DLocalization.T("CONFIRMAR PEDIDO", "CONFIRM ORDER", "CONFIRMAR"));
            GUIStyle footMainSt = new GUIStyle(matchesOrder ? GirlPowerOrla3DUITheme.BtnPrimaryStyle : GirlPowerOrla3DUITheme.BtnTileStyle)
            {
                fontSize = Mathf.RoundToInt(18.5f * s)
            };
            if (GUI.Button(new Rect(box.x + 14f * s + closeW + 10f * s, btnY, confirmW, footerH), confirmTxt, footMainSt))
                ConfirmConeAssembly();
        }
        else if (phase == StoryPhase.Ch1_ChooseUpgrade && cartOpen)
        {
            float pw = Mathf.Min(540f * s, safe.width - 24f * s);
            float ph = Mathf.Min(292f * s, safe.height - 28f * s);
            Rect box = new Rect(safe.x + (safe.width - pw) * 0.5f, safe.y + (safe.height - ph) * 0.5f, pw, ph);
            bottomPanelHudRect = box;
            GUI.Box(box, GUIContent.none, GirlPowerOrla3DUITheme.CardCreamStyle);

            // Header
            Rect hdr = new Rect(box.x + 14f * s, box.y + 10f * s, pw - 28f * s, 38f * s);
            GUI.Box(hdr, GUIContent.none, GirlPowerOrla3DUITheme.PillTealStyle);
            string upgTitle = GirlPowerOrla3DLocalization.T(
                "ESCOLHA UMA MELHORIA",
                "CHOOSE AN UPGRADE",
                "ELIGE UNA MEJORA");
            GirlPowerOrla3DUITheme.DrawOutlinedLabel(hdr, upgTitle, new GUIStyle(GirlPowerOrla3DUITheme.BadgeTextStyle) { fontSize = Mathf.RoundToInt(16f * s) }, Color.white, new Color(0.08f, 0.16f, 0.18f, 0.9f), 1.1f);

            var options = new (string key, string title, string desc)[]
            {
                ("Toldo Listrado",
                    GirlPowerOrla3DLocalization.T("Toldo Listrado", "Striped Awning", "Toldo Rayado"),
                    GirlPowerOrla3DLocalization.T("Adiciona cobertura rosa e creme listrada no quiosque.", "Adds a pink and cream striped canopy to the kiosk.", "Agrega un toldo rayado rosa y crema al quiosco.")),
                ("Placa Pintada",
                    GirlPowerOrla3DLocalization.T("Placa Pintada", "Painted Sign", "Letrero Pintado"),
                    GirlPowerOrla3DLocalization.T("Instala uma placa artesanal colorida em destaque no carrinho.", "Mounts a colorful hand-painted sign on the cart.", "Instala un letrero artesanal colorido en el carrito."))
            };

            // Option switcher tabs (highlights ONE option at a time!)
            float tabY = hdr.yMax + 12f * s;
            float tabW = (pw - 38f * s) * 0.5f;
            for (int i = 0; i < options.Length; i++)
            {
                bool active = selectedUpgradeIndex == i;
                Rect tabRect = new Rect(box.x + 14f * s + i * (tabW + 10f * s), tabY, tabW, 42f * s);
                GUIStyle tSt = new GUIStyle(active ? GirlPowerOrla3DUITheme.BtnPrimaryStyle : GirlPowerOrla3DUITheme.BtnTileStyle) { fontSize = Mathf.RoundToInt(15.5f * s) };
                if (GUI.Button(tabRect, (active ? "● " : "") + options[i].title, tSt))
                {
                    selectedUpgradeIndex = i;
                    if (audioController != null) audioController.PlayChime();
                }
            }

            // Highlighted detail card for the currently selected option ONLY
            var chosen = options[Mathf.Clamp(selectedUpgradeIndex, 0, options.Length - 1)];
            Rect detailRect = new Rect(box.x + 14f * s, tabY + 52f * s, pw - 28f * s, 96f * s);
            GUI.Box(detailRect, GUIContent.none, GirlPowerOrla3DUITheme.CardGlassStyle);
            GUI.DrawTexture(new Rect(detailRect.x + 12f * s, detailRect.y + 18f * s, 58f * s, 58f * s), GirlPowerOrla3DUITheme.IconBrush);
            GUIStyle optNameSt = new GUIStyle(GirlPowerOrla3DUITheme.BodyDarkStyle)
            {
                fontSize = Mathf.RoundToInt(18f * s),
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleLeft
            };
            optNameSt.normal.textColor = new Color(0.22f, 0.08f, 0.15f, 1f);
            GUIStyle optDescSt = new GUIStyle(GirlPowerOrla3DUITheme.BodyDarkStyle)
            {
                fontSize = Mathf.RoundToInt(14.5f * s),
                wordWrap = true,
                alignment = TextAnchor.UpperLeft
            };
            optDescSt.normal.textColor = new Color(0.32f, 0.20f, 0.24f, 1f);
            GUI.Label(new Rect(detailRect.x + 82f * s, detailRect.y + 14f * s, detailRect.width - 96f * s, 28f * s), chosen.title, optNameSt);
            GUI.Label(new Rect(detailRect.x + 82f * s, detailRect.y + 44f * s, detailRect.width - 96f * s, 44f * s), chosen.desc, optDescSt);

            // Footer: Back + Confirm highlighted upgrade
            float footY = box.yMax - 54f * s;
            float backW = 112f * s;
            if (GUI.Button(new Rect(box.x + 14f * s, footY, backW, 44f * s), GirlPowerOrla3DLocalization.T("Voltar", "Back", "Volver"), GirlPowerOrla3DUITheme.BtnSecondaryStyle))
                cartOpen = false;
            string installLbl = GirlPowerOrla3DLocalization.T("✓  INSTALAR ", "✓  INSTALL ", "✓  INSTALAR ") + chosen.title.ToUpper();
            if (GUI.Button(new Rect(box.x + 24f * s + backW, footY, pw - 38f * s - backW, 44f * s), installLbl, GirlPowerOrla3DUITheme.BtnPrimaryStyle))
                ApplyUpgradeChoice(chosen.key);
        }
        else if (phase == StoryPhase.Ch2_InviteChoice && inviteMenuOpen)
        {
            float pw = Mathf.Min(620f * s, safe.width - 24f * s);
            float ph = 128f * s;
            Rect box = new Rect(safe.x + (safe.width - pw) * 0.5f, safe.yMax - ph - 14f * s, pw, ph);
            bottomPanelHudRect = box;
            GUI.Box(box, GUIContent.none, GirlPowerOrla3DUITheme.CardCreamStyle);
            string invTitle = GirlPowerOrla3DLocalization.T("CONVITE PARA MARINA — COMO AJUDAR LUNA?", "INVITE FOR MARINA — HOW TO HELP LUNA?", "INVITACIÓN PARA MARINA — ¿CÓMO AYUDAR A LUNA?");
            GUI.Label(new Rect(box.x + 18f * s, box.y + 12f * s, pw - 36f * s, 30f * s), invTitle, GirlPowerOrla3DUITheme.BodyDarkStyle);
            float bw = (pw - 48f * s) * 0.5f;
            if (GUI.Button(new Rect(box.x + 18f * s, box.y + 56f * s, bw, 52f * s), GirlPowerOrla3DLocalization.T("1  Entregar a Marina", "1  Deliver to Marina", "1  Entregar a Marina"), GirlPowerOrla3DUITheme.BtnPrimaryStyle))
                ChooseInviteApproach("Pessoalmente");
            if (GUI.Button(new Rect(box.x + 30f * s + bw, box.y + 56f * s, bw, 52f * s), GirlPowerOrla3DLocalization.T("2  Dar Coragem a Luna", "2  Encourage Luna", "2  Dar Ánimo a Luna"), GirlPowerOrla3DUITheme.BtnPrimaryStyle))
                ChooseInviteApproach("Coragem");
        }
    }

    private static void DrawIngredientTileRow(
        (string key, string label, Color tint)[] items,
        string activeKey,
        float startX,
        float y,
        float tileW,
        float tileH,
        float gap,
        float s,
        Texture2D iconTex,
        System.Action<string> onTap)
    {
        GUIStyle lblSt = new GUIStyle(GirlPowerOrla3DUITheme.BodyDarkStyle)
        {
            fontSize = Mathf.RoundToInt(16f * s),
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleCenter,
            wordWrap = true
        };
        for (int i = 0; i < items.Length; i++)
        {
            bool isSel = activeKey == items[i].key;
            Rect tr = new Rect(startX + i * (tileW + gap), y, tileW, tileH);
            if (GUI.Button(tr, GUIContent.none, isSel ? GirlPowerOrla3DUITheme.BtnPrimaryStyle : GirlPowerOrla3DUITheme.BtnTileStyle))
                onTap?.Invoke(items[i].key);

            float icSz = Mathf.Min(38f * s, tileH * 0.48f);
            Color prev = GUI.color;
            GUI.color = items[i].tint;
            GUI.DrawTexture(new Rect(tr.x + (tileW - icSz) * 0.5f, tr.y + 6f * s, icSz, icSz), iconTex);
            GUI.color = prev;

            lblSt.normal.textColor = isSel ? Color.white : new Color(0.18f, 0.12f, 0.08f, 1f);
            string txt = (isSel ? "✓ " : "") + items[i].label;
            GUI.Label(new Rect(tr.x + 4f * s, tr.y + icSz + 6f * s, tileW - 8f * s, tileH - icSz - 10f * s), txt, lblSt);
        }
    }

    private void DrawWorldSpaceInteractPrompt(float s)
    {
        if (GirlPowerOrla3DInteractionHub.Instance != null) return;
        if (!TryGetNearbyInteractable(out Transform target, out string actionLabel)) return;
        if (target == null) return;

        Rect safe = GetGuiSafeArea();
        bool isMainMissionAction = (target == GetActiveObjectiveTarget());
        string text = GirlPowerOrla3DLocalization.FormatControlPrompt(actionLabel, "E", IsTouchPrimary);
        float w = Mathf.Clamp(88f * s + text.Length * 8.0f * s, isMainMissionAction ? 215f * s : 184f * s, Mathf.Min(330f * s, safe.width - 36f * s));
        float h = isMainMissionAction ? 54f * s : 46f * s;
        float x = safe.xMax - w - 18f * s;
        float y = safe.yMax - h - 18f * s;

        Rect pill = new Rect(x, y, w, h);
        bottomPanelHudRect = pill;
        // Vivid strawberry pink reserved EXCLUSIVELY for the active main story mission action; calm secondary style for casual NPC chats!
        GUIStyle btnStyle = isMainMissionAction ? GirlPowerOrla3DUITheme.BtnPrimaryStyle : GirlPowerOrla3DUITheme.BtnSecondaryStyle;
        if (GUI.Button(pill, text, btnStyle))
            Interact();
    }

    private bool TryGetNearbyInteractable(out Transform target, out string label)
    {
        target = null;
        label = "";
        if (phase == StoryPhase.Ch2_CollectCards && scatteredCards != null)
        {
            for (int i = 0; i < scatteredCards.Length; i++)
                if (scatteredCards[i] != null && scatteredCards[i].activeSelf && NearXZ(scatteredCards[i].transform, 1.95f))
                { target = scatteredCards[i].transform; label = "Recolher Cartão"; return true; }
        }
        if (basilPot != null && basilPot.gameObject.activeSelf && NearXZ(basilPot, 1.95f))
        { target = basilPot; label = "Colher Manjericão"; return true; }
        if (NearXZ(cart, interactionRadius))
        {
            target = cart;
            if (phase == StoryPhase.Ch1_AtCart) { label = "Montar sorvete"; return true; }
            if (phase == StoryPhase.Ch1_ChooseUpgrade || phase == StoryPhase.Ch1_ReturningForUpgrade) { label = "Escolher melhoria"; return true; }
            if (phase == StoryPhase.Ch3_PrepareFestivalTreat) { label = "Preparar Trio"; return true; }
            if (phase != StoryPhase.Ch1_Delivering) { label = "Servir Sorvete / Açaí"; return true; }
        }
        if (sisterMarina != null && sisterMarina.gameObject.activeSelf && NearXZ(sisterMarina, 2.8f))
        { target = sisterMarina; label = phase == StoryPhase.Ch2_DeliverInviteToMarina ? "Entregar Convite" : "Falar com Marina"; return true; }
        if (NearXZ(florist, interactionRadius))
        {
            target = florist;
            if (phase == StoryPhase.Ch1_Delivering) { label = "Entregar Sorvete"; return true; }
            if (phase == StoryPhase.Ch2_InviteChoice) { label = "Mostrar Convite"; return true; }
            label = "Conversar com Luna"; return true;
        }
        if (NearXZ(pavilion, 4.0f))
        { target = pavilion; label = phase == StoryPhase.Ch3_RestorePavilion ? "Acender Pavilhão" : "Ver Pavilhão"; return true; }
        if (NearXZ(friendNina, 2.5f)) { target = friendNina; label = "Falar com Nina"; return true; }
        if (NearXZ(friendBia, 2.7f)) { target = friendBia; label = "Falar com Bia"; return true; }
        if (NearXZ(pedestrianBlue, 2.6f)) { target = pedestrianBlue; label = "Falar com Beto"; return true; }
        if (NearXZ(pedestrianCoral, 2.6f)) { target = pedestrianCoral; label = "Falar com Clara"; return true; }
        return false;
    }

    private void DrawDirectionalObjectiveIndicator(float s)
    {
        Transform target = GetActiveObjectiveTarget();
        if (target == null || sceneCamera == null || NearXZ(target, 3.8f)) return;

        Vector3 sp = sceneCamera.WorldToScreenPoint(target.position + Vector3.up * 1.4f);
        bool onScreen = sp.z > 0f && sp.x > 60f && sp.x < Screen.width - 60f && sp.y > 90f && sp.y < Screen.height - 90f;
        if (onScreen) return;

        // Project destination direction into CAMERA space so the arrow ALWAYS points accurately even after rotating the camera!
        Vector3 worldDir = target.position - player.position;
        worldDir.y = 0f;
        float distMeters = worldDir.magnitude;
        Vector3 camRight = sceneCamera.transform.right; camRight.y = 0f;
        if (camRight.sqrMagnitude > 0.0001f) camRight.Normalize(); else camRight = Vector3.right;
        Vector3 camFwd = sceneCamera.transform.forward; camFwd.y = 0f;
        if (camFwd.sqrMagnitude > 0.0001f) camFwd.Normalize(); else camFwd = Vector3.forward;

        float screenX = Vector3.Dot(worldDir, camRight);
        float screenY = Vector3.Dot(worldDir, camFwd);
        string arrow = Mathf.Abs(screenX) >= Mathf.Abs(screenY)
            ? (screenX >= 0f ? "→" : "←")
            : (screenY >= 0f ? "↑" : "↓");

        string destName = target == sisterMarina ? "Marina"
            : (target == florist ? "Luna"
            : (target == cart ? "Carrinho"
            : (target == pavilion ? "Pavilhão" : "Destino")));

        Rect safe = GetGuiSafeArea();
        float pw = 152f * s;
        float ph = 36f * s;
        float px = screenX >= 0f ? (safe.xMax - pw - 16f * s) : (safe.x + 16f * s);
        float py = safe.y + safe.height * 0.46f;

        Rect ind = new Rect(px, py, pw, ph);
        GUI.Box(ind, GUIContent.none, GirlPowerOrla3DUITheme.PillCoralStyle);
        GUIStyle st = new GUIStyle(GirlPowerOrla3DUITheme.BadgeTextStyle) { fontSize = Mathf.RoundToInt(13.5f * s) };
        GUI.Label(ind, arrow + " " + destName + " • " + Mathf.RoundToInt(distMeters) + "m", st);
    }

    // ------------------------------------------------------------------
    // SMART MULTIPLATFORM FLOATING ANALOG JOYSTICK
    // ------------------------------------------------------------------
    private bool ShouldShowVirtualJoystick()
    {
        // Mobile-first 3-layer touch (Pan + Tap-to-Move + Direct Drag & Drop) keeps the screen 100% clean;
        // only show the legacy floating joystick if explicitly requested in Settings -> AlwaysShow.
        return gameFlow != null
            && gameFlow.ControlMode == GirlPowerOrla3DGameFlow.TouchControlMode.AlwaysShow
            && (!keyboardUsedRecently || touchDetected);
    }

    private void DrawFloatingAnalogJoystick(float s)
    {
        float baseRadius = 58f * s;
        float knobRadius = 24f * s;
        Vector2 restingCenter = new Vector2(104f * s, Screen.height - 155f * s);
        Rect touchZone = new Rect(14f * s, Screen.height - 270f * s, 240f * s, 210f * s);

        Event ev = Event.current;
        if (ev.type == EventType.MouseDown && touchZone.Contains(ev.mousePosition))
        {
            joyDragging = true;
            joyCenterGui = ev.mousePosition;
            joyVector = Vector2.zero;
            ev.Use();
        }
        else if (joyDragging && (ev.type == EventType.MouseDrag || ev.type == EventType.MouseMove))
        {
            Vector2 delta = ev.mousePosition - joyCenterGui;
            Vector2 clamped = Vector2.ClampMagnitude(delta, baseRadius);
            joyVector = new Vector2(clamped.x / baseRadius, -clamped.y / baseRadius);
            ev.Use();
        }
        else if (joyDragging && ev.type == EventType.MouseUp)
        {
            joyDragging = false;
            joyVector = Vector2.zero;
            ev.Use();
        }

        Vector2 center = joyDragging ? joyCenterGui : restingCenter;
        GUI.DrawTexture(new Rect(center.x - baseRadius, center.y - baseRadius, baseRadius * 2f, baseRadius * 2f), GirlPowerOrla3DUITheme.CircleGlassTex);

        Vector2 knobPos = center + new Vector2(joyVector.x * baseRadius, -joyVector.y * baseRadius);
        GUI.DrawTexture(new Rect(knobPos.x - knobRadius, knobPos.y - knobRadius, knobRadius * 2f, knobRadius * 2f), GirlPowerOrla3DUITheme.CircleCoralTex);

        // Right-side clean circular Interact & Sprint buttons for touch players
        float actSz = 66f * s;
        Rect actRect = new Rect(Screen.width - actSz - 28f * s, Screen.height - actSz - 28f * s, actSz, actSz);
        GUI.DrawTexture(actRect, GirlPowerOrla3DUITheme.CircleCoralTex);
        if (GUI.Button(actRect, "E", GirlPowerOrla3DUITheme.BadgeTextStyle))
            Interact();

        float sprSz = 48f * s;
        Rect sprRect = new Rect(actRect.x - sprSz - 16f * s, actRect.y + 14f * s, sprSz, sprSz);
        GUI.DrawTexture(sprRect, touchSprint ? GirlPowerOrla3DUITheme.CircleCoralTex : GirlPowerOrla3DUITheme.CircleGlassTex);
        if (GUI.Button(sprRect, touchSprint ? "RUN" : "»", new GUIStyle(GirlPowerOrla3DUITheme.BadgeTextStyle) { fontSize = Mathf.RoundToInt(12f * s) }))
            touchSprint = !touchSprint;
    }
}
