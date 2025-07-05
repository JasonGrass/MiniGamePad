using CommunityToolkit.Mvvm.ComponentModel;
using GamePad.Business.Models;

namespace GamePad.Interactive.Models;

public partial class GameCardViewObject : ObservableObject
{
    public string Id { get; set; } = "";

    public string Name { get; set; } = "";

    public string Description { get; set; } = "";

    public string MainImagePath { get; set; } = "";

    public IList<string> Labels { get; set; } = [];

    public DateTime? RecentlyPlayTime { get; set; }

    public string FilePath { get; set; } = "";

    [ObservableProperty]
    private bool _isSelected;

    public GameDescriptor Descriptor { get; }

    private GameCardViewObject(GameDescriptor descriptor)
    {
        Descriptor = descriptor;
    }

    public static GameCardViewObject Convert(GameDescriptor descriptor)
    {
        return new GameCardViewObject(descriptor)
        {
            Id = descriptor.Id,
            Name = descriptor.Name,
            Description = descriptor.Description,
            MainImagePath = descriptor.MainImagePath,
            Labels = descriptor.Labels.ToList(),
            RecentlyPlayTime = descriptor.RecentlyPlayTime,
            FilePath = descriptor.FilePath,
        };
    }

    public static IList<GameCardViewObject> Convert(IList<GameDescriptor> descriptors)
    {
        return descriptors.Select(Convert).ToList();
    }
}
