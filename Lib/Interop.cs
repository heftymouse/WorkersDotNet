using System.Runtime.InteropServices.JavaScript;
using System.Threading.Tasks;

internal static partial class Interop
{
    [JSImport("request.text", "main.mjs")]
    public static partial Task<string> RequestText(JSObject request);

    [JSImport("request.header", "main.mjs")]
    public static partial string? RequestHeader(JSObject request, string name);

    [JSImport("response.make", "main.mjs")]
    public static partial JSObject MakeResponse(string body, int status, string contentType);

    [JSImport("kv.get", "main.mjs")]
    public static partial Task<string?> KvGet(JSObject kv, string key);

    [JSImport("kv.put", "main.mjs")]
    public static partial Task KvPut(JSObject kv, string key, string value);

    [JSImport("kv.delete", "main.mjs")]
    public static partial Task KvDelete(JSObject kv, string key);
}
