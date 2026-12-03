using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Controle de caminhada e corrida a pé (top-down 2D) para a cena Girl power 1- Sorvete.
/// Substitui a condução arcade de veículo/tiro do DriverPro neste fluxo.
/// </summary>
[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(SpriteRenderer))]
public class SorvetePlayerController : MonoBehaviour
{
    public static SorvetePlayerController Instance { get; private set; }

    [Header("Movimento")]
    [SerializeField] private float walkSpeed = 3.8f;
    [SerializeField] private float runSpeed = 6.2f;
    [SerializeField] private float acceleration = 18f;

    [Header("Interação")]
    [SerializeField] private Key interactKey = Key.E;

    public bool IsRunning { get; private set; }
    public Vector2 CurrentVelocity => rb != null ? rb.velocity : Vector2.zero;
    public bool CanMove { get; set; } = true;

    private Rigidbody2D rb;
    private SpriteRenderer sr;
    private Vector2 moveInput;
    private Vector2 mobileMoveInput;
    private bool mobileRunPressed;
    private readonly List<(ISorveteInteractable target, Transform tr)> nearbyInteractables = new List<(ISorveteInteractable, Transform)>();

    public event Action OnInteractPressed;

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else if (Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        rb = GetComponent<Rigidbody2D>();
        sr = GetComponent<SpriteRenderer>();

        rb.gravityScale = 0f;
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        rb.constraints = RigidbodyConstraints2D.FreezeRotation;

        if (sr.sprite == null)
        {
            sr.sprite = CreateFallbackPlayerSprite();
        }
    }

    public void SetMobileMove(Vector2 input) => mobileMoveInput = Vector2.ClampMagnitude(input, 1f);
    public void SetMobileRun(bool running) => mobileRunPressed = running;
    public void TriggerInteract() => HandleInteract();

    public void RegisterInteractable(ISorveteInteractable target, Transform targetTransform)
    {
        if (target == null) return;
        for (int i = 0; i < nearbyInteractables.Count; i++)
        {
            if (nearbyInteractables[i].target == target) return;
        }
        nearbyInteractables.Add((target, targetTransform));
    }

    public void UnregisterInteractable(ISorveteInteractable target)
    {
        for (int i = nearbyInteractables.Count - 1; i >= 0; i--)
        {
            if (nearbyInteractables[i].target == target) nearbyInteractables.RemoveAt(i);
        }
    }

    private void Update()
    {
        if (Time.timeScale < 0.01f) return;

        Vector2 kbMove = Vector2.zero;
        bool kbRun = false;
        bool kbInteract = false;

        if (Keyboard.current != null)
        {
            if (Keyboard.current.wKey.isPressed || Keyboard.current.upArrowKey.isPressed) kbMove.y += 1f;
            if (Keyboard.current.sKey.isPressed || Keyboard.current.downArrowKey.isPressed) kbMove.y -= 1f;
            if (Keyboard.current.dKey.isPressed || Keyboard.current.rightArrowKey.isPressed) kbMove.x += 1f;
            if (Keyboard.current.aKey.isPressed || Keyboard.current.leftArrowKey.isPressed) kbMove.x -= 1f;

            kbRun = Keyboard.current.leftShiftKey.isPressed || Keyboard.current.rightShiftKey.isPressed;
            kbInteract = Keyboard.current[interactKey].wasPressedThisFrame || Keyboard.current.spaceKey.wasPressedThisFrame;
        }

        moveInput = CanMove ? Vector2.ClampMagnitude(kbMove + mobileMoveInput, 1f) : Vector2.zero;
        IsRunning = CanMove && moveInput.sqrMagnitude > 0.01f && (kbRun || mobileRunPressed);

        if (sr != null && Mathf.Abs(moveInput.x) > 0.05f)
        {
            sr.flipX = moveInput.x < 0f;
        }

        if (CanMove && kbInteract)
        {
            HandleInteract();
        }
    }

    private void FixedUpdate()
    {
        if (Time.timeScale < 0.01f || rb == null) return;

        float targetSpeed = IsRunning ? runSpeed : walkSpeed;
        Vector2 targetVelocity = moveInput * targetSpeed;
        rb.velocity = Vector2.Lerp(rb.velocity, targetVelocity, acceleration * Time.fixedDeltaTime);
    }

    private void HandleInteract()
    {
        OnInteractPressed?.Invoke();

        ISorveteInteractable closest = null;
        float bestSqr = float.MaxValue;
        for (int i = nearbyInteractables.Count - 1; i >= 0; i--)
        {
            var entry = nearbyInteractables[i];
            if (entry.target == null || entry.tr == null)
            {
                nearbyInteractables.RemoveAt(i);
                continue;
            }
            float sqr = ((Vector2)entry.tr.position - (Vector2)transform.position).sqrMagnitude;
            if (sqr < bestSqr)
            {
                bestSqr = sqr;
                closest = entry.target;
            }
        }

        if (closest != null)
        {
            closest.Interact(this);
        }
    }

    private static Sprite CreateFallbackPlayerSprite()
    {
        const int size = 24;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Point;

        Color clear = new Color(0f, 0f, 0f, 0f);
        Color hair = new Color(0.36f, 0.20f, 0.42f, 1f);
        Color skin = new Color(1.0f, 0.85f, 0.75f, 1f);
        Color apron = new Color(1.0f, 0.56f, 0.78f, 1f);
        Color cream = new Color(1.0f, 0.97f, 0.92f, 1f);

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                Color c = clear;
                float dx = x - 11.5f;
                float dyHead = y - 16.5f;
                if (dx * dx + dyHead * dyHead <= 22f) c = skin;
                if (dx * dx + (y - 18f) * (y - 18f) <= 24f && y >= 17) c = hair;
                if (Mathf.Abs(dx) <= 4.5f && y >= 5 && y <= 12) c = apron;
                if (Mathf.Abs(dx) <= 2.5f && y >= 7 && y <= 11) c = cream;
                if ((Mathf.Abs(x - 9) <= 1 || Mathf.Abs(x - 14) <= 1) && y >= 2 && y <= 5) c = hair;
                tex.SetPixel(x, y, c);
            }
        }
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 16f);
    }
}
