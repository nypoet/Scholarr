using System.Collections.Generic;
using System.Linq;
using NLog;
using Scholarr.Core.Datastore;
using Scholarr.Core.Messaging.Events;

namespace Scholarr.Core.Books
{
    public interface IResearcherMetadataRepository : IBasicRepository<ResearcherMetadata>
    {
        List<ResearcherMetadata> FindById(List<string> foreignIds);
        bool UpsertMany(List<ResearcherMetadata> data);
    }

    public class ResearcherMetadataRepository : BasicRepository<ResearcherMetadata>, IResearcherMetadataRepository
    {
        private readonly Logger _logger;

        public ResearcherMetadataRepository(IMainDatabase database, IEventAggregator eventAggregator, Logger logger)
            : base(database, eventAggregator)
        {
            _logger = logger;
        }

        public List<ResearcherMetadata> FindById(List<string> foreignIds)
        {
            return Query(x => Enumerable.Contains(foreignIds, x.ForeignResearcherId));
        }

        public bool UpsertMany(List<ResearcherMetadata> data)
        {
            var existingMetadata = FindById(data.Select(x => x.ForeignResearcherId).ToList());
            var updateMetadataList = new List<ResearcherMetadata>();
            var addMetadataList = new List<ResearcherMetadata>();
            var upToDateMetadataCount = 0;

            foreach (var meta in data)
            {
                var existing = existingMetadata.SingleOrDefault(x => x.ForeignResearcherId == meta.ForeignResearcherId);
                if (existing != null)
                {
                    // populate Id in remote data
                    meta.UseDbFieldsFrom(existing);
                    meta.KeepRecordDetailsFrom(existing);

                    // responses vary, so try adding remote to what we have
                    if (!meta.Equals(existing))
                    {
                        updateMetadataList.Add(meta);
                    }
                    else
                    {
                        upToDateMetadataCount++;
                    }
                }
                else
                {
                    addMetadataList.Add(meta);
                }
            }

            UpdateMany(updateMetadataList);
            InsertMany(addMetadataList);

            _logger.Debug($"{upToDateMetadataCount} researcher metadata up to date; Updating {updateMetadataList.Count}, Adding {addMetadataList.Count} researcher metadata entries.");

            return updateMetadataList.Count > 0 || addMetadataList.Count > 0;
        }
    }
}
