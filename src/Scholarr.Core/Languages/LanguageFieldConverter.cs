using System.Collections.Generic;
using Scholarr.Core.Annotations;

namespace Scholarr.Core.Languages
{
    public class LanguageFieldConverter
    {
        public List<FieldSelectOption> GetSelectOptions()
        {
            return Language.All.ConvertAll(v => new FieldSelectOption { Value = v.Id, Name = v.Name });
        }
    }
}
