using System.ComponentModel.DataAnnotations;
using FrequentBlazor.Shared.Settings;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace FrequentBlazor.Server.Settings;

public static class SettingsExtensions
{
    /// <summary>Adds the Setting table to the app's model. Call from OnModelCreating, then add a migration.</summary>
    public static ModelBuilder AddSettings(this ModelBuilder modelBuilder_)
    {
        modelBuilder_.Entity<Setting>().ToTable("Settings");
        return modelBuilder_;
    }

    /// <summary>The app must also register the base DbContext as its own Db.</summary>
    public static IServiceCollection AddSettingsStore(this IServiceCollection services_)
    {
        services_.TryAddScoped<SettingsStore>();
        return services_;
    }

    /// <summary>GET and PUT /api/dev/settings/{key} for one settings class, Dev role only (see SettingsEditor).</summary>
    public static IEndpointRouteBuilder MapSetting<T>(this IEndpointRouteBuilder routes_) where T : class, ISetting, new()
    {
        var group = routes_.MapGroup("/api/dev/settings/" + T.Key)
            .WithTags("Settings")
            .RequireAuthorization(policy => policy.RequireRole("Dev"));

        group.MapGet("", async (SettingsStore store, CancellationToken cancellationToken) =>
                TypedResults.Ok(await store.GetAsync<T>(cancellationToken)))
            .WithName("Get" + T.Key);

        group.MapPut("", async (T value, SettingsStore store, CancellationToken cancellationToken) =>
            {
                List<ValidationResult> errors = [];
                if (!Validator.TryValidateObject(value, new ValidationContext(value), errors, validateAllProperties: true))
                {
                    return Results.Problem(string.Join(" ", errors.Select(e => e.ErrorMessage)), statusCode: StatusCodes.Status400BadRequest);
                }

                await store.SaveAsync(value, cancellationToken);
                return Results.NoContent();
            })
            .WithName("Save" + T.Key)
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status400BadRequest);

        return routes_;
    }
}
