using System.Collections.Generic;
using System.Linq;
using Scholarr.Common.Extensions;
using Scholarr.Core.DecisionEngine;

namespace Scholarr.Core.MediaFiles.WorkImport
{
    public class ImportDecision<T>
    {
        public T Item { get; private set; }
        public IList<Rejection> Rejections { get; private set; }

        public bool Approved => Rejections.Empty();

        public ImportDecision(T localTrack, params Rejection[] rejections)
        {
            Item = localTrack;
            Rejections = rejections.ToList();
        }

        public void Reject(Rejection rejection)
        {
            Rejections.Add(rejection);
        }
    }
}
