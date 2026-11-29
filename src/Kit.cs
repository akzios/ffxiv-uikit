using Dalamud.Plugin;

namespace Noetic;

// Entry point: call Kit.Init once in the plugin constructor, before drawing anything with the kit.
public static class Kit
{
    private static IDalamudPluginInterface? _pluginInterface;

    public static IDalamudPluginInterface PluginInterface
        => _pluginInterface ?? throw new InvalidOperationException("Noetic: call Kit.Init(pluginInterface) first");

    public static void Init(IDalamudPluginInterface pluginInterface) => _pluginInterface = pluginInterface;
}
