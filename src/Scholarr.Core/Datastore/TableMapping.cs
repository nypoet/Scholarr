using System;
using System.Collections.Generic;
using System.Linq;
using Dapper;
using Scholarr.Common.Reflection;
using Scholarr.Core.Authentication;
using Scholarr.Core.Blocklisting;
using Scholarr.Core.Books;
using Scholarr.Core.Configuration;
using Scholarr.Core.CustomFilters;
using Scholarr.Core.CustomFormats;
using Scholarr.Core.Datastore.Converters;
using Scholarr.Core.Download;
using Scholarr.Core.Download.History;
using Scholarr.Core.Download.Pending;
using Scholarr.Core.Extras.Metadata;
using Scholarr.Core.Extras.Metadata.Files;
using Scholarr.Core.Extras.Others;
using Scholarr.Core.History;
using Scholarr.Core.Http;
using Scholarr.Core.ImportLists;
using Scholarr.Core.ImportLists.Exclusions;
using Scholarr.Core.Indexers;
using Scholarr.Core.Instrumentation;
using Scholarr.Core.Jobs;
using Scholarr.Core.MediaFiles;
using Scholarr.Core.Messaging.Commands;
using Scholarr.Core.MetadataSource.Merge;
using Scholarr.Core.Notifications;
using Scholarr.Core.Organizer;
using Scholarr.Core.Parser.Model;
using Scholarr.Core.Profiles;
using Scholarr.Core.Profiles.Delay;
using Scholarr.Core.Profiles.Metadata;
using Scholarr.Core.Profiles.Qualities;
using Scholarr.Core.Profiles.Releases;
using Scholarr.Core.Qualities;
using Scholarr.Core.RemotePathMappings;
using Scholarr.Core.RootFolders;
using Scholarr.Core.Tags;
using Scholarr.Core.ThingiProvider;
using Scholarr.Core.Update.History;
using static Dapper.SqlMapper;

namespace Scholarr.Core.Datastore
{
    public static class TableMapping
    {
        static TableMapping()
        {
            Mapper = new TableMapper();
        }

        public static TableMapper Mapper { get; private set; }

        public static void Map()
        {
            RegisterMappers();

            Mapper.Entity<Config>("Config").RegisterModel();

            Mapper.Entity<RootFolder>("RootFolders").RegisterModel()
                  .Ignore(r => r.Accessible)
                  .Ignore(r => r.FreeSpace)
                  .Ignore(r => r.TotalSpace);

            Mapper.Entity<ScheduledTask>("ScheduledTasks").RegisterModel()
                  .Ignore(i => i.Priority);

            Mapper.Entity<IndexerDefinition>("Indexers").RegisterModel()
                  .Ignore(x => x.ImplementationName)
                  .Ignore(i => i.Enable)
                  .Ignore(i => i.Protocol)
                  .Ignore(i => i.SupportsRss)
                  .Ignore(i => i.SupportsSearch);

            Mapper.Entity<ImportListDefinition>("ImportLists").RegisterModel()
                  .Ignore(x => x.ImplementationName)
                  .Ignore(i => i.ListType)
                  .Ignore(i => i.MinRefreshInterval)
                  .Ignore(i => i.Enable);

            Mapper.Entity<NotificationDefinition>("Notifications").RegisterModel()
                  .Ignore(x => x.ImplementationName)
                  .Ignore(i => i.SupportsOnGrab)
                  .Ignore(i => i.SupportsOnReleaseImport)
                  .Ignore(i => i.SupportsOnUpgrade)
                  .Ignore(i => i.SupportsOnRename)
                  .Ignore(i => i.SupportsOnAuthorAdded)
                  .Ignore(i => i.SupportsOnAuthorDelete)
                  .Ignore(i => i.SupportsOnBookDelete)
                  .Ignore(i => i.SupportsOnBookFileDelete)
                  .Ignore(i => i.SupportsOnBookFileDeleteForUpgrade)
                  .Ignore(i => i.SupportsOnHealthIssue)
                  .Ignore(i => i.SupportsOnDownloadFailure)
                  .Ignore(i => i.SupportsOnImportFailure)
                  .Ignore(i => i.SupportsOnApplicationUpdate);

            Mapper.Entity<MetadataDefinition>("Metadata").RegisterModel()
                  .Ignore(x => x.ImplementationName)
                  .Ignore(d => d.Tags);

            Mapper.Entity<DownloadClientDefinition>("DownloadClients").RegisterModel()
                  .Ignore(x => x.ImplementationName)
                  .Ignore(d => d.Protocol);

            Mapper.Entity<EntityHistory>("History").RegisterModel();

            Mapper.Entity<Researcher>("Authors")
                  .Ignore(s => s.RootFolderPath)
                  .Ignore(s => s.Name)
                  .Ignore(s => s.ForeignAuthorId)
                  .HasOne(a => a.Metadata, a => a.AuthorMetadataId)
                  .HasOne(a => a.QualityProfile, a => a.QualityProfileId)
                  .HasOne(s => s.MetadataProfile, s => s.MetadataProfileId)
                  .LazyLoad(a => a.Books, (db, a) => db.Query<Work>(new SqlBuilder(db.DatabaseType).Where<Work>(b => b.AuthorMetadataId == a.AuthorMetadataId)).ToList(), a => a.AuthorMetadataId > 0);

            Mapper.Entity<Collection>("Series").RegisterModel()
                .Ignore(s => s.ForeignAuthorId)
                .LazyLoad(s => s.LinkItems,
                          (db, collection) => db.Query<CollectionWorkLink>(new SqlBuilder(db.DatabaseType).Where<CollectionWorkLink>(s => s.SeriesId == collection.Id)).ToList(),
                          s => s.Id > 0)
                .LazyLoad(s => s.Books,
                          (db, collection) => db.Query<Work>(new SqlBuilder(db.DatabaseType)
                                                         .Join<Work, CollectionWorkLink>((l, r) => l.Id == r.BookId)
                                                         .Join<CollectionWorkLink, Collection>((l, r) => l.SeriesId == r.Id)
                                                         .Where<Collection>(s => s.Id == collection.Id)).ToList(),
                          s => s.Id > 0);

            Mapper.Entity<CollectionWorkLink>("SeriesBookLink").RegisterModel()
                  .HasOne(l => l.Work, l => l.BookId)
                  .HasOne(l => l.Series, l => l.SeriesId);

            Mapper.Entity<ResearcherMetadata>("AuthorMetadata").RegisterModel();

            Mapper.Entity<Work>("Books").RegisterModel()
                .Ignore(x => x.AuthorId)
                .Ignore(x => x.ForeignEditionId)
                .HasOne(r => r.AuthorMetadata, r => r.AuthorMetadataId)
                .LazyLoad(x => x.BookFiles,
                          (db, work) => db.Query<WorkFile>(new SqlBuilder(db.DatabaseType)
                                                           .Join<WorkFile, WorkVersion>((l, r) => l.EditionId == r.Id)
                                                           .Where<WorkVersion>(b => b.BookId == work.Id)).ToList(),
                          b => b.Id > 0)
                .LazyLoad(x => x.Editions,
                          (db, work) => db.Query<WorkVersion>(new SqlBuilder(db.DatabaseType).Where<WorkVersion>(e => e.BookId == work.Id)).ToList(),
                          b => b.Id > 0)
                .LazyLoad(a => a.Researcher,
                          (db, work) => ResearcherRepository.Query(db,
                                                                new SqlBuilder(db.DatabaseType)
                                                                .Join<Researcher, ResearcherMetadata>((a, m) => a.AuthorMetadataId == m.Id)
                                                                .Where<Researcher>(a => a.AuthorMetadataId == work.AuthorMetadataId)).SingleOrDefault(),
                          a => a.AuthorMetadataId > 0)
                .LazyLoad(b => b.CollectionLinks,
                          (db, work) => db.Query<CollectionWorkLink>(new SqlBuilder(db.DatabaseType).Where<CollectionWorkLink>(s => s.BookId == work.Id)).ToList(),
                          b => b.Id > 0)
                .LazyLoad(b => b.WorkAuthors,
                          (db, work) => WorkAuthorRepository.Query(db, new List<int> { work.Id }),
                          b => b.Id > 0);

            Mapper.Entity<WorkAuthor>("WorkAuthors").RegisterModel()
                .Ignore(w => w.AuthorId);

            Mapper.Entity<WorkVersion>("Editions").RegisterModel()
                .HasOne(r => r.Work, r => r.BookId)
                .LazyLoad(x => x.BookFiles,
                          (db, workVersion) => db.Query<WorkFile>(new SqlBuilder(db.DatabaseType).Where<WorkFile>(f => f.EditionId == workVersion.Id)).ToList(),
                          b => b.Id > 0);

            Mapper.Entity<WorkFile>("BookFiles").RegisterModel()
                .Ignore(x => x.PartCount)
                .HasOne(f => f.WorkVersion, f => f.EditionId)
                .LazyLoad(x => x.Researcher,
                          (db, f) => ResearcherRepository.Query(db,
                                                            new SqlBuilder(db.DatabaseType)
                                                            .Join<Researcher, ResearcherMetadata>((a, m) => a.AuthorMetadataId == m.Id)
                                                            .Join<Researcher, Work>((l, r) => l.AuthorMetadataId == r.AuthorMetadataId)
                                                            .Join<Work, WorkVersion>((l, r) => l.Id == r.BookId)
                                                            .Where<WorkVersion>(a => a.Id == f.EditionId)).SingleOrDefault(),
                          t => t.Id > 0);

            Mapper.Entity<QualityDefinition>("QualityDefinitions").RegisterModel()
                  .Ignore(d => d.GroupName)
                  .Ignore(d => d.GroupWeight)
                  .Ignore(d => d.Weight);

            Mapper.Entity<CustomFormat>("CustomFormats").RegisterModel();

            Mapper.Entity<QualityProfile>("QualityProfiles").RegisterModel();
            Mapper.Entity<MetadataProfile>("MetadataProfiles").RegisterModel();
            Mapper.Entity<Log>("Logs").RegisterModel();
            Mapper.Entity<NamingConfig>("NamingConfig").RegisterModel();

            Mapper.Entity<Blocklist>("Blocklist").RegisterModel();
            Mapper.Entity<MetadataFile>("MetadataFiles").RegisterModel();
            Mapper.Entity<OtherExtraFile>("ExtraFiles").RegisterModel();

            Mapper.Entity<PendingRelease>("PendingReleases").RegisterModel()
                  .Ignore(e => e.RemoteBook);

            Mapper.Entity<RemotePathMapping>("RemotePathMappings").RegisterModel();
            Mapper.Entity<Tag>("Tags").RegisterModel();
            Mapper.Entity<ReleaseProfile>("ReleaseProfiles").RegisterModel();

            Mapper.Entity<DelayProfile>("DelayProfiles").RegisterModel();
            Mapper.Entity<User>("Users").RegisterModel();
            Mapper.Entity<CommandModel>("Commands").RegisterModel()
                  .Ignore(c => c.Message);

            Mapper.Entity<IndexerStatus>("IndexerStatus").RegisterModel();
            Mapper.Entity<DownloadClientStatus>("DownloadClientStatus").RegisterModel();
            Mapper.Entity<ImportListStatus>("ImportListStatus").RegisterModel();
            Mapper.Entity<NotificationStatus>("NotificationStatus").RegisterModel();

            Mapper.Entity<CustomFilter>("CustomFilters").RegisterModel();
            Mapper.Entity<ImportListExclusion>("ImportListExclusions").RegisterModel();

            Mapper.Entity<CachedHttpResponse>("HttpResponse").RegisterModel();
            Mapper.Entity<ProviderRecord>("ProviderRecords").RegisterModel();
            Mapper.Entity<WorkMerge>("WorkMerges").RegisterModel();

            Mapper.Entity<DownloadHistory>("DownloadHistory").RegisterModel();

            Mapper.Entity<UpdateHistory>("UpdateHistory").RegisterModel();
        }

        private static void RegisterMappers()
        {
            RegisterEmbeddedConverter();
            RegisterProviderSettingConverter();

            SqlMapper.RemoveTypeMap(typeof(DateTime));
            SqlMapper.AddTypeHandler(new DapperUtcConverter());
            SqlMapper.AddTypeHandler(new DapperTimeSpanConverter());
            SqlMapper.AddTypeHandler(new DapperQualityIntConverter());
            SqlMapper.AddTypeHandler(new EmbeddedDocumentConverter<List<QualityProfileQualityItem>>(new QualityIntConverter()));
            SqlMapper.AddTypeHandler(new EmbeddedDocumentConverter<List<ProfileFormatItem>>(new CustomFormatIntConverter()));
            SqlMapper.AddTypeHandler(new EmbeddedDocumentConverter<List<ICustomFormatSpecification>>(new CustomFormatSpecificationListConverter()));
            SqlMapper.AddTypeHandler(new EmbeddedDocumentConverter<QualityModel>(new QualityIntConverter()));
            SqlMapper.AddTypeHandler(new EmbeddedDocumentConverter<Dictionary<string, string>>());
            SqlMapper.AddTypeHandler(new EmbeddedDocumentConverter<IDictionary<string, string>>());
            SqlMapper.AddTypeHandler(new EmbeddedDocumentConverter<List<int>>());
            SqlMapper.AddTypeHandler(new EmbeddedDocumentConverter<List<KeyValuePair<string, int>>>());
            SqlMapper.AddTypeHandler(new EmbeddedDocumentConverter<KeyValuePair<string, int>>());
            SqlMapper.AddTypeHandler(new EmbeddedDocumentConverter<List<string>>());
            SqlMapper.AddTypeHandler(new EmbeddedDocumentConverter<ParsedWorkInfo>());
            SqlMapper.AddTypeHandler(new EmbeddedDocumentConverter<ParsedTrackInfo>());
            SqlMapper.AddTypeHandler(new EmbeddedDocumentConverter<ReleaseInfo>());
            SqlMapper.AddTypeHandler(new EmbeddedDocumentConverter<HashSet<int>>());
            SqlMapper.AddTypeHandler(new OsPathConverter());
            SqlMapper.RemoveTypeMap(typeof(Guid));
            SqlMapper.RemoveTypeMap(typeof(Guid?));
            SqlMapper.AddTypeHandler(new GuidConverter());
            SqlMapper.AddTypeHandler(new CommandConverter());
            SqlMapper.AddTypeHandler(new SystemVersionConverter());
        }

        private static void RegisterProviderSettingConverter()
        {
            var settingTypes = typeof(IProviderConfig).Assembly.ImplementationsOf<IProviderConfig>()
                .Where(x => !x.ContainsGenericParameters);

            var providerSettingConverter = new ProviderSettingConverter();
            foreach (var embeddedType in settingTypes)
            {
                SqlMapper.AddTypeHandler(embeddedType, providerSettingConverter);
            }
        }

        private static void RegisterEmbeddedConverter()
        {
            var embeddedTypes = typeof(IEmbeddedDocument).Assembly.ImplementationsOf<IEmbeddedDocument>();

            var embeddedConverterDefinition = typeof(EmbeddedDocumentConverter<>).GetGenericTypeDefinition();
            var genericListDefinition = typeof(List<>).GetGenericTypeDefinition();

            foreach (var embeddedType in embeddedTypes)
            {
                var embeddedListType = genericListDefinition.MakeGenericType(embeddedType);

                RegisterEmbeddedConverter(embeddedType, embeddedConverterDefinition);
                RegisterEmbeddedConverter(embeddedListType, embeddedConverterDefinition);
            }
        }

        private static void RegisterEmbeddedConverter(Type embeddedType, Type embeddedConverterDefinition)
        {
            var embeddedConverterType = embeddedConverterDefinition.MakeGenericType(embeddedType);
            var converter = (ITypeHandler)Activator.CreateInstance(embeddedConverterType);

            SqlMapper.AddTypeHandler(embeddedType, converter);
        }
    }
}
