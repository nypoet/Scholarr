using System.IO.Abstractions;
using NzbDrone.Core.Parser.Model;

namespace NzbDrone.Core.MediaFiles
{
    public interface IMetadataTagService
    {
        ParsedTrackInfo ReadTags(IFileInfo file);
    }

    // Reads the tags import uses to identify a file; Scholarr doesn't write tags into files
    public class MetadataTagService : IMetadataTagService
    {
        private readonly IAudioTagService _audioTagService;
        private readonly IEBookTagService _eBookTagService;

        public MetadataTagService(IAudioTagService audioTagService,
            IEBookTagService eBookTagService)
        {
            _audioTagService = audioTagService;
            _eBookTagService = eBookTagService;
        }

        public ParsedTrackInfo ReadTags(IFileInfo file)
        {
            if (MediaFileExtensions.AudioExtensions.Contains(file.Extension))
            {
                return _audioTagService.ReadTags(file.FullName);
            }
            else
            {
                return _eBookTagService.ReadTags(file);
            }
        }
    }
}
