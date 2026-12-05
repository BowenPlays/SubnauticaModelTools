using UnityEngine;

namespace PrefabCatalogue
{
    internal sealed class ScanProgress
    {
        private int completed, total, failed;
        private string stage;
        private bool visible, finished;
        private float hideAt;

        internal void Begin(int count)
        {
            completed = failed = 0;
            total = count;
            stage = "Scanning prefabs";
            visible = true;
            finished = false;
        }

        internal void Report(int count, int failures)
        {
            completed = count;
            failed = failures;
        }

        internal void Saving() { stage = "Saving catalogue"; }

        internal void Finish(bool success)
        {
            stage = success ? "Catalogue saved" : "Export failed - see BepInEx log";
            finished = true;
            hideAt = Time.realtimeSinceStartup + 12f;
        }

        internal void Draw()
        {
            if (!visible || (finished && Time.realtimeSinceStartup >= hideAt)) return;
            float fraction = total > 0 ? Mathf.Clamp01((float)completed / total) : 0f;
            float width = Mathf.Min(380f, Screen.width - 32f);
            var area = new Rect(16f, 16f, width, 106f);
            GUI.Box(area, GUIContent.none);
            GUI.Label(new Rect(area.x + 12, area.y + 8, width - 24, 22), "Prefab Catalogue - " + stage);
            GUI.Label(new Rect(area.x + 12, area.y + 32, width - 24, 22),
                completed + " / " + total + " prefabs (" + (fraction * 100f).ToString("F1") + "%)");
            var bar = new Rect(area.x + 12, area.y + 57, width - 24, 12);
            Color previous = GUI.color;
            try
            {
                GUI.color = new Color(0.15f, 0.20f, 0.24f, 1f);
                GUI.DrawTexture(bar, Texture2D.whiteTexture);
                GUI.color = new Color(0.20f, 0.72f, 0.86f, 1f);
                GUI.DrawTexture(new Rect(bar.x, bar.y, bar.width * fraction, bar.height), Texture2D.whiteTexture);
            }
            finally { GUI.color = previous; }
            GUI.Label(new Rect(area.x + 12, area.y + 76, width - 24, 22), "Failed: " + failed);
        }
    }
}
