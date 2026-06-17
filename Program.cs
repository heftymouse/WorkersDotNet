using System;
using System.Runtime.CompilerServices;
using System.Text.Json.Serialization;
using System.Threading.Tasks;

return;

public sealed class MyWorker : WorkerEntrypoint
{
    [ModuleInitializer]
    internal static void Register() => WorkerHost.Use(new MyWorker());

    public override async Task<Response> Fetch(Request req, Env env)
    {
        if (req.Path.StartsWith("/kv/"))
        {
            var kv = env.Kv("KV");
            var key = Uri.UnescapeDataString(req.Path["/kv/".Length..]);
            if (key.Length == 0)
                return Response.Text("missing key", 400);

            if (req.Method == "GET")
                return await kv.GetAsync(key) is { } value
                    ? Response.Text(value)
                    : Response.NotFound($"key '{key}' not found");

            if (req.Method == "POST")
            {
                var value = await req.TextAsync();
                await kv.PutAsync(key, value);
                return Response.Text($"stored {key} = {value}");
            }

            return Response.Text($"method '{req.Method}' not allowed", 405);
        }

        if (req.Path == "/json" && req.Method == "POST")
        {
            var person = await req.JsonAsync(AppJsonContext.Default.Person)
                ?? throw new InvalidOperationException("expected a Person object");
            return Response.Json(person, AppJsonContext.Default.Person);
        }

        return Response.Text($$"""
            Hello from C#! .NET {{Environment.Version}}
              GET  /kv/{key}        - read a value
              POST /kv/{key} <body> - store a value
              POST /json   <body>   - parse {"name","age"} and echo as JSON
            """);
    }
}

internal record Person(string Name, int Age);

[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase, WriteIndented = true)]
[JsonSerializable(typeof(Person))]
internal partial class AppJsonContext : JsonSerializerContext;
