namespace Scholarr.Core.Validation
{
    public class ScholarrValidationState
    {
        public static ScholarrValidationState Warning = new ScholarrValidationState { IsWarning = true };

        public bool IsWarning { get; set; }
    }
}
