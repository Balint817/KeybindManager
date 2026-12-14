using System;
using MelonLoader;

namespace KeybindManager
{
    /// <summary>Keys stored in a MelonPreferences entry. Editing the config file takes effect right away.</summary>
    public sealed class MelonParser : AbstractStringParser, ISafeDisposable
    {
        private MelonPreferences_Entry<string> _entry;

        public MelonParser(MelonPreferences_Entry<string> entry)
        {
            _entry = entry ?? throw new ArgumentNullException(nameof(entry));
            entry.OnEntryValueChanged.Subscribe(ReloadEvent);
            Reload();
        }

        public bool IsDisposed { get; private set; }

        public MelonPreferences_Entry<string> Entry => _entry;

        public override string Value
        {
            get => _entry.Value;
            set
            {
                if (_entry.Value == value)
                {
                    // No change means no change event, so reload by hand.
                    Reload();
                    return;
                }
                _entry.Value = value; // raises OnEntryValueChanged, which reloads
            }
        }

        public override string DefaultValue
        {
            get => _entry.DefaultValue;
            set => _entry.DefaultValue = value;
        }

        public void Dispose()
        {
            if (IsDisposed) return;
            IsDisposed = true;
            _entry.OnEntryValueChanged.Unsubscribe(ReloadEvent);
        }

        private void ReloadEvent(string oldValue, string newValue)
        {
            Reload();
        }
    }
}
