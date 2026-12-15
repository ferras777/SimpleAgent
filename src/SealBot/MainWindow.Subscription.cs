using System.IO;
using System.Windows;
using System.Windows.Controls;
using SimpleAgent;

namespace SealBot;

/// <summary>Model selection and remaining Codex usage in the window header.</summary>
internal partial class MainWindow
{
    private void ArrangeHeader()
    {
        bool chat = SubscriptionBar.Visibility == Visibility.Visible;
        Brand.Visibility = Visible(!chat || ActualWidth >= BRAND_WIDTH);
        DisplayModes.Visibility = Visible(ActualWidth >= (chat ? CHAT_HEADER_WIDTH : FULL_HEADER_WIDTH));
    }

    private void UpdateSubscriptionBar()
    {
        SubscriptionBar.Visibility = Visible(_subscription);
        EffortButton.IsEnabled = _operation is null;
        ArrangeHeader();
        ModelButton.IsEnabled = _operation is null && _models.Count > 0;
        LimitsButton.IsEnabled = _codex.Account is not null && _metadata is null && _operation is null;
        string? account = _subscription ? _codex.Account : null;
        if (_account == account && _subscription == _showingSubscription)
        {
            return;
        }

        _showingSubscription = _subscription;
        _account = account;
        _metadata?.Cancel();
        _metadata = null;
        _models.Clear();
        SelectModel(null);
        ModelButton.IsEnabled = false;
        ModelLabel.Text = "Default";
        LimitsLabel.Text = "Limits —";
        LimitsButton.ToolTip = "Sign in to see remaining Codex limits";
        if (account is not null && !_closing)
        {
            RefreshSubscription();
        }
    }

    private void OpenModels(object sender, RoutedEventArgs e)
    {
        ModelItems.Children.Clear();
        foreach (var model in _models)
        {
            var button = new Button
            {
                Content = (model == _model ? "✓  " : "") + model.Name,
                ToolTip = model.Default ? "Default · " + model.Id : model.Id
            };
            button.Click += (_, _) =>
            {
                ModelsMenu.IsOpen = false;
                SelectModel(model);
                SaveSelection();
            };
            ModelItems.Children.Add(button);
        }

        ModelsMenu.IsOpen = true;
    }

    private void SelectModel(ChatModel? model)
    {
        _model = model;
        ModelLabel.Text = model?.Name ?? "Default";
        _effort = model is null ? null : _preferences.Resolve(model.Id, model.Efforts, model.DefaultEffort);
        EffortButton.Visibility = Visible(model?.Efforts.Length > 0);
        EffortLabel.Text = EffortName(_effort);
    }

    private static string EffortName(string? level) => level switch
    {
        null or "" => "Default",
        "xhigh" => "Extra high",
        _ => char.ToUpperInvariant(level[0]) + level[1..]
    };

    private void OpenEfforts(object sender, RoutedEventArgs e)
    {
        if (_model is not { } model || _operation is not null)
        {
            return;
        }

        EffortItems.Children.Clear();
        foreach (var level in model.Efforts)
        {
            var button = new Button
            {
                Content = (level == _effort ? "✓  " : "") + EffortName(level)
                    + (level == model.DefaultEffort ? " · Default" : "")
            };
            button.Click += (_, _) =>
            {
                EffortMenu.IsOpen = false;
                _effort = level;
                EffortLabel.Text = EffortName(level);
                SaveSelection();
            };
            EffortItems.Children.Add(button);
        }

        EffortMenu.IsOpen = true;
    }

    private void SaveSelection()
    {
        if (_model is null)
        {
            return;
        }

        try
        {
            _preferences.Save(_preferencesPath, _model.Id, _effort);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            MessageBox.Show(this, "Model selection could only be saved for this session.", "SealBot");
        }
    }

    private async Task<string> SendSubscriptionAsync(string text, CancellationToken token)
    {
        if (_codex.Account is null)
        {
            await _codex.LoginAsync(token);
            UpdateSubscriptionBar();
        }

        if (_model is null)
        {
            await _loading.WaitAsync(token);
        }

        return await _codex.SendAsync(text, token, _model?.Id, _effort);
    }

    private void RefreshLimits(object sender, RoutedEventArgs e) => RefreshSubscription();

    private void RefreshSubscription() => _loading = LoadSubscriptionAsync();

    private async Task LoadSubscriptionAsync()
    {
        if (!_subscription || _closing || _codex.Account is null)
        {
            return;
        }

        _metadata?.Cancel();
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(METADATA_SECONDS));
        _metadata = timeout;
        LimitsButton.IsEnabled = false;
        LimitsLabel.Text = "Limits …";
        try
        {
            // Use a separate connection so the current chat keeps receiving its notifications.
            using var client = new CodexChat();
            await client.CheckAccountAsync(timeout.Token);
            if (client.Account != _account || _metadata != timeout)
            {
                throw new InvalidOperationException("Check ChatGPT sign-in.");
            }

            if (_models.Count == 0)
            {
                try
                {
                    var models = await client.ModelsAsync(timeout.Token);
                    if (_metadata != timeout)
                    {
                        return;
                    }

                    _models = models;
                    SelectModel(models.FirstOrDefault(m => m.Id == _preferences.Selected)
                        ?? models.FirstOrDefault(m => m.Default) ?? models.FirstOrDefault());
                    ModelButton.ToolTip = "Choose a model for the next message";
                    ModelButton.IsEnabled = _operation is null && models.Count > 0;
                }
                catch (InvalidOperationException ex)
                {
                    ModelButton.ToolTip = ex.Message;
                }
            }

            var windows = await client.LimitsAsync(timeout.Token);
            if (_metadata != timeout)
            {
                return;
            }

            LimitsLabel.Text = windows.Count == 0 ? "Limits —" : string.Join("\n", windows.Select(FormatLimit));
            LimitsButton.ToolTip = "Codex remaining · Click to refresh\n" + (windows.Count == 0
                ? "No limits reported" : string.Join("\n", windows.Select(w => FormatLimit(w)
                    + (w.Reset is { } time ? $" · resets {time.ToLocalTime():dd MMM HH:mm}" : ""))));
        }
        catch (Exception ex)
        {
            if (_metadata == timeout)
            {
                LimitsLabel.Text = "Limits —";
                LimitsButton.ToolTip = "Click to retry · " + ex.Message;
            }
        }
        finally
        {
            if (_metadata == timeout)
            {
                _metadata = null;
                LimitsButton.IsEnabled = _operation is null;
            }
        }
    }

    private static string FormatLimit(ChatLimit window)
    {
        string period = window.Minutes switch
        {
            null => "Left",
            WEEK => "7d",
            int m when m % HOUR == 0 => $"{m / HOUR}h",
            int m => $"{m}m"
        };
        return $"{period}   {window.Remaining:0.#}%";
    }

    private const int WEEK = 10080;
    private const int HOUR = 60;
    private const int METADATA_SECONDS = 20;
    private const int CHAT_HEADER_WIDTH = 1160;
    private const int BRAND_WIDTH = 875;
    private static readonly string _preferencesPath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "SealBot", "models.json");
    private readonly ModelPreferences _preferences = ModelPreferences.Load(_preferencesPath);
    private Task _loading = Task.CompletedTask;
    private string? _effort;
    private CancellationTokenSource? _metadata;
    private string? _account;
    private bool _showingSubscription;
    private List<ChatModel> _models = [];
    private ChatModel? _model;
}
