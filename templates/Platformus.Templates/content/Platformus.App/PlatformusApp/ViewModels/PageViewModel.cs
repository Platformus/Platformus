namespace PlatformusApp.ViewModels;

/// <summary>
/// A page, the model of the view of the "Page" class. Platformus maps the object to it by the member codes, the
/// localizable values are in the culture of the request.
/// </summary>
public class PageViewModel
{
  public string? Title { get; set; }
  public string? MetaDescription { get; set; }
  public string? Content { get; set; }
}
