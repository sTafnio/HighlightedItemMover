using ExileCore2.Shared.Interfaces;
using ExileCore2.Shared.Nodes;

namespace HighlightedItemMover;

public class HighlightedItemMoverSettings : ISettings
{
    //Mandatory setting to allow enabling/disabling your plugin
    public ToggleNode Enable { get; set; } = new ToggleNode(false);

    // Enable moving the mouse cursor to the highlighted item. Disable to use the server only.
    public ToggleNode EnableMouseMove { get; set; } = new ToggleNode(true);

    // Settings for the built-in HTTP server
    public ToggleNode EnableServer { get; set; } = new ToggleNode(false);
    public RangeNode<int> ServerPort { get; set; } = new RangeNode<int>(8080, 1024, 65535);
}