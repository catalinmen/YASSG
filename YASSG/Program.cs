using System.CommandLine;
using System.Text;
using Ganss.Xss;
using Markdig;
using Microsoft.AspNetCore.Builder;
using YASSG.Models;
using YASSG.Publisher;
using YASSG.TreeBuilder;

// CM: you concatenate multiple arguments and options into a root command.
var argument = new Argument<DirectoryInfo>("input");
var outputFolder = new Option<FileInfo?>("--outputFolder")
{
    Description = "The output path for the generated static assets.",
    Required = false
};
var siteName = new Option<string>("--siteName")
{
    Description = "The name to use for the site.",
    Required = true
};
var year = new Option<string>("--year")
{
    Description = "The year used in the copyright footer section.",
    DefaultValueFactory = _ => DateTime.Now.Year.ToString()
};
var mailTo = new Option<string>("--mailTo")
{
    Description = "The email address to use for the contact link.",
    Required = true
};
var htmlTemplate = new Option<FileInfo?>("--template")
{
    Description = "Path to a different HTML template file. Uses built-in template if no value is provided.",
    Required = false
};
var styleSheet = new Option<FileInfo?>("--style")
{
    Description = "Path to custom style sheet to use for output styling. Uses built-in style if no value is provided.",
    Required = false
};
var serve = new Option<bool>("--serve")
{
    Description = "Serve the static page contents from the public folder.",
    Required = false
};

var command = new RootCommand("YASSG - Yet Another Static Site Generator.");
command.Options.Add(outputFolder);
command.Options.Add(siteName);
command.Options.Add(year);
command.Options.Add(mailTo);
command.Options.Add(htmlTemplate);
command.Options.Add(styleSheet);
command.Options.Add(serve);

command.Arguments.Add(argument);
var markdownPipeline = new MarkdownPipelineBuilder().UseAdvancedExtensions().Build();
var sanitizer = new HtmlSanitizer();

command.SetAction(async (parseResult, ct) =>
{
    var options = new HtmlTemplateOptions
    {
        MailTo = parseResult.GetValue(mailTo),
        SiteName = parseResult.GetValue(siteName),
        Year = parseResult.GetValue(year)
    };
    var htmlTemplatePath = parseResult.GetValue(htmlTemplate) 
                           ?? new FileInfo(Path.Combine(AppContext.BaseDirectory, "Resources", "template.html"));
    var outputPath = parseResult.GetValue(outputFolder)
                     ?? new FileInfo(Path.Combine(parseResult.GetValue(argument).FullName, "public"));
    var styleSheetPath = parseResult.GetValue(styleSheet)
                         ?? new FileInfo(Path.Combine(AppContext.BaseDirectory, "Resources",
                             "style.css"));

    Console.WriteLine($"The template path is: {outputPath}");
    var htmlTemplateText = await File.ReadAllTextAsync(htmlTemplatePath.FullName, ct);
    var output = await FolderParser.ParseInputFolderToTree(parseResult.GetValue(argument).FullName,
        parseResult.GetValue(argument).FullName);
    if (output == null)
        return;
    
    // Create a navigation string
    var navigation = NavigationBuilder.CreateNavigationFromFolderTree((output as FolderNode).Children);
    
    var htmlContentCreator = new HTMLContentCreator(options);
    var pages = htmlContentCreator.GenerateHtmlPages(outputPath.FullName, htmlTemplateText, navigation,
        (output as FolderNode).Children, markdownPipeline, sanitizer);
    await SitePublisher.WritePagesToOutputPath(pages);
    SitePublisher.CopyStyleSheetToOutputPath(styleSheetPath.FullName, outputPath.FullName);
    
    if (parseResult.GetValue(serve))
    {
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions
        {
            Args = args,
            WebRootPath = outputPath.FullName 
        });
        var app = builder.Build();
        app.UseDefaultFiles();
        app.UseStaticFiles();
        Console.WriteLine("Serving page on https://localhost:5000");
        await app.RunAsync("http://localhost:5000");
    }
});

return await command.Parse(args).InvokeAsync();