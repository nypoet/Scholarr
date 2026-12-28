using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;
using Scholarr.Common.Extensions;

namespace Scholarr.Core.MediaFiles.PdfDetails
{
    // XMP, the XML block of details in a PDF. What Scholarr doesn't write stays as it was.
    public class XmpDetails
    {
        private const string PrismBase = "http://prismstandard.org/namespaces/basic/";

        private static readonly XNamespace X = "adobe:ns:meta/";
        private static readonly XNamespace Rdf = "http://www.w3.org/1999/02/22-rdf-syntax-ns#";
        private static readonly XNamespace Dc = "http://purl.org/dc/elements/1.1/";
        private static readonly XNamespace Pdf = "http://ns.adobe.com/pdf/1.3/";
        private static readonly XNamespace Xmp = "http://ns.adobe.com/xap/1.0/";

        private static readonly Regex PdfDate = new (@"^D:(\d{4})(\d\d)(\d\d)(\d\d)(\d\d)(\d\d)(Z|[+-])?(?:(\d\d)'?(\d\d)?'?)?", RegexOptions.Compiled);

        private readonly XElement _root;
        private readonly XElement _rdf;
        private readonly XElement _added;
        private readonly XNamespace _prism;

        public XmpDetails(byte[] xml)
        {
            _root = Parse(xml);
            _rdf = _root?.DescendantsAndSelf(Rdf + "RDF").FirstOrDefault();

            if (_rdf == null)
            {
                IsNew = true;
                _rdf = new XElement(Rdf + "RDF", new XAttribute(XNamespace.Xmlns + "rdf", Rdf));
                _root = new XElement(X + "xmpmeta", new XAttribute(XNamespace.Xmlns + "x", X), _rdf);
            }

            // The version of the journal fields that the file uses already
            _prism = _rdf.Descendants().SelectMany(d => d.Attributes().Select(a => a.Name.Namespace).Append(d.Name.Namespace)).FirstOrDefault(n => n.NamespaceName.StartsWith(PrismBase)) ?? PrismBase + "2.0/";
            _added = new XElement(Rdf + "Description",
                new XAttribute(Rdf + "about", _rdf.Elements(Rdf + "Description").Select(d => d.Attribute(Rdf + "about")?.Value).FirstOrDefault(a => a != null) ?? string.Empty),
                new XAttribute(XNamespace.Xmlns + "dc", Dc),
                new XAttribute(XNamespace.Xmlns + "prism", _prism));
        }

        public bool IsNew { get; }

        public string Title => Values("dc:title").FirstOrDefault();
        public string Description => Values("dc:description").FirstOrDefault();
        public List<string> Creators => Values("dc:creator");
        public string Doi => Values("prism:doi").FirstOrDefault();

        public void Set(PaperDetails details, string subject, bool fillGapsOnly)
        {
            void Write(string name, string container, params string[] values)
            {
                values = values.Where(v => v.IsNotNullOrWhiteSpace()).ToArray();

                if (values.Length == 0 || (fillGapsOnly && Values(name).Any()))
                {
                    return;
                }

                foreach (var old in Find(name).ToList())
                {
                    if (old is XElement element)
                    {
                        element.Remove();
                    }
                    else
                    {
                        ((XAttribute)old).Remove();
                    }
                }

                _added.Add(new XElement(Name(name), container == null
                    ? values[0]
                    : new XElement(Rdf + container, values.Select(v => new XElement(Rdf + "li", container == "Alt" ? new XAttribute(XNamespace.Xml + "lang", "x-default") : null, v)))));
            }

            Write("dc:title", "Alt", details.Title);
            Write("dc:creator", "Seq", details.Authors.ToArray());
            Write("dc:description", "Alt", subject);
            Write("dc:publisher", "Bag", details.Publisher);
            Write("dc:date", "Seq", details.Date);
            Write("dc:identifier", null, details.Doi.IsNotNullOrWhiteSpace() ? "doi:" + details.Doi : details.ArxivId.IsNotNullOrWhiteSpace() ? "arXiv:" + details.ArxivId : null);
            Write("dc:relation", "Bag", details.ArxivId.IsNotNullOrWhiteSpace() ? "arXiv:" + details.ArxivId : null);
            Write("prism:doi", null, details.Doi);
            Write("prism:publicationName", null, details.Journal);
            Write("prism:volume", null, details.Volume);
            Write("prism:number", null, details.Issue);
            Write("prism:pageRange", null, details.Pages);
            Write("prism:coverDate", null, details.Date);
        }

        // Readers that find XMP may not look at the older details any more, so a new block needs these too
        public void CopyOlder(Func<string, string> read)
        {
            void Write(XName name, string value)
            {
                if (value.IsNotNullOrWhiteSpace())
                {
                    _added.Add(new XElement(name, new string(value.Where(XmlConvert.IsXmlChar).ToArray())));
                }
            }

            _added.Add(new XAttribute(XNamespace.Xmlns + "pdf", Pdf), new XAttribute(XNamespace.Xmlns + "xmp", Xmp));

            Write(Pdf + "Keywords", read("Keywords"));
            Write(Pdf + "Producer", read("Producer"));
            Write(Xmp + "CreatorTool", read("Creator"));
            Write(Xmp + "CreateDate", IsoDate(read("CreationDate")));
            Write(Xmp + "ModifyDate", IsoDate(read("ModDate")));
        }

        // D:20180719103000+02'00' in a PDF is 2018-07-19T10:30:00+02:00 in XMP
        private static string IsoDate(string date)
        {
            var match = PdfDate.Match(date ?? string.Empty);

            if (!match.Success)
            {
                return null;
            }

            var g = match.Groups;
            var zone = g[8].Success && g[7].Value != "Z" ? $"{g[7].Value}{g[8].Value}:{(g[9].Success ? g[9].Value : "00")}" : g[7].Value;

            return $"{g[1].Value}-{g[2].Value}-{g[3].Value}T{g[4].Value}:{g[5].Value}:{g[6].Value}{zone}";
        }

        public byte[] ToBytes()
        {
            if (_added.Parent == null && _added.HasElements)
            {
                _rdf.Add(_added);
            }

            // The marks around it let programs find the block without reading the PDF
            return Encoding.UTF8.GetBytes("<?xpacket begin=\"\uFEFF\" id=\"W5M0MpCehiHzreSzNTczkc9d\"?>\n" + _root.ToString(SaveOptions.DisableFormatting) + "\n<?xpacket end=\"w\"?>");
        }

        private XName Name(string name)
        {
            return (name.StartsWith("dc:") ? Dc : _prism) + name.Split(':')[1];
        }

        private bool Matches(XName found, string name)
        {
            var wanted = Name(name);

            return found.LocalName == wanted.LocalName &&
                   (found.Namespace == wanted.Namespace || (wanted.Namespace == _prism && found.NamespaceName.StartsWith(PrismBase)));
        }

        // A detail can be written as an element or, in short, as an attribute
        private IEnumerable<XObject> Find(string name)
        {
            var descriptions = _rdf.Elements(Rdf + "Description").ToList();

            return descriptions.Elements().Where(e => Matches(e.Name, name)).Cast<XObject>()
                               .Concat(descriptions.Attributes().Where(a => Matches(a.Name, name)));
        }

        private List<string> Values(string name)
        {
            return Find(name).SelectMany(o => o switch
            {
                XElement e when e.Descendants(Rdf + "li").Any() => e.Descendants(Rdf + "li").Select(l => l.Value),
                XElement e => new[] { e.Value },
                _ => new[] { ((XAttribute)o).Value }
            }).Where(v => v.IsNotNullOrWhiteSpace()).Select(v => v.Trim()).ToList();
        }

        private static XElement Parse(byte[] xml)
        {
            if (xml == null)
            {
                return null;
            }

            try
            {
                // The PDF is somebody else's: no DTDs and nothing from outside
                using var reader = XmlReader.Create(new MemoryStream(xml), new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null });

                return XDocument.Load(reader).Root;
            }
            catch (XmlException)
            {
                return null;
            }
        }
    }
}
