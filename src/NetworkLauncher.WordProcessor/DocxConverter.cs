using System;
using System.Linq;
using System.Windows;
using System.Windows.Documents;
using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;
using WpfParagraph = System.Windows.Documents.Paragraph;
using WpfRun = System.Windows.Documents.Run;
using WordParagraph = DocumentFormat.OpenXml.Wordprocessing.Paragraph;
using WordRun = DocumentFormat.OpenXml.Wordprocessing.Run;

namespace AccessLauncher;

// Reads and writes .docx files for the Network Word
// Processor, keeping paragraphs, headings, bold, italic,
// underline, font size, and alignment. From the old
// in-launcher The Writing Desk in git history.
internal static class DocxConverter
{
    public static void Save(FlowDocument document, string path)
    {
        using var wordDocument = WordprocessingDocument.Create(
            path, WordprocessingDocumentType.Document);
        var mainPart = wordDocument.AddMainDocumentPart();
        mainPart.Document = new Document();
        var body = mainPart.Document.AppendChild(new Body());

        foreach (var block in document.Blocks)
        {
            if (block is not WpfParagraph paragraph)
            {
                continue;
            }

            var wordParagraph = body.AppendChild(new WordParagraph());
            var alignment = paragraph.TextAlignment switch
            {
                System.Windows.TextAlignment.Center => JustificationValues.Center,
                System.Windows.TextAlignment.Right => JustificationValues.Right,
                System.Windows.TextAlignment.Justify => JustificationValues.Both,
                _ => JustificationValues.Left
            };
            wordParagraph.ParagraphProperties = new ParagraphProperties(
                new Justification { Val = alignment });
            // Headings ride as paragraph styles so Word and
            // LibreOffice see them as headings too.
            var style = paragraph.FontSize >= 32 ? "Heading1"
                : paragraph.FontSize >= 26 ? "Heading2"
                : paragraph.FontSize >= 22 &&
                  paragraph.FontWeight == FontWeights.Bold ? "Heading3"
                : null;
            if (style is not null)
            {
                wordParagraph.ParagraphProperties.AppendChild(
                    new ParagraphStyleId { Val = style });
            }

            foreach (var inline in paragraph.Inlines)
            {
                if (inline is not WpfRun run || string.IsNullOrEmpty(run.Text))
                {
                    continue;
                }

                var wordRun = wordParagraph.AppendChild(new WordRun());
                var properties = new RunProperties();
                if (run.FontWeight == FontWeights.Bold)
                {
                    properties.AppendChild(new DocumentFormat.OpenXml.Wordprocessing.Bold());
                }

                if (run.FontStyle == FontStyles.Italic)
                {
                    properties.AppendChild(new DocumentFormat.OpenXml.Wordprocessing.Italic());
                }

                if (run.TextDecorations?.Count > 0)
                {
                    properties.AppendChild(new DocumentFormat.OpenXml.Wordprocessing.Underline { Val = UnderlineValues.Single });
                }

                // Word font sizes are half-points.
                properties.AppendChild(new FontSize
                {
                    Val = ((int)Math.Round(run.FontSize * 2)).ToString()
                });
                wordRun.AppendChild(properties);
                wordRun.AppendChild(new Text(run.Text)
                {
                    Space = SpaceProcessingModeValues.Preserve
                });
            }
        }

        mainPart.Document.Save();
    }

    public static FlowDocument Load(string path)
    {
        var document = new FlowDocument();
        using var wordDocument = WordprocessingDocument.Open(path, false);
        var body = wordDocument.MainDocumentPart?.Document?.Body;
        if (body is null)
        {
            return document;
        }

        foreach (var wordParagraph in body.Elements<WordParagraph>())
        {
            var paragraph = new WpfParagraph();
            var styleId = wordParagraph.ParagraphProperties?
                .GetFirstChild<ParagraphStyleId>()?.Val?.Value;
            if (styleId is "Heading1" or "Heading2" or "Heading3")
            {
                paragraph.FontSize = styleId switch
                {
                    "Heading1" => 32.0,
                    "Heading2" => 26.0,
                    _ => 22.0
                };
                paragraph.FontWeight = FontWeights.Bold;
            }
            var alignment = wordParagraph.ParagraphProperties?
                .GetFirstChild<Justification>()?.Val?.Value;
            paragraph.TextAlignment =
                alignment == JustificationValues.Center ? System.Windows.TextAlignment.Center :
                alignment == JustificationValues.Right ? System.Windows.TextAlignment.Right :
                alignment == JustificationValues.Both ? System.Windows.TextAlignment.Justify :
                System.Windows.TextAlignment.Left;

            foreach (var wordRun in wordParagraph.Elements<WordRun>())
            {
                var text = string.Concat(wordRun.Elements<Text>().Select(t => t.Text));
                if (text.Length == 0)
                {
                    continue;
                }

                var run = new WpfRun(text);
                var properties = wordRun.RunProperties;
                if (properties?.GetFirstChild<DocumentFormat.OpenXml.Wordprocessing.Bold>() is not null)
                {
                    run.FontWeight = FontWeights.Bold;
                }

                if (properties?.GetFirstChild<DocumentFormat.OpenXml.Wordprocessing.Italic>() is not null)
                {
                    run.FontStyle = FontStyles.Italic;
                }

                if (properties?.GetFirstChild<DocumentFormat.OpenXml.Wordprocessing.Underline>() is not null)
                {
                    run.TextDecorations = TextDecorations.Underline;
                }

                var size = properties?.GetFirstChild<FontSize>()?.Val?.Value;
                if (int.TryParse(size, out var halfPoints) && halfPoints > 0)
                {
                    run.FontSize = halfPoints / 2.0;
                }

                paragraph.Inlines.Add(run);
            }

            document.Blocks.Add(paragraph);
        }

        if (document.Blocks.Count == 0)
        {
            document.Blocks.Add(new WpfParagraph());
        }

        return document;
    }
}
