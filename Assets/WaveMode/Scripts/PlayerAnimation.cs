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
        spriteRenderer.sortingLayerName = "Monster";

        LoadDirection(facingDirection);
        idleFrames = LoadIdleFrames();
        ApplyIdleFrame();
    }

    private void LateUpdate()
    {
        Vector2 input = movement.MoveInput;
        if (input.sqrMagnitude < 0.0001f)
        {
            frameIndex = 0;
            frameTimer = 0f;
            ApplyIdleFrame();
            return;
        }

        string nextDirection = DirectionFor(input);
        if (nextDirection != facingDirection)
        {
            facingDirection = nextDirection;
            LoadDirection(facingDirection);
            frameIndex = 0;
            frameTimer = 0f;
        }

        if (currentFrames.Length > 1)
        {
            frameTimer += Time.deltaTime;
            float frameDuration = 1f / Mathf.Max(1f, framesPerSecond);
            while (frameTimer >= frameDuration)
            {
                frameTimer -= frameDuration;
                frameIndex = (frameIndex + 1) % currentFrames.Length;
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

    private void OnDestroy()
    {
        foreach (Sprite sprite in runtimeSprites)
        {
            if (sprite != null)
                Destroy(sprite);
        }
    }
}
