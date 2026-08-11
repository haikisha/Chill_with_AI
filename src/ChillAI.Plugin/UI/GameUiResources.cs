using System;
using BepInEx.Logging;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ChillAI.Plugin.UI;

internal sealed class GameUiResources
{
    private const string PreferredFontName = "Base_SC";
    private const string ButtonSpriteName = "t_ui_letterbutton";
    private const string ButtonActiveSpriteName = "t_ui_letterbutton_active";

    private GameUiResources(
        TMP_FontAsset font,
        Sprite buttonSprite,
        Sprite buttonActiveSprite)
    {
        Font = font;
        ButtonSprite = buttonSprite;
        ButtonActiveSprite = buttonActiveSprite;
    }

    public TMP_FontAsset Font { get; }

    public Sprite ButtonSprite { get; }

    public Sprite ButtonActiveSprite { get; }

    public static GameUiResources Discover(ManualLogSource logger)
    {
        var canvases = Resources.FindObjectsOfTypeAll<Canvas>();
        var fonts = Resources.FindObjectsOfTypeAll<TMP_FontAsset>();
        var sprites = Resources.FindObjectsOfTypeAll<Sprite>();

        var font = FindByName(fonts, PreferredFontName) ?? FindFontInActiveText() ?? GetDefaultFont();
        var buttonSprite = FindByName(sprites, ButtonSpriteName);
        var buttonActiveSprite = FindByName(sprites, ButtonActiveSpriteName);

        logger?.LogInfo(
            $"Game UI resources discovered: canvases={canvases.Length}, " +
            $"fonts={fonts.Length}, sprites={sprites.Length}, " +
            $"font={GetName(font)}, button={GetName(buttonSprite)}, " +
            $"buttonActive={GetName(buttonActiveSprite)}");

        return new GameUiResources(font, buttonSprite, buttonActiveSprite);
    }

    private static T FindByName<T>(T[] assets, string name) where T : UnityEngine.Object
    {
        foreach (var asset in assets)
        {
            if (asset != null && string.Equals(asset.name, name, StringComparison.Ordinal))
            {
                return asset;
            }
        }

        return null;
    }

    private static TMP_FontAsset FindFontInActiveText()
    {
        foreach (var text in Resources.FindObjectsOfTypeAll<TMP_Text>())
        {
            if (text != null && text.isActiveAndEnabled && text.font != null)
            {
                return text.font;
            }
        }

        return null;
    }

    private static TMP_FontAsset GetDefaultFont()
    {
        try
        {
            return TMP_Settings.defaultFontAsset;
        }
        catch
        {
            return null;
        }
    }

    private static string GetName(UnityEngine.Object asset)
    {
        return asset != null ? asset.name : "none";
    }
}
