using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Routing;
using Microsoft.JSInterop;

namespace FrequentBlazor.Client.FormComponents;

/// <summary>
/// A version of the native <see cref="Microsoft.AspNetCore.Components.Forms.EditForm"/> that
/// adds auto-focus on the first field, a scroll-to-first-invalid-field on a failed submit, and
/// a guard against navigating away with unsaved changes. Genuinely inherits from
/// <c>EditForm</c> — <c>Model</c>/<c>EditContext</c>/<c>OnValidSubmit</c>/<c>OnInvalidSubmit</c>/
/// <c>OnSubmit</c> are the same inherited parameters, not redeclared, so
/// <c>&lt;EditFormEnhanced Model="room" OnValidSubmit="Save"&gt;</c> behaves exactly like
/// <c>&lt;EditForm&gt;</c> would beyond the extra behavior described here.
///
/// <para>
/// The unsaved-changes guard currently confirms via the browser's native <c>confirm()</c> —
/// an interim choice, not a final one. Once this package has its own ConfirmDialog component
/// ported over, swapping it in here is a one-line change to <see cref="HandleBeforeInternalNavigation"/>,
/// not a redesign.
/// </para>
/// <para>
/// Also auto-clears <see cref="EditContext.IsModified()"/> after a successful
/// <see cref="EditForm.OnValidSubmit"/> completes (without throwing) — otherwise the unsaved-
/// changes guard above fires on the very navigation a valid submit's own callback triggers (e.g.
/// navigating to a post-login/post-save page), which is never what a caller wants: a field that
/// was "modified" only because the user filled out and submitted the form isn't an unsaved
/// change anymore once that submission has been handled. A caller whose OnValidSubmit handler
/// completes normally but didn't actually persist anything (e.g. it displays a validation-style
/// error and returns without throwing) is responsible for calling
/// <see cref="EditContext.MarkAsUnmodified()"/>'s inverse itself if it needs the guard to still
/// fire — there's no way for this wrapper to distinguish that case from a real success.
/// </para>
/// <para>
/// Known limitation: the <see cref="EditForm.OnInvalidSubmit"/> and <see cref="EditForm.OnValidSubmit"/>
/// wrapping above captures the caller's callback once, the first time parameters are set. Swapping in a
/// different delegate on a later render isn't picked up — fine for the normal "bind once to a
/// method" usage, not for a dynamically-changing delegate.
/// </para>
/// </summary>
public class EditFormEnhanced : Microsoft.AspNetCore.Components.Forms.EditForm, IAsyncDisposable
{
    private const string JsModulePath = "./_content/FrequentBlazor.Client/editFormEnhanced.js";

    /// <summary>Whether to focus the first field automatically once the form first renders. Default true.</summary>
    [Parameter]
    public bool AutoFocus { get; set; } = true;

    /// <summary>Whether to prompt before navigating away with unsaved changes. Default true.</summary>
    [Parameter]
    public bool ConfirmUnsavedChanges { get; set; } = true;

    [Inject]
    private IJSRuntime JsRuntime { get; set; } = null!;

    private ElementReference wrapperElement_;
    private IJSObjectReference jsModule_ = null!;
    private EventCallback<EditContext> userOnInvalidSubmit_;
    private bool onInvalidSubmitWrapped_;
    private EventCallback<EditContext> userOnValidSubmit_;
    private bool onValidSubmitWrapped_;

    protected override void OnParametersSet()
    {
        if (!onInvalidSubmitWrapped_)
        {
            userOnInvalidSubmit_ = OnInvalidSubmit;
            OnInvalidSubmit = EventCallback.Factory.Create<EditContext>(this, HandleInvalidSubmit);
            onInvalidSubmitWrapped_ = true;
        }

        if (!onValidSubmitWrapped_)
        {
            userOnValidSubmit_ = OnValidSubmit;
            OnValidSubmit = EventCallback.Factory.Create<EditContext>(this, HandleValidSubmit);
            onValidSubmitWrapped_ = true;
        }

        base.OnParametersSet();
    }

    protected override void BuildRenderTree(RenderTreeBuilder builder)
    {
        builder.OpenElement(0, "div");
        builder.AddElementReferenceCapture(1, capturedRef => wrapperElement_ = capturedRef);

        if (ConfirmUnsavedChanges)
        {
            builder.OpenComponent<NavigationLock>(2);
            builder.AddComponentParameter(3, nameof(NavigationLock.OnBeforeInternalNavigation),
                EventCallback.Factory.Create<LocationChangingContext>(this, HandleBeforeInternalNavigation));
            builder.CloseComponent();
        }

        base.BuildRenderTree(builder);

        builder.CloseElement();
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        await base.OnAfterRenderAsync(firstRender);

        if (!firstRender || !AutoFocus) return;

        jsModule_ ??= await JsRuntime.InvokeAsync<IJSObjectReference>("import", JsModulePath);
        await jsModule_.InvokeVoidAsync("focusFirstInput", wrapperElement_);
    }

    private async Task HandleInvalidSubmit(EditContext editContext)
    {
        jsModule_ ??= await JsRuntime.InvokeAsync<IJSObjectReference>("import", JsModulePath);
        await jsModule_.InvokeVoidAsync("scrollToFirstInvalid", wrapperElement_);
        await userOnInvalidSubmit_.InvokeAsync(editContext);
    }

    // Only reached once validation has already passed, so any exception here is the caller's
    // handler failing, not a validation failure — let it propagate rather than swallowing it, and
    // deliberately don't mark the context unmodified in that case, since whatever the handler was
    // trying to save/do didn't complete.
    private async Task HandleValidSubmit(EditContext editContext)
    {
        await userOnValidSubmit_.InvokeAsync(editContext);
        editContext.MarkAsUnmodified();
    }

    private async Task HandleBeforeInternalNavigation(LocationChangingContext context)
    {
        if (!(EditContext?.IsModified() ?? false)) return;

        var confirmed = await JsRuntime.InvokeAsync<bool>("confirm", "You have unsaved changes. Leave anyway?");
        if (!confirmed) context.PreventNavigation();
    }

    async ValueTask IAsyncDisposable.DisposeAsync()
    {
        if (jsModule_ is not null)
        {
            await jsModule_.DisposeAsync();
        }
    }
}
