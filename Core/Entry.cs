namespace WarLikeOSW.Core;

/// <summary>Un élément ouvrable : service web WarLike ou raccourci Windows.</summary>
public sealed record Entry(string Name, string Description, string Target);

/// <summary>Un élément tel qu'il est affiché dans une liste.</summary>
public sealed record EntryView(Entry Entry, bool IsFavorite)
{
    public string Name => Entry.Name;
    public string Description => Entry.Description;
    public string Target => Entry.Target;
    public string Star => IsFavorite ? "★" : "";
}
