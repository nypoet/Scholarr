using System.Collections.Generic;
using System.IO;
using System.Linq;
using Scholarr.Core.Books;
using Scholarr.Core.MediaFiles.WorkImport.Identification;

namespace Scholarr.Core.Parser.Model
{
    public class LocalWorkVersion
    {
        public LocalWorkVersion()
        {
            LocalWorks = new List<LocalWork>();

            // A dummy distance, will be replaced
            Distance = new Distance();
            Distance.Add("book_id", 1.0);
        }

        public LocalWorkVersion(List<LocalWork> tracks)
        {
            LocalWorks = tracks;

            // A dummy distance, will be replaced
            Distance = new Distance();
            Distance.Add("book_id", 1.0);
        }

        public List<LocalWork> LocalWorks { get; set; }
        public int TrackCount => LocalWorks.Count;

        public Distance Distance { get; set; }
        public WorkVersion WorkVersion { get; set; }
        public List<LocalWork> ExistingTracks { get; set; }
        public bool NewDownload { get; set; }

        public void PopulateMatch(bool keepAllWorkVersions)
        {
            if (WorkVersion != null)
            {
                LocalWorks = LocalWorks.Concat(ExistingTracks).DistinctBy(x => x.Path).ToList();

                if (!keepAllWorkVersions)
                {
                    // Manually clone the version / work to avoid holding references to *every* version we have
                    // seen during the matching process
                    var workVersion = new WorkVersion();
                    workVersion.UseMetadataFrom(WorkVersion);
                    workVersion.UseDbFieldsFrom(WorkVersion);
                    workVersion.WorkFiles = WorkVersion.WorkFiles;

                    var fullWork = WorkVersion.Work.Value;

                    var work = new Work();
                    work.UseMetadataFrom(fullWork);
                    work.UseDbFieldsFrom(fullWork);
                    work.Researcher.Value.UseMetadataFrom(fullWork.Researcher.Value);
                    work.Researcher.Value.UseDbFieldsFrom(fullWork.Researcher.Value);
                    work.Researcher.Value.Metadata = fullWork.ResearcherMetadata.Value;
                    work.ResearcherMetadata = fullWork.ResearcherMetadata.Value;
                    work.WorkFiles = fullWork.WorkFiles;
                    work.Versions = new List<WorkVersion> { workVersion };

                    // A work found online has no collections
                    if (fullWork.CollectionLinks?.IsLoaded == true)
                    {
                        work.CollectionLinks = fullWork.CollectionLinks.Value.Select(l => new CollectionWorkLink
                        {
                            Work = work,
                            Collection = new Collection
                            {
                                ForeignCollectionId = l.Collection.Value.ForeignCollectionId,
                                Title = l.Collection.Value.Title,
                                Description = l.Collection.Value.Description,
                                Numbered = l.Collection.Value.Numbered,
                                WorkCount = l.Collection.Value.WorkCount,
                                PrimaryWorkCount = l.Collection.Value.PrimaryWorkCount
                            },
                            IsPrimary = l.IsPrimary,
                            Position = l.Position,
                            CollectionPosition = l.CollectionPosition
                        }).ToList();
                    }
                    else
                    {
                        work.CollectionLinks = fullWork.CollectionLinks;
                    }

                    workVersion.Work = work;

                    WorkVersion = workVersion;

                    foreach (var localTrack in LocalWorks)
                    {
                        localTrack.WorkVersion = workVersion;
                        localTrack.Work = work;
                        localTrack.Researcher = work.Researcher.Value;
                        localTrack.PartCount = LocalWorks.Count;
                    }
                }
                else
                {
                    foreach (var localTrack in LocalWorks)
                    {
                        localTrack.WorkVersion = WorkVersion;
                        localTrack.Work = WorkVersion.Work.Value;
                        localTrack.Researcher = WorkVersion.Work.Value.Researcher.Value;
                        localTrack.PartCount = LocalWorks.Count;
                    }
                }
            }
        }

        public override string ToString()
        {
            return "[" + string.Join(", ", LocalWorks.Select(x => Path.GetDirectoryName(x.Path)).Distinct()) + "]";
        }
    }
}
