using System.IO.Abstractions;
using Scholarr.Core.Parser.Model;

namespace Scholarr.Core.MediaFiles
{
    public interface IMetadataTagService
    {
        ParsedTrackInfo ReadTags(IFileInfo file);
    }

    // Reads the tags import uses to identify a file; Scholarr doesn't write tags into files
    public class MetadataTagService : IMetadataTagService
    {
        private readonly IAudioTagService _audioTagService;
        private readonly IEBookTagService _eWorkTagService;

        public MetadataTagService(IAudioTagService audioTagService,
            IEBookTagService eBookTagService)
        {
            _audioTagService = audioTagService;
            _eWorkTagService = eBookTagService;
        }

        public ParsedTrackInfo ReadTags(IFileInfo file)
        {
            if (MediaFileExtensions.AudioExtensions.Contains(file.Extension))
            {
                return _audioTagService.ReadTags(file.FullName);
            }
            else
            {
                return _eWorkTagService.ReadTags(file);
            }
        }
    }
}
