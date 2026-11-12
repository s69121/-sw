using System.Text;
using System.Threading.Tasks;
using Unity.Profiling;
using UnityEngine;

public static class FrameCheck
{
    static readonly string[] Markers =
    {
        "Main Thread", "PlayerLoop", "EditorLoop",
        "PostLateUpdate.FinishFrameRendering", "Camera.Render", "RenderLoop.Draw",
        "Gfx.WaitForPresentOnGfxThread", "Gfx.WaitForGfxCommandsFromMainThread", "Gfx.PresentFrame",
        "TilemapRenderer.Render", "Tilemap.Render", "SpriteRenderer.Render",
        "Inspector.Repaint", "GUIView.RepaintAll", "SceneView.Repaint", "Application.Tick",
    };

    class Probe : MonoBehaviour
    {
        public ProfilerRecorder[] recs;
        public double[] sum, max;
        public int frames;
        void Update()
        {
            frames++;
            for (int i = 0; i < recs.Length; i++)
            {
                if (!recs[i].Valid) continue;
                double ms = recs[i].LastValue / 1e6;
                sum[i] += ms; if (ms > max[i]) max[i] = ms;
            }
        }
    }

    public static async Task<string> Run()
    {
        if (!Application.isPlaying) return "not playing";
        var go = new GameObject("FrameProbe");
        var p = go.AddComponent<Probe>();
        p.recs = new ProfilerRecorder[Markers.Length];
        p.sum = new double[Markers.Length];
        p.max = new double[Markers.Length];
        for (int i = 0; i < Markers.Length; i++)
            p.recs[i] = ProfilerRecorder.StartNew(new ProfilerCategory("Any"), Markers[i]);
        await Task.Delay(12000);
        var sb = new StringBuilder();
        sb.AppendLine($"frames={p.frames}");
        for (int i = 0; i < Markers.Length; i++)
        {
            if (p.recs[i].Valid)
                sb.AppendLine($"{Markers[i]}: avg={p.sum[i] / Mathf.Max(1, p.frames):0.0}ms max={p.max[i]:0.0}ms");
            else sb.AppendLine($"{Markers[i]}: n/a");
            p.recs[i].Dispose();
        }
        int tiles = 0, individual = 0;
        foreach (var tr in Object.FindObjectsByType<UnityEngine.Tilemaps.TilemapRenderer>())
        {
            var tm = tr.GetComponent<UnityEngine.Tilemaps.Tilemap>();
            int c = tm.GetUsedTilesCount() > 0 ? CountTiles(tm) : 0;
            tiles += c;
            if (tr.mode == UnityEngine.Tilemaps.TilemapRenderer.Mode.Individual) individual += c;
            sb.AppendLine($"tilemap {tr.name}: mode={tr.mode} tiles={c}");
        }
        sb.AppendLine($"tiles total={tiles} individualMode={individual} sprites={Object.FindObjectsByType<SpriteRenderer>().Length}");
        var views = Resources.FindObjectsOfTypeAll<UnityEditor.EditorWindow>();
        var names = new StringBuilder();
        foreach (var w in views) names.Append(w.GetType().Name).Append(w.hasFocus ? "*" : "").Append(' ');
        sb.AppendLine("windows: " + names);
        Object.Destroy(go);
        return sb.ToString();
    }

    public static string Static()
    {
        var sb = new StringBuilder();
        int tiles = 0, individual = 0;
        foreach (var tr in Object.FindObjectsByType<UnityEngine.Tilemaps.TilemapRenderer>())
        {
            int c = CountTiles(tr.GetComponent<UnityEngine.Tilemaps.Tilemap>());
            tiles += c;
            if (tr.mode == UnityEngine.Tilemaps.TilemapRenderer.Mode.Individual) individual += c;
            sb.AppendLine($"tilemap {tr.name}: mode={tr.mode} tiles={c} chunk={tr.chunkSize}");
        }
        sb.AppendLine($"tiles total={tiles} individualMode={individual} sprites={Object.FindObjectsByType<SpriteRenderer>().Length}");
        var names = new StringBuilder();
        foreach (var w in Resources.FindObjectsOfTypeAll<UnityEditor.EditorWindow>()) names.Append(w.GetType().Name).Append(' ');
        sb.AppendLine("windows: " + names);
        return sb.ToString();
    }

    static int CountTiles(UnityEngine.Tilemaps.Tilemap tm)
    {
        int n = 0;
        foreach (var pos in tm.cellBounds.allPositionsWithin) if (tm.HasTile(pos)) n++;
        return n;
    }
}
