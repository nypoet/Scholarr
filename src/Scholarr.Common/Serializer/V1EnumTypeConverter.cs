using System;
using System.ComponentModel;
using System.Globalization;
using Scholarr.Common.ApiNames;

namespace Scholarr.Common.Serializer
{
    // For an enum in the address of a request: takes the names /api/v1 has for its values too
    public class V1EnumTypeConverter : EnumConverter
    {
        public V1EnumTypeConverter(Type type)
            : base(type)
        {
        }

        public override object ConvertFrom(ITypeDescriptorContext context, CultureInfo culture, object value)
        {
            return base.ConvertFrom(context, culture, value is string text ? NameTranslator.ToV2.Value(text) ?? text : value);
        }
    }
}
