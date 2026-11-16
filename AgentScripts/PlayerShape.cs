using UnityEngine;

public static class PlayerShape
{
    public static string Run()
    {
        var p = GameObject.FindWithTag("Player");
        var sr = p.GetComponent<SpriteRenderer>();
        var box = p.GetComponent<BoxCollider2D>();
        string s = $"scale={p.transform.lossyScale} box size={box.size} offset={box.offset} worldBounds={box.bounds}\n";
        if (sr != null && sr.sprite != null)
            s += $"sprite {sr.sprite.name} rect={sr.sprite.rect.size} ppu={sr.sprite.pixelsPerUnit} pivot(norm)={sr.sprite.pivot / sr.sprite.rect.size} worldBounds={sr.bounds}\n";
        return s;
    }
}
