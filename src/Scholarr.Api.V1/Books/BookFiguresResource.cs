using System.Collections.Generic;

namespace Scholarr.Api.V1.Books
{
    public class BookFiguresResource
    {
        // 0 is no figure, and the figures count from 1
        public int Selected { get; set; }

        // As data URIs
        public List<string> Figures { get; set; }
    }

    public class ChooseFigureResource
    {
        // Empty is the automatic choice, 0 is no figure
        public int? Figure { get; set; }
    }
}
