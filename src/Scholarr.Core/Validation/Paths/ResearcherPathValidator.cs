using System.Linq;
using FluentValidation.Validators;
using Scholarr.Common.Extensions;
using Scholarr.Core.Books;

namespace Scholarr.Core.Validation.Paths
{
    public class ResearcherPathValidator : PropertyValidator
    {
        private readonly IResearcherService _researcherService;

        public ResearcherPathValidator(IResearcherService researcherService)
        {
            _researcherService = researcherService;
        }

        protected override string GetDefaultMessageTemplate() => "Path '{path}' is already configured for another researcher";

        protected override bool IsValid(PropertyValidatorContext context)
        {
            if (context.PropertyValue == null)
            {
                return true;
            }

            context.MessageFormatter.AppendArgument("path", context.PropertyValue.ToString());

            dynamic instance = context.ParentContext.InstanceToValidate;
            var instanceId = (int)instance.Id;

            return !_researcherService.AllResearcherPaths().Any(s => s.Value.PathEquals(context.PropertyValue.ToString()) && s.Key != instanceId);
        }
    }
}
