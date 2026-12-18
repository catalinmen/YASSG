using System.Text;
using YASSG.Models;

namespace YASSG.TreeBuilder;

public static class NavigationBuilder
{
    public static string CreateNavigationFromFolderTree(List<Node> nodesToParse)
    {
        var navSb = new StringBuilder();
        navSb.Append("<header><nav><ul>");
        foreach (var node in nodesToParse)
        {
            switch (node.NodeType)
            {
                case NodeTypeEnum.FileNode:
                    navSb.Append($"<li><a href=\"/{string.Join('/', node.RelativePathArray)}.html\">{node.RelativePathArray[^1]}</a></li>");
                    break;
                case NodeTypeEnum.FolderNode:
                    navSb.Append($"<li><a href=\"/{string.Join('/', node.RelativePathArray)}.html\">{node.RelativePathArray[^1]}/</a></li>");
                    break;
            }
        }
        navSb.Append("</ul></nav></header>");
        return navSb.ToString();
    }
}