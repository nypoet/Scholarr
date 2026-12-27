using System;
using System.Collections.Generic;
using Scholarr.Core.Messaging.Commands;

namespace Scholarr.Core.Books.Commands
{
    public class BulkMoveAuthorCommand : Command
    {
        public List<BulkMoveResearcher> Author { get; set; }
        public string DestinationRootFolder { get; set; }

        public override bool SendUpdatesToClient => true;
        public override bool RequiresDiskAccess => true;
    }

    public class BulkMoveResearcher : IEquatable<BulkMoveResearcher>
    {
        public int AuthorId { get; set; }
        public string SourcePath { get; set; }

        public bool Equals(BulkMoveResearcher other)
        {
            if (other == null)
            {
                return false;
            }

            return AuthorId.Equals(other.AuthorId);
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

            return AuthorId.Equals(((BulkMoveResearcher)obj).AuthorId);
        }

        public override int GetHashCode()
        {
            return AuthorId.GetHashCode();
        }
    }
}
