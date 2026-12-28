using System.Linq;
using FluentValidation.Validators;
using Scholarr.Common.Extensions;
using Scholarr.Core.Books;

namespace Scholarr.Core.Validation.Paths
{
    public class ResearcherAncestorValidator : PropertyValidator
    {
        private readonly IResearcherService _researcherService;

        public ResearcherAncestorValidator(IResearcherService researcherService)
        {
            _researcherService = researcherService;
        }

        protected override string GetDefaultMessageTemplate() => "Path '{path}' is an ancestor of an existing researcher";

        protected override bool IsValid(PropertyValidatorContext context)
        {
            if (context.PropertyValue == null)
            {
                return true;
            }

            context.MessageFormatter.AppendArgument("path", context.PropertyValue.ToString());

            return !_researcherService.AllResearcherPaths().Any(s => context.PropertyValue.ToString().IsParentPath(s.Value));
        }
    }
}
