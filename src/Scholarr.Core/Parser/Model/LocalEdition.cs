using System.Collections.Generic;
using System.IO;
using System.Linq;
using Scholarr.Core.Books;
using Scholarr.Core.MediaFiles.WorkImport.Identification;

namespace Scholarr.Core.Parser.Model
{
    public class LocalEdition
    {
        public LocalEdition()
        {
            LocalWorks = new List<LocalWork>();

            // A dummy distance, will be replaced
            Distance = new Distance();
            Distance.Add("book_id", 1.0);
        }

        public LocalEdition(List<LocalWork> tracks)
        {
            LocalWorks = tracks;

            // A dummy distance, will be replaced
            Distance = new Distance();
            Distance.Add("book_id", 1.0);
        }

        public List<LocalWork> LocalWorks { get; set; }
        public int TrackCount => LocalWorks.Count;

        public Distance Distance { get; set; }
        public Edition Edition { get; set; }
        public List<LocalWork> ExistingTracks { get; set; }
        public bool NewDownload { get; set; }

        public void PopulateMatch(bool keepAllEditions)
        {
            if (Edition != null)
            {
                LocalWorks = LocalWorks.Concat(ExistingTracks).DistinctBy(x => x.Path).ToList();

                if (!keepAllEditions)
                {
                    // Manually clone the edition / work to avoid holding references to *every* edition we have
                    // seen during the matching process
                    var edition = new Edition();
                    edition.UseMetadataFrom(Edition);
                    edition.UseDbFieldsFrom(Edition);
                    edition.BookFiles = Edition.BookFiles;

                    var fullWork = Edition.Work.Value;

                    var work = new Work();
                    work.UseMetadataFrom(fullWork);
                    work.UseDbFieldsFrom(fullWork);
                    work.Researcher.Value.UseMetadataFrom(fullWork.Researcher.Value);
                    work.Researcher.Value.UseDbFieldsFrom(fullWork.Researcher.Value);
                    work.Researcher.Value.Metadata = fullWork.AuthorMetadata.Value;
                    work.AuthorMetadata = fullWork.AuthorMetadata.Value;
                    work.BookFiles = fullWork.BookFiles;
                    work.Editions = new List<Edition> { edition };

                    if (fullWork.SeriesLinks.IsLoaded)
                    {
                        work.SeriesLinks = fullWork.SeriesLinks.Value.Select(l => new SeriesWorkLink
                        {
                            Work = work,
                            Series = new Series
                            {
                                ForeignSeriesId = l.Series.Value.ForeignSeriesId,
                                Title = l.Series.Value.Title,
                                Description = l.Series.Value.Description,
                                Numbered = l.Series.Value.Numbered,
                                WorkCount = l.Series.Value.WorkCount,
                                PrimaryWorkCount = l.Series.Value.PrimaryWorkCount
                            },
                            IsPrimary = l.IsPrimary,
                            Position = l.Position,
                            SeriesPosition = l.SeriesPosition
                        }).ToList();
                    }
                    else
                    {
                        work.SeriesLinks = fullWork.SeriesLinks;
                    }

                    edition.Work = work;

                    Edition = edition;

                    foreach (var localTrack in LocalWorks)
                    {
                        localTrack.Edition = edition;
                        localTrack.Work = work;
                        localTrack.Researcher = work.Researcher.Value;
                        localTrack.PartCount = LocalWorks.Count;
                    }
                }
                else
                {
                    foreach (var localTrack in LocalWorks)
                    {
                        localTrack.Edition = Edition;
                        localTrack.Work = Edition.Work.Value;
                        localTrack.Researcher = Edition.Work.Value.Researcher.Value;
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
