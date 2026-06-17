import { dotnet } from './_framework/dotnet.js'
import wasm from './_framework/dotnet.native.wasm'

let bootPromise;
function boot() {
    bootPromise ??= (async () => {
        const { setModuleImports, getAssemblyExports, getConfig } = await dotnet
            .withDiagnosticTracing(false)
            .withModuleConfig({ dotnetWasmModule: wasm })
            .create();

        setModuleImports('main.mjs', {
            request: {
                text: (req) => req.text(),                       // Promise<string>
                header: (req, name) => req.headers.get(name),    // string | null
            },
            kv: {
                get: (ns, key) => ns.get(key),                   // Promise<string | null>
                put: (ns, key, value) => ns.put(key, value),     // Promise<void>
                delete: (ns, key) => ns.delete(key),             // Promise<void>
            },
            response: {
                make: (body, status, contentType) =>
                    new Response(body, { status, headers: { "content-type": contentType } }),
            },
        });

        const config = getConfig();
        return await getAssemblyExports(config.mainAssemblyName);
    })();
    return bootPromise;
}

export default {
    async fetch(request, env) {
        const { WorkerHost } = await boot();
        return WorkerHost.Fetch(request, env);
    },
};
