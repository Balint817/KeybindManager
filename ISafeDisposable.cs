using System;

namespace KeybindManager
{
    public interface ISafeDisposable : IDisposable
    {
        bool IsDisposed { get; }
    }
}
