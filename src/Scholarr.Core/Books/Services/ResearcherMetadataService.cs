using System.Collections.Generic;

namespace Scholarr.Core.Books
{
    public interface IResearcherMetadataService
    {
        bool Upsert(ResearcherMetadata researcher);
        bool UpsertMany(List<ResearcherMetadata> researchers);
    }

    public class ResearcherMetadataService : IResearcherMetadataService
    {
        private readonly IResearcherMetadataRepository _researcherMetadataRepository;

        public ResearcherMetadataService(IResearcherMetadataRepository researcherMetadataRepository)
        {
            _researcherMetadataRepository = researcherMetadataRepository;
        }

        public bool Upsert(ResearcherMetadata researcher)
        {
            return _researcherMetadataRepository.UpsertMany(new List<ResearcherMetadata> { researcher });
        }

        public bool UpsertMany(List<ResearcherMetadata> researchers)
        {
            return _researcherMetadataRepository.UpsertMany(researchers);
        }
    }
}
