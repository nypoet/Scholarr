using Scholarr.Core.CustomFormats;
using Scholarr.Core.Datastore;

namespace Scholarr.Core.Profiles
{
    public class ProfileFormatItem : IEmbeddedDocument
    {
        public CustomFormat Format { get; set; }
        public int Score { get; set; }
    }
}
