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

        public virtual string GetFilenameAfterMove(Author author, WorkFile workFile, MetadataFile metadataFile)
        {
            var existingFilename = Path.Combine(author.Path, metadataFile.RelativePath);
            var extension = Path.GetExtension(existingFilename).TrimStart('.');
            var newFileName = Path.ChangeExtension(workFile.Path, extension);

            return newFileName;
        }

        public virtual string GetFilenameAfterMove(Author author, string workPath, MetadataFile metadataFile)
        {
            var existingFilename = Path.GetFileName(metadataFile.RelativePath);
            var newFileName = Path.Combine(author.Path, workPath, existingFilename);

            return newFileName;
        }

        public abstract MetadataFile FindMetadataFile(Author author, string path);

        public abstract MetadataFileResult AuthorMetadata(Author author);
        public abstract MetadataFileResult WorkMetadata(Author author, WorkFile workFile);
        public abstract List<ImageFileResult> AuthorImages(Author author);
        public abstract List<ImageFileResult> WorkImages(Author author, WorkFile workFile);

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
