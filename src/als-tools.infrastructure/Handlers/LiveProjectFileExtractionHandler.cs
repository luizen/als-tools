using AlsTools.Core.Entities;
using AlsTools.Core.Enums;
using AlsTools.Core.Interfaces;
using AlsTools.Infrastructure.Extractors.Collections;

namespace AlsTools.Infrastructure.Handlers;

/// <summary>
/// The entry point, where basically everything begins...
/// </summary>
public class LiveProjectFileExtractionHandler : ILiveProjectFileExtractionHandler
{
    ILogger<LiveProjectFileExtractionHandler> logger;
    private readonly ILiveProjectsCollectionExtractor liveProjectExtractionHandler;
    private readonly ITracksCollectionExtractor trackExtractionHandler;
    private readonly IScenesCollectionExtractor sceneExtractionHandler;
    private readonly ILocatorsCollectionExtractor locatorExtractionHandler;

    public LiveProjectFileExtractionHandler(ILogger<LiveProjectFileExtractionHandler> logger,
        ILiveProjectsCollectionExtractor liveProjectExtractionHandler,
        ITracksCollectionExtractor trackExtractionHandler,
        IScenesCollectionExtractor sceneExtractionHandler,
        ILocatorsCollectionExtractor locatorExtractionHandler)
    {
        this.logger = logger;
        this.liveProjectExtractionHandler = liveProjectExtractionHandler;
        this.trackExtractionHandler = trackExtractionHandler;
        this.sceneExtractionHandler = sceneExtractionHandler;
        this.locatorExtractionHandler = locatorExtractionHandler;
    }

    public LiveProject ExtractProjectFromFile(string projectFileFullPath)
    {
        logger.LogDebug("=========================================================================");
        logger.LogDebug("Start: ExtractProjectFromFile. File: {@File}", projectFileFullPath);

        try
        {
            logger.LogTrace("Opening project file as read-only...");

            using var file = File.OpenRead(projectFileFullPath);
            // Live can also open projects saved as plain XML.
            bool isGzip = file.ReadByte() == 0x1f && file.ReadByte() == 0x8b;
            file.Position = 0;

            using var gzip = isGzip ? new GZipStream(file, CompressionMode.Decompress) : null;
            using var reader = new StreamReader((Stream?)gzip ?? file);

            logger.LogTrace("Creating XPathDocument...");
            var xPathDoc = new XPathDocument(reader);
            var nav = xPathDoc.CreateNavigator();

            logger.LogTrace("Calling the entry point: ExtractProject()...");
            return ExtractProject(Path.GetFileName(projectFileFullPath), projectFileFullPath, nav);
        }
        finally
        {
            logger.LogDebug("End: ExtractProjectFromFile. File: {@File}", projectFileFullPath);
        }


    }

    private LiveProject ExtractProject(string fileName, string fullPath, XPathNavigator nav)
    {
        logger.LogDebug("About to start extracting project data...");
        logger.LogDebug("Project file: {@ProjectFile}", fileName);
        logger.LogDebug("Project path: {@ProjectFullPath}", fullPath);

        // Extract project basic stuff from the project XML
        var project = liveProjectExtractionHandler.ExtractFromXml(nav).Single();
        project.Name = fileName;
        project.Path = fullPath;
        project.ProjectType = Path.GetExtension(fullPath).ToLower() == ".als" ? ProjectType.Set : ProjectType.Clip;

        // Extract the scenes
        project.Scenes = sceneExtractionHandler.ExtractFromXml(nav);

        // Extract the locators
        project.Locators = locatorExtractionHandler.ExtractFromXml(nav);

        // Extract all tracks
        project.Tracks = trackExtractionHandler.ExtractFromXml(nav);

        return project;
    }
}
