using CommunityToolkit.Mvvm.ComponentModel;
using GamePad.Business.Game;

namespace GamePad.Interactive.Models;

public partial class GameCardViewObject(LibraryGame entry, string? cover) : ObservableObject
{
    public LibraryGame Entry { get; } = entry;
    public string Id => Entry.Game.Id;
    public string Name => Entry.Game.Name;
    public override string ToString() => Name;
    public string Accent => Accents[Convert.ToInt32(Id[..2], 16) % Accents.Length];
    private static readonly string[] Accents = ["#396497", "#166A72", "#554379", "#925340", "#315B82", "#365B62"];
    public string Initials => string.Concat(System.Globalization.StringInfo.ParseCombiningCharacters(Name)
        .Take(2).Select(i => System.Globalization.StringInfo.GetNextTextElement(Name, i)));
    public string Source => Path.GetDirectoryName(Entry.Game.FilePath) +
        (Entry.Sources.Length > 1 ? $"  ·  {Entry.Sources.Length} 个副本" : "");
    public string Caption => Entry.Game.Labels.Count > 0
        ? string.Join("  /  ", Entry.Game.Labels)
        : Entry.Game.Description == Name ? "" : Entry.Game.Description;

    [ObservableProperty]
    private bool _isSelected;

    [ObservableProperty]
    private bool _isFavorite;

    [ObservableProperty]
    private string? _coverPath = cover;
}

