using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

namespace AutoRoids.Test
{
    internal class clsRename
    {
        // Sorts filenames from the configured directory and writes their numbered order to a file.
        private static void Main()
        {
            string directoryPath = @"C:\YourDirectory"; // Directory containing the files
            string outputPath = @"C:\YourDirectory\sortedFiles.txt"; // Output file to save sorted filenames with index

            // Get all files in the directory
            string[] files = Directory.GetFiles(directoryPath);

            // Sort files using natural sort order
            List<string> sortedFiles = [.. files.OrderBy(f => f, new NaturalStringComparer())];

            // Save each filename with its index number
            using (StreamWriter writer = new StreamWriter(outputPath))
            {
                for (int i = 0; i < sortedFiles.Count; i++)
                {
                    string filename = Path.GetFileName(sortedFiles[i]);
                    writer.WriteLine($"{i + 1}: {filename}");
                }
            }

            Console.WriteLine("Files have been sorted and saved.");
        }
    }

    // Custom comparer for natural string sorting
    public partial class NaturalStringComparer : IComparer<string>
    {
        [GeneratedRegex(@"(\d+)|(\D+)")]
        private static partial Regex SegmentRegex();

        // Compares alternating digit and non-digit segments, ignoring text case.
        public int Compare(string x, string y)
        {
            // Use regular expressions to separate numbers from text
            Regex regex = SegmentRegex();
            MatchCollection xMatches = regex.Matches(x);
            MatchCollection yMatches = regex.Matches(y);

            for (int i = 0; i < Math.Min(xMatches.Count, yMatches.Count); i++)
            {
                // Compare text
                int textResult = string.Compare(xMatches[i].Value, yMatches[i].Value, StringComparison.OrdinalIgnoreCase);
                if (textResult != 0)
                    return textResult;

                // If texts are equal, compare numbers
                if (int.TryParse(xMatches[i].Value, out int xNum) && int.TryParse(yMatches[i].Value, out int yNum))
                {
                    int numberResult = xNum.CompareTo(yNum);
                    if (numberResult != 0)
                        return numberResult;
                }
            }

            // If one string is a prefix of the other, the shorter string is considered smaller
            return xMatches.Count.CompareTo(yMatches.Count);
        }
    }
}