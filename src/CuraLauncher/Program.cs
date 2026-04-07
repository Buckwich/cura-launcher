using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

namespace CuraLauncher
{
    class Program
    {
        static int Main(string[] args)
        {
            try
            {
                // Search in Program Files and Program Files (x86)
                string[] searchPaths = new[]
                {
                    Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),
                    Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86)
                };

                string? latestCura = null;

                foreach (var path in searchPaths)
                {
                    // Find all folders matching "Ultimaker Cura *"
                    var dirs = Directory.GetDirectories(path, "Ultimaker Cura *");

                    // Parse versions numerically to pick the latest
                    var versionedDirs = dirs
                        .Select(d => new {
                            Path = d,
                            VersionString = Regex.Match(d, @"\d+(\.\d+)+").Value
                        })
                        .Where(x => !string.IsNullOrEmpty(x.VersionString))
                        .Select(x => new {
                            x.Path,
                            Version = Version.Parse(x.VersionString)
                        })
                        .OrderByDescending(x => x.Version)
                        .ToList();

                    if (versionedDirs.Any())
                    {
                        latestCura = versionedDirs.First().Path;
                        break;
                    }
                }

                if (latestCura == null)
                {
                    Console.WriteLine("No Cura installation found!");
                    Console.WriteLine("Press any key to exit...");
                    Console.ReadKey();
                    return 1;
                }

                // Detect executable dynamically (Cura.exe or Ultimaker-Cura.exe)
                var possibleExes = new[] { "Cura.exe", "Ultimaker-Cura.exe" };
                string? exePath = possibleExes
                    .Select(e => Path.Combine(latestCura, e))
                    .FirstOrDefault(File.Exists);

                if (exePath == null)
                {
                    // Fallback: search any exe in top folder containing "cura"
                    exePath = Directory.GetFiles(latestCura, "*.exe", SearchOption.TopDirectoryOnly)
                                       .FirstOrDefault(f => Path.GetFileName(f).ToLower().Contains("cura"));
                }

                if (exePath == null)
                {
                    Console.WriteLine($"No Cura executable found in {latestCura}");
                    Console.WriteLine("Press any key to exit...");
                    Console.ReadKey();
                    return 1;
                }

                var psi = new ProcessStartInfo
                {
                    FileName = exePath,
                    UseShellExecute = true,
                    Arguments = string.Join(" ", args.Select(Quote))
                };

                Process.Start(psi);
                return 0;
            }
            catch (Exception ex)
            {
                Console.WriteLine("Launcher error: " + ex);
                Console.WriteLine("Press any key to exit...");
                Console.ReadKey();
                return 1;
            }
        }

        static string Quote(string arg) => arg.Contains(' ') ? $"\"{arg}\"" : arg;
    }
}
