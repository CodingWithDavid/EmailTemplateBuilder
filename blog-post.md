# Building an Email Template Builder with Native HTML, CSS, and Blazor (.NET 11)

Most business applications eventually need a way for users to write message templates with merge fields—things like `%%CustomerName%%`, `%%RequestNumber%%`, or `%%ApprovalLink%%`.

Teams usually reach for one of two extremes:
1. A plain `<textarea>` with a cheat sheet of tokens beside it, forcing users to type placeholders by hand and inevitably introduce typos.
2. A heavy third-party rich-text editor just to insert a few merge variables.

There is a better middle ground. Using native HTML controls (`<textarea>`, `<output>`, `<mark>`, `<details>`, `<dialog>`), modern CSS, Blazor's component model on .NET 11, and just a handful of lines of JavaScript, you can build a fast, accessible **Email Template Builder** without installing a single UI component library.

---

## What the Application Does

The application is a .NET 11 Blazor WebAssembly **Email Template Builder** built around a reusable `TokenTextArea` component.

Here is what a user can do in the workspace:

- **Switch between multiple templates** (*Request approved*, *Action required*, and *Follow-up check-in*), each with its own default subject, body, available tokens, required tokens, and sample preview data. Modified templates display an unsaved indicator dot while preserving their drafts and edit history as you switch back and forth.
- **Insert tokens at the cursor or replace selected text** in two independent editors—**Subject line** and **Email message**. Clicking a token button inserts the placeholder at the current caret position (or replaces a multi-line selection), returns focus to the `<textarea>`, places the caret immediately after the inserted token, and announces the change to screen readers via `role="status"`.
- **Inspect a live rendered preview as you type.** A side-by-side preview replaces recognized tokens with editable sample values inside a semantic `<output>` element, highlighting resolved values and flagging unknown tokens (such as `%%CustName%%`) inline with `<mark>` elements.
- **Validate templates with Blazor `<EditForm>`.** Both editors participate in standard Blazor form validation. Submitting checks for empty fields, unrecognized `%%...%%` tokens, and missing required tokens (for example, ensuring an approval email still contains `%%ApprovalLink%%`), marking invalid fields with `aria-invalid="true"` and displaying field-level validation messages.
- **Undo, redo, and reset changes in C#.** Every edit or token insertion records a snapshot so users can step backward, step forward, or reset a template to its defaults.
- **Review and test-send in a native `<dialog>`.** Once the form passes validation, clicking **Review & test send** opens a native HTML `<dialog>` modal showing the final plain-text subject and message before queuing a test email.

---

## When You Would Use This Pattern

A caret-aware `TokenTextArea` with live preview and validation is a strong fit whenever users author **structured text with dynamic placeholders** and need guardrails without the complexity of a WYSIWYG document editor:

- **Transactional email templates** — approval notices, onboarding messages, password resets, and billing reminders where missing a required link breaks the workflow.
- **SMS and push notification builders** — short, plain-text messages where character counts and exact placeholder syntax matter.
- **Support and CRM canned responses** — agent macros that merge customer names, ticket numbers, or account owners cleanly into replies.
- **Operational alerts and webhook payloads** — incident notification messages or Slack/Teams templates authored by operations staff.
- **Invoice notes, legal snippets, and contract clauses** — standardized prose that merges dates, totals, or client identifiers.
- **Prompt and workflow templates** — internal tools where operators assemble reusable instructions with named variables.

### When to Choose Something Else

This pattern is intentionally focused on plain text and lightweight templating. Look for a different tool when:
- Authors need full visual email layout editing (multi-column HTML tables, embedded images, drag-and-drop marketing blocks).
- Multiple people need simultaneous real-time collaborative editing on the same template.
- Tokens must behave as indivisible non-editable pills that cannot be partially backspaced (which requires a `contenteditable` editor model and significantly more JavaScript).

---

## How HTML, CSS, and Blazor Share the Work

A useful rule when building UI controls in Blazor is to let **HTML handle semantics**, **CSS handle layout and state feedback**, **C# own application state**, and **JavaScript bridge only the exact DOM APIs the browser does not expose elsewhere**.

### 1. Why a 7-Line JavaScript Module Is Still Needed

`TokenTextArea` keeps all text mutation in C#, but browsers only expose text-selection offsets (`selectionStart`, `selectionEnd`) and caret positioning (`setSelectionRange`) to JavaScript. Blazor has a built-in `FocusAsync()` helper on `ElementReference`, yet neither HTML, CSS, nor Blazor's `EventArgs` exposes selection offsets.

Keeping that boundary explicit produces a tiny colocated module (`Components/TokenTextArea.razor.js`) with zero event listeners and zero stored state:

```js
export function getSelection(input) {
    return [input.selectionStart, input.selectionEnd];
}

export function restoreCaret(input, position) {
    input.focus();
    input.setSelectionRange(position, position);
}
```

In `Components/TokenTextArea.razor`, C# asks JS for the current selection range, slices the string in C#, invokes `ValueChanged`, and restores focus and caret position in `OnAfterRenderAsync` once Blazor finishes updating the DOM. Wrapping those interop calls in `try/catch` for `JSException` and `JSDisconnectedException` also satisfies .NET 11's `BL0016` JS interop analyzer cleanly, and `IAsyncDisposable` disposes the module reference when the component unmounts.

### 2. Making a Custom Control Work Inside `<EditForm>`

Rather than locking `TokenTextArea` exclusively inside a form, the component accepts an optional `[CascadingParameter] private EditContext? EditContext` and `[Parameter] public Expression<Func<string>>? ValueExpression`.

- Used **standalone**, it works with plain `@bind-Value`.
- Used **inside `<EditForm>`**, it creates a `FieldIdentifier`, notifies `EditContext.NotifyFieldChanged` on both typing and token insertions, subscribes to `OnValidationStateChanged`, and sets `aria-invalid="true"` and `aria-describedby` automatically.

Because the Subject line (`Rows="2"`) and Email message (`Rows="6"`) are two separate instances of `TokenTextArea`, each maintains its own `ElementReference`, selection range, and screen-reader status region independently.

On the model side, `EmailTemplateDraft` implements `IValidatableObject` so custom token rules—rejecting unknown `%%...%%` placeholders and requiring template-specific tokens—run through standard `<DataAnnotationsValidator />` and `<ValidationMessage />`.

### 3. Safe Live Preview with Pure C# and Semantic HTML

Instead of using string replacement and rendering raw `MarkupString` (which introduces XSS risk as soon as users type HTML into a template or sample value), `TemplateTokenParser` uses a C# `[GeneratedRegex(@"%%[^%\r\n]+%%")]` matcher to split text into typed segments:

- `PlainText`
- `ResolvedToken` (matched against the active template's allowed tokens and sample data)
- `UnknownToken` (any `%%...%%` pattern not defined for the current template)

`EmailPreview.razor` renders those segments inside a native `<output>` element, wrapping resolved values in `<mark class="token-resolved">` and unrecognized tokens in `<mark class="token-unknown">`. Editable sample inputs live inside a native `<details open>` disclosure panel—giving users collapsible controls with built-in keyboard support and zero extra JavaScript.

> **Blazor CSS Isolation Tip:** When rendering `<mark>` elements dynamically with `RenderTreeBuilder` inside a component, those elements do not automatically receive the component's CSS isolation scope attribute. Scoping the rule from a static parent with `::deep` (`.email-sheet ::deep mark.token-resolved`) ensures your component's styles cleanly override defaults like Bootstrap's yellow `<mark>` background.

### 4. Using `@key` When Switching Templates

When switching between *Request approved*, *Action required*, and *Follow-up check-in*, the template switcher updates the active workspace state while preserving each template's draft and history in memory.

Keying the `<EditForm>` and both `TokenTextArea` instances with `@key` tells Blazor to treat each template's editors as distinct component instances:

```razor
<EditForm @key="_activeState.Definition.Id"
          EditContext="_activeState.EditContext"
          OnValidSubmit="OpenSendDialog"
          class="editor-card">
    ...
    <TokenTextArea @key="@($"{_activeState.Definition.Id}-body")"
                   Label="Email message"
                   Rows="6"
                   Value="@_activeState.Draft.Body"
                   ValueChanged="SetBody"
                   ValueExpression="() => _activeState.Draft.Body"
                   DescribedBy="body-validation"
                   Tokens="@_activeState.Definition.Tokens" />
</EditForm>
```

Without `@key`, Blazor would reuse the same `TokenTextArea` instance across templates, carrying over stale `_status` messages (`"Inserted Customer name."`) or pending caret offsets from the previous template.

### 5. C#-Owned Undo/Redo and Native `<dialog>`

Because C# owns every mutation to `Subject` and `Body`, adding **Undo**, **Redo**, and **Reset** does not require intercepting browser `execCommand` or DOM mutation observers. `TemplateHistory` stores immutable `TemplateSnapshot(Subject, Body)` records in two stacks, and restoring a snapshot notifies `EditContext` and calls .NET 11's `await EditContext.ValidateAsync()` so validation state stays in sync.

When the form is valid, `OnValidSubmit` opens `SendPreviewDialog`, which wraps a native HTML `<dialog>` element:
- Calling `dialog.showModal()` places the modal in the browser's top layer with a native `::backdrop`, built-in focus trapping, and Escape-key dismissal.
- Binding `@onclose` keeps Blazor's `IsOpen` boolean synchronized even when the user closes the dialog with the `Esc` key.

---

## Practical Testing Checklist

Before shipping a token editor like this to production, test these real-world edge cases:

- [ ] Insert tokens at the beginning, middle, and end of both the Subject and Message fields.
- [ ] Highlight text spanning multiple lines and replace it with a token.
- [ ] Insert into an empty field and directly next to multi-byte characters like emoji.
- [ ] Click multiple token buttons in a row and verify the caret lands immediately after each token.
- [ ] Tab to a token button, activate it with `Enter` or `Space`, and verify focus returns to the `<textarea>` while `role="status"` announces the insertion.
- [ ] Verify token buttons wrap cleanly on narrow screens and at 200% browser zoom, keeping minimum `44px` (`2.75rem`) touch targets.
- [ ] Type an unrecognized `%%Token%%` or delete a required token and confirm `<EditForm>` blocks submission and marks the field `aria-invalid="true"`.
- [ ] Switch templates after editing and confirm `@key` clears the status announcement while preserving the previous template's draft.
- [ ] Remember that client-side linting is for immediate user feedback—final token resolution, HTML encoding, and validation should always run on the server before sending real emails.

---

## Takeaways

You do not need a sprawling component library to build polished, interactive forms in Blazor. Start with semantic HTML (`<textarea>`, `<output>`, `<mark>`, `<details>`, `<dialog>`), layer on scoped CSS with accessible focus and touch-target defaults, keep state and validation in C#, and reserve JavaScript strictly for the small slice of browser APIs—like caret selection ranges and `dialog.showModal()`—that only JavaScript can reach.
