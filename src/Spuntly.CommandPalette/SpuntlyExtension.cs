using System;
using System.Runtime.InteropServices;
using System.Threading;
using Microsoft.CommandPalette.Extensions;

namespace Spuntly.CommandPalette;

[Guid("30CC530B-17FE-4F7E-92A7-6D24C99218A5")]
public sealed partial class SpuntlyExtension : IExtension, IDisposable
{
    private readonly ManualResetEvent _disposed;
    private readonly SpuntlyCommandsProvider _provider = new();

    public SpuntlyExtension(ManualResetEvent disposed)
    {
        _disposed = disposed;
    }

    public object? GetProvider(ProviderType providerType) => providerType switch
    {
        ProviderType.Commands => _provider,
        _ => null,
    };

    public void Dispose() => _disposed.Set();
}
