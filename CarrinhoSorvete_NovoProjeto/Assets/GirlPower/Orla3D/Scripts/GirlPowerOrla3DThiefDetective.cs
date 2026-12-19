using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Street Thieves vs. Detective Pipoca & Coastal Police System for Baía do Avesso:
/// - Street thieves periodically sneak into the market stalls & restaurants to rob them!
/// - Detective Pipoca immediately runs to the suspect and gives 5 expressive signals:
///   Latir (bark), Rolar (roll), Morder (bite to slow thief), Se Chacalhar (shake), Chorar (whine)!
/// - If the player & workers notice the signals and call the Police in advance ([L] or HUD button),
///   the Patrol Car & Officer rush in with siren, arrest the thief, award Detective Points + Coins,
///   make Pipoca super happy, and after 3 prevented robberies the player WINS THE GAME!
/// - If 3 robberies succeed before the police arrive, the player LOSES (Game Over)!
/// </summary>
public sealed class GirlPowerOrla3DThiefDetective : MonoBehaviour
{
    private enum RaidState
    {
        Calm,
        ThiefApproaching,
        ThiefStealing,
        PoliceResponding,
        Cooldown
    }

    [Header("Blender 3D Actors")]
    public Transform player;
    public Camera sceneCamera;
    public Transform thiefActor;
    public Transform policeOfficer;
    public Transform policeCar;
    public GirlPowerOrla3DPetCompanion pipocaDog;
    public Transform[] raidTargets; // Market stalls, Restaurant, Kiosk, Florist
    public Transform[] workerNpcs;  // Workers who shout when alerted

    [Header("Connected Systems")]
    public GirlPowerOrla3DGameFlow gameFlow;
    public GirlPowerOrla3DLifeActivities lifeActivities;
    public GirlPowerOrla3DMegaSystems megaSystems;
    public GirlPowerOrla3DAudio audioController;
    public GirlPowerOrla3DCharacterAnimator characterAnimator;

    [Header("Balance & Rules (Lively Detective & Investigator Pacing)")]
    [Tooltip("Enable the investigation events during normal play. Kids Free Play takes precedence.")]
    public bool allowDetectiveInOrla = false;
    public bool enableThiefRaids = false;
    public int arrestsToWin = 3;
    public int maxAllowedThefts = 3;
    public float firstRaidDelay = 14f;
    public float raidInterval = 30f;
    public float stealDurationSeconds = 26f;

    public int ArrestsCount { get; private set; }
    public int TheftsOccurred { get; private set; }
    public int DetectivePoints { get; private set; }
    public bool IsThiefActive => state == RaidState.ThiefApproaching || state == RaidState.ThiefStealing;
    public string LiveGuardianHint => livePipocaSignalText;

    private RaidState state = RaidState.Calm;
    private float stateTimer;
    private int currentTargetIndex = -1;
    private Transform currentTarget;
    private Vector3 targetStandPos;
    private float stealProgress; // 0..1
    private float signalAudioTimer;
    private GirlPowerOrla3DPetCompanion.DetectiveSignal lastSignal = GirlPowerOrla3DPetCompanion.DetectiveSignal.None;
    private string livePipocaSignalText = "";
    private bool policeCalledEarly;
    private Transform investigatorOnCall;
    private Vector3 thiefLocalForward = Vector3.forward;
    private Vector3 policeLocalForward = Vector3.forward;

    private void Start()
    {
        if (sceneCamera == null) sceneCamera = Camera.main;
        if (gameFlow == null) gameFlow = FindObjectOfType<GirlPowerOrla3DGameFlow>();
        if (lifeActivities == null) lifeActivities = FindObjectOfType<GirlPowerOrla3DLifeActivities>();
        if (megaSystems == null) megaSystems = FindObjectOfType<GirlPowerOrla3DMegaSystems>();

        if (thiefActor != null)
        {
            GirlPowerOrla3DCharacterFacing.DisableRootMotion(thiefActor);
            thiefLocalForward = GirlPowerOrla3DCharacterFacing.DetectLocalForwardVector(thiefActor, Vector3.forward);
        }
        if (policeOfficer != null)
        {
            GirlPowerOrla3DCharacterFacing.DisableRootMotion(policeOfficer);
            policeLocalForward = GirlPowerOrla3DCharacterFacing.DetectLocalForwardVector(policeOfficer, Vector3.forward);
        }

        ResetSession();
    }

    public void ResetSession()
    {
        ArrestsCount = 0;
        TheftsOccurred = 0;
        DetectivePoints = 0;
        state = RaidState.Calm;
        stateTimer = firstRaidDelay;
        stealProgress = 0f;
        policeCalledEarly = false;
        livePipocaSignalText = "";
        lastSignal = GirlPowerOrla3DPetCompanion.DetectiveSignal.None;

        if (thiefActor != null) thiefActor.gameObject.SetActive(false);
        if (policeOfficer != null) policeOfficer.gameObject.SetActive(false);
        if (policeCar != null) policeCar.gameObject.SetActive(false);
        if (pipocaDog != null) pipocaDog.ClearDetectiveAlert();
    }

    private void Update()
    {
        if (!allowDetectiveInOrla || !enableThiefRaids)
        {
            if (IsThiefActive) ResetSession();
            return;
        }
        if (gameFlow != null && !gameFlow.IsPlaying) return;
        if (gameFlow != null && gameFlow.FreePlayKidsMode)
        {
            if (IsThiefActive) ResetSession();
            return;
        }
        float dt = Time.deltaTime;

        // Player hotkey [L] to call the Police in advance!
        Keyboard keys = Keyboard.current;
        if (keys != null && keys.lKey.wasPressedThisFrame && IsThiefActive)
            CallPoliceNow();

        switch (state)
        {
            case RaidState.Calm:
            case RaidState.Cooldown:
                stateTimer -= dt;
                if (stateTimer <= 0f)
                    SpawnNextThiefRaid();
                break;

            case RaidState.ThiefApproaching:
                UpdateThiefApproach(dt);
                break;

            case RaidState.ThiefStealing:
                UpdateThiefStealing(dt);
                break;

            case RaidState.PoliceResponding:
                UpdatePoliceArrestSequence(dt);
                break;
        }
    }

    private void SpawnNextThiefRaid()
    {
        if (thiefActor == null || raidTargets == null || raidTargets.Length == 0)
        {
            stateTimer = 15f;
            return;
        }

        // Pick a valid fair stall / restaurant / kiosk target
        for (int tries = 0; tries < 8; tries++)
        {
            int idx = Random.Range(0, raidTargets.Length);
            if (raidTargets[idx] != null)
            {
                currentTargetIndex = idx;
                currentTarget = raidTargets[idx];
                break;
            }
        }
        if (currentTarget == null) return;

        // Spawn thief sneaking from far edge of the promenade
        float spawnX = currentTarget.position.x > 10f ? currentTarget.position.x + 12f : currentTarget.position.x - 12f;
        spawnX = Mathf.Clamp(spawnX, -20f, 40f);
        thiefActor.position = new Vector3(spawnX, 0f, -2.1f);
        thiefActor.gameObject.SetActive(true);

        targetStandPos = new Vector3(currentTarget.position.x, 0f, Mathf.Clamp(currentTarget.position.z - 1.55f, -3.2f, 2.2f));
        stealProgress = 0f;
        policeCalledEarly = false;
        signalAudioTimer = 0.5f;
        state = RaidState.ThiefApproaching;

        if (audioController != null) audioController.PlayThiefAlert();
        UpdatePipocaSignal(GirlPowerOrla3DPetCompanion.DetectiveSignal.Latir,
            GirlPowerOrla3DLocalization.T("Latiu! Suspeito na feira!", "Barking! Suspect at fair!", "¡Ladrando! ¡Sospechoso!"));
    }

    private void UpdateThiefApproach(float dt)
    {
        Vector3 cur = thiefActor.position;
        Vector3 delta = targetStandPos - cur;
        delta.y = 0f;
        float dist = delta.magnitude;

        if (dist > 0.35f)
        {
            Vector3 dir = delta / dist;
            float creepHop = Mathf.Abs(Mathf.Sin(Time.time * 7.5f)) * 0.08f;
            thiefActor.position = new Vector3(cur.x + dir.x * 2.55f * dt, creepHop, cur.z + dir.z * 2.55f * dt);
            if (GirlPowerOrla3DCharacterFacing.TryGetFaceRotation(dir, thiefLocalForward, 0.0001f, out Quaternion thiefRot))
                thiefActor.rotation = Quaternion.Slerp(thiefActor.rotation, thiefRot, dt * 8f);
        }
        else
        {
            state = RaidState.ThiefStealing;
            UpdatePipocaSignal(GirlPowerOrla3DPetCompanion.DetectiveSignal.Rolar,
                GirlPowerOrla3DLocalization.T("Cercou o ladrão na barraca!", "Cornered thief at stall!", "¡Acorraló al ladrón!"));
        }

        TickPipocaAlertSounds(dt);
    }

    private void UpdateThiefStealing(float dt)
    {
        // Pipoca biting the thief slows the robbery down by 45% so the humans have time to call the police!
        bool pipocaBiting = lastSignal == GirlPowerOrla3DPetCompanion.DetectiveSignal.Morder;
        float rate = (1f / Mathf.Max(8f, stealDurationSeconds)) * (pipocaBiting ? 0.55f : 1.0f);
        stealProgress += dt * rate;
        if (stealProgress >= 0.72f && TryGetNearbyInvestigator(out Transform investigator))
        {
            investigatorOnCall = investigator;
            CallPoliceNow();
            return;
        }

        // Sneaky nervous stealing animation on thief
        float wiggle = Mathf.Sin(Time.time * 12f) * 8f;
        thiefActor.position = new Vector3(targetStandPos.x, Mathf.Abs(Mathf.Sin(Time.time * 9f)) * 0.06f, targetStandPos.z);
        thiefActor.rotation = Quaternion.Euler(14f, 0f, wiggle);

        // Cycle Pipoca through ALL 5 cozy beach guardian signals!
        if (stealProgress < 0.20f)
            UpdatePipocaSignal(GirlPowerOrla3DPetCompanion.DetectiveSignal.Latir, "Pipoca latiu! Travesso bagunçando a orla!");
        else if (stealProgress < 0.40f)
            UpdatePipocaSignal(GirlPowerOrla3DPetCompanion.DetectiveSignal.Rolar, "Pipoca rolou avisando o quiosque!");
        else if (stealProgress < 0.62f)
            UpdatePipocaSignal(GirlPowerOrla3DPetCompanion.DetectiveSignal.Morder, "Pipoca está distraindo o travesso!");
        else if (stealProgress < 0.78f)
            UpdatePipocaSignal(GirlPowerOrla3DPetCompanion.DetectiveSignal.Chacalhar, "Pipoca deu sinal! Chame a Guardiã da Orla!");
        else
            UpdatePipocaSignal(GirlPowerOrla3DPetCompanion.DetectiveSignal.Chorar, "Pipoca pediu ajuda! Acione a Guardiã da Orla!");

        TickPipocaAlertSounds(dt);

        // Robbery succeeded -> Player loses a Bay Security heart/shield!
        if (stealProgress >= 1f)
            OnRobberySucceeded();
    }

    private void UpdatePipocaSignal(GirlPowerOrla3DPetCompanion.DetectiveSignal sig, string desc)
    {
        livePipocaSignalText = desc;
        if (pipocaDog != null)
            pipocaDog.SetDetectiveAlert(thiefActor, sig);

        if (sig != lastSignal)
        {
            lastSignal = sig;
            if (pipocaDog != null)
                GirlPowerOrla3DUITheme.SpawnFloatingFeedback(pipocaDog.transform.position, "🐾 " + SignalShortLabel(sig), new Color(1f, 0.84f, 0.32f), 1.6f);

            if (audioController != null)
            {
                if (sig == GirlPowerOrla3DPetCompanion.DetectiveSignal.Latir) audioController.PlayPetSound(false);
                else if (sig == GirlPowerOrla3DPetCompanion.DetectiveSignal.Morder) audioController.PlayPipocaBite();
                else if (sig == GirlPowerOrla3DPetCompanion.DetectiveSignal.Chorar) audioController.PlayPipocaWhine();
            }
        }
    }

    private void TickPipocaAlertSounds(float dt)
    {
        signalAudioTimer -= dt;
        if (signalAudioTimer > 0f || audioController == null) return;
        signalAudioTimer = 2.6f;

        if (lastSignal == GirlPowerOrla3DPetCompanion.DetectiveSignal.Chorar)
            audioController.PlayPipocaWhine();
        else if (lastSignal == GirlPowerOrla3DPetCompanion.DetectiveSignal.Morder)
            audioController.PlayPipocaBite();
        else
            audioController.PlayPetSound(false);
    }

    /// <summary>Called when the player / workers notice Pipoca's signals and call the Police in advance!</summary>
    private bool TryGetNearbyInvestigator(out Transform investigator)
    {
        investigator = null;
        if (workerNpcs == null || thiefActor == null) return false;
        float nearestDistance = 25f;
        foreach (Transform worker in workerNpcs)
        {
            if (worker == null || !worker.gameObject.activeInHierarchy) continue;
            float distance = (worker.position - thiefActor.position).sqrMagnitude;
            if (distance >= nearestDistance) continue;
            nearestDistance = distance;
            investigator = worker;
        }
        return investigator != null;
    }

    public void CallPoliceNow()
    {
        if (!IsThiefActive || policeCalledEarly) return;
        policeCalledEarly = true;
        state = RaidState.PoliceResponding;
        stateTimer = 2.4f;

        if (audioController != null) audioController.PlayChime();
        GirlPowerOrla3DJuice.ShakeCamera(0.06f, 0.12f);
        if (investigatorOnCall != null)
        {
            GirlPowerOrla3DUITheme.SpawnFloatingFeedback(
                investigatorOnCall.position + Vector3.up,
                GirlPowerOrla3DLocalization.T("Vi o ladrão! Polícia a caminho!", "I saw the thief! Police are coming!", "¡Vi al ladrón! ¡Viene la policía!"),
                new Color(0.925f, 0.435f, 0.643f), 2.4f);
            investigatorOnCall = null;
        }

        // Resort hosts celebrate the Fairy Guardian arriving!
        if (workerNpcs != null)
        {
            for (int i = 0; i < workerNpcs.Length; i++)
            {
                if (workerNpcs[i] != null && workerNpcs[i].gameObject.activeInHierarchy)
                {
                    GirlPowerOrla3DJuice.PopScale(workerNpcs[i], 1.15f, 0.26f);
                    if (i == 0)
                        GirlPowerOrla3DUITheme.SpawnFloatingFeedback(workerNpcs[i].position, "✨ Guardiã da Orla a caminho!", new Color(0.925f, 0.435f, 0.643f), 1.8f);
                }
            }
        }

        // Dispatch Coastal Lifeguard / Fairy Guardian gently toward the mischievous prankster (NO police car!)
        if (policeOfficer != null && thiefActor != null)
        {
            policeOfficer.position = thiefActor.position + new Vector3(-2.6f, 0f, -1.6f);
            policeOfficer.gameObject.SetActive(true);
        }
        if (policeCar != null && thiefActor != null)
        {
            policeCar.position = new Vector3(thiefActor.position.x - 10f, 0f, -4.4f);
            policeCar.gameObject.SetActive(true);
        }

        livePipocaSignalText = "✨ Guardiã da Orla a caminho! Pipoca protegeu a Orla das Fadas!";
    }

    private void UpdatePoliceArrestSequence(float dt)
    {
        stateTimer -= dt;

        if (policeCar != null && thiefActor != null)
        {
            Vector3 carGoal = new Vector3(thiefActor.position.x - 1.2f, 0f, -4.4f);
            policeCar.position = Vector3.Lerp(policeCar.position, carGoal, 1f - Mathf.Exp(-4.5f * dt));
        }

        if (policeOfficer != null && thiefActor != null)
        {
            Vector3 offGoal = thiefActor.position + new Vector3(-0.95f, 0f, -0.35f);
            policeOfficer.position = Vector3.Lerp(policeOfficer.position, offGoal, 1f - Mathf.Exp(-5.5f * dt));
            Vector3 look = thiefActor.position - policeOfficer.position;
            look.y = 0f;
            if (GirlPowerOrla3DCharacterFacing.TryGetFaceRotation(look, policeLocalForward, 0.01f, out Quaternion officerRot))
                policeOfficer.rotation = officerRot;
        }

        // Thief trembles in surrender!
        if (thiefActor != null)
            thiefActor.rotation = Quaternion.Euler(0f, Mathf.Sin(Time.time * 28f) * 18f, 0f);

        if (stateTimer <= 0f)
            CompletePoliceArrest();
    }

    private void CompletePoliceArrest()
    {
        ArrestsCount++;
        int earlyBonus = Mathf.RoundToInt((1f - Mathf.Clamp01(stealProgress)) * 60f);
        int pts = 100 + earlyBonus;
        int coinsReward = 25;
        DetectivePoints += pts;

        Vector3 arrestPos = thiefActor != null ? thiefActor.position : (player != null ? player.position : Vector3.zero);

        if (thiefActor != null) thiefActor.gameObject.SetActive(false);
        if (policeOfficer != null) policeOfficer.gameObject.SetActive(false);
        if (policeCar != null) policeCar.gameObject.SetActive(false);

        if (lifeActivities != null) lifeActivities.AddCoins(coinsReward);
        if (megaSystems != null) megaSystems.AddPrestige(15, arrestPos);
        if (characterAnimator != null) characterAnimator.TriggerCelebration();
        if (pipocaDog != null) pipocaDog.TriggerDetectiveHappyVictory();
        if (audioController != null) audioController.PlayVictoryFanfare();

        GirlPowerOrla3DJuice.SpawnFlyingCoins(arrestPos, 9);
        GirlPowerOrla3DJuice.ShakeCamera(0.14f, 0.20f);
        GirlPowerOrla3DUITheme.SpawnFloatingFeedback(arrestPos,
            "✨ ORLA PROTEGIDA! +" + pts + " pts  (+" + coinsReward + " moedas)",
            new Color(0.165f, 0.776f, 0.80f), 2.2f);

        // WIN THE GAME when 3 robberies are prevented in advance!
        if (ArrestsCount >= arrestsToWin)
        {
            state = RaidState.Calm;
            stateTimer = 999f;
            if (gameFlow != null)
                gameFlow.TriggerDetectiveVictory(DetectivePoints, ArrestsCount, ArrestsCount * coinsReward);
            return;
        }

        state = RaidState.Cooldown;
        stateTimer = raidInterval;
        livePipocaSignalText = "";
    }

    private void OnRobberySucceeded()
    {
        TheftsOccurred++;
        Vector3 theftPos = thiefActor != null ? thiefActor.position : Vector3.zero;
        if (thiefActor != null) thiefActor.gameObject.SetActive(false);
        if (pipocaDog != null) pipocaDog.ClearDetectiveAlert();
        if (audioController != null) audioController.PlayFailChime();
        GirlPowerOrla3DJuice.ShakeCamera(0.20f, 0.28f);

        if (lifeActivities != null) lifeActivities.AddCoins(-10);
        GirlPowerOrla3DUITheme.SpawnFloatingFeedback(theftPos,
            "🍃 Bagunça na Orla! (" + TheftsOccurred + "/" + maxAllowedThefts + ")",
            new Color(0.95f, 0.68f, 0.34f), 2.2f);

        // Gentle cozy reset only if 3 pranksters disturb the resort unassisted
        if (TheftsOccurred >= maxAllowedThefts)
        {
            state = RaidState.Calm;
            if (gameFlow != null)
                gameFlow.TriggerGameOver("Os travessos bagunçaram a feira da Orla das Fadas! Observe os sinais do Pipoca e acione a Guardiã da Orla [L]!");
            return;
        }

        state = RaidState.Cooldown;
        stateTimer = raidInterval * 0.85f;
        livePipocaSignalText = "";
    }

    private static string SignalShortLabel(GirlPowerOrla3DPetCompanion.DetectiveSignal sig)
    {
        switch (sig)
        {
            case GirlPowerOrla3DPetCompanion.DetectiveSignal.Latir: return GirlPowerOrla3DLocalization.T("Suspeito na feira!", "Suspect at fair!", "¡Sospechoso en feria!");
            case GirlPowerOrla3DPetCompanion.DetectiveSignal.Rolar: return GirlPowerOrla3DLocalization.T("Cercou o ladrão!", "Cornered the thief!", "¡Acorraló al ladrón!");
            case GirlPowerOrla3DPetCompanion.DetectiveSignal.Morder: return GirlPowerOrla3DLocalization.T("Segurou o ladrão!", "Slowed the thief!", "¡Detuvo al ladrón!");
            case GirlPowerOrla3DPetCompanion.DetectiveSignal.Chacalhar: return GirlPowerOrla3DLocalization.T("Pediu reforço!", "Called for backup!", "¡Pidió refuerzos!");
            case GirlPowerOrla3DPetCompanion.DetectiveSignal.Chorar: return GirlPowerOrla3DLocalization.T("Ajuda urgente!", "Urgent help!", "¡Ayuda urgente!");
            default: return GirlPowerOrla3DLocalization.T("Alerta na orla!", "Coast alert!", "¡Alerta!");
        }
    }

    // ------------------------------------------------------------------
    // DETECTIVE SECURITY HUD & CALL POLICE BUTTON
    // ------------------------------------------------------------------
    private void OnGUI()
    {
        if (gameFlow != null && !gameFlow.IsPlaying) return;
        if (!allowDetectiveInOrla || !enableThiefRaids || (gameFlow != null && gameFlow.FreePlayKidsMode)) return;

        GirlPowerOrla3DUITheme.EnsureInitialized();
        GUI.color = Color.white;
        GUI.contentColor = Color.white;
        GUI.backgroundColor = Color.white;
        float s = Mathf.Clamp(Mathf.Min(Screen.width / 1440f, Screen.height / 810f), 0.68f, 1.15f);
        Rect sa = Screen.safeArea;
        Rect safe = (sa.width < 100f || sa.height < 100f)
            ? new Rect(0f, 0f, Screen.width, Screen.height)
            : new Rect(sa.x, Screen.height - (sa.y + sa.height), sa.width, sa.height);

        // Grouped Top-Right Secondary Detective & Patrol Pill (below Feira & Amigas, never overlapping top-center or mission card!)
        float aw = Mathf.Min(IsThiefActive ? 290f * s : 210f * s, safe.width * 0.36f);
        float ah = IsThiefActive ? 102f * s : 34f * s;
        Rect alert = new Rect(safe.xMax - aw - 12f * s, safe.y + 104f * s, aw, ah);
        GUI.Box(alert, GUIContent.none, GirlPowerOrla3DUITheme.CardCreamStyle);

        GUI.DrawTexture(new Rect(alert.x + 8f * s, alert.y + 6f * s, 20f * s, 20f * s), GirlPowerOrla3DUITheme.IconPaw);
        Color barCol = stealProgress < 0.55f ? new Color(0.165f, 0.776f, 0.80f) : new Color(0.925f, 0.435f, 0.643f);
        GUIStyle lblDark = new GUIStyle(GirlPowerOrla3DUITheme.BodyDarkStyle)
        {
            fontSize = Mathf.RoundToInt(12.5f * s),
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleLeft
        };
        lblDark.normal.textColor = new Color(0.20f, 0.08f, 0.14f, 1f);

        string statLine = GirlPowerOrla3DLocalization.T("Prisões ", "Arrests ", "Arrestos ") + ArrestsCount + "/" + arrestsToWin
            + " • " + GirlPowerOrla3DLocalization.T("Furtos ", "Thefts ", "Robos ") + TheftsOccurred + "/" + maxAllowedThefts;
        float textW = IsThiefActive ? (aw - 40f * s) : (aw - 108f * s);
        GUI.Label(new Rect(alert.x + 32f * s, alert.y + 4f * s, textW, 26f * s), statLine, lblDark);

        if (!IsThiefActive && state != RaidState.PoliceResponding)
        {
            if (GUI.Button(new Rect(alert.xMax - 72f * s, alert.y + 4f * s, 66f * s, 26f * s),
                GirlPowerOrla3DLocalization.T("Patrulha", "Patrol", "Patrulla"),
                GirlPowerOrla3DUITheme.BtnSecondaryStyle))
            {
                SpawnNextThiefRaid();
            }
        }

        if (IsThiefActive)
        {
            string sigMsg = !string.IsNullOrEmpty(livePipocaSignalText)
                ? ("Pipoca: " + livePipocaSignalText)
                : ("Pipoca: " + SignalShortLabel(lastSignal));
            GUIStyle sigSt = new GUIStyle(lblDark)
            {
                fontSize = Mathf.RoundToInt(12f * s),
                wordWrap = false,
                clipping = TextClipping.Clip
            };
            GUI.Label(new Rect(alert.x + 10f * s, alert.y + 32f * s, aw - 20f * s, 22f * s), sigMsg, sigSt);
            GirlPowerOrla3DUITheme.DrawProgressBar(new Rect(alert.x + 10f * s, alert.y + 56f * s, aw - 20f * s, 7f * s), stealProgress, barCol);
            bool touchPrimary = gameFlow != null && gameFlow.storyController != null && gameFlow.storyController.IsTouchPrimary;
            string callTxt = GirlPowerOrla3DLocalization.FormatControlPrompt(
                GirlPowerOrla3DLocalization.T("Chamar Investigadores", "Call Investigators", "Llamar Investigadores"),
                "L",
                touchPrimary);
            if (GUI.Button(new Rect(alert.x + 10f * s, alert.y + 66f * s, aw - 20f * s, 30f * s),
                callTxt,
                GirlPowerOrla3DUITheme.BtnPrimaryStyle))
                CallPoliceNow();
        }
    }
}
