using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;
using Scholarr.Core.Messaging.Commands;

namespace Scholarr.Core.Books.Commands
{
    public class BulkMoveResearcherCommand : Command
    {
        [JsonPropertyName("author")]
        public List<BulkMoveResearcher> Researcher { get; set; }

        public string DestinationRootFolder { get; set; }

        public override bool SendUpdatesToClient => true;
        public override bool RequiresDiskAccess => true;
    }

    // JsonPropertyName keeps the names /api/v1 has for these
    public class BulkMoveResearcher : IEquatable<BulkMoveResearcher>
    {
        [JsonPropertyName("authorId")]
        public int ResearcherId { get; set; }

        public string SourcePath { get; set; }

        public bool Equals(BulkMoveResearcher other)
        {
            if (other == null)
            {
                return false;
            }

            return ResearcherId.Equals(other.ResearcherId);
        }

        public override bool Equals(object obj)
        {
            if (obj == null)
            {
                return false;
            }

            if (obj.GetType() != GetType())
            {
                return false;
            }

            return ResearcherId.Equals(((BulkMoveResearcher)obj).ResearcherId);
        }

        public override int GetHashCode()
        {
            return ResearcherId.GetHashCode();
        }
    }
}
