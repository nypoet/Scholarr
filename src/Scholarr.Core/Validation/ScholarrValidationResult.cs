using System.Collections.Generic;
using System.Linq;
using FluentValidation.Results;
using Scholarr.Common.Extensions;

namespace Scholarr.Core.Validation
{
    public class ScholarrValidationResult : ValidationResult
    {
        public ScholarrValidationResult()
        {
            Failures = new List<ScholarrValidationFailure>();
            Errors = new List<ScholarrValidationFailure>();
            Warnings = new List<ScholarrValidationFailure>();
        }

        public ScholarrValidationResult(ValidationResult validationResult)
            : this(validationResult.Errors)
        {
        }

        public ScholarrValidationResult(IEnumerable<ValidationFailure> failures)
        {
            var errors = new List<ScholarrValidationFailure>();
            var warnings = new List<ScholarrValidationFailure>();

            foreach (var failureBase in failures)
            {
                if (failureBase is not ScholarrValidationFailure failure)
                {
                    failure = new ScholarrValidationFailure(failureBase);
                }

                if (failure.IsWarning)
                {
                    warnings.Add(failure);
                }
                else
                {
                    errors.Add(failure);
                }
            }

            Failures = errors.Concat(warnings).ToList();
            Errors = errors;
            errors.ForEach(base.Errors.Add);
            Warnings = warnings;
        }

        public IList<ScholarrValidationFailure> Failures { get; private set; }
        public new IList<ScholarrValidationFailure> Errors { get; private set; }
        public IList<ScholarrValidationFailure> Warnings { get; private set; }

        public virtual bool HasWarnings => Warnings.Any();

        public override bool IsValid => Errors.Empty();
    }
}
