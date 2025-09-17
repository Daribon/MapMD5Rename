using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace FileRenamer
{
    class Program
    {
        static void Main(string[] args)
        {
            string translationFile = "md5translate.trs";
            string rootDirectory = Directory.GetCurrentDirectory();

            try
            {
                // Read and parse the translation file
                var mappings = ParseTranslationFile(translationFile);

                // Process files in directories and subdirectories
                ProcessDirectory(rootDirectory, mappings);

                Console.WriteLine("File renaming completed successfully.");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error: {ex.Message}");
            }
        }

        static Dictionary<string, string> ParseTranslationFile(string translationFile)
        {
            var mappings = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            string currentDir = null;

            if (!File.Exists(translationFile))
                throw new FileNotFoundException($"Translation file '{translationFile}' not found.");

            foreach (var line in File.ReadAllLines(translationFile))
            {
                string trimmedLine = line.Trim();
                if (string.IsNullOrEmpty(trimmedLine))
                    continue;

                if (trimmedLine.StartsWith("dir:"))
                {
                    currentDir = trimmedLine.Substring(4).Trim();
                    continue;
                }

                if (currentDir == null)
                    continue;

                var parts = trimmedLine.Split(new[] { '\t' }, StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length != 2)
                {
                    Console.WriteLine($"Warning: Skipping invalid line in translation file: {trimmedLine}");
                    continue;
                }

                string originalPath = parts[0].Trim();
                string hashedFile = parts[1].Trim();

                // Validate file extensions match
                if (Path.GetExtension(originalPath).ToLower() != Path.GetExtension(hashedFile).ToLower())
                {
                    Console.WriteLine($"Warning: Extension mismatch for {originalPath} and {hashedFile}");
                    continue;
                }

                // Combine directory with original filename
                string fullOriginalPath = Path.Combine(currentDir, Path.GetFileName(originalPath));

                if (mappings.ContainsKey(hashedFile))
                {
                    Console.WriteLine($"Warning: Duplicate hash '{hashedFile}' found. Keeping first mapping.");
                    continue;
                }

                mappings[hashedFile] = fullOriginalPath;
            }

            return mappings;
        }

        static void ProcessDirectory(string directory, Dictionary<string, string> mappings)
        {
            try
            {
                // Process all files in the current directory
                foreach (var file in Directory.GetFiles(directory, "*.blp"))
                {
                    string fileName = Path.GetFileName(file);
                    if (mappings.TryGetValue(fileName, out string originalPath))
                    {
                        string destinationPath = Path.Combine(directory, originalPath);
                        string destinationDir = Path.GetDirectoryName(destinationPath);

                        try
                        {
                            // Ensure the destination directory exists
                            if (!Directory.Exists(destinationDir))
                                Directory.CreateDirectory(destinationDir);

                            // Check if destination file already exists
                            if (File.Exists(destinationPath))
                            {
                                Console.WriteLine($"Warning: Destination file '{destinationPath}' already exists. Skipping.");
                                continue;
                            }

                            File.Move(file, destinationPath);
                            Console.WriteLine($"Renamed '{file}' to '{destinationPath}'");
                        }
                        catch (IOException ex)
                        {
                            Console.WriteLine($"Error renaming '{file}' to '{destinationPath}': {ex.Message}");
                        }
                    }
                }

                // Recursively process subdirectories
                foreach (var subDir in Directory.GetDirectories(directory))
                {
                    ProcessDirectory(subDir, mappings);
                }
            }
            catch (UnauthorizedAccessException ex)
            {
                Console.WriteLine($"Error accessing directory '{directory}': {ex.Message}");
            }
            catch (IOException ex)
            {
                Console.WriteLine($"Error processing directory '{directory}': {ex.Message}");
            }
        }
    }
}