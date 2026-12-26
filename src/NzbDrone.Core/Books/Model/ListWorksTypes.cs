namespace NzbDrone.Core.Books
{
    // Which of a researcher's works a refresh brings in (#106)
    public enum ListWorksTypes
    {
        All,

        // Only works added one by one or by an import list
        Added
    }
}
