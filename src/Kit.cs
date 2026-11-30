using Dalamud.Plugin;
using Dalamud.Plugin.Services;

namespace Noetic;

// Entry point: call Kit.Init once in the plugin constructor, before drawing anything with the kit.
public static class Kit
{
    private static IDalamudPluginInterface? _pluginInterface;

    public static IDalamudPluginInterface PluginInterface
        => _pluginInterface ?? throw new InvalidOperationException("Noetic: call Kit.Init(pluginInterface) first");

    // Game textures for components that draw game icons (the gil coin). Null when the plugin passed none: those
    // components fall back to text.
    public static ITextureProvider? Textures { get; private set; }

    public static void Init(IDalamudPluginInterface pluginInterface, ITextureProvider? textures = null)
    {
        _pluginInterface = pluginInterface;
        Textures = textures;
    }
}
