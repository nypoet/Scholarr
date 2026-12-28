using System;
using System.Collections.Generic;
using System.Linq;
using Dapper;
using Scholarr.Common.Extensions;
using Scholarr.Core.Datastore;
using Scholarr.Core.MediaFiles;
using Scholarr.Core.Messaging.Events;
using Scholarr.Core.Qualities;

namespace Scholarr.Core.Books
{
    public interface IWorkRepository : IBasicRepository<Work>
    {
        List<Work> GetWorks(int researcherId);
        List<Work> GetLinkedWorks(int researcherId);
        Dictionary<int, Work> GetLastWorks(IEnumerable<int> researcherMetadataIds);
        Dictionary<int, Work> GetNextWorks(IEnumerable<int> researcherMetadataIds);
        List<Work> GetWorksByResearcherMetadataId(int researcherMetadataId);
        List<Work> GetWorksForRefresh(int researcherMetadataId, List<string> foreignIds);
        List<Work> GetWorksByFileIds(IEnumerable<int> fileIds);
        Work FindByTitle(int researcherMetadataId, string title);
        Work FindById(string foreignWorkId);
        Work FindBySlug(string titleSlug);
        PagingSpec<Work> WorksWithoutFiles(PagingSpec<Work> pagingSpec);
        PagingSpec<Work> WorksWhereCutoffUnmet(PagingSpec<Work> pagingSpec, List<QualitiesBelowCutoff> qualitiesBelowCutoff);
        List<Work> WorksBetweenDates(DateTime startDate, DateTime endDate, bool includeUnmonitored);
        List<Work> WorksFoundBetweenDates(DateTime startDate, DateTime endDate, bool includeUnmonitored);
        List<Work> WorksWithArxivVersionBetweenDates(DateTime startDate, DateTime endDate, bool includeUnmonitored);
        List<Work> ResearcherWorksBetweenDates(Researcher researcher, DateTime startDate, DateTime endDate, bool includeUnmonitored);
        void SetMonitoredFlat(Work work, bool monitored);
        void SetMonitored(IEnumerable<int> ids, bool monitored);
        List<Work> GetResearcherWorksWithFiles(Researcher researcher);
        List<Work> GetLinkedWorksWithFiles(int researcherId);
        List<int> WithMonitoredResearcher(IEnumerable<int> workIds);
        Dictionary<int, string> GetCitekeys();
        Dictionary<int, string> GetTitles();
        List<Work> FindByDoiOrArxivId(string doi, string arxivId);
    }

    public class WorkRepository : BasicRepository<Work>, IWorkRepository
    {
        public WorkRepository(IMainDatabase database, IEventAggregator eventAggregator)
            : base(database, eventAggregator)
        {
        }

        public Dictionary<int, string> GetCitekeys()
        {
            using var conn = _database.OpenConnection();

            return conn.Query<(int Id, string Citekey)>("SELECT \"Id\", \"Citekey\" FROM \"Works\" WHERE \"Citekey\" IS NOT NULL")
                .ToDictionary(b => b.Id, b => b.Citekey);
        }

        public Dictionary<int, string> GetTitles()
        {
            using var conn = _database.OpenConnection();

            return conn.Query<(int Id, string Title)>("SELECT \"Id\", \"Title\" FROM \"Works\" WHERE \"Title\" IS NOT NULL")
                .ToDictionary(b => b.Id, b => b.Title);
        }

        public List<Work> FindByDoiOrArxivId(string doi, string arxivId)
        {
            return doi != null ? Query(w => w.Doi == doi) : Query(w => w.ArxivId == arxivId);
        }

        public List<Work> GetWorks(int researcherId)
        {
            return Query(Builder().Join<Work, Researcher>((l, r) => l.ResearcherMetadataId == r.ResearcherMetadataId).Where<Researcher>(a => a.Id == researcherId));
        }

        public List<Work> GetLinkedWorks(int researcherId)
        {
            return Query(Builder().Where(WorkAuthorRepository.LinkedTo(researcherId)));
        }

        public Dictionary<int, Work> GetLastWorks(IEnumerable<int> researcherMetadataIds)
        {
            return GetClosestWorks(researcherMetadataIds, "<", "DESC");
        }

        public Dictionary<int, Work> GetNextWorks(IEnumerable<int> researcherMetadataIds)
        {
            return GetClosestWorks(researcherMetadataIds, ">", "ASC");
        }

        // Each researcher's work with the release date closest to now, by ResearcherMetadataId
        private Dictionary<int, Work> GetClosestWorks(IEnumerable<int> researcherMetadataIds, string comparison, string order)
        {
            var ids = string.Join(",", researcherMetadataIds);

            if (ids.Length == 0)
            {
                return new Dictionary<int, Work>();
            }

            var sql = $@"SELECT ""ResearcherMetadataId"", ""WorkId"" FROM (
                SELECT ""Links"".""ResearcherMetadataId"", ""Links"".""WorkId"",
                       ROW_NUMBER() OVER (PARTITION BY ""Links"".""ResearcherMetadataId"" ORDER BY ""Works"".""ReleaseDate"" {order}, ""Works"".""Id"") AS ""Place""
                FROM ({WorkAuthorRepository.LinksSql}) ""Links""
                JOIN ""Works"" ON ""Works"".""Id"" = ""Links"".""WorkId""
                WHERE ""Links"".""ResearcherMetadataId"" IN ({ids}) AND ""Works"".""ReleaseDate"" {comparison} @now) ""Ranked""
                WHERE ""Place"" = 1";

            using var conn = _database.OpenConnection();

            var closest = conn.Query<(int ResearcherMetadataId, int WorkId)>(sql, new { now = DateTime.UtcNow }).ToList();
            var works = Get(closest.Select(c => c.WorkId).Distinct()).ToDictionary(b => b.Id);

            return closest.ToDictionary(c => c.ResearcherMetadataId, c => works[c.WorkId]);
        }

        public List<Work> GetWorksByResearcherMetadataId(int researcherMetadataId)
        {
            return Query(s => s.ResearcherMetadataId == researcherMetadataId);
        }

        public List<Work> GetWorksForRefresh(int researcherMetadataId, List<string> foreignIds)
        {
            return Query(a => a.ResearcherMetadataId == researcherMetadataId || foreignIds.Contains(a.ForeignWorkId));
        }

        public List<Work> GetWorksByFileIds(IEnumerable<int> fileIds)
        {
            return Query(new SqlBuilder(_database.DatabaseType)
                         .Join<Work, WorkVersion>((b, e) => b.Id == e.WorkId)
                         .Join<WorkVersion, WorkFile>((l, r) => l.Id == r.VersionId)
                         .Where<WorkFile>(f => fileIds.Contains(f.Id)))
                .DistinctBy(x => x.Id)
                .ToList();
        }

        public Work FindById(string foreignWorkId)
        {
            return Query(s => s.ForeignWorkId == foreignWorkId).SingleOrDefault();
        }

        public Work FindBySlug(string titleSlug)
        {
            return Query(s => s.TitleSlug == titleSlug).SingleOrDefault();
        }

        //x.Id == null is converted to SQL, so warning incorrect
#pragma warning disable CS0472
        private SqlBuilder WorksWithoutFilesBuilder(DateTime currentTime) => Builder()
            .Join<Work, Researcher>((l, r) => l.ResearcherMetadataId == r.ResearcherMetadataId)
            .Join<Researcher, ResearcherMetadata>((l, r) => l.ResearcherMetadataId == r.Id)
            .Join<Work, WorkVersion>((b, e) => b.Id == e.WorkId)
            .LeftJoin<WorkVersion, WorkFile>((t, f) => t.Id == f.VersionId)
            .Where<WorkFile>(f => f.Id == null)
            .Where<WorkVersion>(e => e.Monitored == true)
            .Where<Work>(a => a.ReleaseDate <= currentTime);
#pragma warning restore CS0472

        public PagingSpec<Work> WorksWithoutFiles(PagingSpec<Work> pagingSpec)
        {
            var currentTime = DateTime.UtcNow;

            pagingSpec.Records = GetPagedRecords(WorksWithoutFilesBuilder(currentTime), pagingSpec, PagedQuery);
            pagingSpec.TotalRecords = GetPagedRecordCount(WorksWithoutFilesBuilder(currentTime).SelectCountDistinct<Work>(x => x.Id), pagingSpec);

            return pagingSpec;
        }

        private SqlBuilder WorksWhereCutoffUnmetBuilder(List<QualitiesBelowCutoff> qualitiesBelowCutoff) => Builder()
            .Join<Work, Researcher>((l, r) => l.ResearcherMetadataId == r.ResearcherMetadataId)
            .Join<Researcher, ResearcherMetadata>((l, r) => l.ResearcherMetadataId == r.Id)
            .Join<Work, WorkVersion>((b, e) => b.Id == e.WorkId)
            .LeftJoin<WorkVersion, WorkFile>((t, f) => t.Id == f.VersionId)
            .Where<WorkVersion>(e => e.Monitored == true)
            .Where(BuildQualityCutoffWhereClause(qualitiesBelowCutoff));

        private string BuildQualityCutoffWhereClause(List<QualitiesBelowCutoff> qualitiesBelowCutoff)
        {
            var clauses = new List<string>();

            foreach (var profile in qualitiesBelowCutoff)
            {
                foreach (var belowCutoff in profile.QualityIds)
                {
                    clauses.Add(string.Format("(\"Researchers\".\"QualityProfileId\" = {0} AND \"WorkFiles\".\"Quality\" LIKE '%_quality_: {1},%')", profile.ProfileId, belowCutoff));
                }
            }

            return string.Format("({0})", string.Join(" OR ", clauses));
        }

        public PagingSpec<Work> WorksWhereCutoffUnmet(PagingSpec<Work> pagingSpec, List<QualitiesBelowCutoff> qualitiesBelowCutoff)
        {
            pagingSpec.Records = GetPagedRecords(WorksWhereCutoffUnmetBuilder(qualitiesBelowCutoff), pagingSpec, PagedQuery);

            var countTemplate = $"SELECT COUNT(*) FROM (SELECT /**select**/ FROM \"{TableMapping.Mapper.TableNameMapping(typeof(Work))}\" /**join**/ /**innerjoin**/ /**leftjoin**/ /**where**/ /**groupby**/ /**having**/) AS \"Inner\"";
            pagingSpec.TotalRecords = GetPagedRecordCount(WorksWhereCutoffUnmetBuilder(qualitiesBelowCutoff).Select(typeof(Work)), pagingSpec, countTemplate);

            return pagingSpec;
        }

        public List<Work> WorksBetweenDates(DateTime startDate, DateTime endDate, bool includeUnmonitored)
        {
            var builder = Builder().Where<Work>(rg => rg.ReleaseDate >= startDate && rg.ReleaseDate <= endDate);

            if (!includeUnmonitored)
            {
                builder = builder.Where(WorkAuthorRepository.WantedSql);
            }

            return Query(builder);
        }

        // Leaves out works that were over a year old when found. They come with a new researcher or a
        // correction at OpenAlex, hundreds at a time (#104).
        public List<Work> WorksFoundBetweenDates(DateTime startDate, DateTime endDate, bool includeUnmonitored)
        {
            var oldest = startDate.AddYears(-1);
            var builder = Builder().Where<Work>(b => b.Added >= startDate && b.Added <= endDate && b.ReleaseDate >= oldest);

            if (!includeUnmonitored)
            {
                builder = builder.Where(WorkAuthorRepository.WantedSql);
            }

            return Query(builder).Where(b => b.ReleaseDate >= b.Added.AddYears(-1)).ToList();
        }

        public List<Work> WorksWithArxivVersionBetweenDates(DateTime startDate, DateTime endDate, bool includeUnmonitored)
        {
            var builder = Builder().Where(@"""Works"".""Id"" IN (SELECT ""WorkVersions"".""WorkId"" FROM ""WorkVersions""
                WHERE ""WorkVersions"".""ArxivVersion"" IS NOT NULL AND ""WorkVersions"".""ReleaseDate"" >= @VersionsFrom AND ""WorkVersions"".""ReleaseDate"" <= @VersionsTo)",
                new { VersionsFrom = startDate, VersionsTo = endDate });

            if (!includeUnmonitored)
            {
                builder = builder.Where(WorkAuthorRepository.WantedSql);
            }

            return Query(builder);
        }

        public List<Work> ResearcherWorksBetweenDates(Researcher researcher, DateTime startDate, DateTime endDate, bool includeUnmonitored)
        {
            var builder = Builder().Where<Work>(rg => rg.ReleaseDate >= startDate &&
                                                 rg.ReleaseDate <= endDate &&
                                                 rg.ResearcherMetadataId == researcher.ResearcherMetadataId);

            if (!includeUnmonitored)
            {
                builder = builder.Where(WorkAuthorRepository.WantedSql);
            }

            return Query(builder);
        }

        public void SetMonitoredFlat(Work work, bool monitored)
        {
            work.Monitored = monitored;
            SetFields(work, p => p.Monitored);

            ModelUpdated(work, true);
        }

        public void SetMonitored(IEnumerable<int> ids, bool monitored)
        {
            var works = ids.Select(x => new Work { Id = x, Monitored = monitored }).ToList();
            SetFields(works, p => p.Monitored);
        }

        public Work FindByTitle(int researcherMetadataId, string title)
        {
            var cleanTitle = Parser.Parser.CleanResearcherName(title);

            if (string.IsNullOrEmpty(cleanTitle))
            {
                cleanTitle = title;
            }

            return Query(s => (s.CleanTitle == cleanTitle || s.Title == title) && s.ResearcherMetadataId == researcherMetadataId)
                .ExclusiveOrDefault();
        }

        public List<Work> GetResearcherWorksWithFiles(Researcher researcher)
        {
            return Query(Builder()
                         .Join<Work, WorkVersion>((b, e) => b.Id == e.WorkId)
                         .Join<WorkVersion, WorkFile>((t, f) => t.Id == f.VersionId)
                         .Where<Work>(x => x.ResearcherMetadataId == researcher.ResearcherMetadataId)
                         .Where<WorkVersion>(e => e.Monitored == true));
        }

        public List<Work> GetLinkedWorksWithFiles(int researcherId)
        {
            return Query(Builder()
                         .Join<Work, WorkVersion>((b, e) => b.Id == e.WorkId)
                         .Join<WorkVersion, WorkFile>((t, f) => t.Id == f.VersionId)
                         .Where(WorkAuthorRepository.LinkedTo(researcherId))
                         .Where<WorkVersion>(e => e.Monitored == true));
        }

        public List<int> WithMonitoredResearcher(IEnumerable<int> workIds)
        {
            var ids = string.Join(",", workIds);

            if (ids.Length == 0)
            {
                return new List<int>();
            }

            using var conn = _database.OpenConnection();

            return conn.Query<int>($"SELECT \"Id\" FROM \"Works\" WHERE \"Id\" IN ({ids}) AND \"Id\" IN ({WorkAuthorRepository.MonitoredSql})").ToList();
        }
    }
}
