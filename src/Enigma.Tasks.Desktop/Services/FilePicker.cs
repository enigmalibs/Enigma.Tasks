using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Platform.Storage;
using Enigma.Avalonia.Desktop.Services;
using Enigma.Tasks.Desktop.Resources;
using Enigma.Tasks.Core.Backup;
using Enigma.Tasks.Core.Serialization;
using Enigma.Tasks.Core.Workspace;

namespace Enigma.Tasks.Desktop.Services;

/// <summary>
/// Default <see cref="IFilePicker"/>, over the control library's file dialogs.
/// </summary>
public sealed class FilePicker : IFilePicker
{
    private static readonly FilePickerFileType ListFiles = new(Strings.FileTypeLists)
    {
        Patterns = ["*.json", "*.md", "*.markdown", "*.txt"],
        MimeTypes = ["application/json", "text/markdown", "text/plain"],
    };

    private static readonly FilePickerFileType JsonFiles = new(Strings.FileTypeJson)
    {
        Patterns = ["*.json"],
        MimeTypes = ["application/json"],
    };

    private static readonly FilePickerFileType MarkdownFiles = new(Strings.FileTypeMarkdown)
    {
        Patterns = ["*.md", "*.markdown"],
        MimeTypes = ["text/markdown"],
    };

    private readonly IFileDialogService _files;

    /// <summary>
    /// Initialises a new instance.
    /// </summary>
    /// <param name="files">The file dialogs.</param>
    public FilePicker(IFileDialogService files)
    {
        ArgumentNullException.ThrowIfNull(files);

        _files = files;
    }

    /// <inheritdoc />
    public async Task<string?> PickListToOpenAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        IEnumerable<string> picked = await _files.ShowOpenFileDialogAsync(
            title: Strings.ImportFileTitle,
            allowMultiple: false,
            fileTypeFilter: [ListFiles, JsonFiles, MarkdownFiles, FilePickerFileTypes.All]);

        return picked.FirstOrDefault();
    }

    /// <inheritdoc />
    public async Task<string?> PickDestinationAsync(
        string suggestedFileName,
        ListFormat format,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        bool markdown = format == ListFormat.Markdown;

        return await _files.ShowSaveFileDialogAsync(
            title: markdown ? Strings.ExportMarkdownTitle : Strings.ExportJsonTitle,
            suggestedFileName: suggestedFileName,
            defaultExtension: markdown ? ListFileName.MarkdownExtension[1..] : ListFileName.JsonExtension[1..],
            fileTypeChoices: markdown ? [MarkdownFiles] : [JsonFiles]);
    }

    /// <inheritdoc />
    public async Task<string?> PickBackupDestinationAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        return await _files.ShowSaveFileDialogAsync(
            title: Strings.BackupExportTitle,
            suggestedFileName: BackupFile.SuggestedName,
            defaultExtension: ListFileName.JsonExtension[1..],
            fileTypeChoices: [JsonFiles]);
    }

    /// <inheritdoc />
    public async Task<string?> PickBackupToOpenAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        IEnumerable<string> picked = await _files.ShowOpenFileDialogAsync(
            title: Strings.BackupImportTitle,
            allowMultiple: false,
            fileTypeFilter: [JsonFiles]);

        return picked.FirstOrDefault();
    }
}
