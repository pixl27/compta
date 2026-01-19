using Microsoft.JSInterop;

namespace ComptaBlazor.Client.Services
{
    public class SessionService
    {
        private readonly IJSRuntime _jsRuntime;
        private const string USERNAME_KEY = "compta_username";
        private const string SOCIETE_CODE_KEY = "compta_societe_code";

        public string? CurrentUsername { get; private set; }
        public string? CurrentSocieteCode { get; private set; }

        public SessionService(IJSRuntime jsRuntime)
        {
            _jsRuntime = jsRuntime;
        }

        public async Task LoadSession()
        {
            try
            {
                CurrentUsername = await _jsRuntime.InvokeAsync<string?>("localStorage.getItem", USERNAME_KEY);
                CurrentSocieteCode = await _jsRuntime.InvokeAsync<string?>("localStorage.getItem", SOCIETE_CODE_KEY);
            }
            catch
            {
                // Ignore errors on first load
            }
        }

        public async Task SetUsername(string username)
        {
            CurrentUsername = username;
            await _jsRuntime.InvokeVoidAsync("localStorage.setItem", USERNAME_KEY, username);
        }

        public async Task SetSocieteCode(string societeCode)
        {
            CurrentSocieteCode = societeCode;
            await _jsRuntime.InvokeVoidAsync("localStorage.setItem", SOCIETE_CODE_KEY, societeCode);
        }

        public async Task ClearSession()
        {
            CurrentUsername = null;
            CurrentSocieteCode = null;
            await _jsRuntime.InvokeVoidAsync("localStorage.removeItem", USERNAME_KEY);
            await _jsRuntime.InvokeVoidAsync("localStorage.removeItem", SOCIETE_CODE_KEY);
        }

        public bool IsLoggedIn() => !string.IsNullOrEmpty(CurrentUsername);
        public bool HasSelectedSociete() => !string.IsNullOrEmpty(CurrentSocieteCode);
    }
}
