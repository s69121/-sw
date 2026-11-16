using UnityEngine;
using UnityEngine.Tilemaps;

public static class TileAt
{
    public static string Run()
    {
        var tm = GameObject.Find("BuildingWalls").GetComponent<Tilemap>();
        string s = "";
        for (float y = 13.5f; y >= 10.5f; y -= 1f)
        {
            s += $"y={y}: ";
            for (float x = -52.5f; x <= -44.5f; x += 1f)
            {
                var t = tm.GetTile(tm.WorldToCell(new Vector3(x, y, 0)));
                s += $"{x}:{(t ? t.name : "-")} ";
            }
            s += "\n";
        }
        return s;
    }
}
