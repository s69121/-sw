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
    //   - 던지는 동안만 그림을 허리에서 위/아래 두 장으로 나눔: 하체는 땅에 그대로(걷는 중이면 계속 걷기),
    //     상체만 엉덩이를 축으로 뒤로 젖혔다가 겨눈 쪽으로 숙이며 던지고, 살짝 되튕기며 돌아옴
    //   - 몸 전체(충돌체)는 움직이지 않음. 겉모습 그림만 따로 띄워서 움직임
    //   - Resources/PlayerFrames/throw/<방향>/ 에 던지기 그림을 넣으면 그 그림을 재생함 (없으면 서 있는/걷는 그림 사용)
    private const float ThrowDuration = 0.26f;
    private const float WaistFraction = 0.44f;   // 그림 아래에서 몇 % 높이를 허리로 볼지
    private const float UpperTilt = 13f;         // 상체가 숙는 각도 (좌우로 던질 때)
    private const float UpperLean = 0.045f;      // 상체가 겨눈 쪽으로 나가는 거리 (월드 칸)
    private const float UpperStretch = 0.06f;    // 위/아래로 던질 때 상체가 늘었다 줄어드는 정도
    private const float LowerSquash = 0.025f;    // 내디딜 때 하체가 살짝 눌리는 정도 (체중 이동)

    private const float AimHold = 0.6f;         // 쏜 뒤 겨눈 방향을 유지하는 시간 (연사 간격 0.5초보다 길게 → 꾹 누르는 동안 계속 겨눈 쪽을 봄)
    private float aimHoldUntil = -1f;
    private float throwTime = -1f;
    private float throwWindup;
    private Vector2 throwDir;
    private SpriteRenderer throwVisual;      // 상체 (나눌 수 없는 그림이면 몸 전체)
    private SpriteRenderer throwLower;       // 하체
    private readonly Dictionary<string, Sprite[]> throwFrames = new Dictionary<string, Sprite[]>();

    private struct SplitSprite { public Sprite upper, lower; public float waistY; }
    private readonly Dictionary<Sprite, SplitSprite> splitCache = new Dictionary<Sprite, SplitSprite>();

    public SpriteRenderer ThrowVisual => throwVisual != null && throwVisual.enabled ? throwVisual : null;

    // 던지는 중이면 (위/아래로 나뉜) 겉모습 전체의 가운데. PlayerAttack이 손 위치 계산에 사용
    public bool TryGetThrowBodyCenter(out Vector2 center)
    {
        center = default;
        if (ThrowVisual == null) return false;
        Bounds b = throwVisual.bounds;
        if (throwLower != null && throwLower.enabled) b.Encapsulate(throwLower.bounds);
        center = b.center;
        return true;
    }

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

        float k = ThrowCurve();

        if (throwVisual == null) throwVisual = NewThrowRenderer("Throw Upper");
        if (throwLower == null) throwLower = NewThrowRenderer("Throw Lower");
        CopyLook(throwVisual);
        CopyLook(throwLower);
        spriteRenderer.enabled = false;

        // 좌우 성분만큼 숙이고, 위아래 성분만큼 늘었다/눌림 (대각선이면 둘이 섞임)
        float side = throwDir.x;
        float vertical = throwDir.y;
        float forward = Mathf.Max(0f, k);   // 내디딤 정도 (준비 동작에서는 0)

        if (TrySplit(spriteRenderer.sprite, out SplitSprite split))
        {
            // 하체: 제자리. 내디딜 때만 아주 살짝 눌림
            throwLower.enabled = true;
            throwLower.sprite = split.lower;
            Transform low = throwLower.transform;
            low.localPosition = Vector3.zero;
            low.localRotation = Quaternion.identity;
            low.localScale = new Vector3(1f + LowerSquash * forward * 0.5f, 1f - LowerSquash * forward, 1f);

            // 상체: 엉덩이(허리 가운데)를 축으로 회전
            throwVisual.sprite = split.upper;
            Transform up = throwVisual.transform;
            float waistY = split.waistY * low.localScale.y;
            // 앞뒤로만 나감 (위아래로 띄우면 허리에 틈이 보임. 위아래 느낌은 늘어남/눌림으로)
            up.localPosition = new Vector3(side * UpperLean * k, waistY, 0f);
            up.localRotation = Quaternion.Euler(0f, 0f, -side * UpperTilt * k);
            up.localScale = new Vector3(1f, 1f + UpperStretch * k * vertical, 1f);
        }
        else
        {
            // 나눌 수 없는 그림: 예전처럼 몸 전체를 (작게) 기울임
            throwLower.enabled = false;
            throwVisual.sprite = spriteRenderer.sprite;
            Transform v = throwVisual.transform;
            v.localPosition = (Vector3)(throwDir * (UpperLean * k));
            v.localRotation = Quaternion.Euler(0f, 0f, -side * UpperTilt * 0.5f * k);
            v.localScale = new Vector3(1f, 1f + UpperStretch * k * vertical, 1f);
        }
    }

    // 동작 곡선 k: 음수 = 뒤로 젖힘, 양수 = 겨눈 쪽으로 숙임
    //   준비(windup): 0 → -0.45 / 던짐: 빠르게 1까지 → 살짝 반대로 되튕김(-0.12) → 0
    private float ThrowCurve()
    {
        if (throwTime < throwWindup) return -0.45f * Mathf.SmoothStep(0f, 1f, throwTime / throwWindup);
        float t = (throwTime - throwWindup) / ThrowDuration;
        float from = throwWindup > 0f ? -0.45f : 0f;
        if (t < 0.18f)
        {
            float a = t / 0.18f;
            return Mathf.Lerp(from, 1f, 1f - (1f - a) * (1f - a));          // 빠르게 시작해서 끝에서 멈춤
        }
        if (t < 0.62f) return Mathf.Lerp(1f, -0.12f, Mathf.SmoothStep(0f, 1f, (t - 0.18f) / 0.44f));
        return Mathf.Lerp(-0.12f, 0f, Mathf.SmoothStep(0f, 1f, (t - 0.62f) / 0.38f));
    }

    private SpriteRenderer NewThrowRenderer(string name)
    {
        var go = new GameObject(name);
        go.transform.SetParent(transform, false);
        return go.AddComponent<SpriteRenderer>();
    }

    private void CopyLook(SpriteRenderer r)
    {
        r.enabled = true;
        r.flipX = spriteRenderer.flipX;
        r.flipY = spriteRenderer.flipY;
        r.color = spriteRenderer.color;                  // 피격 시 빨갛게 되는 것도 그대로
        r.sharedMaterial = spriteRenderer.sharedMaterial;
        r.sortingLayerID = spriteRenderer.sortingLayerID;
        r.sortingOrder = spriteRenderer.sortingOrder;
    }

    // 그림을 허리에서 위/아래 두 장으로 자름 (그림마다 한 번만 만들고 저장)
    private bool TrySplit(Sprite source, out SplitSprite split)
    {
        split = default;
        if (source == null || spriteRenderer.flipY) return false;
        if (splitCache.TryGetValue(source, out split)) return split.upper != null;

        try
        {
            if (source.packed && source.packingMode == SpritePackingMode.Tight) { splitCache[source] = split; return false; }
            Rect r = source.packed ? source.textureRect : source.rect;
            Vector2 pivot = source.pivot - (source.packed ? source.textureRectOffset : Vector2.zero);   // 자른 영역 기준 축(픽셀)
            float ppu = source.pixelsPerUnit;
            int cut = Mathf.Clamp(Mathf.RoundToInt(r.height * WaistFraction), 2, Mathf.RoundToInt(r.height) - 2);
            const int Overlap = 1;   // 위아래가 1픽셀 겹치게 (기울일 때 틈이 보이지 않게)

            var lowerRect = new Rect(r.x, r.y, r.width, cut);
            var upperRect = new Rect(r.x, r.y + cut - Overlap, r.width, r.height - cut + Overlap);
            split.lower = Sprite.Create(source.texture, lowerRect,
                new Vector2(pivot.x / r.width, pivot.y / cut), ppu, 0, SpriteMeshType.FullRect);
            split.upper = Sprite.Create(source.texture, upperRect,
                new Vector2(pivot.x / r.width, Overlap / upperRect.height), ppu, 0, SpriteMeshType.FullRect);
            split.lower.name = source.name + " (하체)";
            split.upper.name = source.name + " (상체)";
            split.waistY = (cut - pivot.y) / ppu;   // 원래 축에서 허리까지 높이 (월드 칸)
            runtimeSprites.Add(split.lower);
            runtimeSprites.Add(split.upper);
        }
        catch (Exception)
        {
            split = default;
        }
        splitCache[source] = split;
        return split.upper != null;
    }

    private void EndThrow()
    {
        throwTime = -1f;
        if (throwVisual != null) throwVisual.enabled = false;
        if (throwLower != null) throwLower.enabled = false;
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
