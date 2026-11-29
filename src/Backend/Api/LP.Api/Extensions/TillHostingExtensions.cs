using LP.Api.Configuration;
using Microsoft.Extensions.FileProviders;
namespace LP.Api.Extensions;

public static class TillHostingExtensions
{
    public static bool UsePublishedTill(this WebApplication app, TillHostingSettings settings)
    {
        ArgumentNullException.ThrowIfNull(app);
        ArgumentNullException.ThrowIfNull(settings);

        if (!settings.Enabled)
        {
            return false;
        }
        var root = Path.GetFullPath(settings.PublishedPath, app.Environment.ContentRootPath);

        if (!File.Exists(Path.Combine(root, "index.html")) || !File.Exists(Path.Combine(root, "service-worker.js")))
        {
            throw new InvalidOperationException("Publish the till PWA before enabling TillHosting.");
        }
        var files = new PhysicalFileProvider(root);
        app.Lifetime.ApplicationStopped.Register(files.Dispose);
        app.Use(async (context, next) =>
        {
            if (context.Request.Path == "/" || files.GetFileInfo(context.Request.Path.Value ?? "").Exists)
            {
                // This policy applies only to the published till assets, never API responses.
                context.Response.Headers.ContentSecurityPolicy = "default-src 'self'; script-src 'self' 'unsafe-inline' 'wasm-unsafe-eval'; style-src 'self' 'unsafe-inline'; connect-src 'self'; img-src 'self' data:; font-src 'self'; worker-src 'self'; frame-ancestors 'none'; object-src 'none'; base-uri 'self'; form-action 'self';";
            }
            await next(context).ConfigureAwait(false);
        });

        app.UseStaticFiles(new StaticFileOptions { FileProvider = files, ServeUnknownFileTypes = true });
        app.MapGet("/", async context =>
        {
            context.Response.ContentType = "text/html";
            await context.Response.SendFileAsync(Path.Combine(root, "index.html"), context.RequestAborted).ConfigureAwait(false);
        }).AllowAnonymous().ExcludeFromDescription();

        return true;
    }
}
