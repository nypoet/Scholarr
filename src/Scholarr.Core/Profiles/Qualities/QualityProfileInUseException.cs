using System.Net;
using Scholarr.Core.Exceptions;

namespace Scholarr.Core.Profiles.Qualities
{
    public class QualityProfileInUseException : NzbDroneClientException
    {
        public QualityProfileInUseException(string name)
            : base(HttpStatusCode.BadRequest, "Profile [{0}] is in use.", name)
        {
        }
    }
}
