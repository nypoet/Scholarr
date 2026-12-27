using Microsoft.AspNetCore.Mvc;
using Scholarr.Api.V1.Author;
using Scholarr.Api.V1.Books;
using Scholarr.Common.Extensions;
using Scholarr.Core.Parser;
using Scholarr.Http;

namespace Scholarr.Api.V1.Parse
{
    [V1ApiController]
    public class ParseController : Controller
    {
        private readonly IParsingService _parsingService;

        public ParseController(IParsingService parsingService)
        {
            _parsingService = parsingService;
        }

        [HttpGet]
        public ParseResource Parse(string title)
        {
            if (title.IsNullOrWhiteSpace())
            {
                return null;
            }

            var parsedWorkInfo = Parser.ParseWorkTitle(title);

            if (parsedWorkInfo == null)
            {
                return new ParseResource
                {
                    Title = title
                };
            }

            var remoteWork = _parsingService.Map(parsedWorkInfo);

            if (remoteWork != null)
            {
                return new ParseResource
                {
                    Title = title,
                    ParsedBookInfo = remoteWork.ParsedBookInfo,
                    Author = remoteWork.Researcher.ToResource(),
                    Books = remoteWork.Books.ToResource()
                };
            }
            else
            {
                return new ParseResource
                {
                    Title = title,
                    ParsedBookInfo = parsedWorkInfo
                };
            }
        }
    }
}
