using FluentValidation.Results;

namespace Scholarr.Core.Validation
{
    public class ScholarrValidationFailure : ValidationFailure
    {
        public bool IsWarning { get; set; }

        // A warning that only Test shows; it never holds up Save
        public bool IsInfo { get; set; }
        public string DetailedDescription { get; set; }
        public string InfoLink { get; set; }

        public ScholarrValidationFailure(string propertyName, string error)
            : base(propertyName, error)
        {
        }

        public ScholarrValidationFailure(string propertyName, string error, object attemptedValue)
            : base(propertyName, error, attemptedValue)
        {
        }

        public ScholarrValidationFailure(ValidationFailure validationFailure)
            : base(validationFailure.PropertyName, validationFailure.ErrorMessage, validationFailure.AttemptedValue)
        {
            CustomState = validationFailure.CustomState;
            var state = validationFailure.CustomState as ScholarrValidationState;

            IsWarning = state is { IsWarning: true };
        }
    }
}
