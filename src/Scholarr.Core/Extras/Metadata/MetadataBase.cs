using System;
using System.Collections.Generic;
using System.IO;
using FluentValidation.Results;
using Scholarr.Core.Books;
using Scholarr.Core.Extras.Metadata.Files;
using Scholarr.Core.MediaFiles;
using Scholarr.Core.ThingiProvider;

namespace Scholarr.Core.Extras.Metadata
{
    public abstract class MetadataBase<TSettings> : IMetadata
        where TSettings : IProviderConfig, new()
    {
        public abstract string Name { get; }

        public Type ConfigContract => typeof(TSettings);

        public virtual ProviderMessage Message => null;

        public IEnumerable<ProviderDefinition> DefaultDefinitions => new List<ProviderDefinition>();

        public ProviderDefinition Definition { get; set; }

        public ValidationResult Test()
        {
            return new ValidationResult();
        }

        public virtual string GetFilenameAfterMove(Researcher researcher, WorkFile workFile, MetadataFile metadataFile)
        {
            var existingFilename = Path.Combine(researcher.Path, metadataFile.RelativePath);
            var extension = Path.GetExtension(existingFilename).TrimStart('.');
            var newFileName = Path.ChangeExtension(workFile.Path, extension);

            return newFileName;
        }

        public virtual string GetFilenameAfterMove(Researcher researcher, string workPath, MetadataFile metadataFile)
        {
            var existingFilename = Path.GetFileName(metadataFile.RelativePath);
            var newFileName = Path.Combine(researcher.Path, workPath, existingFilename);

            return newFileName;
        }

        public abstract MetadataFile FindMetadataFile(Researcher researcher, string path);

        public abstract MetadataFileResult ResearcherMetadata(Researcher researcher);
        public abstract MetadataFileResult WorkMetadata(Researcher researcher, WorkFile workFile);
        public abstract List<ImageFileResult> ResearcherImages(Researcher researcher);
        public abstract List<ImageFileResult> WorkImages(Researcher researcher, WorkFile workFile);

        public virtual object RequestAction(string action, IDictionary<string, string> query)
        {
            return null;
        }

        protected TSettings Settings => (TSettings)Definition.Settings;

        public override string ToString()
        {
            return GetType().Name;
        }
    }
}
