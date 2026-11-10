using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Copies the 병합-테스트 player animation, dead-zone camera and WaveSystem settings
// from TestScene_Wave.unity into the map scene TestScene.unity.
public static class MergeWaveIntoMap
{
    const string MapPath = "Assets/Scenes/TestScene.unity";
    const string WavePath = "Assets/Scenes/TestScene_Wave.unity";

    public static string Run()
    {
        var log = new StringBuilder();
        Scene map = EditorSceneManager.OpenScene(MapPath, OpenSceneMode.Single);
        Scene wave = EditorSceneManager.OpenScene(WavePath, OpenSceneMode.Additive);

        GameObject mapPlayer = FindTagged(map, "Player");
        GameObject wavePlayer = FindTagged(wave, "Player");
        log.AppendLine($"player map={Path(mapPlayer)} wave={Path(wavePlayer)}");

        // Player: PlayerAnimation (PlayerMovement was already swapped to the Wave script)
        if (mapPlayer != null && wavePlayer != null)
        {
            CopyComp<PlayerAnimation>(wavePlayer, mapPlayer, map, mapPlayer, log);
            CopyComp<PlayerMovement>(wavePlayer, mapPlayer, map, mapPlayer, log);
        }

        // Camera: CameraDeadZoneFollow on the map's main camera
        var waveCamFollow = FindComp<CameraDeadZoneFollow>(wave);
        Camera mapCam = FindMainCamera(map);
        if (waveCamFollow != null && mapCam != null)
            CopyComp<CameraDeadZoneFollow>(waveCamFollow.gameObject, mapCam.gameObject, map, mapPlayer, log);
        else log.AppendLine($"camera skipped (waveFollow={waveCamFollow != null}, mapCam={mapCam != null})");

        // WaveSystem settings
        var waveWs = FindComp<WaveSystem>(wave);
        var mapWs = FindComp<WaveSystem>(map);
        if (waveWs != null)
        {
            GameObject dst = mapWs != null ? mapWs.gameObject : null;
            if (dst == null)
            {
                dst = new GameObject(waveWs.gameObject.name);
                SceneManager.MoveGameObjectToScene(dst, map);
            }
            CopyComp<WaveSystem>(waveWs.gameObject, dst, map, mapPlayer, log);
        }

        EditorSceneManager.MarkSceneDirty(map);
        EditorSceneManager.SaveScene(map);
        EditorSceneManager.CloseScene(wave, true);
        log.AppendLine("saved " + MapPath);
        return log.ToString();
    }

    static void CopyComp<T>(GameObject srcGo, GameObject dstGo, Scene dstScene, GameObject dstPlayer, StringBuilder log) where T : Component
    {
        T src = srcGo.GetComponent<T>();
        if (src == null) { log.AppendLine($"{typeof(T).Name}: not on source"); return; }
        T dst = dstGo.GetComponent<T>();
        if (dst == null) dst = Undo.AddComponent<T>(dstGo);

        var so = new SerializedObject(src);
        var dso = new SerializedObject(dst);
        var it = so.GetIterator();
        bool enter = true;
        while (it.Next(enter))
        {
            enter = false; // CopyFromSerializedProperty copies the whole subtree
            if (it.propertyPath == "m_Script") continue;
            dso.CopyFromSerializedProperty(it);
        }
        dso.ApplyModifiedPropertiesWithoutUndo();

        // Remap scene-object references that point into the source scene.
        dso.Update();
        it = dso.GetIterator();
        enter = true;
        var unresolved = new List<string>();
        while (it.Next(enter))
        {
            enter = true;
            if (it.propertyType != SerializedPropertyType.ObjectReference || it.objectReferenceValue == null) continue;
            Object r = it.objectReferenceValue;
            GameObject rGo = r is GameObject g ? g : (r is Component c ? c.gameObject : null);
            if (rGo == null || !rGo.scene.IsValid() || rGo.scene == dstScene) continue; // asset or already local

            GameObject mapped = rGo.CompareTag("Player") ? dstPlayer : FindByPath(dstScene, Path(rGo));
            Object newRef = null;
            if (mapped != null) newRef = r is GameObject ? mapped : (Object)mapped.GetComponent(r.GetType());
            it.objectReferenceValue = newRef;
            if (newRef == null) unresolved.Add($"{it.propertyPath}->{Path(rGo)}");
        }
        dso.ApplyModifiedPropertiesWithoutUndo();
        log.AppendLine($"{typeof(T).Name} -> {Path(dstGo)}" + (unresolved.Count > 0 ? "  UNRESOLVED: " + string.Join(", ", unresolved) : ""));
    }

    static GameObject FindTagged(Scene s, string tag)
    {
        foreach (var root in s.GetRootGameObjects())
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
                if (t.CompareTag(tag)) return t.gameObject;
        return null;
    }

    static T FindComp<T>(Scene s) where T : Component
    {
        foreach (var root in s.GetRootGameObjects())
        {
            var c = root.GetComponentInChildren<T>(true);
            if (c != null) return c;
        }
        return null;
    }

    static Camera FindMainCamera(Scene s)
    {
        Camera any = null;
        foreach (var root in s.GetRootGameObjects())
            foreach (var cam in root.GetComponentsInChildren<Camera>(true))
            {
                if (cam.CompareTag("MainCamera")) return cam;
                if (any == null) any = cam;
            }
        return any;
    }

    static GameObject FindByPath(Scene s, string path)
    {
        foreach (var root in s.GetRootGameObjects())
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
                if (Path(t.gameObject) == path) return t.gameObject;
        return null;
    }

    static string Path(GameObject go)
    {
        if (go == null) return "null";
        string p = go.name;
        for (Transform t = go.transform.parent; t != null; t = t.parent) p = t.name + "/" + p;
        return p;
    }
}
