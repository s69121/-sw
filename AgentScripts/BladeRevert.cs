var spawner = Object.FindFirstObjectByType<MaterialSpawner>(FindObjectsInactive.Include);
if (EditorApplication.isPlayingOrWillChangePlaymode) return "플레이 중이라 중단";
if (spawner == null) return "MaterialSpawner 없음";
var so = new SerializedObject(spawner);
var rules = so.FindProperty("rules");
for (int i = 0; i < rules.arraySize; i++) {
  var r = rules.GetArrayElementAtIndex(i);
  if (r.FindPropertyRelative("label").stringValue.StartsWith("칼날")) {
    r.FindPropertyRelative("maxAlive").intValue = 0;
    so.ApplyModifiedProperties();
    UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(spawner.gameObject.scene);
    return $"칼날: {r.FindPropertyRelative("interval").floatValue}초 / {r.FindPropertyRelative("count").intValue}개 / 최대 {r.FindPropertyRelative("maxAlive").intValue} (제한 없음), override={r.FindPropertyRelative("overrideSettings").boolValue}, scene={spawner.gameObject.scene.name}";
  }
}
return "칼날 규칙 없음";
