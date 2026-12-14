using System;
using System.Collections.Generic;
using System.Linq;
using MelonLoader;
using UnityEngine;

namespace KeybindManager
{
    /// <summary>Where a listener gets its keys from.</summary>
    public abstract class AbstractParser
    {
        protected bool _forceOrder;

        protected static readonly KeyCode[] EmptyKeys = Array.Empty<KeyCode>();

        /// <summary>The arguments are null only when that part was never set; the same value set again is still not null.</summary>
        public delegate void ParserReloadHandler(AbstractParser instance, KeyCode[] oldKeys, bool? oldForceOrder);

        public event ParserReloadHandler OnReload;

        public virtual bool ForceOrder => _forceOrder;

        public KeyCode[] Keys => KeysInternal.ToArray();

        public bool LastReloadSuccess { get; protected set; }

        private KeyCode[] _keys;

        /// <summary>The keys without duplicates. Setting it does not raise OnReload, the caller does that.</summary>
        protected internal KeyCode[] KeysInternal
        {
            get => _keys ?? EmptyKeys;
            protected set
            {
                if (value == null) throw new ArgumentNullException(nameof(value));
                _keys = value.Distinct().ToArray();
            }
        }

        public abstract void Reload();

        protected void InvokeOnReload(KeyCode[] oldKeys, bool? oldForceOrder)
        {
            var handlers = OnReload;
            if (handlers == null) return;
            foreach (ParserReloadHandler item in handlers.GetInvocationList())
            {
                try
                {
                    item(this, oldKeys, oldForceOrder);
                }
                catch (Exception ex)
                {
                    MelonLogger.Error(ex.ToString());
                }
            }
        }

        public override string ToString()
        {
            return Utils.GetKeybindString(ForceOrder, KeysInternal);
        }
    }
}
