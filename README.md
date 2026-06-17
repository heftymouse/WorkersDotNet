# WorkersDotNet

An experiment at running .NET on Cloudflare Workers via WASM. The example here can handle `fetch`, with typed wrappers, read/write KV, and parse JSON using source-generated `System.Text.Json`.

# How to run

Get the .NET 10 SDK and a JS package manager of your choice.
```
# Install wasm-tools
dotnet workload restore 

# Publish the project in Release mode:
dotnet publish -c Release

# Install Wrangler
bun dev

# Start `wrangler dev` in the output directory
bun dev
```

## How it works

.NET WASM mostly functions as intended. However, there are some workerd-specific quirks to work around, all within the JS side of the runtime:

1. There is no `import.meta.url`. I patched these out to hardcode the expected path of the module, like `file:///bundle/_framework/dotnet.js`. A path relative to `/bundle` lets `node:fs` access bundle assets on Workers. It uses this to determine relative paths to the rest of the assets, so it only needs to be changed in a few places.

2. It uses `WebAssembly.compile`(`streaming`), which is forbidden on Workers. Since this is only used for one WASM module, we can import it as intended in our entry point, pass that into `withModuleConfig()`, and simply early-return with that in `streamingCompileWasm`.

3. This was a nasty one to diagnose. Async calls from C# (like reading request bodies or using Workers service bindings) would cause all async calls in further requests to fail with [this error](https://developers.cloudflare.com/workers/observability/errors/#the-script-will-never-generate-a-response-errors), indicating a dangling promise somewhere.
  
  The root cause ended up being surprisingly close to the example in the docs page above. Tracing the call path from C# to JS (in [invoke-js.ts, line 170](runtime/invoke-js.ts#170)), we understand that every JS call is wrapped with `setTimeout(fn, 0)` through Emscripten's `Module.safeSetTimeout`. Like in the docs example, this means the function will exit before the promise can be settled. The fix(?) for this is to use `queueMicrotask` [here](runtime_patched/dotnet.native.js#5068) instead to make sure it runs.

All these changes were implemented on a copy of the dotnet/runtime repo. There is a modified copy of the `src/mono/browser/runtime` directory at tag `v10.0.9` in `runtime/` that you could copy into a complete clone to build these changes. Since you probably don't want to build the .NET runtime to make this work, I've taken the extreme measure of including a pre-built `dotnet.js` and `dotnet.native.js` in `runtime_patched/` that will be copied over by MSBuild.


## Don't do this

As much as I would like to use .NET on Workers, this is simply not worth using. The output bundle, even without AOT, is too big to fit in the 3MB max size of a free plan Worker. The build times with AOT are also completely unreasonable. This is only good to get a laugh out of running it locally. Maybe some of these issues will be solved by NativeAOT-LLVM but I haven't experimented with this, nor have I looked into the incoming release of CoreCLR on WASM and how that might affect this.

## References

- [Running .NET in the browser without Blazor](https://andrewlock.net/running-dotnet-in-the-browser-without-blazor/) by Andrew Lock
- [So You Want To Compile Your C# Game Engine To The Web With WASM](https://kylekukshtel.com/csharp-wasm-game-engine-compile-web-emscripten) by Kyle Kukshtel
- [JavaScript [JSImport]/[JSExport] interop in .NET WebAssembly](https://learn.microsoft.com/en-us/aspnet/core/client-side/dotnet-interop/?view=aspnetcore-10.0#performance-considerations) on Microsoft Learn