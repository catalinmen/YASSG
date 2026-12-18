using YASSG.Models;

namespace YASSG.Publisher;

public static class SitePublisher
{
    // given a list of pages write these to the output folder
    public static async Task WritePagesToOutputPath(List<Page> pagesToPublish)
    {
        foreach (var page in pagesToPublish)
        {
            var directoryName = Path.GetDirectoryName(page.OutputPath);
            if (!string.IsNullOrWhiteSpace(directoryName) && !Directory.Exists(directoryName))
                Directory.CreateDirectory(directoryName);
            await File.WriteAllTextAsync(page.OutputPath, page.Content);
        }
    }

    public static void CopyStyleSheetToOutputPath(string styleSheetPath, string outputPath)
    {
        var styleFileName = Path.GetFileName(styleSheetPath);
        File.Copy(styleSheetPath, Path.Join(outputPath, styleFileName), true);
    }
}