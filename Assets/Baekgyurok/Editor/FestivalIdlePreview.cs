using UnityEditor;
using UnityEngine;

namespace Baekgyurok.Editor
{
    public sealed class FestivalIdlePreview : EditorWindow
    {
        const string Root = "Assets/Baekgyurok/Art/";
        static readonly string[] Styles = { "기본", "강조색", "강조색 · 다부진 체형" };
        static readonly string[] Folders = { "FestivalIdle/", "FestivalAccent/", "FestivalSturdy/" };
        int style = 2;
        bool markers = true;
        Color first = new Color32(255, 186, 82, 255);
        Color second = new Color32(96, 229, 255, 255);

        [MenuItem("Baekgyurok/Festival Idle Preview")]
        static void Open()
        {
            var window = GetWindow<FestivalIdlePreview>("전야제 대기 자세");
            window.minSize = new Vector2(480, 340);
        }

        void OnGUI()
        {
            using (new EditorGUILayout.HorizontalScope(EditorStyles.toolbar))
            {
                style = EditorGUILayout.Popup(style, Styles, EditorStyles.toolbarPopup, GUILayout.Width(145));
                markers = GUILayout.Toggle(markers, "플레이어 표시", EditorStyles.toolbarButton);
                GUILayout.Label("1P");
                first = EditorGUILayout.ColorField(first, GUILayout.Width(65));
                GUILayout.Label("2P");
                second = EditorGUILayout.ColorField(second, GUILayout.Width(65));
            }
            var bg = AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "FestivalIdle/FestivalConcept.jpg");
            if (!bg) return;
            float dpi = EditorGUIUtility.pixelsPerPoint;
            float scale = Mathf.Max(1, Mathf.Floor(Mathf.Min(position.width / 160, (position.height - 24) / 100) * dpi)) / dpi;
            float left = Mathf.Floor((position.width - 160 * scale) * dpi / 2) / dpi;
            GUI.DrawTextureWithTexCoords(new Rect(left, 24, 160 * scale, 100 * scale), bg,
                new Rect(530f / 1672, 131f / 941, 627f / 1672, 392f / 941));
            DrawPlayer("Gangrim", left + 47 * scale, scale, first);
            DrawPlayer("Ihyeon", left + 117 * scale, scale, second);
        }

        void DrawPlayer(string namePrefix, float x, float s, Color color)
        {
            string folder = Folders[style];
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(Root + folder + namePrefix + "_Idle64_01.png");
            if (!tex) return;
            GUI.DrawTexture(new Rect(x - 48 * s, 24 - 2 * s, 96 * s, 84 * s), tex);
            if (!markers) return;
            for (int i = 0; i < 5; i++)
                EditorGUI.DrawRect(new Rect(x - (5-i)*s, 24 + (6+i)*s, (11-2*i)*s, 3*s), Color.black);
            for (int i = 0; i < 4; i++)
                EditorGUI.DrawRect(new Rect(x - (4-i)*s, 24 + (7+i)*s, (9-2*i)*s, s), color);
        }
    }
}
