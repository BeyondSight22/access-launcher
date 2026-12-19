namespace AccessLauncher;

// A document handed from Files to the Word Processor:
// pressing Enter on a .docx file in Files opens it in
// the Word Processor instead of Microsoft Word.
public static class PendingDocument
{
    public static string? Path { get; set; }
}
