namespace FrequentBlazor.Client.Loading;

// Centralizes the "fetch on page load, handle failure, allow retry" pattern almost every
// data-driven page needs: without this, an unhandled HttpRequestException during
// OnInitializedAsync leaves the page's data field permanently null and its LoadingIndicator
// spinning forever, with no way out for a user on an installed PWA with no browser refresh
// button. Pair with LoadErrorAlert for the matching markup.
public class AsyncDataLoader
{
    public bool IsLoading { get; private set; } = true;
    public string ErrorMessage { get; private set; }

    private Func<Task> loadFunc_;

    // Runs loadFunc, remembering it so RetryAsync (wired to the Retry button) can re-run the
    // exact same load rather than the page needing its own separate retry method.
    public Task LoadAsync(Func<Task> loadFunc)
    {
        loadFunc_ = loadFunc;
        return RetryAsync();
    }

    public async Task RetryAsync()
    {
        if (loadFunc_ is null) return;

        IsLoading = true;
        ErrorMessage = null;
        try
        {
            await loadFunc_();
        }
        catch (HttpRequestException)
        {
            ErrorMessage = "Couldn't load this page — check your connection and try again.";
        }
        finally
        {
            IsLoading = false;
        }
    }
}
