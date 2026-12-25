using System.IO.Compression;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using HRManager.Application.Common;

namespace HRManager.Application.Recruitment;

public sealed record ParsedCvData(string CandidateName, string Email, string Phone, string CvText);

public interface ICvParser
{
    Result<ParsedCvData> Parse(string fileName, byte[] content);
}

public sealed partial class CvParser : ICvParser
{
    private const int MaxFileBytes = 5 * 1024 * 1024;
    private const int MaxStoredTextLength = 20_000;

    public Result<ParsedCvData> Parse(string fileName, byte[] content)
    {
        var errors = new List<ResultError>();
        if (string.IsNullOrWhiteSpace(fileName))
            errors.Add(new ResultError(ResultErrorType.Validation, "CV file name is required."));

        if (content.Length == 0)
            errors.Add(new ResultError(ResultErrorType.Validation, "CV file is required."));
        else if (content.Length > MaxFileBytes)
            errors.Add(new ResultError(ResultErrorType.Validation, "CV file must be 5 MB or smaller."));

        if (errors.Count > 0)
            return Result.Failure<ParsedCvData>(errors);

        var extension = Path.GetExtension(fileName.Trim()).ToLowerInvariant();
        string? extracted;
        switch (extension)
        {
            case ".docx":
                extracted = ExtractDocxText(content);
                break;
            case ".pdf":
                extracted = ExtractPdfText(content);
                break;
            case ".txt" or ".md" or ".csv":
                extracted = DecodeText(content);
                break;
            default:
                return Result.Failure<ParsedCvData>(
                    new ResultError(
                        ResultErrorType.Validation,
                        "Unsupported CV file type. Use PDF, DOCX, TXT, MD, or CSV."));
        }

        var text = extracted is null ? string.Empty : Normalize(extracted);
        if (string.IsNullOrWhiteSpace(text))
        {
            return Result.Failure<ParsedCvData>(
                new ResultError(
                    ResultErrorType.Validation,
                    "Could not extract text from the CV file."));
        }

        var emailMatch = EmailRegex().Match(text);
        var email = emailMatch.Success ? emailMatch.Value.Trim() : string.Empty;
        var phone = ExtractPhone(text, email);
        var name = ExtractName(text, email, phone);
        var storedText = text.Length > MaxStoredTextLength
            ? text[..MaxStoredTextLength]
            : text;
        return Result.Success(new ParsedCvData(name, email, phone, storedText));
    }

    private static string? DecodeText(byte[] content) => Encoding.UTF8.GetString(content);

    private static string? ExtractDocxText(byte[] content)
    {
        try
        {
            using var stream = new MemoryStream(content, writable: false);
            using var archive = new ZipArchive(stream, ZipArchiveMode.Read);
            var entry = archive.GetEntry("word/document.xml");
            if (entry is null)
                return null;

            using var documentStream = entry.Open();
            var document = XDocument.Load(documentStream);
            var paragraphs = document
                .Descendants()
                .Where(element => element.Name.LocalName == "p")
                .Select(paragraph => string.Concat(paragraph
                    .Descendants()
                    .Where(element => element.Name.LocalName == "t")
                    .Select(element => element.Value)))
                .Where(paragraph => !string.IsNullOrWhiteSpace(paragraph));
            return string.Join('\n', paragraphs);
        }
        catch (Exception exception) when (exception is InvalidDataException or IOException or System.Xml.XmlException)
        {
            return null;
        }
    }

    private static string? ExtractPdfText(byte[] content)
    {
        var raw = Encoding.Latin1.GetString(content);
        var chunks = new List<string>();
        foreach (Match streamMatch in PdfStreamRegex().Matches(raw))
        {
            var streamText = Encoding.Latin1.GetString(
                Encoding.Latin1.GetBytes(streamMatch.Groups["data"].Value));
            var decoded = TryDecompress(Encoding.Latin1.GetBytes(streamText)) ?? streamText;
            foreach (Match block in PdfTextBlockRegex().Matches(decoded))
            {
                var strings = PdfLiteralRegex().Matches(block.Groups["body"].Value)
                    .Select(match => UnescapePdfString(match.Groups["text"].Value))
                    .Where(value => !string.IsNullOrWhiteSpace(value))
                    .ToList();
                if (strings.Count > 0)
                    chunks.Add(string.Join('\n', strings));
            }
        }

        return chunks.Count == 0 ? null : string.Join('\n', chunks);
    }

    private static string? TryDecompress(byte[] bytes)
    {
        try
        {
            using var input = new MemoryStream(bytes, writable: false);
            using var zlib = new ZLibStream(input, CompressionMode.Decompress);
            using var output = new MemoryStream();
            zlib.CopyTo(output);
            return Encoding.Latin1.GetString(output.ToArray());
        }
        catch (InvalidDataException)
        {
            return null;
        }
    }

    private static string UnescapePdfString(string value)
    {
        var builder = new StringBuilder(value.Length);
        for (var index = 0; index < value.Length; index++)
        {
            if (value[index] != '\\' || index == value.Length - 1)
            {
                builder.Append(value[index]);
                continue;
            }

            index++;
            builder.Append(value[index] switch
            {
                'n' => '\n',
                'r' => '\r',
                't' => '\t',
                '(' => '(',
                ')' => ')',
                '\\' => '\\',
                var other => other
            });
        }

        return builder.ToString();
    }

    private static string Normalize(string text) =>
        text.Replace("\r\n", "\n", StringComparison.Ordinal)
            .Replace('\r', '\n')
            .Trim();

    private static string ExtractPhone(string text, string email)
    {
        var withoutEmail = string.IsNullOrEmpty(email)
            ? text
            : text.Replace(email, " ", StringComparison.OrdinalIgnoreCase);
        foreach (Match match in PhoneRegex().Matches(withoutEmail))
        {
            var digits = match.Value.Count(char.IsDigit);
            if (digits is >= 7 and <= 15)
                return match.Value.Trim();
        }

        return string.Empty;
    }

    private static string ExtractName(string text, string email, string phone)
    {
        foreach (var rawLine in text.Split('\n'))
        {
            var line = rawLine.Trim();
            if (line.Length > 100)
                continue;

            if ((!string.IsNullOrEmpty(email) && line.Contains(email, StringComparison.OrdinalIgnoreCase))
                || (!string.IsNullOrEmpty(phone) && line.Contains(phone, StringComparison.Ordinal))
                || line.Contains("http://", StringComparison.OrdinalIgnoreCase)
                || line.Contains("https://", StringComparison.OrdinalIgnoreCase)
                || line.Contains('@', StringComparison.Ordinal)
                || HeadingRegex().IsMatch(line))
            {
                continue;
            }

            line = NameLabelRegex().Replace(line, string.Empty).Trim();
            if (line.Length == 0 || line.Count(char.IsLetter) < 2 || line.Count(char.IsDigit) > 3)
                continue;

            return line;
        }

        return string.Empty;
    }

    [GeneratedRegex(@"[A-Z0-9._%+-]+@[A-Z0-9.-]+\.[A-Z]{2,}", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex EmailRegex();

    [GeneratedRegex(@"(?<![\w@])\+?\d(?:[\d \t().-]{5,}\d)(?![\w@])", RegexOptions.CultureInvariant)]
    private static partial Regex PhoneRegex();

    [GeneratedRegex(@"^(curriculum vitae|resume|résumé|cv|profile|personal information|contact|skills|experience|education)$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex HeadingRegex();

    [GeneratedRegex(@"^(name|nome|candidate|candidato)\s*[:\-]\s*", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex NameLabelRegex();

    [GeneratedRegex(@"stream\r?\n(?<data>.*?)\r?\nendstream", RegexOptions.Singleline | RegexOptions.CultureInvariant)]
    private static partial Regex PdfStreamRegex();

    [GeneratedRegex(@"BT(?<body>.*?)ET", RegexOptions.Singleline | RegexOptions.CultureInvariant)]
    private static partial Regex PdfTextBlockRegex();

    [GeneratedRegex(@"\((?<text>(?:\\.|[^\\()])*)\)", RegexOptions.CultureInvariant)]
    private static partial Regex PdfLiteralRegex();
}
