namespace AlsTools.Infrastructure.Extractors.Collections;

/// <summary>
/// Interface defining a collection extractor specific for Samples
/// </summary>
public interface ISamplesCollectionExtractor : ICollectionExtractor<string>
{
}

/// <summary>
/// Extracts the file paths of all samples referenced under a given XML node (usually a track).
/// </summary>
/// <remarks>
/// Live stores sample locations in a <c>SampleRef/FileRef</c> node, in one of two formats:
/// <list type="bullet">
///   <item>Live 11 and later: a single <c>Path/@Value</c> attribute holding the full path.</item>
///   <item>Live 8, 9 and 10: the file <c>Name/@Value</c>, plus the folders as a list of
///   <c>RelativePathElement/@Dir</c> nodes, either under <c>SearchHint/PathHint</c> (absolute location)
///   or under <c>RelativePath</c> (relative to the project, where an empty <c>Dir</c> means the parent folder).</item>
/// </list>
/// </remarks>
public class SamplesCollectionExtractor : ISamplesCollectionExtractor
{
    private readonly ILogger<SamplesCollectionExtractor> logger;

    public SamplesCollectionExtractor(ILogger<SamplesCollectionExtractor> logger)
    {
        this.logger = logger;
    }

    public IReadOnlyList<string> ExtractFromXml(XPathNavigator nav)
    {
        logger.LogDebug("----");
        logger.LogDebug("Extracting Samples from XML...");

        var fileRefsIterator = nav.Select(".//SampleRef/FileRef");
        var samples = new List<string>();

        foreach (XPathNavigator fileRefNode in fileRefsIterator)
        {
            var samplePath = GetSamplePath(fileRefNode);

            if (string.IsNullOrWhiteSpace(samplePath))
            {
                logger.LogDebug("Skipping a sample reference with no usable path information.");
                continue;
            }

            samples.Add(samplePath);
        }

        return samples;
    }

    private static string? GetSamplePath(XPathNavigator fileRefNode)
    {
        // Live 11+ format: the full path is stored directly
        var path = fileRefNode.SelectSingleNode("Path/@Value")?.Value;
        if (!string.IsNullOrWhiteSpace(path))
            return path;

        // Live 8-10 format: file name + folder elements
        var fileName = fileRefNode.SelectSingleNode("Name/@Value")?.Value;
        if (string.IsNullOrWhiteSpace(fileName))
            return null;

        // Prefer the absolute location hint
        var hintDirs = GetDirs(fileRefNode, "SearchHint/PathHint/RelativePathElement");
        if (hintDirs.Count > 0)
            return BuildAbsolutePath(hintDirs, fileName);

        // Fall back to the path relative to the project, where an empty Dir means "go up one level"
        var relativeDirs = GetDirs(fileRefNode, "RelativePath/RelativePathElement")
            .Select(dir => dir.Length == 0 ? ".." : dir)
            .ToList();

        return relativeDirs.Count > 0
            ? string.Join('/', relativeDirs.Append(fileName))
            : fileName;
    }

    private static List<string> GetDirs(XPathNavigator fileRefNode, string elementsExpression)
    {
        var dirs = new List<string>();

        foreach (XPathNavigator element in fileRefNode.Select(elementsExpression))
            dirs.Add(element.GetAttribute("Dir", string.Empty));

        return dirs;
    }

    private static string BuildAbsolutePath(IReadOnlyList<string> dirs, string fileName)
    {
        var joined = string.Join('/', dirs.Append(fileName));

        // Windows sets start with a drive (e.g. "C:"), so they must not get a leading slash
        var startsWithDrive = dirs[0].Length == 2 && dirs[0][1] == ':';

        return startsWithDrive ? joined : "/" + joined;
    }
}
