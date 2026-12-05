using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.Components;
using WebCodeCli.Domain.Domain.Service;

namespace WebCodeCli.Pages;

public sealed partial class SystemStatus : IDisposable
{
    [Inject] private ILocalizationService Localization { get; set; } = default!;

    private readonly Dictionary<string, string> _translations = new();
    private SystemMetricsSnapshot? _snapshot;
    private string? _error;
    private bool _isLoading;
    private bool _autoRefresh;
    private CancellationTokenSource? _refreshCts;

    protected override async Task OnInitializedAsync()
    {
        await LoadTranslationsAsync();
        await LoadAsync();
    }

    private async Task LoadTranslationsAsync()
    {
        try
        {
            var language = await Localization.GetCurrentLanguageAsync();
            var all = await Localization.GetAllTranslationsAsync(language);
            foreach (var item in FlattenTranslations(all))
            {
                _translations[item.Key] = item.Value;
            }
        }
        catch (Exception)
        {
            // 本地化不可用时回退到键名中的最后一段，页面仍可使用。
        }
    }

    private string T(string key)
    {
        return _translations.TryGetValue(key, out var value)
            ? value
            : key.Split('.').LastOrDefault() ?? key;
    }

    private async Task LoadAsync()
    {
        if (_isLoading)
        {
            return;
        }

        _isLoading = true;
        try
        {
            _snapshot = await Http.GetFromJsonAsync<SystemMetricsSnapshot>("/api/system/metrics");
            _error = null;
        }
        catch (HttpRequestException ex) when (ex.StatusCode == HttpStatusCode.Unauthorized)
        {
            // 未登录或会话失效：交给登录页处理，避免停留在报错界面。
            NavigationManager.NavigateTo("/login");
        }
        catch (Exception ex)
        {
            _error = $"{T("systemStatus.error")}: {ex.Message}";
        }
        finally
        {
            _isLoading = false;
            await InvokeAsync(StateHasChanged);
        }
    }

    private async Task ToggleAutoRefreshAsync()
    {
        _autoRefresh = !_autoRefresh;
        if (_autoRefresh)
        {
            _refreshCts = new CancellationTokenSource();
            _ = RefreshLoopAsync(_refreshCts.Token);
        }
        else
        {
            _refreshCts?.Cancel();
            _refreshCts?.Dispose();
            _refreshCts = null;
        }

        await Task.CompletedTask;
    }

    private async Task RefreshLoopAsync(CancellationToken cancellationToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(10));
        try
        {
            while (await timer.WaitForNextTickAsync(cancellationToken))
            {
                await InvokeAsync(LoadAsync);
            }
        }
        catch (OperationCanceledException)
        {
            // 用户关闭自动刷新或组件销毁时正常退出。
        }
    }

    public void Dispose()
    {
        _refreshCts?.Cancel();
        _refreshCts?.Dispose();
        _refreshCts = null;
    }

    private static Dictionary<string, string> FlattenTranslations(
        Dictionary<string, object> source,
        string prefix = "")
    {
        var result = new Dictionary<string, string>();
        foreach (var pair in source)
        {
            var key = string.IsNullOrEmpty(prefix) ? pair.Key : $"{prefix}.{pair.Key}";
            switch (pair.Value)
            {
                case JsonElement element when element.ValueKind == JsonValueKind.Object:
                    var nested = JsonSerializer.Deserialize<Dictionary<string, object>>(element.GetRawText());
                    if (nested != null)
                    {
                        foreach (var item in FlattenTranslations(nested, key))
                        {
                            result[item.Key] = item.Value;
                        }
                    }
                    break;
                case JsonElement element when element.ValueKind == JsonValueKind.String:
                    result[key] = element.GetString() ?? key;
                    break;
                case Dictionary<string, object> dict:
                    foreach (var item in FlattenTranslations(dict, key))
                    {
                        result[item.Key] = item.Value;
                    }
                    break;
                case string text:
                    result[key] = text;
                    break;
            }
        }

        return result;
    }
}
