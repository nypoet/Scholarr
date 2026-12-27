using System;
using Microsoft.AspNetCore.Mvc;

namespace Scholarr.Http.REST.Attributes
{
    [AttributeUsage(AttributeTargets.Method)]
    public class RestPostByIdAttribute : HttpPostAttribute
    {
    }
}
