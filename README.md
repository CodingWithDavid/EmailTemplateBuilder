# Tokens — Blazor Email Template Builder (.NET 11)

A .NET 11 Blazor WebAssembly demo showcasing how to build an accessible, interactive **Email Template Builder** using native HTML controls (`<textarea>`, `<output>`, `<mark>`, `<details>`, `<dialog>`), scoped CSS, and C# state ownership—with JavaScript isolated to just the two DOM APIs the browser does not expose elsewhere (`selectionStart`/`selectionEnd` and `setSelectionRange`, plus `dialog.showModal()`).

## Features

- **Caret-aware `TokenTextArea` component** — Inserts merge tokens (such as `%%CustomerName%%` or `%%ApprovalLink%%`) at the current cursor position or replaces a multi-line selection, returns focus to the `<textarea>`, restores the caret after the inserted token, and announces the insertion via `role="status"`.
- **Two independent editors inside `<EditForm>`** — Uses `TokenTextArea` for both **Subject line** and **Email message**, integrating with cascading `EditContext`, `ValueExpression`, `aria-invalid`, `aria-describedby`, and `<ValidationMessage />`.
- **Custom C# template validation** — `EmailTemplateDraft` (`IValidatableObject`) enforces required fields, flags unknown `%%...%%` tokens, and ensures template-specific required placeholders are present before submission.
- **Live rendered preview & unknown-token linter** — Pure C# `[GeneratedRegex]` parsing renders resolved sample values and unrecognized tokens inside `<output>` with `<mark>` highlights (without `MarkupString`), paired with editable sample inputs in a native `<details>` panel.
- **Multi-template switcher using `@key`** — Switch between *Request approved*, *Action required*, and *Follow-up check-in* while preserving per-template drafts and edit history, showing unsaved-change indicators, and cleanly resetting internal component state via `@key`.
- **C#-owned Undo, Redo, and Reset** — `TemplateHistory` tracks `(Subject, Body)` snapshots in C# and syncs validation using .NET 11's `EditContext.ValidateAsync()`.
- **Native HTML `<dialog>` review modal** — Valid form submissions open a modal `<dialog>` (`showModal()` + `::backdrop` + `@onclose`) showing the rendered plain-text subject and body before queuing a test email.
- **Clean `.NET 11` build** — JS interop calls are guarded for `JSException` and `JSDisconnectedException` (0 errors, 0 `BL0016` warnings).

## Prerequisites

- [.NET 11 SDK](https://dotnet.microsoft.com/download) (`11.0.100` or later)

## Getting Started

Clone the repository and run the Blazor WebAssembly app locally:

```bash
dotnet build
dotnet run
```

By default, the app listens on the URLs configured in `Properties/launchSettings.json`:
- HTTP: `http://localhost:5124`
- HTTPS: `https://localhost:7130`

## Project Structure

```text
Tokens/
├── Components/
│   ├── TokenTextArea.razor           # Caret-aware token textarea with optional EditContext support
│   ├── TokenTextArea.razor.js        # 7-line JS bridge for selectionStart/End and setSelectionRange
│   ├── TokenTextArea.razor.css       # Scoped styles, focus rings, and 44px button targets
│   ├── EmailPreview.razor            # Live <output> preview, <mark> linter, and <details> sample data
│   ├── EmailPreview.razor.css
│   ├── SendPreviewDialog.razor       # Native HTML <dialog> modal for test-send review
│   ├── SendPreviewDialog.razor.js    # Minimal showModal() / close() helper
│   └── SendPreviewDialog.razor.css
├── Layout/
│   ├── MainLayout.razor(.css)        # Responsive matte-graphite sidebar shell
│   └── NavMenu.razor(.css)
├── Models/
│   ├── EmailTemplate.cs              # Template catalog, draft model, and IValidatableObject rules
│   ├── TemplateTokenParser.cs        # [GeneratedRegex] token parser and plain-text renderer
│   └── TemplateHistory.cs            # C# Undo / Redo snapshot stack
├── Pages/
│   ├── Home.razor(.css)              # Two-column workspace, template switcher (@key), and EditForm
│   └── NotFound.razor
├── wwwroot/
│   ├── css/app.css                   # Theme custom properties and base typography
│   └── index.html
├── blog-post.md                      # Companion blog post draft
└── Tokens.csproj
```

## Manual Testing Checklist

- [ ] Insert tokens at the beginning, middle, and end of both Subject and Message fields.
- [ ] Replace a selection spanning multiple lines.
- [ ] Insert into an empty field and next to emoji.
- [ ] Perform repeated insertions and verify the caret lands after each token.
- [ ] Tab to a token button, activate it with `Enter` or `Space`, and confirm focus returns to the textarea while `role="status"` announces the insertion.
- [ ] Type an unrecognized `%%Token%%` or remove a required token and verify `<EditForm>` blocks submission and sets `aria-invalid="true"`.
- [ ] Test Undo, Redo, and Reset after typing and token insertions.
- [ ] Switch templates and verify `@key` resets the status announcement while preserving drafts and dirty indicators.
- [ ] Verify token buttons wrap cleanly on narrow viewports and at 200% zoom.

## Production Note

Client-side token linting and live previews are strictly for authoring feedback. Final token resolution, HTML encoding, and template validation should always be performed on the server before sending real emails.
