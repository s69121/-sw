using System;
using System.Collections.Generic;
using UnityEngine;

public enum PlayerCharacterVariant
{
    [InspectorName("기존 캐릭터")] Current,
    [InspectorName("여성 연금술사")] Character2
}

[DisallowMultipleComponent]
[RequireComponent(typeof(PlayerMovement))]
public sealed class PlayerAnimation : MonoBehaviour
{
    [SerializeField, InspectorName("캐릭터 종류")] private PlayerCharacterVariant characterVariant;
    [SerializeField, Min(1f)] private float framesPerSecond = 8f;

    private static readonly string[] DirectionNames =
    {
        "east", "north-east", "north", "north-west",
        "west", "south-west", "south", "south-east"
    };

    private static readonly string[] IdleFrameDirections =
    {
        "south", "south-east", "east", "north-east",
        "north", "north-west", "west", "south-west"
    };

    private PlayerMovement movement;
    private SpriteRenderer spriteRenderer;
    private readonly List<Sprite> runtimeSprites = new List<Sprite>();
    private readonly Dictionary<string, Sprite[]> framesByDirection = new Dictionary<string, Sprite[]>();
    private Sprite[] currentFrames = Array.Empty<Sprite>();
    private Sprite[] idleFrames = Array.Empty<Sprite>();
    private string facingDirection = "south";
    private int frameIndex;
    private float frameTimer;
    private const string Character2Root = "PlayerFrames/Character2/Female_fantasy_artificer_adventurer_tied_brown_hai/Idle";

    private void Awake()
    {
        movement = GetComponent<PlayerMovement>();
        spriteRenderer = GetComponent<SpriteRenderer>();
        if (spriteRenderer == null)
            spriteRenderer = gameObject.AddComponent<SpriteRenderer>();
        spriteRenderer.sortingLayerName = "Player";

        LoadDirection(facingDirection);
        idleFrames = LoadIdleFrames();
        ApplyIdleFrame();
    }

    private void LateUpdate()
    {
        UpdateWalk();
        UpdateThrow();
    }

    private void UpdateWalk()
    {
        Vector2 input = movement.MoveInput;
        if (input.sqrMagnitude < 0.0001f)
        {
            frameIndex = 0;
            frameTimer = 0f;
            ApplyIdleFrame();
            return;
        }

        // 둔화탄을 쏜 직후에는 걷는 중에도 겨눈 방향을 봄 (다리는 계속 걸음)
        bool aiming = Time.time < aimHoldUntil;
        string nextDirection = DirectionFor(aiming ? throwDir : input);
        if (nextDirection != facingDirection)
        {
            facingDirection = nextDirection;
            LoadDirection(facingDirection);
            // 걷기 중 방향만 바뀐 경우는 다리 동작을 이어서 (프레임 0으로 튀지 않게)
            if (currentFrames.Length > 0) frameIndex %= currentFrames.Length;
            else frameIndex = 0;
        }
        // 보는 방향과 반대로 걸으면(뒷걸음질) 걷기 그림을 거꾸로 재생
        bool backward = aiming && Vector2.Dot(input.normalized, throwDir) < -0.3f;

        if (currentFrames.Length > 1)
        {
            frameTimer += Time.deltaTime;
            float frameDuration = 1f / Mathf.Max(1f, framesPerSecond);
            while (frameTimer >= frameDuration)
            {
                frameTimer -= frameDuration;
                int n = currentFrames.Length;
                frameIndex = backward ? (frameIndex - 1 + n) % n : (frameIndex + 1) % n;
            }
        }

        ApplyCurrentFrame();
    }

    private void LoadDirection(string direction)
    {
        if (framesByDirection.TryGetValue(direction, out currentFrames))
            return;

        currentFrames = LoadFrames(FramePath(direction));
        framesByDirection[direction] = currentFrames;
    }

    private string FramePath(string animation)
    {
        return characterVariant == PlayerCharacterVariant.Current
            ? "PlayerFrames/" + animation
            : Character2Root + "/animations/Running/" + animation;
    }

    private Sprite[] LoadIdleFrames()
    {
        if (characterVariant == PlayerCharacterVariant.Current)
            return LoadFrames("PlayerFrames/idle");

        Sprite[] frames = new Sprite[IdleFrameDirections.Length];
        for (int i = 0; i < frames.Length; i++)
            frames[i] = LoadNamedSprite(Character2Root + "/rotations/" + IdleFrameDirections[i]);
        return frames;
    }

    private Sprite LoadNamedSprite(string resourcePath)
    {
        Sprite[] sprites = Resources.LoadAll<Sprite>(resourcePath);
        if (sprites.Length > 0)
        {
            Array.Sort(sprites, CompareSpriteNames);
            return sprites[0];
        }
        Texture2D texture = Resources.Load<Texture2D>(resourcePath);
        if (texture == null) return null;
        Sprite sprite = Sprite.Create(texture, new Rect(0f, 0f, texture.width, texture.height), new Vector2(0.5f, 0.5f), 100f);
        runtimeSprites.Add(sprite);
        return sprite;
    }

    private Sprite[] LoadFrames(string resourcePath)
    {
        Sprite[] frames = Resources.LoadAll<Sprite>(resourcePath);
        Array.Sort(frames, CompareSpriteNames);

        // This fallback also works if Unity imported the PNGs as textures instead of sprites.
        if (frames.Length == 0)
        {
            Texture2D[] textures = Resources.LoadAll<Texture2D>(resourcePath);
            Array.Sort(textures, CompareTextureNames);
            frames = new Sprite[textures.Length];

            for (int i = 0; i < textures.Length; i++)
            {
                Texture2D texture = textures[i];
                Sprite sprite = Sprite.Create(
                    texture,
                    new Rect(0f, 0f, texture.width, texture.height),
                    new Vector2(0.5f, 0.5f),
                    100f);
                sprite.name = texture.name;
                frames[i] = sprite;
                runtimeSprites.Add(sprite);
            }
        }

        if (frames.Length == 0)
            Debug.LogWarning("No player animation frames found at Resources/" + resourcePath, this);

        return frames;
    }

    private void ApplyCurrentFrame()
    {
        if (spriteRenderer != null && currentFrames.Length > 0)
            spriteRenderer.sprite = currentFrames[Mathf.Clamp(frameIndex, 0, currentFrames.Length - 1)];
    }

    private void ApplyIdleFrame()
    {
        if (spriteRenderer == null)
            return;

        int idleIndex = Array.IndexOf(IdleFrameDirections, facingDirection);
        if (idleIndex >= 0 && idleIndex < idleFrames.Length)
            spriteRenderer.sprite = idleFrames[idleIndex];
        else if (currentFrames.Length > 0)
            spriteRenderer.sprite = currentFrames[0];
    }

    private static string DirectionFor(Vector2 direction)
    {
        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
        if (angle < 0f)
            angle += 360f;

        int sector = Mathf.FloorToInt((angle + 22.5f) / 45f) % DirectionNames.Length;
        return DirectionNames[sector];
    }

    private static int CompareSpriteNames(Sprite left, Sprite right)
    {
        return StringComparer.Ordinal.Compare(left.name, right.name);
    }

    private static int CompareTextureNames(Texture2D left, Texture2D right)
    {
        return StringComparer.Ordinal.Compare(left.name, right.name);
    }

    // ===================== 던지기 동작 (둔화탄) =====================
    // PlayerAttack이 쏠 때 PlayThrow(방향)를 부름.
    //   - 서 있으면 겨눈 방향으로 몸을 돌림 (걷는 중이면 걷는 방향 유지)
    //   - 짧게 겨눈 쪽으로 몸을 내밀며 기울고(늘어남) 반동으로 돌아옴
    //   - 몸 전체(충돌체)를 움직이지 않도록, 던지는 동안만 겉모습 그림을 따로 띄워서 그걸 움직임
    //   - Resources/PlayerFrames/throw/<방향>/ 에 던지기 그림을 넣으면 그 그림을 재생함 (없으면 서 있는 그림 사용)
    private const float ThrowDuration = 0.24f;
    private const float ThrowLunge = 0.09f;     // 앞으로 내미는 거리 (월드 칸)
    private const float ThrowTilt = 9f;         // 기우는 각도
    private const float ThrowStretch = 0.07f;   // 늘었다 줄어드는 정도

    private const float AimHold = 0.6f;         // 쏜 뒤 겨눈 방향을 유지하는 시간 (연사 간격 0.5초보다 길게 → 꾹 누르는 동안 계속 겨눈 쪽을 봄)
    private float aimHoldUntil = -1f;
    private float throwTime = -1f;
    private float throwWindup;
    private Vector2 throwDir;
    private SpriteRenderer throwVisual;
    private readonly Dictionary<string, Sprite[]> throwFrames = new Dictionary<string, Sprite[]>();

    public SpriteRenderer ThrowVisual => throwVisual != null && throwVisual.enabled ? throwVisual : null;

    // windup: 던지기 전 뒤로 살짝 당기는(눌리는) 준비 시간. 그 뒤 앞으로 내밀며 던짐
    public void PlayThrow(Vector2 direction, float windup = 0f)
    {
        if (direction.sqrMagnitude < 0.0001f) return;
        throwDir = direction.normalized;
        throwTime = 0f;
        throwWindup = Mathf.Max(0f, windup);
        aimHoldUntil = Time.time + AimHold;
        // 서 있든 걷든 바로 겨눈 쪽으로 몸을 돌림 (걷는 중이면 다음 프레임부터 그 방향 걷기 그림)
        string aimDirection = DirectionFor(throwDir);
        if (aimDirection != facingDirection)
        {
            facingDirection = aimDirection;
            LoadDirection(facingDirection);
            if (currentFrames.Length > 0) frameIndex %= currentFrames.Length;
        }
        if (movement.MoveInput.sqrMagnitude < 0.0001f) ApplyIdleFrame();
        else ApplyCurrentFrame();
    }

    private void UpdateThrow()
    {
        if (throwTime < 0f) return;
        throwTime += Time.deltaTime;
        float total = throwWindup + ThrowDuration;
        if (throwTime >= total || spriteRenderer == null) { EndThrow(); return; }

        // 던지기 그림이 있으면 그 프레임으로 (겨눈 방향 기준, 준비 동작 포함 전체 길이)
        Sprite[] frames = ThrowFrames(DirectionFor(throwDir));
        if (frames.Length > 0)
            spriteRenderer.sprite = frames[Mathf.Min(frames.Length - 1, Mathf.FloorToInt(throwTime / total * frames.Length))];

        // k: 음수 = 뒤로 당김(눌림), 양수 = 앞으로 내밈(늘어남)
        //   준비: 0 → -0.5 / 던짐: -0.5 → 1 (빠르게) → 0 (부드럽게)
        float k;
        if (throwTime < throwWindup) k = -0.5f * Mathf.SmoothStep(0f, 1f, throwTime / throwWindup);
        else
        {
            float t = (throwTime - throwWindup) / ThrowDuration;
            k = t < 0.16f ? Mathf.Lerp(throwWindup > 0f ? -0.5f : 0f, 1f, t / 0.16f)
                          : 1f - Mathf.SmoothStep(0f, 1f, (t - 0.16f) / 0.84f);
        }

        if (throwVisual == null)
        {
            var go = new GameObject("Throw Pose");
            go.transform.SetParent(transform, false);
            throwVisual = go.AddComponent<SpriteRenderer>();
        }
        throwVisual.enabled = true;
        throwVisual.sprite = spriteRenderer.sprite;
        throwVisual.flipX = spriteRenderer.flipX;
        throwVisual.flipY = spriteRenderer.flipY;
        throwVisual.color = spriteRenderer.color;                  // 피격 시 빨갛게 되는 것도 그대로
        throwVisual.sharedMaterial = spriteRenderer.sharedMaterial;
        throwVisual.sortingLayerID = spriteRenderer.sortingLayerID;
        throwVisual.sortingOrder = spriteRenderer.sortingOrder;
        spriteRenderer.enabled = false;

        Transform v = throwVisual.transform;
        v.position = transform.position + (Vector3)(throwDir * (ThrowLunge * k));
        // 좌우로 던지면 그쪽으로 기울고, 위아래로 던지면 거의 안 기움
        v.rotation = transform.rotation * Quaternion.Euler(0f, 0f, -throwDir.x * ThrowTilt * k);
        // 겨눈 방향으로 늘어남 (가로로 던지면 가로로, 세로로 던지면 세로로)
        float sx = 1f + ThrowStretch * k * (Mathf.Abs(throwDir.x) - Mathf.Abs(throwDir.y));
        float sy = 1f + ThrowStretch * k * (Mathf.Abs(throwDir.y) - Mathf.Abs(throwDir.x));
        v.localScale = new Vector3(sx, sy, 1f);
    }

    private void EndThrow()
    {
        throwTime = -1f;
        if (throwVisual != null) throwVisual.enabled = false;
        if (spriteRenderer != null) spriteRenderer.enabled = true;
    }

    private void OnDisable() => EndThrow();

    // 던지기 그림 (없으면 빈 배열, 경고 없음)
    private Sprite[] ThrowFrames(string direction)
    {
        if (throwFrames.TryGetValue(direction, out Sprite[] cached)) return cached;
        string path = characterVariant == PlayerCharacterVariant.Current
            ? "PlayerFrames/throw/" + direction
            : Character2Root + "/animations/Throw/" + direction;
        Sprite[] frames = Resources.LoadAll<Sprite>(path);
        if (frames.Length == 0)
        {
            Texture2D[] textures = Resources.LoadAll<Texture2D>(path);
            frames = new Sprite[textures.Length];
            for (int i = 0; i < textures.Length; i++)
            {
                frames[i] = Sprite.Create(textures[i], new Rect(0f, 0f, textures[i].width, textures[i].height), new Vector2(0.5f, 0.5f), 100f);
                frames[i].name = textures[i].name;
                runtimeSprites.Add(frames[i]);
            }
        }
        Array.Sort(frames, CompareSpriteNames);
        throwFrames[direction] = frames;
        return frames;
    }

    private void OnDestroy()
    {
        foreach (Sprite sprite in runtimeSprites)
        {
            if (sprite != null)
                Destroy(sprite);
        }
    }
}
