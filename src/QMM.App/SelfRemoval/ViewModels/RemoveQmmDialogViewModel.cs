using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using QMM.App.Dialogs.ViewModels;
using QMM.Core.SelfRemoval.Models;

namespace QMM.App.SelfRemoval.ViewModels;

/// <summary>
/// The Linux "Remove QMM from this computer" dialog: removes the desktop entries, and asks whether to delete QMM's data
/// and the AppImage too (both unchecked). Its result is the answers; Cancel or closing gives none.
/// </summary>
public sealed partial class RemoveQmmDialogViewModel : DialogViewModel<QmmRemovalRequest>
{
    /// <summary>
    /// Creates the dialog for <paramref name="options" />.
    /// </summary>
    public RemoveQmmDialogViewModel(QmmRemovalOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        DataFolder = options.DataFolder;
        AppImageFile = options.AppImageFile;
        LeftOverFolder = options.AppImageFile is null ? options.ApplicationLocation : null;
        RemoveCommand = new RelayCommand(() => Close(new QmmRemovalRequest(DeleteData && CanDeleteData, DeleteAppImage && CanDeleteAppImage)));
        CancelCommand = new RelayCommand(() => Close(null));
    }

    /// <inheritdoc />
    public override string Title => "Remove QMM from this computer";

    /// <summary>
    /// QMM's data folder, or <see langword="null" /> when this run uses another one, which is never deleted.
    /// </summary>
    public string? DataFolder { get; }

    /// <summary>
    /// Whether the data can be deleted.
    /// </summary>
    public bool CanDeleteData => DataFolder is not null;

    /// <summary>
    /// "Also delete QMM's data".
    /// </summary>
    [ObservableProperty]
    public partial bool DeleteData { get; set; }

    /// <summary>
    /// The AppImage QMM runs from, or <see langword="null" /> for the tar.gz.
    /// </summary>
    public string? AppImageFile { get; }

    /// <summary>
    /// Whether the AppImage can be deleted.
    /// </summary>
    public bool CanDeleteAppImage => AppImageFile is not null;

    /// <summary>
    /// "Also delete the AppImage".
    /// </summary>
    [ObservableProperty]
    public partial bool DeleteAppImage { get; set; }

    /// <summary>
    /// The tar.gz folder the user deletes afterwards, or <see langword="null" /> for the AppImage.
    /// </summary>
    public string? LeftOverFolder { get; }

    /// <summary>
    /// "Afterwards, delete QMM's folder yourself: …", for the tar.gz.
    /// </summary>
    public string? LeftOverMessage => LeftOverFolder is null ? null : $"Afterwards, delete QMM's folder yourself: {LeftOverFolder}";

    /// <summary>
    /// Whether to tell the user to delete <see cref="LeftOverFolder" />.
    /// </summary>
    public bool HasLeftOverFolder => LeftOverFolder is not null;

    /// <summary>
    /// Removes QMM as the check boxes say.
    /// </summary>
    public IRelayCommand RemoveCommand { get; }

    /// <summary>
    /// Removes nothing.
    /// </summary>
    public IRelayCommand CancelCommand { get; }
}