using System;
using System.IO;
using System.Linq;
using System.Reflection;

using Microsoft.Extensions.Logging;

using TagLib;


// ID3Minimiser - Simplify ID3 metadata in MP3 audio files to maximise compatibility with audio players 
// (c) Andrew Johnson | andy@andyjohnson.uk
// https://github.com/andyjohnson0/ID3Minimiser
// Licenced under the MIT Licence - see LICENSE.MD and README.md in the project root for details


namespace uk.andyjohnson.ID3Minimiser.App
{
    /// <summary>
    /// Simplify MP3 metadata
    /// </summary>
    internal class Program
    {
        /// <summary>
        /// Main function
        /// </summary>
        /// <param name="args">Command-line arguments</param>
        static void Main(string[] args)
        {
            var dir = args.FirstOrDefault(a => !a.StartsWith("-"));
            var helpFlag = args.Any(a => a == "-h" || a == "/h" || a == "-help" || a == "/help");
            var verboseFlag = args.Any(a => a == "-v" || a == "/v" || a == "-verbose" || a == "/verbose");
            var quietFlag = args.Any(a => a == "-q" || a == "/q" || a == "-quiet" || a == "/quiet");

            if (dir == null || helpFlag || (verboseFlag && quietFlag))
            {
                ShowHelp();
                return;
            }

            //
            using var loggerFactory = LoggerFactory.Create(builder =>
            {
                builder.ClearProviders();
                builder.AddConsole();
                builder.SetMinimumLevel(quietFlag ? LogLevel.None : verboseFlag ? LogLevel.Debug : LogLevel.Information);
            });
            var logger = loggerFactory.CreateLogger<Program>();

            //
            var di = new DirectoryInfo(dir);
            if (di.Exists)
            {
                if (!quietFlag)
                {
                    Console.WriteLine($"Do you wish to make permanent changes to the metadata in all mp3 files in and below {di.FullName} ?");
                    Console.WriteLine("This cannot be undone. Use this tool with caution and only on a copy of your files.");
                    Console.WriteLine("Proceed (y/n)?");
                    if (Console.ReadLine()?.ToLower() != "y")
                    {
                        return;
                    }
                }
            }
            else
            {
                logger.LogError("Directory does not exist: {directoryPath}", args[0]);
                return;
            }

            //
            ProcessDir(di, logger);
            logger.LogDebug("Done");
        }


        /// <summary>
        /// Display help/usage information.
        /// </summary>
        private static void ShowHelp()
        {
            var assembly = Assembly.GetEntryAssembly() ?? Assembly.GetExecutingAssembly();
            var assemblyName = assembly?.GetName();
            var appVersion = assembly?.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion ?? assemblyName?.Version?.ToString() ?? "(unknown)";

            Console.WriteLine($"ID3Minimiser v{appVersion}");
            Console.WriteLine();
            Console.WriteLine("Usage:");
            Console.WriteLine("      id3min [-h] [-v] [-q] <directory path>");
            Console.WriteLine();
            Console.WriteLine("-h    Display this help");
            Console.WriteLine("-v    Verbose output");
            Console.WriteLine("-q    Quiet, no output, no confirmation");
            Console.WriteLine();
            Console.WriteLine("Examples:");
            Console.WriteLine("      id3min d:\\MyMusic");
            Console.WriteLine("      id3min -v e:\\");
        }


        /// <summary>
        /// Process the supplied directory, and all sub-directories
        /// </summary>
        /// <param name="di">Directory</param>
        /// <param name="logger">Logger</param>
        private static void ProcessDir(DirectoryInfo di, ILogger logger)
        {
            ArgumentNullException.ThrowIfNull(di);
            ArgumentNullException.ThrowIfNull(logger);

            MinimiseDir(di, logger);

            foreach(var subDi in di.GetDirectories())
            {
                ProcessDir(subDi, logger);
            }
        }


        /// <summary>
        /// Process the supplied directory, editing all mp3 in and below it.
        /// </summary>
        /// <param name="di">Directory</param>
        /// <param name="logger">Logger</param>
        public static void MinimiseDir(DirectoryInfo di, ILogger logger)
        {
            ArgumentNullException.ThrowIfNull(di);
            ArgumentNullException.ThrowIfNull(logger);

            var mp3Files = di.GetFiles("*.mp3").Select(f => TagLib.File.Create(f.FullName)).ToList();
            var mp3AlbumFiles = mp3Files.GroupBy(f => f.Tag.Album).ToList();

            foreach (var albumKvp in mp3AlbumFiles)
            {
                var albumName = albumKvp.Key;
                var albumMp3Files = albumKvp.OrderBy(f => f.Tag.Disc).ThenBy(f => f.Tag.Track).ToList();
                logger.LogInformation("Processing album: {AlbumName} with {FileCount} files in {dir}", albumName, albumMp3Files.Count, di.FullName);

                var trackFmt = new string('0', Math.Max(2, albumMp3Files.Count.ToString().Length));
                for (int i = 0; i < albumMp3Files.Count; i++)
                {
                    var mp3File = albumMp3Files[i];
                    try
                    {

                        //
                        mp3File.Tag.Track = (uint)i + 1;
                        mp3File.Tag.TrackCount = (uint)albumMp3Files.Count;
                        mp3File.Tag.Disc = 0;
                        mp3File.Tag.DiscCount = 0;
                        if (mp3File.Tag.AlbumArtists?.Length > 1)
                        {
                            logger.LogDebug("Simplified {artistCount} artists to {artist}", mp3File.Tag.AlbumArtists.Length, mp3File.Tag.AlbumArtists[0]);
                            mp3File.Tag.AlbumArtists = new string[] { mp3File.Tag.AlbumArtists[0] };
                        }
                        else if (mp3File.Tag.Performers?.Length > 1)
                        {
                            logger.LogDebug("Simplified {performerCount} performers to {performer}", mp3File.Tag.Performers.Length, mp3File.Tag.Performers[0]);
                            mp3File.Tag.Performers = new string[] { mp3File.Tag.Performers[0] };
                        }
                        if (mp3File.Tag.Genres?.Length > 1)
                        {
                            logger.LogDebug("Simplified {genreCount} genres to {genre}", mp3File.Tag.Genres.Length, mp3File.Tag.Genres[0]);
                            mp3File.Tag.Genres = new string[] { mp3File.Tag.Genres[0] };
                        }
                        if (mp3File.Tag.Pictures?.Length > 0)
                        {
                            logger.LogDebug("Removed {picCount} pictures", mp3File.Tag.Pictures.Length);
                            mp3File.Tag.Pictures = Array.Empty<IPicture>();
                        }
                        if ((mp3File.Tag.TagTypes & TagTypes.Id3v1) == TagTypes.Id3v1)
                        {
                            logger.LogDebug("Removed Id3v1 tags");
                            mp3File.RemoveTags(TagTypes.Id3v1);
                        }

                        // Save changes
                        mp3File.Save();
                        logger.LogDebug("Saved");

                        // Rename
                        var illegalChars = "/\\?%*:|\"<>".ToCharArray();
                        var currentFileName = Path.GetFileName(mp3File.FileAbstraction.Name);
                        var newFileName = $"{mp3File.Tag.Track.ToString(trackFmt)} {mp3File.Tag.Title}.mp3";
                        if (illegalChars.Any(c => newFileName.Contains(c)))
                        {
                            foreach (var ch in illegalChars)
                            {
                                newFileName = newFileName.Replace(ch, '_');
                            }
                        }
                        if (newFileName != currentFileName)
                        {
                            logger.LogDebug("Renamed {CurrentFileName} to {NewFileName}", currentFileName, newFileName);
                            System.IO.File.Move(Path.Combine(di.FullName, currentFileName), Path.Combine(di.FullName, newFileName));
                        }
                    }
                    catch (Exception ex)
                    {
                        logger.LogError(ex, "Error processing file: {FileName}", mp3File.FileAbstraction.Name);
                    }
                }
            }
        }

    }
}
