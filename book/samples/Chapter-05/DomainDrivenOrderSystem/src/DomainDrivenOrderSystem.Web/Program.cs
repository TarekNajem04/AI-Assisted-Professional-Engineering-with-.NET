using DomainDrivenOrderSystem.Domain.Exceptions;
using DomainDrivenOrderSystem.Infrastructure;
using DomainDrivenOrderSystem.Web.Components;
using DomainDrivenOrderSystem.Web.Endpoints;
using Microsoft.AspNetCore.Diagnostics;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

builder.Services.AddProblemDetails();
builder.Services.AddOrderSystem();

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    app.UseHsts();
}

app.UseStatusCodePagesWithReExecute("/not-found");
app.UseExceptionHandler(errorApp =>
{
    errorApp.Run(async context =>
    {
        var feature = context.Features.Get<IExceptionHandlerFeature>();
        var (status, title) = feature?.Error switch
        {
            EntityNotFoundException => (StatusCodes.Status404NotFound, "Resource not found"),
            DomainRuleException => (StatusCodes.Status409Conflict, "Domain rule violation"),
            _ => (StatusCodes.Status500InternalServerError, "Unexpected error")
        };

        context.Response.StatusCode = status;
        context.Response.ContentType = "application/problem+json";
        await context.Response.WriteAsJsonAsync(new
        {
            type = "about:blank",
            title,
            status,
            detail = feature?.Error.Message
        });
    });
});

app.UseAntiforgery();
app.MapStaticAssets();
app.MapGet("/health", () => Results.Ok(new { status = "Healthy" }));
app.MapOrderSystemApi();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();
