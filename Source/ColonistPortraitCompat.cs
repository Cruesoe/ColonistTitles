using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using UnityEngine;
using Verse;

namespace ColonistTitles;

/// <summary>[LFS] UI Rethemed - Colonist Portrait draws its own colonist card; title lines go under its name.</summary>
public static class ColonistPortraitCompat
{
    private const float Gap = 2f;

    private static Func<bool>? barOn;
    private static Func<bool>? handingOnName;
    private static Func<float, float>? footRoom;
    private static Func<float, float>? weaponsUnderRoom;
    private static Func<float, float>? columnGap;

    // Name pill bottom of the card being drawn, recorded when the themed card hands its name to the game's pawn label.
    private static Pawn? pillPawn;
    private static float pillBottom;

    // Room under each row's names the themed layout was last built with (session); the most any card drawn needed in the frame being counted.
    private static float layoutRoom;
    private static float frameRoom;
    private static int roomFrame = -1;

    public static void Patch(Harmony harmony)
    {
        if (!ModsConfig.IsActive("LazyFridayStudio.UIRethemed.ColonistPortrait"))
        {
            return;
        }

        MethodInfo? on = AccessTools.PropertyGetter("UIRethemed.ColonistPortrait.PortraitPart:BarOn");
        MethodInfo? handing = AccessTools.PropertyGetter("UIRethemed.ColonistPortrait.PortraitCard:HandingOnName");
        MethodInfo? foot = AccessTools.Method("UIRethemed.ColonistPortrait.PortraitLayout:FootRoom", new[] { typeof(float) });
        MethodInfo? weapons = AccessTools.Method("UIRethemed.ColonistPortrait.PortraitLayout:WeaponsUnderRoom", new[] { typeof(float) });
        MethodInfo? gap = AccessTools.Method("UIRethemed.ColonistPortrait.BarLayout:Gap", new[] { typeof(float) });
        MethodInfo? rowStep = AccessTools.Method("UIRethemed.ColonistPortrait.BarLayout:RowStep", new[] { typeof(float) });
        MethodInfo? label = AccessTools.Method(typeof(GenMapUI), nameof(GenMapUI.DrawPawnLabel), new[] { typeof(Pawn), typeof(Rect), typeof(float), typeof(float), typeof(Dictionary<string, string>), typeof(GameFont), typeof(bool), typeof(bool) });
        if (on?.ReturnType != typeof(bool) || handing?.ReturnType != typeof(bool) || foot?.ReturnType != typeof(float) || weapons?.ReturnType != typeof(float) || gap?.ReturnType != typeof(float) || rowStep?.ReturnType != typeof(float) || label == null)
        {
            Log.Warning("[Colonist Titles] UI Rethemed - Colonist Portrait found, but its colonist bar has changed. Titles may overlap its cards.");
            return;
        }

        try
        {
            handingOnName = AccessTools.MethodDelegate<Func<bool>>(handing);
            footRoom = AccessTools.MethodDelegate<Func<float, float>>(foot);
            weaponsUnderRoom = AccessTools.MethodDelegate<Func<float, float>>(weapons);
            columnGap = AccessTools.MethodDelegate<Func<float, float>>(gap);
            harmony.Patch(label, postfix: new HarmonyMethod(typeof(ColonistPortraitCompat), nameof(DrawPawnLabelPostfix)));
            harmony.Patch(rowStep, postfix: new HarmonyMethod(typeof(ColonistPortraitCompat), nameof(RowStepPostfix)));
            barOn = AccessTools.MethodDelegate<Func<bool>>(on);
        }
        catch (Exception e)
        {
            Log.Warning("[Colonist Titles] UI Rethemed - Colonist Portrait found, but its colonist bar has changed. Titles may overlap its cards. " + e.Message);
        }
    }

    public static bool BarOn
    {
        get
        {
            if (barOn == null)
            {
                return false;
            }

            try
            {
                return barOn();
            }
            catch (Exception e)
            {
                Log.Error("[Colonist Titles] Reading UI Rethemed - Colonist Portrait's bar failed; titles go back to vanilla's place. " + e.Message);
                barOn = null;
                return false;
            }
        }
    }

    /// <summary>Top of the first title line under a themed card: below its name, or below its squares when it shows no name, and below any weapons drawn under the name.</summary>
    public static float LinesTop(Rect card, Pawn colonist)
    {
        float top = (pillPawn == colonist ? pillBottom : card.yMax + footRoom!(card.height)) + weaponsUnderRoom!(card.height);
        pillPawn = null;
        return top + Gap;
    }

    public static float CardGap(float scale)
    {
        return columnGap!(scale);
    }

    /// <summary>Counts the room a card's lines need (repaint only); when the most needed in a frame differs from the layout's, the bar is rebuilt.</summary>
    public static void NoteLines(int count)
    {
        if (roomFrame != RealTime.frameCount)
        {
            if (roomFrame >= 0 && Mathf.Abs(frameRoom - layoutRoom) > 0.5f)
            {
                layoutRoom = frameRoom;
                Find.ColonistBar.MarkColonistsDirty();
            }

            roomFrame = RealTime.frameCount;
            frameRoom = 0f;
        }

        if (count > 0)
        {
            frameRoom = Mathf.Max(frameRoom, Gap + ColonistTitlesMod.Settings.BarOffset + count * LabelDrawer.ScaledLineHeight);
        }
    }

    // Postfix on BarLayout.RowStep(float scale): adds room under each row for its title lines.
    private static void RowStepPostfix(ref float __result)
    {
        __result += layoutRoom;
    }

    // Postfix on GenMapUI.DrawPawnLabel(Pawn, Rect, ...); still runs when the themed card skips the label, so it records the name pill.
    private static void DrawPawnLabelPostfix(Pawn pawn, Rect bgRect)
    {
        if (handingOnName != null && handingOnName())
        {
            pillPawn = pawn;
            pillBottom = bgRect.yMax;
        }
    }
}
