using FluentValidation;
using FluentValidation.Results;
using Scholarr.Core.Validation;
using Scholarr.Core.Validation.Paths;

namespace Scholarr.Core.Books
{
    public interface IAddResearcherValidator
    {
        ValidationResult Validate(Researcher instance);
    }

    public class AddResearcherValidator : AbstractValidator<Researcher>, IAddResearcherValidator
    {
        public AddResearcherValidator(RootFolderValidator rootFolderValidator,
                                  RecycleBinValidator recycleBinValidator,
                                  ResearcherPathValidator researcherPathValidator,
                                  ResearcherAncestorValidator researcherAncestorValidator,
                                  QualityProfileExistsValidator qualityProfileExistsValidator,
                                  MetadataProfileExistsValidator metadataProfileExistsValidator)
        {
            RuleFor(c => c.Path).Cascade(CascadeMode.Stop)
                                .IsValidPath()
                                .SetValidator(rootFolderValidator)
                                .SetValidator(recycleBinValidator)
                                .SetValidator(researcherPathValidator)
                                .SetValidator(researcherAncestorValidator);

            RuleFor(c => c.QualityProfileId).SetValidator(qualityProfileExistsValidator);

            RuleFor(c => c.MetadataProfileId).SetValidator(metadataProfileExistsValidator);
        }
    }
}
