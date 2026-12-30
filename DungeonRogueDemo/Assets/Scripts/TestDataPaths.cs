using System.IO;

public static class TestDataPaths
{
    public const string DirectoryPath = @"D:\Github\Roguelike-Dungeon\DungeonRogueDemo";

    public static string GetFilePath(string fileName)
    {
        Directory.CreateDirectory(DirectoryPath);
        return Path.Combine(DirectoryPath, fileName);
    }
}
