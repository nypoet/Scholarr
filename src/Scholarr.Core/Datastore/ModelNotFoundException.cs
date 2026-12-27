using System;
using Scholarr.Common.Exceptions;

namespace Scholarr.Core.Datastore
{
    public class ModelNotFoundException : ScholarrException
    {
        public ModelNotFoundException(Type modelType, int modelId)
            : base("{0} with ID {1} does not exist", modelType.Name, modelId)
        {
        }
    }
}
