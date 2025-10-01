using System;
using System.IO;
using System.IO.Compression;

namespace EditMizApp.Services
{
    /// <summary>
    /// Service for handling zip/unzip operations on mission files
    /// </summary>
    public static class ZipService
    {
        /// <summary>
        /// Extracts a mission file (.miz) to a temporary directory
        /// </summary>
        /// <param name="missionFilePath">Path to the .miz file</param>
        /// <returns>Path to the extracted directory</returns>
        public static string ExtractMissionFile(string missionFilePath)
        {
            if (!File.Exists(missionFilePath))
                throw new FileNotFoundException($"Mission file not found: {missionFilePath}");

            if (!missionFilePath.EndsWith(".miz", StringComparison.OrdinalIgnoreCase))
                throw new ArgumentException("File must have .miz extension", nameof(missionFilePath));

            string tempDirectory = Path.Combine(Path.GetTempPath(), "EditMizApp", Guid.NewGuid().ToString());
            
            try
            {
                Directory.CreateDirectory(tempDirectory);
                ZipFile.ExtractToDirectory(missionFilePath, tempDirectory);
                return tempDirectory;
            }
            catch (Exception ex)
            {
                // Clean up on failure
                if (Directory.Exists(tempDirectory))
                {
                    try
                    {
                        Directory.Delete(tempDirectory, true);
                    }
                    catch
                    {
                        // Ignore cleanup errors
                    }
                }
                throw new InvalidOperationException($"Failed to extract mission file: {ex.Message}", ex);
            }
        }

        /// <summary>
        /// Creates a mission file (.miz) from an extracted directory
        /// </summary>
        /// <param name="extractedDirectory">Path to the extracted directory</param>
        /// <param name="outputPath">Path where the new .miz file should be created</param>
        public static void CreateMissionFile(string extractedDirectory, string outputPath)
        {
            if (!Directory.Exists(extractedDirectory))
                throw new DirectoryNotFoundException($"Extracted directory not found: {extractedDirectory}");

            // Ensure output directory exists
            string outputDirectory = Path.GetDirectoryName(outputPath);
            if (!string.IsNullOrEmpty(outputDirectory) && !Directory.Exists(outputDirectory))
            {
                Directory.CreateDirectory(outputDirectory);
            }

            try
            {
                // Remove existing file if it exists
                if (File.Exists(outputPath))
                {
                    File.Delete(outputPath);
                }

                ZipFile.CreateFromDirectory(extractedDirectory, outputPath);
            }
            catch (Exception ex)
            {
                throw new InvalidOperationException($"Failed to create mission file: {ex.Message}", ex);
            }
        }

        /// <summary>
        /// Cleans up a temporary extracted directory
        /// </summary>
        /// <param name="extractedDirectory">Path to the directory to clean up</param>
        public static void CleanupTempDirectory(string extractedDirectory)
        {
            if (string.IsNullOrEmpty(extractedDirectory) || !Directory.Exists(extractedDirectory))
                return;

            try
            {
                // Only delete if it's in our temp directory to prevent accidental deletion
                if (extractedDirectory.Contains(Path.Combine(Path.GetTempPath(), "EditMizApp")))
                {
                    Directory.Delete(extractedDirectory, true);
                }
            }
            catch (Exception ex)
            {
                // Log the error but don't throw - cleanup failures shouldn't crash the app
                System.Diagnostics.Debug.WriteLine($"Failed to cleanup temp directory: {ex.Message}");
            }
        }

        /// <summary>
        /// Gets the mission file path within an extracted directory
        /// </summary>
        /// <param name="extractedDirectory">Path to the extracted directory</param>
        /// <returns>Path to the mission file</returns>
        public static string GetMissionFilePath(string extractedDirectory)
        {
            string missionFile = Path.Combine(extractedDirectory, "mission");
            if (File.Exists(missionFile))
                return missionFile;

            throw new FileNotFoundException($"Mission file not found in extracted directory: {extractedDirectory}");
        }

        /// <summary>
        /// Gets the options file path within an extracted directory
        /// </summary>
        /// <param name="extractedDirectory">Path to the extracted directory</param>
        /// <returns>Path to the options file</returns>
        public static string GetOptionsFilePath(string extractedDirectory)
        {
            string optionsFile = Path.Combine(extractedDirectory, "options");
            if (File.Exists(optionsFile))
                return optionsFile;

            // Options file might not exist in all missions
            return null;
        }

        /// <summary>
        /// Gets the dictionary file path within an extracted directory
        /// </summary>
        /// <param name="extractedDirectory">Path to the extracted directory</param>
        /// <returns>Path to the dictionary file</returns>
        public static string GetDictionaryFilePath(string extractedDirectory)
        {
            // Dictionary file is located in l10n/DEFAULT/dictionary
            string dictionaryFile = Path.Combine(extractedDirectory, "l10n", "DEFAULT", "dictionary");
            if (File.Exists(dictionaryFile))
                return dictionaryFile;

            // Dictionary file might not exist in all missions
            return null;
        }
    }
}
