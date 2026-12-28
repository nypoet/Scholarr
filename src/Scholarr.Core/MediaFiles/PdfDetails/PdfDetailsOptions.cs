namespace Scholarr.Core.MediaFiles.PdfDetails
{
    public enum WritePdfDetails
    {
        Never = 0,
        OnImport = 1,
        OnImportAndChange = 2
    }

    public enum ExistingPdfDetails
    {
        Replace = 0,
        FillGaps = 1
    }
}
