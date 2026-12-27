using System;
using System.Collections.Generic;
using System.Linq;
using Scholarr.Core.Books;
using Scholarr.Core.CustomFormats;
using Scholarr.Core.Download.Clients;

namespace Scholarr.Core.Parser.Model
{
    public class RemoteWork
    {
        public ReleaseInfo Release { get; set; }
        public ParsedWorkInfo ParsedBookInfo { get; set; }
        public Researcher Researcher { get; set; }
        public List<Work> Books { get; set; }
        public bool DownloadAllowed { get; set; }
        public TorrentSeedConfiguration SeedConfiguration { get; set; }
        public List<CustomFormat> CustomFormats { get; set; }
        public int CustomFormatScore { get; set; }
        public ReleaseSourceType ReleaseSource { get; set; }

        public RemoteWork()
        {
            Books = new List<Work>();
            CustomFormats = new List<CustomFormat>();
        }

        public bool IsRecentWork()
        {
            return Books.Any(e => e.ReleaseDate >= DateTime.UtcNow.Date.AddDays(-14));
        }

        public override string ToString()
        {
            return Release.Title;
        }
    }

    public enum ReleaseSourceType
    {
        Unknown = 0,
        Rss = 1,
        Search = 2,
        UserInvokedSearch = 3,
        InteractiveSearch = 4,
        ReleasePush = 5
    }
}
