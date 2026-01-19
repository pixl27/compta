using System.Collections.Generic;
using System.Threading.Tasks;
using System;
using ComptaBlazor.Shared;

namespace ComptaBlazor.Client.Services
{
    public class TextService
    {
        private readonly IDatabaseService _db;
        private readonly SessionService _session;
        private Dictionary<string, string> _texts = new();
        private string? _loadedSocieteCode;

        public bool IsEditMode { get; private set; } = false;
        public event Action? OnEditModeChanged;
        public event Action? OnTextsChanged;

        public TextService(IDatabaseService db, SessionService session)
        {
            _db = db;
            _session = session;
        }

        public async Task LoadTexts()
        {
            var code = _session.CurrentSocieteCode;
            if (string.IsNullOrEmpty(code)) return;

            if (_loadedSocieteCode == code) return;

            _texts = await _db.GetAllAppTexts(code);
            _loadedSocieteCode = code;
            OnTextsChanged?.Invoke();
        }

        public string GetText(string key, string defaultValue)
        {
            if (string.IsNullOrWhiteSpace(key)) return defaultValue;
            return _texts.ContainsKey(key) && !string.IsNullOrEmpty(_texts[key]) ? _texts[key] : defaultValue;
        }

        public async Task UpdateText(string key, string value)
        {
            var code = _session.CurrentSocieteCode;
            if (string.IsNullOrEmpty(code)) return;

            // If value is default or empty, we could remove it? 
            // For now, save it. But GetText logic handles empty/null by returning default.
            _texts[key] = value;
            OnTextsChanged?.Invoke();
            await _db.SaveAppText(code, key, value);
        }

        public void ToggleEditMode()
        {
            IsEditMode = !IsEditMode;
            OnEditModeChanged?.Invoke();
        }
    }
}
