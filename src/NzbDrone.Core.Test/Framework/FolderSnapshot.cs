using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace NzbDrone.Core.Test.Framework
{
    public static class FolderSnapshot
    {
        // Each folder, and each file with its last write time and its bytes: two equal snapshots mean that nothing
        // was added, removed, moved or written.
        public static List<string> Take(string folder)
        {
            return new DirectoryInfo(folder)
                .EnumerateFileSystemInfos("*", SearchOption.AllDirectories)
                .Select(entry => $"{Path.GetRelativePath(folder, entry.FullName)} {Describe(entry)}")
                .Order(StringComparer.Ordinal)
                .ToList();
        }

        private static string Describe(FileSystemInfo entry)
        {
            return entry is FileInfo file
                ? $"{file.LastWriteTimeUtc:O} {Convert.ToHexString(File.ReadAllBytes(file.FullName))}"
                : "folder";
        }
    }
}
