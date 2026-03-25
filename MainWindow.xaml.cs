using System.Collections.Specialized;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using AgoraVideoCall.Helpers;
using AgoraVideoCall.Models;
using AgoraVideoCall.ViewModels;

namespace AgoraVideoCall;

/// <summary>
/// Code-behind for <see cref="MainWindow"/>.
/// Handles creation of <see cref="VideoHwndHost"/> controls for both the
/// local preview and remote participants, and wires them to the ViewModel.
/// </summary>
public partial class MainWindow : Window
{
    private readonly MainViewModel _viewModel;
    private VideoHwndHost? _localVideoHost;

    // Maps remote UID → VideoHwndHost so we can remove them on leave
    private readonly Dictionary<uint, (VideoHwndHost Host, Border Container)> _remoteHosts = new();

    public MainWindow()
    {
        InitializeComponent();

        _viewModel = new MainViewModel();
        DataContext = _viewModel;

        // Watch for remote user collection changes
        _viewModel.RemoteUsers.CollectionChanged += RemoteUsers_CollectionChanged;

        // Watch for status colour changes to animate the indicator
        _viewModel.PropertyChanged += ViewModel_PropertyChanged;
    }

    // ---------------------------------------------------------------
    // Local video host setup
    // ---------------------------------------------------------------

    /// <summary>
    /// Called when the Join operation succeeds and we need to attach the local
    /// preview.  Because HwndHost must be in the visual tree to produce a valid
    /// handle, we create it here (after the window is shown).
    /// </summary>
    private void AttachLocalVideo()
    {
        if (_localVideoHost != null) return; // already attached

        _localVideoHost = new VideoHwndHost
        {
            HorizontalAlignment = HorizontalAlignment.Stretch,
            VerticalAlignment = VerticalAlignment.Stretch
        };

        // Insert HwndHost into the border
        LocalVideoBorder.Child = _localVideoHost;

        // Wait for the HwndHost to be fully initialised, then pass the handle
        _localVideoHost.Loaded += (_, _) =>
        {
            _viewModel.SetLocalVideoHandle(_localVideoHost.VideoHandle);
            LocalVideoPlaceholder.Visibility = Visibility.Collapsed;
        };
    }

    private void DetachLocalVideo()
    {
        if (_localVideoHost == null) return;
        LocalVideoBorder.Child = null;
        _localVideoHost.Dispose();
        _localVideoHost = null;
        LocalVideoPlaceholder.Visibility = Visibility.Visible;
    }

    // ---------------------------------------------------------------
    // Remote video hosts
    // ---------------------------------------------------------------

    private void AddRemoteVideoPanel(RemoteUserModel user)
    {
        if (_remoteHosts.ContainsKey(user.Uid)) return;

        var host = new VideoHwndHost
        {
            HorizontalAlignment = HorizontalAlignment.Stretch,
            VerticalAlignment = VerticalAlignment.Stretch
        };

        var nameBorder = new Border
        {
            VerticalAlignment = VerticalAlignment.Bottom,
            HorizontalAlignment = HorizontalAlignment.Left,
            Margin = new Thickness(8),
            CornerRadius = new CornerRadius(4),
            Padding = new Thickness(6, 3, 6, 3),
            Background = new SolidColorBrush(Color.FromArgb(0x90, 0, 0, 0))
        };
        nameBorder.Child = new TextBlock
        {
            Text = user.DisplayName,
            Foreground = Brushes.WhiteSmoke,
            FontSize = 11
        };

        var innerGrid = new Grid();
        innerGrid.Children.Add(host);
        innerGrid.Children.Add(nameBorder);

        var container = new Border
        {
            Width = 300,
            Height = 220,
            Margin = new Thickness(8),
            CornerRadius = new CornerRadius(8),
            Background = new SolidColorBrush(Color.FromRgb(0x0D, 0x16, 0x25)),
            ClipToBounds = true,
            Child = innerGrid
        };

        RemoteVideoPanel.Children.Add(container);
        _remoteHosts[user.Uid] = (host, container);

        // Pass the handle once loaded
        host.Loaded += (_, _) =>
        {
            _viewModel.SetRemoteVideoHandle(user.Uid, host.VideoHandle);
        };

        UpdateEmptyStatePlaceholder();
    }

    private void RemoveRemoteVideoPanel(uint uid)
    {
        if (!_remoteHosts.TryGetValue(uid, out var entry)) return;

        RemoteVideoPanel.Children.Remove(entry.Container);
        entry.Host.Dispose();
        _remoteHosts.Remove(uid);

        UpdateEmptyStatePlaceholder();
    }

    private void RemoveAllRemoteVideoPanels()
    {
        foreach (var uid in _remoteHosts.Keys.ToList())
            RemoveRemoteVideoPanel(uid);
    }

    private void UpdateEmptyStatePlaceholder()
    {
        EmptyStatePlaceholder.Visibility = _remoteHosts.Count == 0 && !_viewModel.IsConnected
            ? Visibility.Visible
            : Visibility.Collapsed;
    }

    // ---------------------------------------------------------------
    // CollectionChanged handler
    // ---------------------------------------------------------------

    private void RemoteUsers_CollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        if (e.Action == NotifyCollectionChangedAction.Add && e.NewItems != null)
        {
            foreach (RemoteUserModel user in e.NewItems)
                AddRemoteVideoPanel(user);
        }
        else if (e.Action == NotifyCollectionChangedAction.Remove && e.OldItems != null)
        {
            foreach (RemoteUserModel user in e.OldItems)
                RemoveRemoteVideoPanel(user.Uid);
        }
        else if (e.Action == NotifyCollectionChangedAction.Reset)
        {
            RemoveAllRemoteVideoPanels();
        }
    }

    // ---------------------------------------------------------------
    // ViewModel property changes
    // ---------------------------------------------------------------

    private void ViewModel_PropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(MainViewModel.IsConnected))
        {
            if (_viewModel.IsConnected)
                AttachLocalVideo();
            else
            {
                DetachLocalVideo();
                UpdateEmptyStatePlaceholder();
            }
        }

        if (e.PropertyName == nameof(MainViewModel.StatusColor))
        {
            if (ColorConverter.ConvertFromString(_viewModel.StatusColor) is Color c)
                StatusIndicatorBrush.Color = c;
        }
    }

    // ---------------------------------------------------------------
    // Window events
    // ---------------------------------------------------------------

    private void Window_Closing(object sender, System.ComponentModel.CancelEventArgs e)
    {
        _viewModel.Dispose();
    }
}
