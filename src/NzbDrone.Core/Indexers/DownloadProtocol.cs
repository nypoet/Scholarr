namespace NzbDrone.Core.Indexers
{
    public enum DownloadProtocol
    {
        Unknown = 0,
        Usenet = 1,
        Torrent = 2,

        // Files fetched straight from open-access links by Scholarr itself (#64)
        Direct = 3
    }
}
