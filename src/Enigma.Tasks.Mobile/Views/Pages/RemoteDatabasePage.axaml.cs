using Avalonia;
using Avalonia.Controls;
using Enigma.Tasks.Mobile.ViewModels.Pages;

namespace Enigma.Tasks.Mobile.Views.Pages;

/// <summary>
/// The connection to a remote database: its fields, its test and its removal.
/// </summary>
public partial class RemoteDatabasePage : ContentPage
{
    /// <summary>
    /// Initialises a new instance.
    /// </summary>
    public RemoteDatabasePage() => InitializeComponent();

    /// <inheritdoc />
    /// <remarks>
    /// Leaving the page takes it out of the tree; switching to another application, to copy a password for
    /// instance, does not.
    /// </remarks>
    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        (DataContext as RemoteDatabasePageViewModel)?.ForgetTypedSecrets();

        base.OnDetachedFromVisualTree(e);
    }
}
