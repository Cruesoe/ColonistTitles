using System.Collections.Generic;
using UnityEngine;
using Verse;

namespace ColonistTitles;

public static class LabelDrawer
{
    public const float LineHeight = GenMapUI.NameBGHeight_Small;

    private const float BackgroundPadding = GenMapUI.NameBGExtraWidth_Small;

    // Height of the vanilla name label this mod draws under.
    public static float NameHeight => Prefs.DisableTinyText ? GenMapUI.NameBGHeight_Small : GenMapUI.NameBGHeight_Tiny;

    public static float ScaledLineHeight => LineHeight * ColonistTitlesMod.Settings.TextScale;

    /// <summary>Draws up to maxLines lines centered on x, the first one's top at y.</summary>
    public static void DrawLines(IReadOnlyList<TitleLine> lines, float x, float y, float maxWidth, float alpha, int maxLines = int.MaxValue)
    {
        int count = Mathf.Min(lines.Count, maxLines);
        if (count <= 0)
        {
            return;
        }

        ColonistTitlesSettings settings = ColonistTitlesMod.Settings;
        GameFont oldFont = Text.Font;
        TextAnchor oldAnchor = Text.Anchor;
        Color oldColor = GUI.color;
        Matrix4x4 oldMatrix = GUI.matrix;
        Text.Font = GameFont.Small;
        Text.Anchor = TextAnchor.UpperCenter;
        float opacity = settings.Opacity * alpha;

        // Layout below stays in unscaled units; the matrix scales it around the first line's top center.
        float scale = settings.TextScale;
        bool scaled = scale != 1f;
        if (scaled)
        {
            ScaleAround(scale, new Vector2(x, y));
        }

        float scaledMaxWidth = maxWidth / scale;

        for (int i = 0; i < count; i++)
        {
            string text = lines[i].Shown(scaledMaxWidth, out float width);
            Rect background = new Rect(x - width / 2f - BackgroundPadding, y + i * LineHeight, width + BackgroundPadding * 2f, LineHeight);
            if (settings.DrawBackground)
            {
                GUI.color = new Color(1f, 1f, 1f, alpha);
                GUI.DrawTexture(background, TexUI.GrayTextBG);
            }

            Color color = lines[i].Color;
            color.a = opacity;
            GUI.color = color;
            Widgets.Label(new Rect(x - width / 2f, background.y - 2f, width, 100f), text);
        }

        if (scaled)
        {
            GUI.matrix = oldMatrix;
        }

        GUI.color = oldColor;
        Text.Anchor = oldAnchor;
        Text.Font = oldFont;
    }

    // GUIUtility.ScaleAroundPivot applies the pivot after the UI scale, which moves it off when the UI scale isn't 100%.
    private static void ScaleAround(float scale, Vector2 pivot)
    {
        Matrix4x4 matrix = GUI.matrix;
        GUI.matrix = Matrix4x4.identity;
        Vector2 groupOrigin = GUIUtility.GUIToScreenPoint(Vector2.zero);
        Vector3 point = new Vector3(groupOrigin.x + pivot.x, groupOrigin.y + pivot.y, 0f);
        GUI.matrix = matrix * Matrix4x4.TRS(point, Quaternion.identity, new Vector3(scale, scale, 1f)) * Matrix4x4.TRS(-point, Quaternion.identity, Vector3.one);
    }
}
