using UnityEditor;
using UnityEngine;

namespace Uninarok.Audio.Editor
{
    // SPEC-0013 FR-7, FR-12, T7.14: the SoundSettings inspector. Shows the FR-7 validation message and, for valid
    // spatial data, a preview of the built fall-off (green) and blend (blue) curves.
    [CustomEditor(typeof(SoundSettings))]
    public sealed class SoundSettingsEditor : UnityEditor.Editor
    {
        const int PreviewHeight = 110;
        const int Samples = 64;
        static readonly Color Background = new Color(0.12f, 0.12f, 0.12f, 1f);
        static readonly Color FallOffColor = new Color(0.3f, 0.85f, 0.35f, 1f);
        static readonly Color BlendColor = new Color(0.35f, 0.6f, 1f, 1f);

        // The HelpBox text for invalid spatial data, or null when it is valid.
        public static string WarningMessage(in SoundSpatialData d)
        {
            if (SoundSpatial.Validate(d, out string reason))
            {
                return null;
            }

            return "Invalid spatial settings: " + reason + ". The defaults are used.";
        }

        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();

            var settings = (SoundSettings)target;
            EditorGUILayout.Space();
            string warning = WarningMessage(settings.Spatial);
            if (warning != null)
            {
                EditorGUILayout.HelpBox(warning, MessageType.Warning);
                return;
            }

            SoundSpatialCurves curves = SoundSpatial.Build(settings.Spatial);
            DrawPreview(curves);
        }

        static void DrawPreview(SoundSpatialCurves curves)
        {
            EditorGUILayout.LabelField("Spatial preview (0 to " + curves.MaxDistance.ToString("0.##") + " units)", EditorStyles.boldLabel);
            Rect rect = GUILayoutUtility.GetRect(0f, PreviewHeight, GUILayout.ExpandWidth(true));
            if (Event.current.type == EventType.Repaint)
            {
                EditorGUI.DrawRect(rect, Background);
                DrawCurve(rect, curves, FallOffColor, SoundSpatial.VolumeAt);
                DrawCurve(rect, curves, BlendColor, SoundSpatial.BlendAt);
            }

            EditorGUILayout.BeginHorizontal();
            DrawLegend(FallOffColor, "fall-off (volume)");
            DrawLegend(BlendColor, "blend (2D to 3D)");
            GUILayout.FlexibleSpace();
            EditorGUILayout.EndHorizontal();
        }

        static void DrawCurve(Rect rect, SoundSpatialCurves curves, Color color, System.Func<SoundSpatialCurves, float, float> eval)
        {
            var points = new Vector3[Samples];
            for (int i = 0; i < Samples; i++)
            {
                float t = i / (float)(Samples - 1);
                float v = Mathf.Clamp01(eval(curves, t * curves.MaxDistance));
                points[i] = new Vector3(rect.x + t * rect.width, rect.yMax - v * rect.height, 0f);
            }

            Color old = Handles.color;
            Handles.color = color;
            Handles.DrawAAPolyLine(2f, points);
            Handles.color = old;
        }

        static void DrawLegend(Color color, string text)
        {
            Rect swatch = GUILayoutUtility.GetRect(10f, 10f, GUILayout.Width(10f), GUILayout.Height(10f));
            swatch.y += 3f;
            EditorGUI.DrawRect(swatch, color);
            GUILayout.Label(text, EditorStyles.miniLabel);
        }
    }
}
