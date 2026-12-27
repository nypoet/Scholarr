using System;
using System.Collections.Generic;
using System.Linq;
using Scholarr.Core.Configuration;
using Scholarr.Core.Indexers;
using Scholarr.Core.Parser.Model;
using Scholarr.Core.Profiles.Delay;
using Scholarr.Core.Qualities;

namespace Scholarr.Core.DecisionEngine
{
    public class DownloadDecisionComparer : IComparer<DownloadDecision>
    {
        private readonly IConfigService _configService;
        private readonly IDelayProfileService _delayProfileService;

        public delegate int CompareDelegate(DownloadDecision x, DownloadDecision y);
        public delegate int CompareDelegate<TSubject, TValue>(DownloadDecision x, DownloadDecision y);

        public DownloadDecisionComparer(IConfigService configService, IDelayProfileService delayProfileService)
        {
            _configService = configService;
            _delayProfileService = delayProfileService;
        }

        public int Compare(DownloadDecision x, DownloadDecision y)
        {
            var comparers = new List<CompareDelegate>
            {
                CompareQuality,
                CompareCustomFormatScore,
                CompareProtocol,
                CompareIndexerPriority,
                ComparePeersIfTorrent,
                CompareWorkCount,
                CompareAgeIfUsenet,
                CompareSize
            };

            return comparers.Select(comparer => comparer(x, y)).FirstOrDefault(result => result != 0);
        }

        private int CompareBy<TSubject, TValue>(TSubject left, TSubject right, Func<TSubject, TValue> funcValue)
            where TValue : IComparable<TValue>
        {
            var leftValue = funcValue(left);
            var rightValue = funcValue(right);

            return leftValue.CompareTo(rightValue);
        }

        private int CompareByReverse<TSubject, TValue>(TSubject left, TSubject right, Func<TSubject, TValue> funcValue)
            where TValue : IComparable<TValue>
        {
            return CompareBy(left, right, funcValue) * -1;
        }

        private int CompareAll(params int[] comparers)
        {
            return comparers.Select(comparer => comparer).FirstOrDefault(result => result != 0);
        }

        private int CompareIndexerPriority(DownloadDecision x, DownloadDecision y)
        {
            return CompareByReverse(x.RemoteWork.Release, y.RemoteWork.Release, release => release.IndexerPriority);
        }

        private int CompareQuality(DownloadDecision x, DownloadDecision y)
        {
            // Without preferring propers, a newer arXiv version still wins (#52)
            if (_configService.DownloadPropersAndRepacks == ProperDownloadTypes.DoNotPrefer)
            {
                return CompareAll(CompareBy(x.RemoteWork, y.RemoteWork, remoteWork => remoteWork.Researcher.QualityProfile.Value.GetIndex(remoteWork.ParsedBookInfo.Quality.Quality)),
                               CompareBy(x.RemoteWork, y.RemoteWork, remoteWork => remoteWork.ParsedBookInfo.Quality.IsArxivVersion() ? remoteWork.ParsedBookInfo.Quality.Revision.Version : 0));
            }

            return CompareAll(CompareBy(x.RemoteWork, y.RemoteWork, remoteWork => remoteWork.Researcher.QualityProfile.Value.GetIndex(remoteWork.ParsedBookInfo.Quality.Quality)),
                           CompareBy(x.RemoteWork, y.RemoteWork, remoteWork => remoteWork.ParsedBookInfo.Quality.Revision));
        }

        private int CompareCustomFormatScore(DownloadDecision x, DownloadDecision y)
        {
            return CompareBy(x.RemoteWork, y.RemoteWork, remoteWork => remoteWork.CustomFormatScore);
        }

        private int CompareProtocol(DownloadDecision x, DownloadDecision y)
        {
            var result = CompareBy(x.RemoteWork, y.RemoteWork, remoteWork =>
            {
                var delayProfile = _delayProfileService.BestForTags(remoteWork.Researcher.Tags);
                var downloadProtocol = remoteWork.Release.DownloadProtocol;
                return downloadProtocol == delayProfile.PreferredProtocol;
            });

            return result;
        }

        private int CompareWorkCount(DownloadDecision x, DownloadDecision y)
        {
            var discographyCompare = CompareBy(x.RemoteWork,
                y.RemoteWork,
                remoteWork => remoteWork.ParsedBookInfo.Discography);

            if (discographyCompare != 0)
            {
                return discographyCompare;
            }

            return CompareByReverse(x.RemoteWork, y.RemoteWork, remoteWork => remoteWork.Books.Count);
        }

        private int ComparePeersIfTorrent(DownloadDecision x, DownloadDecision y)
        {
            // Different protocols should get caught when checking the preferred protocol,
            // since we're dealing with the same series in our comparisions
            if (x.RemoteWork.Release.DownloadProtocol != DownloadProtocol.Torrent ||
                y.RemoteWork.Release.DownloadProtocol != DownloadProtocol.Torrent)
            {
                return 0;
            }

            return CompareAll(
                CompareBy(x.RemoteWork, y.RemoteWork, remoteWork =>
                {
                    var seeders = TorrentInfo.GetSeeders(remoteWork.Release);

                    return seeders.HasValue && seeders.Value > 0 ? Math.Round(Math.Log10(seeders.Value)) : 0;
                }),
                CompareBy(x.RemoteWork, y.RemoteWork, remoteWork =>
                {
                    var peers = TorrentInfo.GetPeers(remoteWork.Release);

                    return peers.HasValue && peers.Value > 0 ? Math.Round(Math.Log10(peers.Value)) : 0;
                }));
        }

        private int CompareAgeIfUsenet(DownloadDecision x, DownloadDecision y)
        {
            if (x.RemoteWork.Release.DownloadProtocol != DownloadProtocol.Usenet ||
                y.RemoteWork.Release.DownloadProtocol != DownloadProtocol.Usenet)
            {
                return 0;
            }

            return CompareBy(x.RemoteWork, y.RemoteWork, remoteWork =>
            {
                var ageHours = remoteWork.Release.AgeHours;
                var age = remoteWork.Release.Age;

                if (ageHours < 1)
                {
                    return 1000;
                }

                if (ageHours <= 24)
                {
                    return 100;
                }

                if (age <= 7)
                {
                    return 10;
                }

                return 1;
            });
        }

        private int CompareSize(DownloadDecision x, DownloadDecision y)
        {
            // TODO: Is smaller better? Smaller for usenet could mean no par2 files.
            return CompareBy(x.RemoteWork, y.RemoteWork, remoteWork => remoteWork.Release.Size.Round(200.Megabytes()));
        }
    }
}
