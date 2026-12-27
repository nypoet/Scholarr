using Scholarr.Core.Parser.Model;

namespace Scholarr.Core.MediaFiles
{
    public interface IAudioTagService
    {
        ParsedTrackInfo ReadTags(string file);
    }

    public class AudioTagService : IAudioTagService
    {
        public AudioTag ReadAudioTag(string path)
        {
            return new AudioTag(path);
        }

        public ParsedTrackInfo ReadTags(string path)
        {
            return new AudioTag(path);
        }
    }
}
