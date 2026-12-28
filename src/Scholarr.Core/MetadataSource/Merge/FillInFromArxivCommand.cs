using System.Text.Json.Serialization;
using Scholarr.Core.Messaging.Commands;

namespace Scholarr.Core.MetadataSource.Merge
{
    // Asks arXiv about a researcher's works that have an arXiv copy; queued after each refresh
    // JsonPropertyName keeps the names /api/v1 has for these
    public class FillInFromArxivCommand : Command
    {
        [JsonPropertyName("authorId")]
        public int ResearcherId { get; set; }

        public FillInFromArxivCommand()
        {
        }

        public FillInFromArxivCommand(int researcherId)
        {
            ResearcherId = researcherId;
        }

        public override string CompletionMessage => null;
    }
}
