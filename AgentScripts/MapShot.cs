using System.IO;
using UnityEngine;

public static class MapShot
{
    const string Dir = @"C:\Users\lsw\AppData\Local\Temp\claude\3f48cb3127c03a38\26b30410-a2b5-4d50-98f5-77c676680965\scratchpad\";

    public static string Run() => Shot(0f, 0f, 66f, 2048, "map_full.png");
    public static string Police() => Shot(48f, -48f, 10f, 1024, "map_police.png");
    public static string Bunker() => Shot(-16f, 16f, 13f, 832, "fort_bunker.png");
    public static string TwinGate() => Shot(16f, -16f, 13f, 832, "fort_twingate.png");
    public static string Alley() => Shot(48f, 16f, 13f, 832, "fort_alley.png");
    public static string Jail() => Shot(43f, -44.5f, 5f, 768, "map_jail.png");
    public static string Ruin() => Shot(-48f, 48f, 14f, 1024, "map_ruin.png");

    static string Shot(float cx, float cy, float half, int px, string file)
    {
        var go = new GameObject("TmpShotCam");
        var cam = go.AddComponent<Camera>();
        cam.orthographic = true;
        cam.orthographicSize = half;
        cam.transform.position = new Vector3(cx, cy, -50f);
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = Color.black;
        var rt = new RenderTexture(px, px, 24);
        cam.targetTexture = rt;
        cam.Render();
        RenderTexture.active = rt;
        var tex = new Texture2D(px, px, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, px, px), 0, 0);
        tex.Apply();
        RenderTexture.active = null;
        File.WriteAllBytes(Dir + file, tex.EncodeToPNG());
        cam.targetTexture = null;
        Object.DestroyImmediate(rt);
        Object.DestroyImmediate(tex);
        Object.DestroyImmediate(go);
        return Dir + file;
    }
}
