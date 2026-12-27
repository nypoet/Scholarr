using System.Collections.Generic;
using System.Linq;
using Scholarr.Common.EnsureThat;
using Scholarr.Core.Parser.Model;

namespace Scholarr.Core.MediaFiles.WorkImport
{
    public class ImportResult
    {
        public ImportDecision<LocalWork> ImportDecision { get; private set; }
        public List<string> Errors { get; private set; }

        public ImportResultType Result
        {
            get
            {
                if (Errors.Any())
                {
                    if (ImportDecision.Approved)
                    {
                        return ImportResultType.Skipped;
                    }

                    return ImportResultType.Rejected;
                }

                return ImportResultType.Imported;
            }
        }

        public ImportResult(ImportDecision<LocalWork> importDecision, params string[] errors)
        {
            Ensure.That(importDecision, () => importDecision).IsNotNull();

            ImportDecision = importDecision;
            Errors = errors.ToList();
        }
    }
}
