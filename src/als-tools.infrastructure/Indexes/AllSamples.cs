using AlsTools.Core.Entities;
using AlsTools.Core.ValueObjects.ResultSets;
using Raven.Client.Documents.Indexes;

namespace AlsTools.Infrastructure.Indexes;

/// <summary>
/// All distinct sample paths used across all projects.
/// </summary>
/// <remarks>
/// This must be a map-reduce index: querying a map-only index returns the source
/// <see cref="LiveProject"/> documents instead of the mapped results, which would leave
/// <see cref="StringItemResult.Value"/> empty.
/// </remarks>
public class AllSamples : AbstractIndexCreationTask<LiveProject, StringItemResult>
{
    public AllSamples()
    {
        Map = projects => from project in projects
                          from track in project.Tracks
                          from sample in track.Samples
                          where !string.IsNullOrEmpty(sample)
                          select new StringItemResult { Value = sample };

        Reduce = results => from result in results
                            group result by result.Value into g
                            select new StringItemResult { Value = g.Key };
    }
}
