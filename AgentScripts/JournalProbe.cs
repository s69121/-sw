using System.Reflection;

var j = ResearchJournal.Instance;
if (j == null) return "ResearchJournal 없음";
var open = typeof(ResearchJournal).GetMethod("Open", BindingFlags.Instance | BindingFlags.NonPublic);
open.Invoke(j, null);
return $"opened={j.IsOpen} paused={PauseManager.IsPaused} timeScale={Time.timeScale} pos={j.transform.position}";
