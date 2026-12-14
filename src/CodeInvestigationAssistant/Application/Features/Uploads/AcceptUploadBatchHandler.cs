using System.IO.Compression;
using System.Text;
using CodeInvestigationAssistant.Application.Features.Sessions;

namespace CodeInvestigationAssistant.Application.Features.Uploads;

internal sealed class AcceptUploadBatchHandler : IAcceptUploadBatchHandler
{
    #region Member Variables

    /// <summary>Represents the <see cref="ISessionStore"/> that owns snapshot publication.</summary>
    private readonly ISessionStore _sessions;

    /// <summary>Represents the <see cref="UTF8Encoding"/> that rejects malformed uploads.</summary>
    private static readonly UTF8Encoding StrictUtf8 = new(false, true);

    #endregion

    #region Constructors

    /// <param name="sessions">The <see cref="ISessionStore"/> that represents session and upload state.</param>
    public AcceptUploadBatchHandler(ISessionStore sessions)
    {
        _sessions = sessions ?? throw new ArgumentNullException(nameof(sessions));
    }

    #endregion

    #region Upload Methods

    /// <summary>Represents the method that stages and atomically accepts a batch of source files.</summary>
    public async Task<SourceSnapshot> AcceptAsync(string owner, Guid sessionId, IAsyncEnumerable<UploadPart> parts, CancellationToken cancellationToken)
    {
        _sessions.BeginUpload(owner, sessionId);
        try
        {
            var lifetime = _sessions.Access(owner, sessionId, false, session => session.Lifetime.Token);
            using var linked = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, lifetime);
            var files = await ReadBatchAsync(parts, linked.Token);
            linked.Token.ThrowIfCancellationRequested();
            return _sessions.PublishUpload(owner, sessionId, files);
        }
        catch (Exception exception) when (exception is InvalidDataException or DecoderFallbackException or NotSupportedException)
        {
            throw new InvestigationException("The batch contains invalid UTF-8 text or an unsupported ZIP entry.");
        }
        finally
        {
            _sessions.EndUpload(sessionId);
        }
    }

    /// <summary>Represents the method that stages a bounded batch before publication.</summary>
    private static async Task<SourceFile[]> ReadBatchAsync(IAsyncEnumerable<UploadPart> parts, CancellationToken cancellationToken)
    {
        var files = new Dictionary<string, SourceFile>(StringComparer.OrdinalIgnoreCase);
        var submitted = 0;
        var expanded = 0;
        var entries = 0;
        var partsRead = 0;
        await foreach (var part in parts.WithCancellation(cancellationToken))
        {
            if (++partsRead > InvestigationLimits.Entries)
                throw new InvestigationException("The upload contains too many files.");
            var name = NormalizePath(part.Name);
            var zip = name.EndsWith(".zip", StringComparison.OrdinalIgnoreCase);
            var allowance = InvestigationLimits.SubmittedBytes - submitted;
            var limit = zip ? allowance : Math.Min(allowance, InvestigationLimits.FileBytes);
            using var bytes = await ReadBoundedAsync(part.Content, limit, cancellationToken);
            submitted += (int)bytes.Length;
            bytes.Position = 0;

            if (zip)
            {
                using var archive = new ZipArchive(bytes, ZipArchiveMode.Read);
                foreach (var entry in archive.Entries)
                {
                    CheckCount(++entries);
                    var directory = entry.FullName.EndsWith('/');
                    var path = NormalizePath(directory ? entry.FullName[..^1] : entry.FullName);
                    ValidateArchiveEntry(entry, directory);
                    if (directory)
                        continue;

                    var remaining = Math.Min(InvestigationLimits.FileBytes, InvestigationLimits.ExpandedBytes - expanded);
                    if (entry.Length > remaining)
                        throw new InvestigationException("The ZIP exceeds the allowed expanded size.");
                    using var input = entry.Open();
                    using var content = await ReadBoundedAsync(input, remaining, cancellationToken);
                    expanded += (int)content.Length;
                    AddFile(files, path, content);
                }
            }
            else
            {
                CheckCount(++entries);
                expanded += (int)bytes.Length;
                if (expanded > InvestigationLimits.ExpandedBytes)
                    throw new InvestigationException("The batch exceeds the allowed expanded size.");
                AddFile(files, name, bytes);
            }
        }

        if (files.Count == 0)
            throw new InvestigationException("Select at least one source file.");
        return files.Values.ToArray();
    }

    /// <summary>Represents the method that checks the batch entry count.</summary>
    private static void CheckCount(int count)
    {
        if (count > InvestigationLimits.Entries)
            throw new InvestigationException("The batch contains too many entries.");
    }

    /// <summary>Represents the method that rejects archive objects outside the regular file contract.</summary>
    private static void ValidateArchiveEntry(ZipArchiveEntry entry, bool directory)
    {
        var unixType = (entry.ExternalAttributes >> 16) & 0xF000;
        var expected = directory ? 0x4000 : 0x8000;
        if (entry.IsEncrypted || (unixType != 0 && unixType != expected) || (entry.ExternalAttributes & 0x400) != 0 ||
            (!directory && entry.FullName.EndsWith(".zip", StringComparison.OrdinalIgnoreCase)))
            throw new InvestigationException("The ZIP contains a nested archive, link, or unsupported entry.");
    }

    /// <summary>Represents the method that reads actual bytes up to the available budget.</summary>
    private static async Task<MemoryStream> ReadBoundedAsync(Stream input, int maximum, CancellationToken cancellationToken)
    {
        var data = new MemoryStream();
        try
        {
            var buffer = new byte[16 * 1024];
            int read;
            while ((read = await input.ReadAsync(buffer, cancellationToken)) != 0)
            {
                if (read > maximum - data.Length)
                    throw new InvestigationException("The upload exceeds its size limit.");
                data.Write(buffer, 0, read);
            }
            return data;
        }
        catch
        {
            data.Dispose();
            throw;
        }
    }

    #endregion

    #region Source Normalization Methods

    /// <summary>Represents the method that validates a logical path without accessing the filesystem.</summary>
    private static string NormalizePath(string raw)
    {
        var path = raw.Replace('\\', '/').Normalize(NormalizationForm.FormC);
        if (path.Length > 240 || path.Contains(':') || path.Any(char.IsControl) ||
            path.Split('/').Any(segment => segment is "" or "." or ".." || segment.Trim() != segment || segment.EndsWith('.')))
            throw new InvestigationException("The batch contains an unsafe or ambiguous path.");
        return path;
    }

    /// <summary>Represents the method that indexes one normalized text file.</summary>
    private static void AddFile(Dictionary<string, SourceFile> files, string path, MemoryStream bytes)
    {
        var content = bytes.GetBuffer().AsSpan(0, (int)bytes.Length);
        if (content.StartsWith(new byte[] { 0x50, 0x4B, 0x03, 0x04 }))
            throw new InvestigationException("Nested archives are unsupported.");

        var text = StrictUtf8.GetString(content).TrimStart('\uFEFF').ReplaceLineEndings("\n");
        if (text.Any(character => char.IsControl(character) && character is not ('\n' or '\t' or '\f')))
            throw new InvestigationException("The batch contains unsupported binary data.");
        var lines = text.Split('\n');
        if (lines.Length > 50_000)
            throw new InvestigationException("A source file exceeds the supported line count.");
        if (!files.TryAdd(path, new SourceFile(path, text, lines, StrictUtf8.GetByteCount(text))))
            throw new InvestigationException("The batch contains duplicate logical paths.");
    }

    #endregion
}
