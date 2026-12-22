using Microsoft.JSInterop;
using ModuloDeVacaciones.Web.Application.Interfaces;

namespace ModuloDeVacaciones.Web.Infrastructure.Services;

public sealed class SystemClockService : IClockService
{
    public DateOnly Today => DateOnly.FromDateTime(DateTime.Today);
    public DateTime Now => DateTime.Now;
}

public sealed class BrowserInteropService
{
    private readonly IJSRuntime _js;

    public BrowserInteropService(IJSRuntime js)
    {
        _js = js;
    }

    public async Task<string?> GetLocalStorageItemAsync(string key)
    {
        try
        {
            return await _js.InvokeAsync<string?>("vacacionesInterop.getItem", key);
        }
        catch
        {
            return null;
        }
    }

    public async Task SetLocalStorageItemAsync(string key, string value)
    {
        try
        {
            await _js.InvokeVoidAsync("vacacionesInterop.setItem", key, value);
        }
        catch
        {
            // Fallback silencioso si el navegador bloquea storage
        }
    }

    public async Task RemoveLocalStorageItemAsync(string key)
    {
        try
        {
            await _js.InvokeVoidAsync("vacacionesInterop.removeItem", key);
        }
        catch
        {
            // Fallback silencioso
        }
    }

    public async Task<bool> CopyToClipboardAsync(string text)
    {
        try
        {
            return await _js.InvokeAsync<bool>("vacacionesInterop.copyText", text);
        }
        catch
        {
            return false;
        }
    }

    public async Task DownloadTextFileAsync(string filename, string content, string mimeType, bool includeUtf8Bom = false)
    {
        await _js.InvokeVoidAsync("vacacionesInterop.downloadTextFile", filename, content, mimeType, includeUtf8Bom);
    }
}
