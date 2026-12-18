using System.Reflection.Metadata.Ecma335;
using YASSG.Models;

namespace YASSG.TreeBuilder;

/// <summary>
/// Class that handles parsing a given folder path into a Node tree structure.
/// </summary>
public static class FolderParser
{
    public static async Task<Node?> ParseInputFolderToTree(string root, string pathToParse)
    {
        if (string.Equals(Path.GetFileNameWithoutExtension(pathToParse), "public"))
            return null;
        
        var fileAttributes = File.GetAttributes(pathToParse);
        var relativePathArray = Path.GetRelativePath(root, pathToParse)
            .Split(Path.DirectorySeparatorChar);
        relativePathArray[^1] = Path.GetFileNameWithoutExtension(relativePathArray[^1]);
        if ((fileAttributes & FileAttributes.Directory) == 0)
        {
            var fileNode = new FileNode
            {
                NodeType = NodeTypeEnum.FileNode,
                Name = Path.GetFileNameWithoutExtension(pathToParse),
                FullPathArray = root.Split(Path.DirectorySeparatorChar),
                RelativePathArray = relativePathArray,
                Content = await File.ReadAllTextAsync(pathToParse)
            };
            
            return fileNode;
        }

        var folderNode = new FolderNode
        {
            NodeType = NodeTypeEnum.FolderNode,
            Children = [],
            Name = Path.GetFileNameWithoutExtension(pathToParse),
            FullPathArray = root.Split(Path.DirectorySeparatorChar),
            RelativePathArray = relativePathArray
        };
        var childEntries = Directory.GetFileSystemEntries(pathToParse);
        foreach (var child in childEntries)
        {
            var outputNode = await ParseInputFolderToTree(root, child);
            if (outputNode != null)
                folderNode.Children.Add(outputNode);
        }

        return folderNode;
    }
}