using System.Collections.Generic;
using Scholarr.Core.Books;
using Scholarr.Core.Datastore;
using Scholarr.Core.Messaging.Events;

namespace Scholarr.Core.Blocklisting
{
    public interface IBlocklistRepository : IBasicRepository<Blocklist>
    {
        List<Blocklist> BlocklistedByTitle(int researcherId, string sourceTitle);
        List<Blocklist> BlocklistedByTorrentInfoHash(int researcherId, string torrentInfoHash);
        List<Blocklist> BlocklistedByResearcher(int researcherId);
    }

    public class BlocklistRepository : BasicRepository<Blocklist>, IBlocklistRepository
    {
        public BlocklistRepository(IMainDatabase database, IEventAggregator eventAggregator)
            : base(database, eventAggregator)
        {
        }

        public List<Blocklist> BlocklistedByTitle(int researcherId, string sourceTitle)
        {
            return Query(e => e.ResearcherId == researcherId && e.SourceTitle.Contains(sourceTitle));
        }

        public List<Blocklist> BlocklistedByTorrentInfoHash(int researcherId, string torrentInfoHash)
        {
            return Query(e => e.ResearcherId == researcherId && e.TorrentInfoHash.Contains(torrentInfoHash));
        }

        public List<Blocklist> BlocklistedByResearcher(int researcherId)
        {
            return Query(b => b.ResearcherId == researcherId);
        }

        protected override SqlBuilder PagedBuilder() => new SqlBuilder(_database.DatabaseType)
            .Join<Blocklist, Researcher>((b, m) => b.ResearcherId == m.Id)
            .Join<Researcher, ResearcherMetadata>((l, r) => l.ResearcherMetadataId == r.Id);
        protected override IEnumerable<Blocklist> PagedQuery(SqlBuilder builder) => _database.QueryJoined<Blocklist, Researcher, ResearcherMetadata>(builder,
            (bl, researcher, metadata) =>
                    {
                        researcher.Metadata = metadata;
                        bl.Researcher = researcher;
                        return bl;
                    });
    }
}
