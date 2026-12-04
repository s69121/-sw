using UnityEngine;
using UnityEngine.Tilemaps;

public sealed class CityConnectedTile : Tile
{
    private enum Surface { Wall, Curb, Fence }

    [SerializeField] private Surface surface;
    [SerializeField] private Sprite[] variants;

    // Bit order shared with the sprite atlases. Axes are in tilemap coordinates.
    private static readonly Vector3Int[] Directions =
    {
        Vector3Int.up, Vector3Int.right, Vector3Int.down, Vector3Int.left
    };

    public override void GetTileData(Vector3Int position, ITilemap tilemap, ref TileData tileData)
    {
        base.GetTileData(position, tilemap, ref tileData);
        if (variants == null) return;

        int mask = 0;
        for (int i = 0; i < Directions.Length; i++)
        {
            if (ConnectsTo(tilemap.GetTile(position + Directions[i]))) mask |= 1 << i;
        }

        int variant = mask;
        if (surface == Surface.Curb && mask == 0)
        {
            variant = -1;
            for (int i = 0; i < Directions.Length; i++)
            {
                Vector3Int diagonal = Directions[i] + Directions[(i + 1) % Directions.Length];
                if (!ConnectsTo(tilemap.GetTile(position + diagonal))) continue;
                variant = 16 + i;
                break;
            }
        }

        if (variant >= 0 && variant < variants.Length && variants[variant] != null)
            tileData.sprite = variants[variant];
    }

    public override void RefreshTile(Vector3Int position, ITilemap tilemap)
    {
        for (int y = -1; y <= 1; y++)
            for (int x = -1; x <= 1; x++)
                tilemap.RefreshTile(position + new Vector3Int(x, y, 0));
    }

    private bool ConnectsTo(TileBase other)
    {
        if (other == null) return false;

        string tileName = other.name;
        if (surface == Surface.Curb)
            return tileName.StartsWith("asphalt") || tileName.StartsWith("lane_") ||
                tileName.StartsWith("crosswalk_") || tileName == "pothole";

        if (surface == Surface.Fence)
            return tileName.StartsWith("fence_") || tileName.StartsWith("gate_");

        return other is CityConnectedTile connected && connected.surface == Surface.Wall ||
            tileName.StartsWith("door_") || tileName.StartsWith("jail_") || tileName == "glass_wall";
    }
}
