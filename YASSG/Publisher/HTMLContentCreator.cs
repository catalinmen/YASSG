using System.Text;
using Ganss.Xss;
using YASSG.Models;
using Markdig;

namespace YASSG.Publisher;

public class HTMLContentCreator(HtmlTemplateOptions options)
{
    public List<Page> GenerateHtmlPages(string outputPath, string htmlTemplate,
        string navigationString,
        List<Node> children, MarkdownPipeline pipeline, HtmlSanitizer sanitizer)
    {
        var pageList = new List<Page>();
        foreach (var child in children)
        {
            switch (child.NodeType)
            {
                case (NodeTypeEnum.FileNode):
                    pageList.Add(GeneratePageFromFileNode(child as FileNode, pipeline, htmlTemplate,
                        navigationString, options, sanitizer, outputPath));
                    break;
                case (NodeTypeEnum.FolderNode):
                    pageList.Add(GenerateListPageFromFolderNode(child as FolderNode, htmlTemplate,
                        navigationString, options, outputPath));
                    pageList.AddRange(GenerateHtmlPages(outputPath, htmlTemplate, navigationString,
                        (child as FolderNode).Children, pipeline, sanitizer));
                    break;
            }
        }

        return pageList;
    }

    private Page GeneratePageFromFileNode(FileNode fileNode, MarkdownPipeline pipeline,
        string htmlTemplate, string navigationString, HtmlTemplateOptions currentOptions,
        HtmlSanitizer sanitizer, string outputPath)
    {
        var htmlMarkdown = Markdown.ToHtml(fileNode.Content, pipeline);
        var article = sanitizer.SanitizeDocument(htmlMarkdown);
        var content = PopulateHtmlTemplate(htmlTemplate, article, currentOptions.SiteName,
            fileNode.Name, currentOptions.Year, navigationString, currentOptions.MailTo);
        string[] outputArray = [outputPath, ..fileNode.RelativePathArray];
        outputArray[^1] += ".html";
        return new Page
        {
            Content = content,
            OutputPath = Path.Join(outputArray)
        };
    }

    private Page GenerateListPageFromFolderNode(FolderNode folderNode, string htmlTemplate,
        string navigationString, HtmlTemplateOptions currentOptions, string outputPath)
    {
        var articleSB = new StringBuilder();
        articleSB.Append($"<h1>{folderNode.Name}:</h1><ul>");
        foreach (var child in folderNode.Children)
        {
            articleSB.Append(
                $"<li><a href=\"/{string.Join('/', child.RelativePathArray)}.html\">{Path.GetFileNameWithoutExtension(child.RelativePathArray[^1])}</a></li>");
        }

        articleSB.Append("</ul>");
        var article = articleSB.ToString();
        var content = PopulateHtmlTemplate(htmlTemplate, article, currentOptions.SiteName,
            folderNode.Name, currentOptions.Year, navigationString, currentOptions.MailTo);
        string[] outputArray = [outputPath, .. folderNode.RelativePathArray];
        outputArray[^1] += ".html";
        return new Page
        {
            Content = content,
            OutputPath = Path.Join(outputArray)
        };
    }

    private string PopulateHtmlTemplate(string template, string article, string siteName,
        string title, string year, string navigationString, string mailTo)
    {
        var builder = new StringBuilder();
        builder.Append(template);
        builder.Replace("{{ARTICLE}}", article);
        builder.Replace("{{SITENAME}}", siteName);
        builder.Replace("{{PAGETITLE}}", title);
        builder.Replace("{{YEAR}}", year);
        builder.Replace("{{MAILTO}}", mailTo);
        builder.Replace("{{HEADER}}", navigationString);
        return builder.ToString();
    }
}