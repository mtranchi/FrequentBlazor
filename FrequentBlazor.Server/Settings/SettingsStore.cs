using System.Text.Json;
using FrequentBlazor.Shared.Settings;
using Microsoft.EntityFrameworkCore;

namespace FrequentBlazor.Server.Settings;

/// <summary>Loads a Setting row into its class and writes it back. Uses the app's own database (the base DbContext).</summary>
public class SettingsStore(DbContext db_)
{
    /// <summary>
    /// The saved settings, or the class's defaults when nothing is saved yet. Saved JSON that cannot be read throws
    /// rather than falling back to the defaults, so a damaged "off" can never turn into a default "on".
    /// </summary>
    public async Task<T> GetAsync<T>(CancellationToken cancellationToken_ = default) where T : class, ISetting, new()
    {
        string key = T.Key;
        string json = await db_.Set<Setting>()
            .AsNoTracking()
            .Where(s => s.Key == key)
            .Select(s => s.Json)
            .FirstOrDefaultAsync(cancellationToken_);

        if (json == null) return new T();

        return JsonSerializer.Deserialize<T>(json) ?? throw new JsonException($"The saved setting {key} is empty.");
    }

    public async Task SaveAsync<T>(T value_, CancellationToken cancellationToken_ = default) where T : class, ISetting, new()
    {
        string key = T.Key;
        string json = JsonSerializer.Serialize(value_);
        DateTime now = DateTime.UtcNow;

        int updated = await db_.Set<Setting>()
            .Where(s => s.Key == key)
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.Json, json).SetProperty(x => x.UpdatedDate, now), cancellationToken_);

        if (updated > 0) return;

        db_.Set<Setting>().Add(new Setting { Key = key, Json = json, UpdatedDate = now });
        await db_.SaveChangesAsync(cancellationToken_);
    }
}
