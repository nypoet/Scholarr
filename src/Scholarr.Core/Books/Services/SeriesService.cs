using System.Collections.Generic;

namespace Scholarr.Core.Books
{
    public interface ISeriesService
    {
        Series FindById(string foreignSeriesId);
        List<Series> FindById(List<string> foreignSeriesId);
        List<Series> GetByResearcherMetadataId(int researcherMetadataId);
        List<Series> GetByResearcherId(int researcherId);
        void Delete(int seriesId);
        void InsertMany(IList<Series> series);
        void UpdateMany(IList<Series> series);
    }

    public class SeriesService : ISeriesService
    {
        private readonly ISeriesRepository _seriesRepository;

        public SeriesService(ISeriesRepository seriesRepository)
        {
            _seriesRepository = seriesRepository;
        }

        public Series FindById(string foreignSeriesId)
        {
            return _seriesRepository.FindById(foreignSeriesId);
        }

        public List<Series> FindById(List<string> foreignSeriesId)
        {
            return _seriesRepository.FindById(foreignSeriesId);
        }

        public List<Series> GetByResearcherMetadataId(int researcherMetadataId)
        {
            return _seriesRepository.GetByResearcherMetadataId(researcherMetadataId);
        }

        public List<Series> GetByResearcherId(int researcherId)
        {
            return _seriesRepository.GetByResearcherId(researcherId);
        }

        public void Delete(int seriesId)
        {
            _seriesRepository.Delete(seriesId);
        }

        public void InsertMany(IList<Series> series)
        {
            _seriesRepository.InsertMany(series);
        }

        public void UpdateMany(IList<Series> series)
        {
            _seriesRepository.UpdateMany(series);
        }
    }
}
