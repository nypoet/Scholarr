namespace NzbDrone.Core.Books
{
    // Which version of a work a copy is (#62), from OpenAlex's locations[].version; the quality
    // ladder (#52) ranks them
    public enum VersionType
    {
        Unknown = 0,
        Preprint = 1,
        Accepted = 2,
        Published = 3
    }
}
