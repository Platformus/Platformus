namespace App.Import;

public record ImportedPost(string Url, Dictionary<string, string> Title, Dictionary<string, string> Content, string? Cover);
