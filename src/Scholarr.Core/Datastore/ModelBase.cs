using System.Diagnostics;

namespace Scholarr.Core.Datastore
{
    [DebuggerDisplay("{GetType().FullName} ID = {Id}")]
    public abstract class ModelBase
    {
        public int Id { get; set; }
    }
}
