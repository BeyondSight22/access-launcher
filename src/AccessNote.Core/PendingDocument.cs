namespace AccessNote;

// A document handed from Access Files to the Word Processor:
// pressing Enter on a .docx file in Access Files opens it in
// the Word Processor instead of Microsoft Word.
public static class PendingDocument
{
    public static string? Path { get; set; }
}
