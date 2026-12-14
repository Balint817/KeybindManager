using System;

namespace KeybindManager
{
    /// <summary>Keys read from a plain string, with a default to fall back on if the string is invalid.</summary>
    public sealed class StringParser : AbstractStringParser
    {
        private string _value;
        private string _default;

        public StringParser(string defaultValue)
        {
            DefaultValue = defaultValue;
            Value = defaultValue;
        }

        public StringParser(string value, string defaultValue)
        {
            DefaultValue = defaultValue;
            Value = value;
        }

        public override string Value
        {
            get => _value;
            set
            {
                _value = value ?? throw new ArgumentNullException(nameof(value));
                Reload();
            }
        }

        public override string DefaultValue
        {
            get => _default;
            set => _default = value ?? throw new ArgumentNullException(nameof(value));
        }
    }
}
