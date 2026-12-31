namespace NzbDrone.Core.Platforms;

// Reads as "[folder] is [Relationship] [Name] [Path]"
public record PlatformFolderConflict(string Relationship, string Name, string Path);
