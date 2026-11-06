using System;
using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(PlayerMovement))]
public sealed class PlayerAnimation : MonoBehaviour
{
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

    private void Awake()
    {
        movement = GetComponent<PlayerMovement>();
        spriteRenderer = GetComponent<SpriteRenderer>();
        if (spriteRenderer == null)
            spriteRenderer = gameObject.AddComponent<SpriteRenderer>();
        spriteRenderer.sortingLayerName = "Monster";

        LoadDirection(facingDirection);
        idleFrames = LoadFrames("PlayerFrames/idle");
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

        currentFrames = LoadFrames("PlayerFrames/" + direction);
        framesByDirection[direction] = currentFrames;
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
