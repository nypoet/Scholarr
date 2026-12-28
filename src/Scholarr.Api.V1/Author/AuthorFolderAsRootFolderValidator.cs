using System;
using System.IO;
using FluentValidation.Validators;
using Scholarr.Common.Extensions;
using Scholarr.Core.Organizer;

namespace Scholarr.Api.V1.Author
{
    public class AuthorFolderAsRootFolderValidator : PropertyValidator
    {
        private readonly IBuildFileNames _fileNameBuilder;

        public AuthorFolderAsRootFolderValidator(IBuildFileNames fileNameBuilder)
        {
            _fileNameBuilder = fileNameBuilder;
        }

        protected override string GetDefaultMessageTemplate() => "Root folder path '{rootFolderPath}' contains researcher folder '{authorFolder}'";

        protected override bool IsValid(PropertyValidatorContext context)
        {
            if (context.PropertyValue == null)
            {
                return true;
            }

            if (context.ParentContext.InstanceToValidate is not AuthorResource researcherResource)
            {
                return true;
            }

            var rootFolderPath = context.PropertyValue.ToString();

            if (rootFolderPath.IsNullOrWhiteSpace())
            {
                return true;
            }

            var rootFolder = new DirectoryInfo(rootFolderPath!).Name;
            var researcher = researcherResource.ToModel();
            var researcherFolder = _fileNameBuilder.GetResearcherFolder(researcher);

            context.MessageFormatter.AppendArgument("rootFolderPath", rootFolderPath);
            context.MessageFormatter.AppendArgument("authorFolder", researcherFolder);

            if (researcherFolder == rootFolder)
            {
                return false;
            }

            var distance = researcherFolder.LevenshteinDistance(rootFolder);

            return distance >= Math.Max(1, researcherFolder.Length * 0.2);
        }
    }
}
