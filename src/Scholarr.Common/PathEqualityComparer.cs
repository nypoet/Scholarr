using System.Collections.Generic;
using Scholarr.Common.EnvironmentInfo;
using Scholarr.Common.Extensions;

namespace Scholarr.Common
{
    public class PathEqualityComparer : IEqualityComparer<string>
    {
        public static readonly PathEqualityComparer Instance = new PathEqualityComparer();

        private PathEqualityComparer()
        {
        }

        public bool Equals(string x, string y)
        {
            return x.PathEquals(y);
        }

        public int GetHashCode(string obj)
        {
            if (OsInfo.IsWindows)
            {
                return obj.CleanFilePath().ToLower().GetHashCode();
            }

            return obj.CleanFilePath().GetHashCode();
        }
    }
}
