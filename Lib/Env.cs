using System;
using System.Collections.Generic;
using System.Runtime.InteropServices.JavaScript;
using System.Threading.Tasks;


/// <summary>Worker bindings (the env object). Resolves typed bindings like KV namespaces.</summary>
public sealed class Env : IDisposable
{
    private readonly JSObject _js;
    private readonly Dictionary<string, KvNamespace> _kv = new();
    internal Env(JSObject js) => _js = js;

    /// <summary>The KV namespace bound under <paramref name="binding"/> (e.g. "KV"). Cached per binding.</summary>
    public KvNamespace Kv(string binding)
    {
        if (!_kv.TryGetValue(binding, out var ns))
        {
            var obj = _js.GetPropertyAsJSObject(binding)
                ?? throw new InvalidOperationException($"KV binding '{binding}' is not configured");
            ns = new KvNamespace(obj);
            _kv[binding] = ns;
        }
        return ns;
    }

    /// <summary>A plain string binding (var or secret).</summary>
    public string? Var(string name) => _js.GetPropertyAsString(name);

    public void Dispose()
    {
        foreach (var ns in _kv.Values) ns.Dispose();
        _js.Dispose();
    }
}

/// <summary>A Cloudflare KV namespace.</summary>
public sealed class KvNamespace : IDisposable
{
    private readonly JSObject _js;
    internal KvNamespace(JSObject js) => _js = js;

    public Task<string?> GetAsync(string key) => Interop.KvGet(_js, key);
    public Task PutAsync(string key, string value) => Interop.KvPut(_js, key, value);
    public Task DeleteAsync(string key) => Interop.KvDelete(_js, key);

    public void Dispose() => _js.Dispose();
}
