using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace MediaViewer.Core
{
    public sealed class ImageCatalog
    {
        private readonly List<string> paths = new List<string>();

        public IReadOnlyList<string> Paths => paths;

        public int Count => paths.Count;

        public int CurrentIndex { get; private set; } = -1;

        public string CurrentPath => CurrentIndex >= 0 && CurrentIndex < paths.Count
            ? paths[CurrentIndex]
            : string.Empty;

        public void ReplacePaths(IEnumerable<string?>? newPaths)
        {
            paths.Clear();
            CurrentIndex = -1;

            if (newPaths == null)
            {
                return;
            }

            paths.AddRange(
                newPaths
                    .Where(path => !string.IsNullOrWhiteSpace(path))
                    .Select(path => path!)
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .OrderBy(path => Path.GetFileName(path), NaturalPathComparer.Instance)
                    .ThenBy(path => path, StringComparer.OrdinalIgnoreCase));
        }

        public bool TryGetPath(int index, out string path)
        {
            if (index < 0 || index >= paths.Count)
            {
                path = string.Empty;
                return false;
            }

            path = paths[index];
            return true;
        }

        public bool TryGetAdjacentIndex(int direction, out int index)
        {
            index = CurrentIndex + direction;
            return direction != 0 && index >= 0 && index < paths.Count;
        }

        public bool TryCommitIndex(int index)
        {
            if (index < 0 || index >= paths.Count)
            {
                return false;
            }

            CurrentIndex = index;
            return true;
        }

        private sealed class NaturalPathComparer : IComparer<string>
        {
            public static readonly NaturalPathComparer Instance = new NaturalPathComparer();

            public int Compare(string? left, string? right)
            {
                if (ReferenceEquals(left, right))
                {
                    return 0;
                }

                if (left == null)
                {
                    return -1;
                }

                if (right == null)
                {
                    return 1;
                }

                int leftIndex = 0;
                int rightIndex = 0;

                while (leftIndex < left.Length && rightIndex < right.Length)
                {
                    char leftCharacter = left[leftIndex];
                    char rightCharacter = right[rightIndex];

                    if (char.IsDigit(leftCharacter) && char.IsDigit(rightCharacter))
                    {
                        int leftNumberStart = leftIndex;
                        int rightNumberStart = rightIndex;

                        while (leftIndex < left.Length && char.IsDigit(left[leftIndex]))
                        {
                            leftIndex++;
                        }

                        while (rightIndex < right.Length && char.IsDigit(right[rightIndex]))
                        {
                            rightIndex++;
                        }

                        string leftNumber = left.Substring(leftNumberStart, leftIndex - leftNumberStart).TrimStart('0');
                        string rightNumber = right.Substring(rightNumberStart, rightIndex - rightNumberStart).TrimStart('0');
                        leftNumber = leftNumber.Length == 0 ? "0" : leftNumber;
                        rightNumber = rightNumber.Length == 0 ? "0" : rightNumber;

                        int lengthComparison = leftNumber.Length.CompareTo(rightNumber.Length);
                        if (lengthComparison != 0)
                        {
                            return lengthComparison;
                        }

                        int numberComparison = string.Compare(leftNumber, rightNumber, StringComparison.Ordinal);
                        if (numberComparison != 0)
                        {
                            return numberComparison;
                        }

                        int digitCountComparison =
                            (leftIndex - leftNumberStart).CompareTo(rightIndex - rightNumberStart);
                        if (digitCountComparison != 0)
                        {
                            return digitCountComparison;
                        }

                        continue;
                    }

                    int characterComparison = char.ToUpperInvariant(leftCharacter)
                        .CompareTo(char.ToUpperInvariant(rightCharacter));
                    if (characterComparison != 0)
                    {
                        return characterComparison;
                    }

                    leftIndex++;
                    rightIndex++;
                }

                return left.Length.CompareTo(right.Length);
            }
        }
    }
}
