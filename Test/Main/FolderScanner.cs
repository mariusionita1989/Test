using System.Collections.Frozen;
using System.Runtime.CompilerServices;

namespace Test.Main
{
    public static class FolderScanner
    {
        private static readonly EnumerationOptions Options = new()
        {
            RecurseSubdirectories = true,
            IgnoreInaccessible = true,
            AttributesToSkip = FileAttributes.None,
            MatchCasing = MatchCasing.CaseInsensitive
        };

        [MethodImpl(MethodImplOptions.AggressiveOptimization)]
        public static IEnumerable<string> ScanFiles(string rootPath, ReadOnlySpan<string> extensions)
        {
            ArgumentException.ThrowIfNullOrEmpty(rootPath);
            if (!Directory.Exists(rootPath))
                throw new DirectoryNotFoundException(rootPath);

            if (extensions.Length == 0)
                return Directory.EnumerateFiles(rootPath, "*", Options);

            var set = BuildExtensionSet(extensions);
            return ScanFilesFiltered(rootPath, set);
        }

        [MethodImpl(MethodImplOptions.AggressiveOptimization)]
        private static IEnumerable<string> ScanFilesFiltered(string rootPath, FrozenSet<string> extensionSet)
        {
            foreach (var file in Directory.EnumerateFiles(rootPath, "*", Options))
            {
                if (HasAllowedExtension(file.AsSpan(), extensionSet))
                    yield return file;
            }
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static FrozenSet<string> BuildExtensionSet(ReadOnlySpan<string> extensions)
        {
            var builder = new HashSet<string>(extensions.Length, StringComparer.OrdinalIgnoreCase);

            foreach (var ext in extensions)
            {
                if (!string.IsNullOrEmpty(ext))
                    builder.Add(ext.TrimStart('.'));
            }

            return builder.ToFrozenSet(StringComparer.OrdinalIgnoreCase);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static bool HasAllowedExtension(ReadOnlySpan<char> path, FrozenSet<string> allowed)
        {
            int dot = path.LastIndexOf('.');
            if ((uint)dot >= (uint)(path.Length - 1))
                return false;

            return allowed.Contains(path[(dot + 1)..].ToString());
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static void PrintFiles(string rootPath, ReadOnlySpan<string> extensions)
        {
            foreach (var file in ScanFiles(rootPath, extensions))
                Console.WriteLine(file);
        }
    }
}
