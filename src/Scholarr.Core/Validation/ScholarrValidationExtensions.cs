using System.Collections.Generic;
using System.Linq;
using FluentValidation;
using FluentValidation.Results;

namespace Scholarr.Core.Validation
{
    public static class ScholarrValidationExtensions
    {
        public static ScholarrValidationResult Filter(this ScholarrValidationResult result, params string[] fields)
        {
            var failures = result.Failures.Where(v => fields.Contains(v.PropertyName)).ToArray();

            return new ScholarrValidationResult(failures);
        }

        public static void ThrowOnError(this ScholarrValidationResult result)
        {
            if (!result.IsValid)
            {
                throw new ValidationException(result.Errors);
            }
        }

        public static bool HasErrors(this List<ValidationFailure> list)
        {
            return list.Any(item => item is not ScholarrValidationFailure { IsWarning: true });
        }
    }
}
