using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using System.Threading.Tasks;
using System.Runtime.InteropServices.JavaScript;

/// <summary>
/// Base class for a Worker. Override <see cref="Fetch"/>, then register the worker from a
/// <c>[ModuleInitializer]</c> with <c>WorkerHost.Use(new MyWorker())</c>.
/// </summary>
public abstract class WorkerEntrypoint
{
    public abstract Task<Response> Fetch(Request request, Env env);
}

/// <summary>Holds the worker instance and is the JS entry point (main.mjs calls WorkerHost.Fetch).</summary>
public static partial class WorkerHost
{
    private static WorkerEntrypoint? s_worker;

    public static void Use(WorkerEntrypoint worker) => s_worker = worker;

    [JSExport]
    internal static async Task<JSObject> Fetch(JSObject request, JSObject env)
    {
        using var req = new Request(request);
        using var e = new Env(env);
        try
        {
            var worker = s_worker ?? throw new InvalidOperationException(
                "No worker registered. Add: [ModuleInitializer] static void Init() => WorkerHost.Use(new MyWorker());");
            var response = await worker.Fetch(req, e);
            return response.ToJs();
        }
        catch (Exception ex)
        {
            Console.WriteLine(ex);
            return Response.Text(ex.Message, 500).ToJs();
        }
    }
}

/// <summary>Typed view over the JS Request object.</summary>
public sealed class Request : IDisposable
{
    private readonly JSObject _js;
    private Uri? _uri;
    internal Request(JSObject js) => _js = js;

    public string Method => _js.GetPropertyAsString("method") ?? "GET";
    public string Url => _js.GetPropertyAsString("url") ?? "";
    public Uri Uri => _uri ??= new Uri(Url);
    public string Path => Uri.AbsolutePath;

    public string? Header(string name) => Interop.RequestHeader(_js, name);

    /// <summary>Reads the request body as text.</summary>
    public Task<string> TextAsync() => Interop.RequestText(_js);

    /// <summary>Reads and deserializes the JSON body using a source-generated type info.</summary>
    public async Task<T?> JsonAsync<T>(JsonTypeInfo<T> typeInfo)
        => JsonSerializer.Deserialize(await TextAsync(), typeInfo);

    public void Dispose() => _js.Dispose();
}

/// <summary>A response to return from <see cref="WorkerEntrypoint.Fetch"/>.</summary>
public sealed record Response(string Body, int Status, string ContentType)
{
    public static Response Text(string body, int status = 200)
        => new(body, status, "text/plain; charset=utf-8");

    public static Response Json<T>(T value, JsonTypeInfo<T> typeInfo, int status = 200)
        => new(JsonSerializer.Serialize(value, typeInfo), status, "application/json");

    public static Response NotFound(string body = "Not Found") => Text(body, 404);

    internal JSObject ToJs() => Interop.MakeResponse(Body, Status, ContentType);
}

