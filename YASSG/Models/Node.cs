namespace YASSG.Models;

public class Node
{
    public NodeTypeEnum NodeType { get; set; }
    public required string Name { get; set; }
    public string[] FullPathArray { get; set; } = [];
    public string[] RelativePathArray { get; set; } = [];
}