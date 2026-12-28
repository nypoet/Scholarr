using FluentValidation.Validators;
using Scholarr.Core.Books;

namespace Scholarr.Core.Validation.Paths
{
    public class ResearcherExistsValidator : PropertyValidator
    {
        private readonly IResearcherService _researcherService;

        public ResearcherExistsValidator(IResearcherService researcherService)
        {
            _researcherService = researcherService;
        }

        protected override string GetDefaultMessageTemplate() => "This researcher has already been added";

        protected override bool IsValid(PropertyValidatorContext context)
        {
            if (context.PropertyValue == null)
            {
                return true;
            }

            var foreignResearcherId = context.PropertyValue.ToString();

            return _researcherService.FindById(foreignResearcherId) == null;
        }
    }
}
