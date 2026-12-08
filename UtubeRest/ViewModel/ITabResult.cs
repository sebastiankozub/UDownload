namespace UtubeRest.ViewModel;

/// <summary>A playlist or channel search result: something with an id and a title (R6).</summary>
public interface ITabResult
{
    string Id { get; }
    string Title { get; }
}
